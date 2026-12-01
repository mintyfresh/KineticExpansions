using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// The Cutthroat channels blasts through real light weapons, so it can't take Kinetic Blade, Extended Range,
/// Blade Whirlwind, or any infusion built on Kinetic Blade or Extended Range. Discovered from the infusion
/// selection after every mod has added to it, so modded whip and blade infusions are caught too.
/// </summary>
internal static class CutthroatInfusionExclusions
{
    public static void Configure()
    {
        var roots = new HashSet<string> { GameRefs.KineticBladeInfusion, GameRefs.ExtendedRangeInfusion };
        var excluded = new HashSet<BlueprintFeature>();
        foreach (var guid in roots.Append(GameRefs.BladeWhirlwindInfusion))
        {
            if (BlueprintTool.TryGet<BlueprintFeature>(guid, out var feature))
            {
                excluded.Add(feature);
            }
        }

        var selection = BlueprintTool.Get<BlueprintFeatureSelection>(GameRefs.InfusionSelection);
        foreach (var infusion in selection.AllFeatures.Where(f => f != null))
        {
            if (RequiresAny(infusion, roots))
            {
                excluded.Add(infusion);
            }
        }

        foreach (var infusion in excluded)
        {
            FeatureConfigurator.For(infusion)
                .AddPrerequisiteNoArchetype(Guids.CutthroatArchetype, GameRefs.KineticistClass)
                .Configure();
        }
        Main.Log.Log($"Kinetic Cutthroat: excluded infusions {string.Join(", ", excluded.Select(f => f.name))}");
    }

    private static bool RequiresAny(BlueprintFeature feature, HashSet<string> guids)
    {
        foreach (var p in feature.GetComponents<PrerequisiteFeature>())
        {
            if (p.m_Feature != null && guids.Contains(p.m_Feature.deserializedGuid.ToString()))
            {
                return true;
            }
        }
        foreach (var p in feature.GetComponents<PrerequisiteFeaturesFromList>())
        {
            if (p.m_Features != null && p.m_Features.Any(f => f != null && guids.Contains(f.deserializedGuid.ToString())))
            {
                return true;
            }
        }
        return false;
    }
}
