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
        part.Log.Prune(now - HarmLogMath.HistoryTicks);
        part.Log.Add(now, amount);
    }

    internal static void TurnStarted(UnitEntityData unit)
    {
        restorativeBlast ??= BlueprintTool.Get<BlueprintFeature>(Guids.RestorativeBlastFeature);
        if (!unit.Descriptor.HasFact(restorativeBlast))
        {
            return;
        }
        var part = unit.Ensure<UnitPartRecentHarm>();
        part.PreviousTurnStart = part.CurrentTurnStart;
        part.CurrentTurnStart = Now;
    }

    /// <summary>Removes the part once it holds nothing worth keeping.</summary>
    private static void Tidy(UnitEntityData unit, UnitPartRecentHarm part, long now)
    {
        if (part.Log.IsEmpty && part.CurrentTurnStart < now - HarmLogMath.HistoryTicks)
        {
            unit.Remove<UnitPartRecentHarm>();
        }
    }
}

/// <summary>
/// Records every creature's HP losses and spends them on healing, and a Chirurgeon's turn starts. Subscribed once
/// for the session. A rule nested inside another on the same creature counts once, by itself.
/// </summary>
internal sealed class RecentHarmListener : IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleHealDamage>, ITurnBasedModeHandler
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
}
