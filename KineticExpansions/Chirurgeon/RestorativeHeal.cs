using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Heals the blast's dice only (d6 per kinetic blast die, times the composite multiplier), with no
/// Constitution bonus and no +1 per die. The dice are rolled here rather than inside RuleHealDamage so
/// Lingering Mend and the substance riders can work from the rolled amount; Empower and Maximize are
/// applied here for the same reason.
/// </summary>
[TypeId(Guids.TypeIdRestorativeHeal)]
public class RestorativeHeal : ContextAction
{
    public int DiceMultiplier = 1;
    public bool Half;
    public bool Lingering;

    private const int LingeringRounds = 3;

    private static BlueprintFeature kineticBlastFeature;
    private static BlueprintBuff lingeringMendBuff;

    public override string GetCaption() => $"Restorative heal (x{DiceMultiplier}{(Half ? ", half" : "")}{(Lingering ? ", lingering" : "")})";

    public override void RunAction()
    {
        var caster = Context?.MaybeCaster;
        var target = Target?.Unit;
        if (caster == null || target == null)
        {
            return;
        }

        kineticBlastFeature ??= BlueprintTool.Get<BlueprintFeature>(GameRefs.KineticBlastFeature);
        int rank = caster.Descriptor.Progression.Features.GetRank(kineticBlastFeature);
        int dice = RestorativeMath.HealDice(rank, DiceMultiplier, Half);
        if (dice <= 0)
        {
            return;
        }

        int rolled = RulebookEvent.Dice.D(new DiceFormula(dice, DiceType.D6));
        int total = RestorativeMath.MetamagicHeal(
            rolled, dice, Context.HasMetamagic(Metamagic.Empower), Context.HasMetamagic(Metamagic.Maximize));

        if (Lingering)
        {
            var (now, perRound) = RestorativeMath.LingeringSplit(total);
            Heal(caster, target, now);
            if (perRound > 0)
            {
                ApplyLingering(target, perRound);
            }
        }
        else
        {
            Heal(caster, target, total);
        }
    }

    private void Heal(UnitEntityData caster, UnitEntityData target, int amount)
    {
        if (amount <= 0)
        {
            return;
        }
        var rule = new RuleHealDamage(caster, target, amount);
        rule.SourceFact = ContextDataHelper.GetFact();
        Context.TriggerRule(rule);
    }

    /// <summary>
    /// Fast healing for the rest of a Lingering Mend. The amount is stored in the buff's own context; the
    /// buff has no ContextCalculateSharedValue, so context recalculation never overwrites it.
    /// </summary>
    private void ApplyLingering(UnitEntityData target, int perRound)
    {
        lingeringMendBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.LingeringMendBuff);
        var buff = target.Buffs.AddBuff(lingeringMendBuff, Context, LingeringRounds.Rounds().Seconds);
        if (buff != null)
        {
            buff.Context[AbilitySharedValue.Heal] = perRound;
        }
    }
}
