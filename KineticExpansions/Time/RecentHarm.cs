using BlueprintCore.Utils;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json;

namespace KineticExpansions.Time;

/// <summary>
/// A creature's recent harm (HP lost, temporary HP excluded), saved with it. Only exists while there is
/// something to remember: removed once the log empties and its turn stamps age out.
/// </summary>
public class UnitPartRecentHarm : UnitPart
{
    [JsonProperty] public HarmLog Log = new();

    /// <summary>Game-time ticks of a Chirurgeon's last two turn starts (turn-based), or -1.</summary>
    [JsonProperty] public long PreviousTurnStart = -1;
    [JsonProperty] public long CurrentTurnStart = -1;

    // A loaded record is swept like any other, so it can't outlive its history.
    public override void OnPostLoad() => RecentHarm.Track(Owner);
}

/// <summary>One damage or heal rule in progress: HP damage before it, and the HP change of rules nested inside it.</summary>
internal sealed class DamageFrame
{
    public int Before;
    public int Nested;
}

/// <summary>Reading and spending recent harm (Temporal healing and the Rewind talent).</summary>
internal static class RecentHarm
{
    /// <summary>Heals from these buffs don't spend the record: Temporal Lingering Mend's ticks, paid for at cast.</summary>
    internal static readonly HashSet<BlueprintBuff> NonSpendingHealSources = new();

    private static BlueprintFeature restorativeBlast;

    /// <summary>Game time in ticks. It advances in turn-based combat too (CombatController sets it per turn).</summary>
    public static long Now => Game.Instance.TimeController.GameTime.Ticks;

    /// <summary>HP the target lost since <paramref name="since"/> (never before the kept history), at most its missing HP.</summary>
    public static int Rewindable(UnitEntityData target, long since)
    {
        var part = target?.Get<UnitPartRecentHarm>();
        if (part == null)
        {
            return 0;
        }
        long now = Now;
        part.Log.Prune(now - HarmLogMath.HistoryTicks);
        int amount = part.Log.SumSince(System.Math.Max(since, now - HarmLogMath.HistoryTicks), target.Damage);
        Tidy(target, part, now);
        return amount;
    }

    /// <summary>Spends <paramref name="amount"/> of the target's record, newest losses first.</summary>
    public static void Spend(UnitEntityData target, int amount)
    {
        var part = target?.Get<UnitPartRecentHarm>();
        if (part == null || amount <= 0)
        {
            return;
        }
        part.Log.Spend(amount);
        Tidy(target, part, Now);
    }

    /// <summary>
    /// Where a Chirurgeon's window starts: turn-based, the start of its previous turn (the whole kept history when
    /// it has none, or it is older than that); real time, or outside the turn-based fight, the previous round's start.
    /// </summary>
    public static long ChirurgeonWindowStart(UnitEntityData caster)
    {
        long now = Now;
        long oldest = now - HarmLogMath.HistoryTicks;
        if (TurnBased.Controllers.CombatController.IsInTurnBasedCombat() && caster.IsInCombat)
        {
            long previous = caster.Get<UnitPartRecentHarm>()?.PreviousTurnStart ?? -1;
            return previous < oldest ? oldest : previous;
        }
        return now - HarmLogMath.RealTimeWindowTicks;
    }

    internal static void AddLoss(UnitEntityData target, int amount)
    {
        if (amount <= 0)
        {
            return;
        }
        long now = Now;
        var part = target.Ensure<UnitPartRecentHarm>();
        Track(target);
        part.Log.Prune(now - HarmLogMath.HistoryTicks);
        part.Log.Add(now, amount);
    }

    internal static void TurnStarted(UnitEntityData unit)
    {
        // Only once the Chirurgeon built its feature; otherwise every turn start would retry the lookup.
        if (!Main.ChirurgeonReady)
        {
            return;
        }
        restorativeBlast ??= BlueprintTool.Get<BlueprintFeature>(Guids.RestorativeBlastFeature);
        if (restorativeBlast == null || !unit.Descriptor.HasFact(restorativeBlast))
        {
            return;
        }
        var part = unit.Ensure<UnitPartRecentHarm>();
        Track(unit);
        part.PreviousTurnStart = part.CurrentTurnStart;
        part.CurrentTurnStart = Now;
    }

    /// <summary>Removes the part once it holds nothing worth keeping.</summary>
    private static void Tidy(UnitEntityData unit, UnitPartRecentHarm part, long now)
    {
        if (HarmLogMath.Expired(part.Log, part.CurrentTurnStart, now))
        {
            unit.Remove<UnitPartRecentHarm>();
            tracked.Remove(unit);
        }
    }

    // Every creature holding a record, so a sweep can drop the stale ones: a creature that is only ever damaged
    // (an enemy) or healed outside a heal rule (resting) is otherwise never tidied.
    private static readonly HashSet<UnitEntityData> tracked = new();
    private static long lastSweep = long.MinValue;

    internal static void Track(UnitEntityData unit)
    {
        if (unit != null)
        {
            tracked.Add(unit);
        }
    }

    /// <summary>
    /// An area is unloading: drop its expired records, then stop tracking creatures that stay behind (their records
    /// are saved with the area and tracked again when it loads, through OnPostLoad). The party travels on.
    /// </summary>
    internal static void AreaUnloading()
    {
        Sweep(force: true);
        var party = Game.Instance.Player?.PartyAndPets;
        tracked.RemoveWhere(u => party == null || !party.Contains(u));
    }

    /// <summary>Drops every record with nothing worth keeping. Before each save, and at most once a round otherwise.</summary>
    internal static void Sweep(bool force = false)
    {
        long now = Now;
        if (!force && now - lastSweep < HarmLogMath.RoundTicks)
        {
            return;
        }
        lastSweep = now;
        foreach (var unit in tracked.ToList())
        {
            var part = unit.Get<UnitPartRecentHarm>();
            if (part == null)
            {
                tracked.Remove(unit);
            }
            else
            {
                Tidy(unit, part, now);
            }
        }
    }
}

/// <summary>
/// Records every creature's HP losses and spends them on healing, and a Chirurgeon's turn starts. Subscribed once
/// for the session. A rule nested inside another on the same creature counts once, by itself.
/// </summary>
internal sealed class RecentHarmListener : IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleHealDamage>, ITurnBasedModeHandler,
    IUnitNewCombatRoundHandler, IUnitCombatHandler, IAreaHandler
{
    // Frames per creature for rules in progress; an entry is removed as soon as its stack empties.
    private readonly Dictionary<UnitEntityData, Stack<DamageFrame>> frames = new();

    public void OnEventAboutToTrigger(RuleDealDamage evt) => Push(evt.Target);

    public void OnEventDidTrigger(RuleDealDamage evt)
    {
        int own = Pop(evt.Target);
        RecentHarm.AddLoss(evt.Target, own);
    }

    public void OnEventAboutToTrigger(RuleHealDamage evt) => Push(evt.Target);

    public void OnEventDidTrigger(RuleHealDamage evt)
    {
        // Pop gives the HP change (damage after minus before), so a heal is negative.
        int healed = -Pop(evt.Target);
        if (healed > 0 && !(evt.SourceFact?.Blueprint is BlueprintBuff buff && RecentHarm.NonSpendingHealSources.Contains(buff)))
        {
            RecentHarm.Spend(evt.Target, healed);
        }
    }

    private void Push(UnitEntityData target)
    {
        if (target == null)
        {
            return;
        }
        if (!frames.TryGetValue(target, out var stack))
        {
            frames[target] = stack = new Stack<DamageFrame>();
        }
        stack.Push(new DamageFrame { Before = target.Damage });
    }

    /// <summary>This rule's own HP change, excluding rules nested in it; its whole change passes up to the enclosing rule.</summary>
    private int Pop(UnitEntityData target)
    {
        if (target == null || !frames.TryGetValue(target, out var stack) || stack.Count == 0)
        {
            return 0;
        }
        var frame = stack.Pop();
        int total = target.Damage - frame.Before;
        if (stack.Count > 0)
        {
            stack.Peek().Nested += total;
        }
        else
        {
            frames.Remove(target);
        }
        return total - frame.Nested;
    }

    public void HandleTurnStarted(UnitEntityData unit)
    {
        if (unit != null)
        {
            RecentHarm.TurnStarted(unit);
        }
    }

    public void HandleSurpriseRoundStarted()
    {
    }

    public void HandleRoundStarted(int round)
    {
    }

    public void HandleUnitControlChanged(UnitEntityData unit)
    {
    }

    public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck)
    {
    }

    // Sweeps: once a round during combat (any unit's new round), and when units leave combat.
    public void HandleNewCombatRound(UnitEntityData unit) => RecentHarm.Sweep();

    public void HandleUnitJoinCombat(UnitEntityData unit)
    {
    }

    public void HandleUnitLeaveCombat(UnitEntityData unit) => RecentHarm.Sweep();

    // Leaving an area: no rule in progress can finish, so in-progress frames (left behind if a rule's last step
    // was ever skipped) are dropped, and the area's creatures are no longer held.
    public void OnAreaBeginUnloading()
    {
        frames.Clear();
        RecentHarm.AreaUnloading();
    }

    public void OnAreaDidLoad()
    {
    }
}

/// <summary>
/// Before every save, drop records with nothing worth keeping, so a save only carries the recent harm of creatures
/// hurt in the last few rounds. Runs when the save routine is created, before it walks any entity's parts.
/// </summary>
[HarmonyLib.HarmonyPatch(typeof(Kingmaker.EntitySystem.Persistence.SaveManager), nameof(Kingmaker.EntitySystem.Persistence.SaveManager.SaveRoutine))]
internal static class RecentHarmSavePatch
{
    [HarmonyLib.HarmonyPrefix]
    internal static void Prefix()
    {
        try
        {
            RecentHarm.Sweep(force: true);
        }
        catch (Exception e)
        {
            Main.Log.Error($"Recent harm sweep before save failed: {e}");
        }
    }
}
