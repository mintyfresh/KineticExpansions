using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>
/// Caustic Hide, acid's defense: built from Searing Flesh's five blueprints (feature, burn ability, stacking
/// buff, effect feature whose rank counts the burn, and the resource that caps it at 7). The effect gives acid
/// resistance 5 per rank (5 + 5 per burn invested) and deals 1d6 acid per 4 kineticist levels to any melee
/// attacker that hits, where Searing Flesh hurts only natural and unarmed attackers.
/// </summary>
internal static class CausticHide
{
    private const string SearingFlesh = "8ad77685e64842c45a6f5b19f9086c6c";
    private const string SearingFleshAbility = "04a61f1221b79a742912cfd847b65911";
    private const string SearingFleshBuff = "c20076a00355d2b4b863892f09a8655b";
    private const string SearingFleshEffect = "642bb6097c37b3b4b8be1f46d2d9296e";
    private const string SearingFleshResource = "081b766c9a8c1b84fa0b38b46912451c";
    private const string ResistAcidIcon = "fedc77de9b7aad54ebcc43b4daf8decd";

    public static void Configure()
    {
        var map = new Dictionary<string, string>
        {
            [SearingFlesh] = Guids.CausticHide,
            [SearingFleshAbility] = Guids.CausticHideAbility,
            [SearingFleshBuff] = Guids.CausticHideBuff,
            [SearingFleshEffect] = Guids.CausticHideEffect,
            [SearingFleshResource] = Guids.CausticHideResource,
            ["cbc88c4c166a0ce4a95375a0a721bd01"] = Guids.AcidBlastFeature, // FireBlastFeature
            ["17fc78086533bfd4aa3818317c6210bc"] = Guids.AcidKineticBladeFeature, // FireKineticBladeFeature
        };
        var copies = new BlueprintScriptableObject[]
        {
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(SearingFlesh), "CausticHide", Guids.CausticHide),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintAbility>(SearingFleshAbility), "CausticHideAbility", Guids.CausticHideAbility),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintBuff>(SearingFleshBuff), "CausticHideBuff", Guids.CausticHideBuff),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(SearingFleshEffect), "CausticHideEffect", Guids.CausticHideEffect),
            BlueprintCopier.Copy(BlueprintTool.Get<BlueprintAbilityResource>(SearingFleshResource), "CausticHideResource", Guids.CausticHideResource),
        };
        foreach (var copy in copies)
        {
            BlueprintCopier.Repoint(copy, map, new Dictionary<string, string>());
            if (copy is BlueprintUnitFact fact)
            {
                fact.m_DisplayName = LocalizationTool.GetString(copy is BlueprintAbility ? "CausticHide.Ability.Name" : "CausticHide.Name");
                fact.m_Description = LocalizationTool.GetString("CausticHide.Description");
                fact.m_Icon = Icons.Of(ResistAcidIcon);
            }
        }

        var effect = (BlueprintFeature)copies[3];
        foreach (var trigger in effect.GetComponents<AddTargetAttackWithWeaponTrigger>())
        {
            trigger.CheckCategory = false;
            trigger.ActionsOnAttacker = ActionsBuilder.New()
                .DealDamage(DamageTypes.Energy(DamageEnergyType.Acid),
                    ContextDice.Value(DiceType.D6, ContextValues.Rank(AbilityRankType.DamageDice)), ignoreCritical: true)
                .Build();
        }
        // Rank = 1 + burn invested, so 5 × rank is the resistance; the resource's 7 caps it at 40.
        var resistanceRank = ContextRankConfigs.FeatureRank(Guids.CausticHideEffect, type: AbilityRankType.StatBonus)
            .WithMultiplyByModifierProgression(5);
        effect.SetComponents(effect.ComponentsArray.Concat(new BlueprintComponent[]
        {
            resistanceRank,
            new AddDamageResistanceEnergy { Type = DamageEnergyType.Acid, Value = ContextValues.Rank(AbilityRankType.StatBonus) },
            new RecalculateOnFactsChange { m_CheckedFacts = new[] { effect.ToReference<BlueprintUnitFactReference>() } },
        }).ToArray());

        foreach (var copy in copies)
        {
            BlueprintCopier.Finish(copy);
        }
    }
}
