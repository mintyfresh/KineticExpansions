using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.Controllers.Units;

namespace KineticExpansions.Conduit;

/// <summary>
/// Each round: resets Draconic Release's once-per-round use, and while the Conduit is ascendant and in
/// combat, deals Ascendance's damage to it. Ticks every round in real time and at the start of the unit's
/// turn in turn-based mode, whatever actions it takes. It sits on a feature because the game's round
/// ticker skips buffs. Out of combat it never deals damage, so the Conduit can't die in camp or dialogue.
/// </summary>
[TypeId(Guids.TypeIdAscendanceTick)]
public class AscendanceTick : UnitFactComponentDelegate, ITickEachRound
{
    public void OnNewRound()
    {
        ConduitState.ResetRound(Owner);
        if (!Owner.IsInCombat || !ConduitState.IsAscendant(Owner))
        {
            return;
        }
        var bloodline = ConduitState.Bloodline(Owner);
        int dice = ConduitMath.AscendanceDice(ConduitState.KineticistLevel(Owner), ConduitState.Over(Owner));
        if (bloodline == null || dice <= 0)
        {
            return;
        }
        var energy = (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), bloodline.Energy);
        var damage = new DamageTypeDescription { Type = DamageType.Energy, Energy = energy }
            .CreateDamage(new DiceFormula(dice, DiceType.D6), 0);
        // Ascendance's own damage ignores the Conduit's own resistance and immunity to its energy.
        damage.IgnoreImmunities = true;
        damage.IgnoreReduction = true;
        Context.TriggerRule(new RuleDealDamage(Owner, Owner, damage));
    }
}
