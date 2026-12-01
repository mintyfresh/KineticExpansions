using BlueprintCore.Blueprints.CustomConfigurators.Classes;

namespace KineticExpansions.Chirurgeon;

/// <summary>Kinetic Chirurgeon: turns healing-element blasts into ally healing (docs/spec.md).</summary>
internal static class Chirurgeon
{
    public static void Configure()
    {
        ChirurgeonElements.Configure();
        HealingFormInfusions.ConfigureFeatures();
        HealingSubstanceInfusions.ConfigureEffectBuffs();
        HealingBlasts.Configure();
        HealingSubstanceInfusions.Configure();
        ConfigureArchetype();
    }

    internal static void ConfigureArchetype()
    {
        ArchetypeConfigurator.New("KineticChirurgeonArchetype", Guids.ChirurgeonArchetype, GameRefs.KineticistClass)
            .SetLocalizedName("Chirurgeon.Archetype.Name")
            .SetLocalizedDescription("Chirurgeon.Archetype.Description")
            .AddToRemoveFeatures(1, GameRefs.InfusionSelection)
            .AddToAddFeatures(1, GameRefs.KineticHealerFeature, Guids.RestorativeBlastFeature)
            .Configure();
    }
}
