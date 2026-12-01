using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>
/// The Acid element (docs/superpowers/specs/2026-12-01-acid-element-design.md): its blasts, built from
/// base-game templates, and its element focus entries. Runs before the archetypes, so their discovery sees it.
/// </summary>
internal static class Acid
{
    // Fire's element blueprints, the template for acid's.
    private const string FireBlastProgression = "fbed3ca8c0d89124ebb3299ccf68c439";
    private const string FireClassSkills = "e76a453abe7a7304cbde17a8c123ad76";
    private const string FireKineticBladeFeature = "17fc78086533bfd4aa3818317c6210bc";
    private const string FireBlastFeature = "cbc88c4c166a0ce4a95375a0a721bd01";
    private const string ElementalFocusFire = "3d8d3d6678b901444a07984294a1bc24";
    private const string KnightFocusFire = "d4a2a75d01d1e77489ff692636a538bf";
    private const string ElementalFocusSelection = "1f3a15a3ae8a5524ab8b97f469bf4e3d";
    private const string KnightFocusSelection = "b1f296f0bd16bc242ae35d0638df82eb";
    private const string KineticistProgression = "b79e92dd495edd64e90fb483c504b8df";
    private const string AcidIcon = "0c852a2405dd9f14a8bbcfaf245ff823"; // Acid Splash

    public static void Configure()
    {
        AcidVisuals.Configure();
        if (AcidBlasts.Build(AcidBlastKey.Acid, AcidBlasts.AcidBlast) == null)
        {
            throw new InvalidOperationException("Acid Blast failed to build, so the acid element is skipped");
        }
        ConfigureElement();
    }

    /// <summary>Steps that need other mods' content (KEE). Runs before the archetypes' late steps.</summary>
    public static void ConfigureLate()
    {
    }

    private static void ConfigureElement()
    {
        var map = new Dictionary<string, string>
        {
            [FireBlastFeature] = Guids.AcidBlastFeature,
            [FireKineticBladeFeature] = Guids.AcidKineticBladeFeature,
        };
        var none = new Dictionary<string, string>();

        var skills = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(FireClassSkills), "AcidClassSkills", Guids.AcidClassSkills);
        skills.m_Description = LocalizationTool.GetString("Acid.ClassSkills.Description");
        BlueprintCopier.Finish(skills);

        var progression = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(FireBlastProgression), "AcidBlastProgression", Guids.AcidBlastProgression);
        BlueprintCopier.Repoint(progression, map, none);
        progression.LevelEntries = new[] { Entry(1, Guids.AcidBlastFeature) };
        SetText(progression, "Acid.Name", "Acid.Description");
        BlueprintCopier.Finish(progression);

        foreach (var (template, guid, name) in new[] { (ElementalFocusFire, Guids.AcidFocus, "ElementalFocusAcid"), (KnightFocusFire, Guids.AcidKnightFocus, "KineticKnightElementalFocusAcid") })
        {
            // The fire foci also add fire's body effect (AddEquipmentEntity), which acid doesn't have.
            var focus = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(template), name, guid,
                c => c is not Kingmaker.UnitLogic.FactLogic.AddEquipmentEntity);
            focus.LevelEntries = new[] { Entry(1, Guids.AcidBlastProgression, Guids.AcidClassSkills) };
            SetText(focus, "Acid.Focus.Name", "Acid.Focus.Description");
            BlueprintCopier.Finish(focus);
        }

        FeatureSelectionConfigurator.For(ElementalFocusSelection).AddToAllFeatures(Guids.AcidFocus).Configure();
        FeatureSelectionConfigurator.For(KnightFocusSelection).AddToAllFeatures(Guids.AcidKnightFocus).Configure();
        AddToUiGroup(Guids.AcidFocus, Guids.AcidKnightFocus);
    }

    /// <summary>Lists acid's element choices beside the other elements' in the class's level-up screen.</summary>
    internal static void AddToUiGroup(params string[] features)
    {
        var group = BlueprintTool.Get<BlueprintProgression>(KineticistProgression).UIGroups
            .FirstOrDefault(g => g.m_Features.Any(f => f.deserializedGuid.ToString() == ElementalFocusFire));
        foreach (var feature in features)
        {
            group?.m_Features.Add(BlueprintTool.GetRef<BlueprintFeatureBaseReference>(feature));
        }
    }

    internal static LevelEntry Entry(int level, params string[] features)
    {
        var entry = new LevelEntry { Level = level };
        entry.m_Features.AddRange(features.Select(f => BlueprintTool.GetRef<BlueprintFeatureBaseReference>(f)));
        return entry;
    }

    internal static void SetText(BlueprintFeature feature, string nameKey, string descriptionKey)
    {
        feature.m_DisplayName = LocalizationTool.GetString(nameKey);
        feature.m_Description = LocalizationTool.GetString(descriptionKey);
        feature.m_Icon = Icons.Of(AcidIcon);
    }
}
