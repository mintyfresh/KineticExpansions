using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;

namespace KineticExpansions.Conduit;

/// <summary>
/// The Conduit's dragon colour pick and first-element restriction, built from discovered elements and
/// bloodlines once every mod has loaded its content.
/// </summary>
internal static class ConduitBloodlines
{
    private static readonly Dictionary<string, DiscoveredBloodline> byColourFeature = new();

    /// <summary>Colour feature GUID → the bloodline it stands for.</summary>
    public static IReadOnlyDictionary<string, DiscoveredBloodline> ByColourFeature => byColourFeature;

    public static void ConfigureSelection()
    {
        FeatureSelectionConfigurator.New("ConduitColourSelection", Guids.ConduitColourSelection)
            .SetDisplayName("Conduit.Colour.Name")
            .SetDescription("Conduit.Colour.Description")
            .SetIcon(Icons.Of(Icons.DraconicBloodlineSource))
            .SetIsClassFeature(true)
            .Configure();
    }

    public static void ConfigureLate()
    {
        var bloodlineEnergy = DraconicCatalog.Bloodlines.ToDictionary(b => b.ProgressionGuid, b => b.Energy);
        var pairings = DraconicPairing.Compute(DraconicCatalog.ElementEnergies, bloodlineEnergy);

        var colourFeatures = new List<Blueprint<BlueprintFeatureReference>>();
        foreach (var bloodline in DraconicCatalog.Bloodlines)
        {
            if (!pairings.TryGetValue(bloodline.ProgressionGuid, out var elements))
            {
                continue;
            }
            string guid = ConduitMath.DerivedGuid("Conduit.Colour", bloodline.ProgressionGuid);
            var colour = FeatureConfigurator.New($"ConduitColour{bloodline.Progression.name}", guid)
                .SetDisplayName(bloodline.Progression.m_DisplayName)
                .SetDescription("Conduit.Colour.Description")
                .SetIcon(bloodline.Progression.Icon)
                .SetIsClassFeature(true);
            foreach (var element in elements)
            {
                colour.AddPrerequisiteFeature(element, group: Prerequisite.GroupType.Any);
            }
            colour.Configure();
            colourFeatures.Add(guid);
            byColourFeature[guid] = bloodline;
        }

        FeatureSelectionConfigurator.For(Guids.ConduitColourSelection)
            .AddToAllFeatures(colourFeatures.ToArray())
            .Configure();

        // A first element with no colour of its energy can't start a Conduit (earth, and acid-less pairings).
        var allowed = new HashSet<string>(DraconicPairing.AllowedElements(pairings));

        // Within an allowed element's 1st-level blast choice, a blast dealing none of its dragons' energies
        // (water blast beside cold blast) needs the paired blast first, so the Conduit's first blast is the
        // energy blast its dragon breathes. Expanded element can still add the other blast later.
        foreach (var element in allowed)
        {
            var pairedEnergies = pairings.Where(p => p.Value.Contains(element)).Select(p => bloodlineEnergy[p.Key]).Distinct().ToList();
            foreach (var selection in DraconicCatalog.FirstLevelSelections(element))
            {
                var optionEnergies = selection.AllFeatures.Where(f => f != null)
                    .ToDictionary(f => f.AssetGuid.ToString(), f => DraconicCatalog.EnergiesGrantedBy(f));
                foreach (var restricted in DraconicPairing.RestrictedOptions(optionEnergies, pairedEnergies))
                {
                    FeatureConfigurator.For(restricted.Key)
                        .AddComponent(PrerequisiteArchetypeNeedsFeature.Create(Guids.ConduitArchetype, restricted.Value.ToArray()))
                        .Configure();
                }
            }
        }
        foreach (var element in DraconicCatalog.ElementEnergies.Keys.Where(e => !allowed.Contains(e)))
        {
            FeatureConfigurator.For(element)
                .AddPrerequisiteNoArchetype(Guids.ConduitArchetype, GameRefs.KineticistClass)
                .Configure();
        }
    }
}
