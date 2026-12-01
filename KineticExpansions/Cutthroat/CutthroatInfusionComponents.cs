using BlueprintCore.Utils;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Controllers.Units;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Fan of Knives: throws the wielded weapon's charge at the nearest visible enemies within 30 feet, one attack each,
/// at most 3. WotR has no thrown light blades, so each throw is a weapon attack made at range with the
/// weapon in hand; it never leaves the hand. Charged Steel charges each hit.
/// </summary>
[TypeId(Guids.TypeIdFanOfKnivesAttack)]
public class FanOfKnivesAttack : ContextAction
{
    public int MaxTargets = 3;
    public float RangeFeet = 30;

    public override string GetCaption() => "Fan of Knives";

    public override void RunAction()
    {
        var caster = Context?.MaybeCaster;
        var weapon = caster?.Body.PrimaryHand.MaybeWeapon;
        if (caster == null || weapon == null || !ChargedSteel.Qualifies(weapon))
        {
            return;
        }
        var targets = GameHelper.GetTargetsAround(caster.Position, RangeFeet.Feet())
            // Only enemies the Cutthroat could pick out itself: in line of sight and seen (not invisible).
            .Where(u => u != caster && u.IsEnemy(caster) && !u.Descriptor.State.IsDead
                && caster.HasLOS(u) && caster.Group.Memory.ContainsVisible(u))
            .OrderBy(u => caster.DistanceTo(u))
            .Take(MaxTargets)
            .ToList();
        foreach (var target in targets)
        {
            Context.TriggerRule(new RuleAttackWithWeapon(caster, target, weapon, 0) { Reason = Context, ExtraAttack = true });
        }
    }
}

/// <summary>
/// Death by a Thousand Cuts, on the caster during its full attack: each hit on a target after the first
/// gives that target a stacking -1 to attack and AC (at most -5) until the end of the caster's next turn.
/// </summary>
[TypeId(Guids.TypeIdThousandCutsTrigger)]
public class ThousandCutsTrigger : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleAttackWithWeapon>
{
    private static BlueprintBuff penalty;
    private readonly Dictionary<UnitEntityData, int> hits = new();

    public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
    {
    }

    public void OnEventDidTrigger(RuleAttackWithWeapon evt)
    {
        if (evt.AttackRoll == null || !evt.AttackRoll.IsHit || evt.Target == null)
        {
            return;
        }
        hits.TryGetValue(evt.Target, out int count);
        hits[evt.Target] = ++count;
        if (count < 2)
        {
            return;
        }
        penalty ??= BlueprintTool.Get<BlueprintBuff>(Guids.ThousandCutsPenaltyBuff);
        var duration = PenaltyRounds.Rounds().Seconds;
        // Re-applying a rank-stacking buff only adds a rank (capped at the blueprint's 5) and keeps the first
        // application's end time, so every qualifying hit also pushes the whole stack's end time out again:
        // the penalty always lasts until the end of the caster's next turn after its latest hit.
        var buff = evt.Target.Buffs.AddBuff(penalty, Context, duration);
        buff?.SetEndTime(Kingmaker.Game.Instance.TimeController.GameTime + duration);
    }

    /// <summary>Until the end of the caster's next turn.</summary>
    private const int PenaltyRounds = 2;

    public override void OnDeactivate() => hits.Clear();
}

/// <summary>
/// Opportunist's Edge lasts until the start of the Cutthroat's next turn. In turn-based combat this feature's round tick (at the
/// start of its turn) removes it; in real time its 1-round duration ends it (see CutthroatMath.EdgeExpiresOnTick).
/// </summary>
[TypeId(Guids.TypeIdOpportunistsEdgeExpiry)]
public class OpportunistsEdgeExpiry : UnitFactComponentDelegate, ITickEachRound
{
    private static BlueprintBuff edge;

    public void OnNewRound()
    {
        if (!CutthroatMath.EdgeExpiresOnTick(TurnBased.Controllers.CombatController.IsInTurnBasedCombat(), Owner.IsInCombat))
        {
            return;
        }
        edge ??= BlueprintTool.Get<BlueprintBuff>(Guids.OpportunistsEdgeBuff);
        Owner.Buffs.RemoveFact(edge);
    }
}
