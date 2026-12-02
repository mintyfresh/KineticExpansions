using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.FactLogic;
using KineticExpansions.Blasts;

namespace KineticExpansions.Time;

/// <summary>
/// The Time element (docs/superpowers/specs/2026-12-01-time-element-design.md): Temporal Blast, its composites,
/// Temporal Blur and the time talents. Built like acid, from fire's blueprints; runs after acid and Noxious and
/// before the archetypes.
/// </summary>
internal static class Time
{
    private const string FireBlastProgression = "fbed3ca8c0d89124ebb3299ccf68c439";
    private const string FireClassSkills = "e76a453abe7a7304cbde17a8c123ad76";
    private const string FireKineticBladeFeature = "17fc78086533bfd4aa3818317c6210bc";
    private const string FireBlastFeature = "cbc88c4c166a0ce4a95375a0a721bd01";
    private const string ElementalFocusFire = "3d8d3d6678b901444a07984294a1bc24";
    private const string KnightFocusFire = "d4a2a75d01d1e77489ff692636a538bf";
    private const string ElementalFocusSelection = "1f3a15a3ae8a5524ab8b97f469bf4e3d";
    private const string KnightFocusSelection = "b1f296f0bd16bc242ae35d0638df82eb";

    /// <summary>Level-entry extras other tasks add to the foci (Temporal Blur at 2nd, 4th for Kinetic Knight).</summary>
    internal static readonly List<(int Primary, int Knight, string Feature)> FocusExtras = new();

    /// <summary>Steps run last, once everything else succeeded, that make Time selectable.</summary>
    internal static readonly List<Action> MakeSelectable = new();

    public static void Configure()
    {
        TimeVisuals.Configure();
        if (TimeBlasts.Build(TimeBlastKey.Temporal, TimeBlasts.TemporalBlast) == null)
        {
            throw new InvalidOperationException("Temporal Blast failed to build, so the Time element is skipped");
        }
        TemporalBlur.Configure();
        ConfigureElement();
        TimeComposites.Configure();
        TimeTalents.Configure();

        // Last: Time becomes selectable only once everything above succeeded.
        FeatureSelectionConfigurator.For(ElementalFocusSelection).AddToAllFeatures(Guids.TimeFocus).Configure();
        FeatureSelectionConfigurator.For(KnightFocusSelection).AddToAllFeatures(Guids.TimeKnightFocus).Configure();
        Acid.Acid.AddToUiGroup(Guids.TimeFocus, Guids.TimeKnightFocus);
        foreach (var step in MakeSelectable)
        {
            step();
        }
    }

    /// <summary>Steps that need other mods' content (Entropic needs KEE's void).</summary>
    public static void ConfigureLate() => TimeComposites.ConfigureLate();

    private static void ConfigureElement()
    {
        var skills = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(FireClassSkills), "TimeClassSkills", Guids.TimeClassSkills);
        foreach (var skill in skills.GetComponents<AddClassSkill>())
        {
            skill.Skill = StatType.SkillKnowledgeArcana;
        }
        skills.m_Description = LocalizationTool.GetString("Time.ClassSkills.Description");
        BlueprintCopier.Finish(skills);

        var progression = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(FireBlastProgression), "TemporalBlastProgression", Guids.TemporalBlastProgression);
        BlueprintCopier.Repoint(progression, new Dictionary<string, string>
        {
            [FireBlastFeature] = Guids.TemporalBlastFeature,
            [FireKineticBladeFeature] = Guids.TemporalKineticBladeFeature,
        }, new Dictionary<string, string>());
        progression.LevelEntries = new[] { Acid.Acid.Entry(1, Guids.TemporalBlastFeature) };
        SetText(progression, "Temporal.Name", "Temporal.Description");
        BlueprintCopier.Finish(progression);

        foreach (var (template, guid, name, knight) in new[]
        {
            (ElementalFocusFire, Guids.TimeFocus, "ElementalFocusTime", false),
            (KnightFocusFire, Guids.TimeKnightFocus, "KineticKnightElementalFocusTime", true),
        })
        {
            var focus = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(template), name, guid,
                c => c is not AddEquipmentEntity);
            var entries = new List<LevelEntry> { Acid.Acid.Entry(1, Guids.TemporalBlastProgression, Guids.TimeClassSkills) };
            entries.AddRange(FocusExtras.Select(e => Acid.Acid.Entry(knight ? e.Knight : e.Primary, e.Feature)));
            focus.LevelEntries = entries.ToArray();
            SetText(focus, "Time.Focus.Name", "Time.Focus.Description");
            BlueprintCopier.Finish(focus);
        }
    }

    internal static void SetText(BlueprintFeature feature, string nameKey, string descriptionKey)
    {
        feature.m_DisplayName = LocalizationTool.GetString(nameKey);
        feature.m_Description = LocalizationTool.GetString(descriptionKey);
        feature.m_Icon = Icons.Of(TimeBlasts.TimeIcon);
    }
}
