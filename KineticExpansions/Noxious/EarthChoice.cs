using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Designers.EventConditionActionSystem.Events;
using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>
/// Earth's blast becomes a choice between Earth Blast and Noxious, as water's is between Water and Cold: a
/// selection copied from water's replaces Earth Blast in every earth focus. Metal still needs Earth Blast, and
/// pre-built earth kineticists get Earth Blast picked for the new choice.
/// </summary>
internal static class EarthChoice
{
    private const string WaterBlastSelection = "53a8c2f3543147b4d913c6de0c57c7e8";
    private const string EarthBlastProgression = "d945ac76fc6a06e44b890252824db30a";
    private const string EarthBlastFeature = "7f5f82c1108b961459c9884a0fa0f5c4";
    private const string MetalBlastFeature = "ad20bc4e586278c4996d4a81b2448998";
    private const string ElementalFocusEarth = "c6816ad80a3df9c4ea7d3b012b06bacd";
    private const string KnightFocusEarth = "d2a93ab18fcff8c419b03a2c3d573606";
    private const string SecondaryElementEarth = "956b65effbf37e5419c13100ab4385a3";
    private const string ThirdElementEarth = "c43d9c2d23e56fb428a4eb60da9ba1cb";

    /// <summary>Blueprints of pre-built earth kineticists (units and feature lists with level-up picks).</summary>
    private static readonly (string Guid, string Name)[] PreBuilt =
    {
        ("c492371c65b2b944e82f0c141bf67eef", "DuergarKineticist13_FeatureList"),
        ("17c83213a13646e9892d63d5004fd87f", "AlushynirraDemodandKineticist"),
        ("9985ef20ad8c9024e8a97176938776cd", "IvoryLabyrinthDemodandKineticist18"),
        ("6d4ee360322a3bc439c0dad1b9679bbf", "CR18_IvoryLabyrinthDemodandKineticist"),
        ("4d3485ad2fe43cd40b6cfbc1a3b9e484", "PrebuildKineticistFeatureList"),
        ("005465f689347de499a8d7d1791aedd1", "KineticistBase 1"),
        ("7081420f73029d243978c27fa3606eab", "KineticistBase"),
    };

    private static readonly HashSet<string> EarthFoci = new() { ElementalFocusEarth, KnightFocusEarth, SecondaryElementEarth, ThirdElementEarth };

    public static void Configure()
    {
        var selection = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeatureSelection>(WaterBlastSelection), "EarthBlastSelection", Guids.EarthBlastSelection);
        var choices = new[] { EarthBlastProgression, Guids.NoxiousBlastProgression }
            .Select(g => BlueprintTool.GetRef<BlueprintFeatureReference>(g)).ToArray();
        selection.m_AllFeatures = choices;
        selection.m_Features = choices;
        selection.m_DisplayName = LocalizationTool.GetString("Earth.BlastSelection.Name");
        selection.m_Description = LocalizationTool.GetString("Earth.BlastSelection.Description");
        BlueprintCopier.Finish(selection);

        MetalNeedsEarthBlast();
        foreach (var (focus, level) in new[] { (ElementalFocusEarth, 1), (KnightFocusEarth, 1), (SecondaryElementEarth, 7), (ThirdElementEarth, 15) })
        {
            ReplaceEarthBlast(focus, level);
        }
        FixPreBuilt();
    }

    /// <summary>In one focus's level entries, Earth Blast becomes the choice (new entry objects, never edited in place).</summary>
    private static void ReplaceEarthBlast(string focus, int level)
    {
        var progression = BlueprintTool.Get<BlueprintProgression>(focus);
        progression.LevelEntries = progression.LevelEntries.Select(entry =>
        {
            var features = entry.m_Features.Select(f => f.deserializedGuid.ToString() == EarthBlastProgression ? Guids.EarthBlastSelection : f.deserializedGuid.ToString()).ToArray();
            return Acid.Acid.Entry(entry.Level, features);
        }).ToArray();
        if (!progression.LevelEntries.Any(e => e.Level == level && e.m_Features.Any(f => f.deserializedGuid.ToString() == Guids.EarthBlastSelection)))
        {
            Main.Log.Warning($"Noxious: {progression.name} had no Earth Blast at level {level} to replace");
        }
    }

    /// <summary>
    /// Expanded Element (earth) granted Metal from a one-time trigger and Earth Blast outright when missing.
    /// Now it grants a helper that adds Metal once the character has Earth Blast (checked again at every level
    /// gain, so picking Earth Blast at the same level-up counts), and no longer grants Earth Blast itself.
    /// </summary>
    private static void MetalNeedsEarthBlast()
    {
        FeatureConfigurator.New("NoxiousMetalGrant", Guids.MetalGrantFeature)
            .SetHideInUI(true)
            .SetHideInCharacterSheetAndLevelUp(true)
            .AddFeatureIfHasFact(checkedFact: EarthBlastFeature, feature: MetalBlastFeature)
            .Configure();
        foreach (var guid in new[] { SecondaryElementEarth, ThirdElementEarth })
        {
            var element = BlueprintTool.Get<BlueprintProgression>(guid);
            element.SetComponents(element.ComponentsArray
                .Where(c => !(c is AddFeatureIfHasFact add && add.m_CheckedFact?.deserializedGuid.ToString() == EarthBlastFeature && add.Not))
                .ToArray());
            foreach (var trigger in element.GetComponents<ActivateTrigger>())
            {
                foreach (var add in trigger.Actions.Actions.OfType<AddFact>().Where(a => a.m_Fact?.deserializedGuid.ToString() == MetalBlastFeature))
                {
                    add.m_Fact = BlueprintTool.GetRef<BlueprintUnitFactReference>(Guids.MetalGrantFeature);
                }
            }
            element.OnEnable();
        }
    }

    /// <summary>Pre-built earth kineticists pick Earth Blast for each earth choice their level-ups now meet.</summary>
    private static void FixPreBuilt()
    {
        int fixedCount = 0;
        foreach (var (guid, name) in PreBuilt)
        {
            if (!BlueprintTool.TryGet<BlueprintScriptableObject>(guid, out var blueprint))
            {
                Main.Log.Warning($"Noxious: pre-built earth kineticist {name} not found; it may lack Earth Blast");
                continue;
            }
            foreach (var levels in blueprint.GetComponents<AddClassLevels>())
            {
                int earthPicks = levels.Selections.SelectMany(s => s.m_Features ?? new BlueprintFeatureReference[0])
                    .Count(f => f != null && EarthFoci.Contains(f.deserializedGuid.ToString()));
                if (earthPicks == 0 || levels.Selections.Any(s => s.m_Selection?.deserializedGuid.ToString() == Guids.EarthBlastSelection))
                {
                    continue;
                }
                levels.Selections = levels.Selections.Append(new SelectionEntry
                {
                    m_Selection = BlueprintTool.GetRef<BlueprintFeatureSelectionReference>(Guids.EarthBlastSelection),
                    m_Features = Enumerable.Repeat(BlueprintTool.GetRef<BlueprintFeatureReference>(EarthBlastProgression), earthPicks).ToArray(),
                }).ToArray();
                fixedCount++;
            }
            Main.Log.Log($"Noxious: {name} picks Earth Blast for the earth blast choice");
        }
        Main.Log.Log($"Noxious: {fixedCount} pre-built earth kineticist level-ups pick Earth Blast");
    }
}
