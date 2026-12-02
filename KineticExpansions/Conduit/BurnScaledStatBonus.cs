using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// A stat modifier that follows current burn: burn / Divisor * Multiplier. Re-applied whenever burn changes,
/// like AddContextStatBonus but live (Scales' natural armor and the tiers' skill and save penalties).
/// </summary>
[AllowMultipleComponents]
[TypeId(Guids.TypeIdBurnScaledStatBonus)]
public class BurnScaledStatBonus : UnitFactComponentDelegate, IKineticistBurnValueHandler
{
    public StatType Stat;
    public ModifierDescriptor Descriptor = ModifierDescriptor.UntypedStackable;
    public int Multiplier = 1;
    public int Divisor = 1;

    public override void OnTurnOn() => Apply();

    public override void OnTurnOff() => Owner.Stats.GetStat(Stat)?.RemoveModifiersFrom(Runtime);

    public void HandleKineticistBurnValueChanged(UnitPartKineticist kineticist, int prevBurnValue, AbilityData ability)
    {
        Owner.Stats.GetStat(Stat)?.RemoveModifiersFrom(Runtime);
        Apply();
    }

    private void Apply()
    {
        int value = ConduitState.Burn(Owner) / Math.Max(1, Divisor) * Multiplier;
        if (value != 0)
        {
            Owner.Stats.GetStat(Stat)?.AddModifier(value, Runtime, Descriptor);
        }
    }
}
