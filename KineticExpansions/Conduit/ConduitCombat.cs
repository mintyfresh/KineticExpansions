using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// Combat-bound Conduit rules, subscribed once for the whole session. Ascendance hurts the Conduit at the
/// start of each of its turns, only while it is in combat, so it can never die in camp or dialogue; leaving
/// combat sheds burn above maximum, which ends Overburn's stat changes with it.
/// </summary>
internal sealed class ConduitCombat : IUnitNewCombatRoundHandler, IUnitCombatHandler
{
    public void HandleNewCombatRound(UnitEntityData unit)
    {
        ConduitState.ResetRound(unit);
        if (unit == null || !unit.IsInCombat || !ConduitState.IsAscendant(unit))
        {
            return;
        }
        var bloodline = ConduitState.Bloodline(unit);
        int dice = ConduitMath.AscendanceDice(ConduitState.KineticistLevel(unit), ConduitState.Over(unit));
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
        Rulebook.Trigger(new RuleDealDamage(unit, unit, damage));
    }

    public void HandleUnitJoinCombat(UnitEntityData unit)
    {
    }

    public void HandleUnitLeaveCombat(UnitEntityData unit)
    {
        int over = ConduitState.Over(unit);
        if (over > 0)
        {
            unit.Get<UnitPartKineticist>()?.HealBurn(over);
        }
    }
}
