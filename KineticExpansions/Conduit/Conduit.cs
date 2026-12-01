using BlueprintCore.Blueprints.CustomConfigurators.Classes;

namespace KineticExpansions.Conduit;

/// <summary>Draconic Conduit: a Charisma-based draconic blaster (docs/spec.md).</summary>
internal static class Conduit
{
    /// <summary>Blueprints that don't depend on other mods' content. Runs from BlueprintsCache.Init.</summary>
    public static void Configure()
    {
        ConduitBurn.Configure();
        ConduitBloodlines.ConfigureSelection();
        ConduitTiers.ConfigureFrightfulPresence();
        ConfigureArchetype();
    }

    /// <summary>
    /// Blueprints built from discovered elements, bloodlines and blasts. Runs after every mod has added its
    /// content (StartGameLoader.LoadAllJson postfix).
    /// </summary>
    public static void ConfigureLate()
    {
        DraconicCatalog.Discover();
        ConduitBloodlines.ConfigureLate();
        ConduitTiers.ConfigureLate(ConduitBloodlines.ByColourFeature.Values);
    }

    internal static void ConfigureArchetype()
    {
        ArchetypeConfigurator.New("DraconicConduitArchetype", Guids.ConduitArchetype, GameRefs.KineticistClass)
            .SetLocalizedName("Conduit.Archetype.Name")
            .SetLocalizedDescription("Conduit.Archetype.Description")
            .AddToRemoveFeatures(1, ConduitBurn.BurnFeature)
            .AddToAddFeatures(1, Guids.ConduitBurnFeature, Guids.ConduitMindOverMatter, Guids.ConduitColourSelection)
            .Configure();
    }
}
