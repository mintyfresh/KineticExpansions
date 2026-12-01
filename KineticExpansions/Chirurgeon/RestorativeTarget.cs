using BlueprintCore.Utils;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics.Conditions;

namespace KineticExpansions.Chirurgeon;

public enum HealsWhom
{
    Living,
    UndeadOrConstruct,
    Both,
}

/// <summary>
/// Whether a Restorative heal affects its target. Water and wood heal the living; Galvanic (electric)
/// heals undead and constructs only. Ineligible targets are skipped entirely, never damaged.
/// </summary>
[TypeId(Guids.TypeIdRestorativeTarget)]
public class RestorativeTarget : ContextCondition
{
    public HealsWhom Mode;

    /// <summary>Second Breath targets only the dead; everything else only the living.</summary>
    public bool TargetDead;

    private static BlueprintUnitFact negativeEnergyAffinity;
    private static BlueprintUnitFact constructType;

    // Public, not protected: the game assembly is referenced publicized, which widens these members.
    public override string GetConditionCaption() => $"Restorative target ({Mode})";

    public override bool CheckCondition()
    {
        var unit = Target?.Unit;
        if (unit == null || unit.Descriptor.State.IsDead != TargetDead)
        {
            return false;
        }
        if (Mode == HealsWhom.Both)
        {
            return true;
        }

        negativeEnergyAffinity ??= BlueprintTool.Get<BlueprintUnitFact>(GameRefs.NegativeEnergyAffinity);
        constructType ??= BlueprintTool.Get<BlueprintUnitFact>(GameRefs.ConstructType);
        bool undeadOrConstruct = unit.Descriptor.HasFact(negativeEnergyAffinity) || unit.Descriptor.HasFact(constructType);
        return Mode == HealsWhom.UndeadOrConstruct ? undeadOrConstruct : !undeadOrConstruct;
    }
}
