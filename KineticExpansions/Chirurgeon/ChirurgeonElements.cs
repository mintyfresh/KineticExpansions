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

        // Air must lead to electric blast: a Chirurgeon may take plain air blast only once it already
        // has electric blast. Any-group, so non-Chirurgeons pass through the first prerequisite.
        ProgressionConfigurator.For(GameRefs.AirBlastProgression)
            .AddPrerequisiteNoArchetype(Guids.ChirurgeonArchetype, GameRefs.KineticistClass, group: Prerequisite.GroupType.Any)
            .AddPrerequisiteFeature(GameRefs.ElectricBlastFeature, group: Prerequisite.GroupType.Any)
            .Configure();
    }
}
