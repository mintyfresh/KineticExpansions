using BlueprintCore.Blueprints.CustomConfigurators.Classes;

namespace KineticExpansions.Conduit;

/// <summary>Draconic Conduit: a Charisma-based draconic blaster (docs/Archetypes.md).</summary>
internal static class Conduit
{
    /// <summary>Blueprints that don't depend on other mods' content. Runs from BlueprintsCache.Init.</summary>
    public static void Configure()
    {
        ConduitSpellbook.Configure();
        ConduitBurn.Configure();
        ConduitBloodlines.ConfigureSelection();
        ConduitTiers.ConfigureFrightfulPresence();
        DraconicRelease.Configure();
        ConfigureArchetype();
    }

    /// <summary>
    /// Blueprints built from discovered elements, bloodlines and blasts. Runs after every mod has added its
    /// content (StartGameLoader.LoadAllJson postfix).
    /// </summary>
    public static void ConfigureLate()
    {
        DraconicCatalog.Discover();
        ConduitBurn.ConfigureLate();
        ConduitBloodlines.ConfigureLate();
        ConduitTiers.ConfigureLate(ConduitBloodlines.ByColourFeature.Values);
        ConduitInfusions.ConfigureLate(ConduitBloodlines.ByColourFeature.Values.ToList());
    }

    internal static void ConfigureArchetype()
    {
        ArchetypeConfigurator.New("DraconicConduitArchetype", Guids.ConduitArchetype, GameRefs.KineticistClass)
            .SetLocalizedName("Conduit.Archetype.Name")
            .SetLocalizedDescription("Conduit.Archetype.Description")
            .AddToRemoveFeatures(1, ConduitBurn.BurnFeature)
            .AddToAddFeatures(1, Guids.ConduitBurnFeature, Guids.ConduitMindOverMatter, Guids.ConduitColourSelection)
            .SetReplaceSpellbook(Guids.ConduitSpellbook)
            .AddToAddFeatures(4, Guids.ConduitBloodlineSpells, Guids.DraconicReleaseFeature)
            // Spellcasting and Draconic Release take the utility wild talents at 4, 8, 12 and 16.
            .AddToRemoveFeatures(4, GameRefs.WildTalentSelection)
            .AddToRemoveFeatures(8, GameRefs.WildTalentSelection)
            .AddToRemoveFeatures(12, GameRefs.WildTalentSelection)
            .AddToRemoveFeatures(16, GameRefs.WildTalentSelection)
            .Configure();
    }
}
