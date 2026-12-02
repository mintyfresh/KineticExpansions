using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Components;
using KineticExpansions.Blasts;

namespace KineticExpansions.Time;

/// <summary>
/// Temporal Blur, Time's defense: built from Searing Flesh's five blueprints, as Caustic Hide is, with its
/// retaliation replaced by a miss chance for attacks against the kineticist: 10%, +5% per burn invested (the
/// effect's rank is 1 + burn), at most 45% with the resource's cap of 7.
/// </summary>
internal static class TemporalBlur
{
    private const string SearingFlesh = "8ad77685e64842c45a6f5b19f9086c6c";
    private const string SearingFleshAbility = "04a61f1221b79a742912cfd847b65911";
    private const string SearingFleshBuff = "c20076a00355d2b4b863892f09a8655b";
    private const string SearingFleshEffect = "642bb6097c37b3b4b8be1f46d2d9296e";
    private const string SearingFleshResource = "081b766c9a8c1b84fa0b38b46912451c";
    private const string BlurIcon = "14ec7a4e52e90fa47a4c8d63c69fd5c1"; // the Blur spell, as the defense's icon

    public static void Configure()
    {
        var map = new Dictionary<string, string>
        {
            [SearingFlesh] = Guids.TemporalBlur,
            [SearingFleshAbility] = Guids.TemporalBlurAbility,
            [SearingFleshBuff] = Guids.TemporalBlurBuff,
            [SearingFleshEffect] = Guids.TemporalBlurEffect,
            [SearingFleshResource] = Guids.TemporalBlurResource,
            ["cbc88c4c166a0ce4a95375a0a721bd01"] = Guids.TemporalBlastFeature, // FireBlastFeature
            ["17fc78086533bfd4aa3818317c6210bc"] = Guids.TemporalKineticBladeFeature, // FireKineticBladeFeature
        };
        var copies = new BlueprintScriptableObject[]
        {
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(SearingFlesh), "TemporalBlur", Guids.TemporalBlur),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintAbility>(SearingFleshAbility), "TemporalBlurAbility", Guids.TemporalBlurAbility),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintBuff>(SearingFleshBuff), "TemporalBlurBuff", Guids.TemporalBlurBuff),
            // The effect keeps none of Searing Flesh's components: its retaliation and rank configs go.
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(SearingFleshEffect), "TemporalBlurEffect", Guids.TemporalBlurEffect, _ => false),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintAbilityResource>(SearingFleshResource), "TemporalBlurResource", Guids.TemporalBlurResource),
        };
        foreach (var copy in copies)
        {
            BlueprintCopier.Repoint(copy, map, new Dictionary<string, string>());
            if (copy is BlueprintUnitFact fact)
            {
                fact.m_DisplayName = LocalizationTool.GetString(copy is BlueprintAbility ? "TemporalBlur.Ability.Name" : "TemporalBlur.Name");
                fact.m_Description = LocalizationTool.GetString("TemporalBlur.Description");
                fact.m_Icon = Icons.Of(BlurIcon);
            }
        }

        var effect = (BlueprintFeature)copies[3];
        effect.SetComponents(new BlueprintComponent[]
        {
            // Rank = 1 + burn invested: 5 × rank + 5 = 10% + 5% per burn, at most 45%.
            ContextRankConfigs.FeatureRank(Guids.TemporalBlurEffect)
                .WithLinearProgression(5, 5, maxProgressionValue: TimeMath.BlurMissChance(TimeMath.BlurMaxBurn)),
            new SetAttackerMissChance
            {
                m_Type = SetAttackerMissChance.Type.All,
                Value = ContextValues.Rank(),
                Conditions = new ConditionsChecker(),
            },
            new RecalculateOnFactsChange { m_CheckedFacts = new[] { effect.ToReference<BlueprintUnitFactReference>() } },
        });

        foreach (var copy in copies)
        {
            BlueprintCopier.Finish(copy);
        }
        // Gained at 2nd level from the Time focus, 4th for Kinetic Knight, as Searing Flesh.
        Time.FocusExtras.Add((2, 4, Guids.TemporalBlur));
    }
}
