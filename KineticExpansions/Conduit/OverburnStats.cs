using BlueprintCore.Utils;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// Overburn's stat changes: +1 Charisma and -1 Constitution (Wisdom if undead) per point of burn above
/// maximum, never taking the penalised score below 1. They are buff modifiers, not ability damage. Max burn
/// ignores the Charisma: it is a resource snapshot the game only refreshes on rest or when the burn feature
/// reactivates, never mid-combat, and the buff ends with combat.
/// </summary>
[TypeId(Guids.TypeIdOverburnStats)]
public class OverburnStats : UnitFactComponentDelegate, IKineticistBurnValueHandler
{
    private static BlueprintUnitFact negativeEnergyAffinity;

    public override void OnTurnOn() => Apply();

    public override void OnTurnOff() => Remove();

    public void HandleKineticistBurnValueChanged(UnitPartKineticist kineticist, int prevBurnValue, AbilityData ability)
    {
        Remove();
        Apply();
    }

    private StatType PenalisedStat()
    {
        negativeEnergyAffinity ??= BlueprintTool.Get<BlueprintUnitFact>(GameRefs.NegativeEnergyAffinity);
        return Owner.Descriptor.HasFact(negativeEnergyAffinity) ? StatType.Wisdom : StatType.Constitution;
    }

    private void Apply()
    {
        int over = ConduitState.Over(Owner);
        if (over <= 0)
        {
            return;
        }
        Owner.Stats.GetStat(StatType.Charisma).AddModifier(over, Runtime, ModifierDescriptor.UntypedStackable);
        var penalised = Owner.Stats.GetStat(PenalisedStat());
        int penalty = ConduitMath.OverburnPenalty(over, penalised.ModifiedValue);
        if (penalty > 0)
        {
            penalised.AddModifier(-penalty, Runtime, ModifierDescriptor.UntypedStackable);
        }
    }

    private void Remove()
    {
        Owner.Stats.GetStat(StatType.Charisma).RemoveModifiersFrom(Runtime);
        Owner.Stats.GetStat(StatType.Constitution).RemoveModifiersFrom(Runtime);
        Owner.Stats.GetStat(StatType.Wisdom).RemoveModifiersFrom(Runtime);
    }
}
