using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using KineticExpansions.Blasts;

namespace KineticExpansions;

/// <summary>
/// Fills in "Prerequisite For" on the features the mod's blueprints require. The game doesn't work this out:
/// each feature stores the list (BlueprintFeature.IsPrerequisiteFor), naming every feature with a
/// PrerequisiteFeature on it. Fire's focus lists Kineticist Bonus Feat — Fire, Iron Will lists the selections
/// that require it, and Fire Blast lists Searing Flesh. Covers the mod's named blueprints and its copies, but
/// not features generated per discovered source, such as the Draconic Conduit's dragon colours, which would
/// otherwise list Conduit-only choices on every kineticist's element.
/// </summary>
internal static class PrerequisiteLinks
{
    public static void Run()
    {
        var owners = BlueprintCheck.ModGuids()
            .Select(g => BlueprintTool.TryGet<SimpleBlueprint>(g, out var bp) ? bp : null)
            .Concat(BlueprintCopier.Created)
            .OfType<BlueprintFeature>()
            .Distinct();
        int added = 0;
        foreach (var owner in owners)
        {
            foreach (var prerequisite in owner.GetComponents<PrerequisiteFeature>())
            {
                if (prerequisite.m_Feature?.Get() is not { } target)
                {
                    continue;
                }
                target.IsPrerequisiteFor ??= new List<BlueprintFeatureReference>();
                if (target.IsPrerequisiteFor.Any(r => r?.deserializedGuid == owner.AssetGuid))
                {
                    continue;
                }
                target.IsPrerequisiteFor.Add(owner.ToReference<BlueprintFeatureReference>());
                added++;
            }
        }
        Main.Log.Log($"Prerequisite links: {added} added");
    }
}
