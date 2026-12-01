using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Heals the blast's dice only (d6 per kinetic blast die, times the composite multiplier), with no
/// Constitution bonus and no +1 per die. Metamagic is honoured the same way ContextActionHealTarget does.
/// </summary>
[TypeId(Guids.TypeIdRestorativeHeal)]
public class RestorativeHeal : ContextAction
{
    public int DiceMultiplier = 1;
    public bool Half;
    public bool Lingering;

    private static BlueprintFeature kineticBlastFeature;

    public override string GetCaption() => $"Restorative heal (x{DiceMultiplier}{(Half ? ", half" : "")})";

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

        var rule = new RuleHealDamage(caster, target, new DiceFormula(dice, DiceType.D6), 0);
        if (Context.HasMetamagic(Metamagic.Empower))
        {
            rule.Empower.Set(value: true, Metamagic.Empower);
        }
        if (Context.HasMetamagic(Metamagic.Maximize))
        {
            rule.CalculationType.Set(DamageCalculationType.Maximized, Metamagic.Maximize);
        }
        Context.TriggerRule(rule);
    }
}
