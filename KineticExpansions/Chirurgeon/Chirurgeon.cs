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
        Metahealer.Configure();
        ConfigureArchetype();
    }

    internal static void ConfigureArchetype()
    {
        var archetype = ArchetypeConfigurator.New("KineticChirurgeonArchetype", Guids.ChirurgeonArchetype, GameRefs.KineticistClass)
            .SetLocalizedName("Chirurgeon.Archetype.Name")
            .SetLocalizedDescription("Chirurgeon.Archetype.Description")
            .AddToRemoveFeatures(1, GameRefs.InfusionSelection)
            .AddToAddFeatures(1, GameRefs.KineticHealerFeature, Guids.RestorativeBlastFeature);

        // Metahealer replaces metakinesis at each level it is gained, and Metakinetic Master at 19,
        // so damage blasts never get metakinesis.
        foreach (var kind in Metahealer.All)
        {
            archetype
                .AddToRemoveFeatures(kind.Level, kind.ReplacedFeature)
                .AddToAddFeatures(kind.Level, kind.Feature);
        }
        archetype
            .AddToRemoveFeatures(19, GameRefs.MetakinesisMaster)
            .AddToAddFeatures(19, Guids.MetahealerMasterSelection);

        archetype.Configure();
    }
}
