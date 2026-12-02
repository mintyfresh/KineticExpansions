using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// First element must heal: water or air (and KEE wood, added later). The shared ElementalFocusSelection
/// is kept because base infusions and blast visibility require it; Fire and Earth are excluded with
/// prerequisites instead, the same way Kinetic Sharpshooter excludes infusions.
/// </summary>
internal static class ChirurgeonElements
{
    public static void Configure()
    {
        ProgressionConfigurator.For(GameRefs.ElementalFocusFire)
            .AddPrerequisiteNoArchetype(Guids.ChirurgeonArchetype, GameRefs.KineticistClass)
            .Configure();
        ProgressionConfigurator.For(GameRefs.ElementalFocusEarth)
            .AddPrerequisiteNoArchetype(Guids.ChirurgeonArchetype, GameRefs.KineticistClass)
            .Configure();
        // Acid and Time aren't healing elements either (acid's composites heal only through a healing partner).
        foreach (var focus in new[] { Guids.AcidFocus, Guids.TimeFocus }.Where(f => BlueprintCore.Utils.BlueprintTool.TryGet<Kingmaker.Blueprints.Classes.BlueprintProgression>(f, out _)))
        {
            ProgressionConfigurator.For(focus)
                .AddPrerequisiteNoArchetype(Guids.ChirurgeonArchetype, GameRefs.KineticistClass)
                .Configure();
        }

        // Air must lead to electric blast: a Chirurgeon may take plain air blast only once it already
        // has electric blast. Other kineticists are unaffected.
        ProgressionConfigurator.For(GameRefs.AirBlastProgression)
            .AddComponent(PrerequisiteArchetypeNeedsFeature.Create(Guids.ChirurgeonArchetype, GameRefs.ElectricBlastFeature))
            .Configure();
    }
}
