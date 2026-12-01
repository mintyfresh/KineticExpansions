using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>Acid's composite blasts and how a kineticist gains them.</summary>
internal static class AcidComposites
{
    private const string BlueFlameBase = "d29186edb20be6449b23660b39435398";
    private const string BlueFlameFeature = "89dfce413170db049b0386fff333e9e1";
    private const string PureFlameInfusionBuff = "1b9f7db78467ff34ab2e1c0f86cdaa77";
    private const string AcidSplashIcon = "0c852a2405dd9f14a8bbcfaf245ff823";
    private const string CompositeBlastBuff = "cb30a291c75def84090430fbf2b5c05e";
    private const string MagmaFeature = "408b25c6d9f223b41b935e6ec550e88d";
    private const string EarthBlastProgression = "d945ac76fc6a06e44b890252824db30a";
    public const string FireBlastProgression = "fbed3ca8c0d89124ebb3299ccf68c439";

    /// <summary>The Blue Flame template's visuals, mapped to acid's.</summary>
    private static void MapBlueFlameVisuals()
    {
        AcidVisuals.MapProjectile("e72b90d2ddaae204297120233a74b236", Guids.AcidProjectile); // Kinetic_BlueFlame00_Projectile
        AcidVisuals.MapProjectile("798cd7f47c65e794bba6d7f696b6ef87", Guids.AcidLineProjectile); // Kinetic_BlueFlameLine00
        AcidVisuals.Assets["0d7292baf0315aa468c04307a64ad006"] = AcidVisuals.Assets["098a29fefbbc4564281afa5a6887cd2c"]; // Wall
        AcidVisuals.Assets["fafefd27475150f499b5c7275a851f2f"] = AcidVisuals.Assets["98080b9ed84b7d845bc9549e99652048"]; // blade
    }

    /// <summary>Caustic Blast and Searing Acid, both built from Blue Flame.</summary>
    public static void ConfigureEnergy()
    {
        MapBlueFlameVisuals();
        Dissolution.Configure();

        var caustic = AcidBlasts.Build(AcidBlastKey.Caustic, () => new BlastSpec(
            Key: "Caustic",
            TemplateBase: BlueFlameBase,
            TemplateFeature: BlueFlameFeature,
            BaseGuid: Guids.CausticBlastBase,
            FeatureGuid: Guids.CausticBlastFeature,
            BladeFeatureGuid: Guids.CausticKineticBladeFeature,
            Infusions: AcidInfusionTable.For(AcidBlastKey.Caustic),
            Damage: DamageRewrite.Energy(DamageEnergyType.Fire, DamageEnergyType.Acid),
            Descriptor: SpellDescriptor.Acid,
            Projectiles: AcidVisuals.Projectiles,
            Assets: AcidVisuals.Assets,
            IconSource: AcidSplashIcon) { Rider = Dissolution.Rider });
        if (caustic != null)
        {
            DropPureFlame(caustic);
        }

        var searing = AcidBlasts.Build(AcidBlastKey.SearingAcid, () => new BlastSpec(
            Key: "SearingAcid",
            TemplateBase: BlueFlameBase,
            TemplateFeature: BlueFlameFeature,
            BaseGuid: Guids.SearingAcidBlastBase,
            FeatureGuid: Guids.SearingAcidBlastFeature,
            BladeFeatureGuid: Guids.SearingAcidKineticBladeFeature,
            Infusions: AcidInfusionTable.For(AcidBlastKey.SearingAcid),
            Damage: DamageRewrite.Split(DamageEnergyType.Fire, DamageEnergyType.Fire, DamageEnergyType.Acid),
            Descriptor: SpellDescriptor.Fire | SpellDescriptor.Acid,
            Projectiles: AcidVisuals.Projectiles,
            Assets: AcidVisuals.Assets,
            IconSource: AcidSplashIcon));
        if (searing != null)
        {
            DropPureFlame(searing);
            AddCompositeConditional(Guids.SearingAcidBlastFeature, FireBlastProgression, Guids.AcidBlastProgression);
        }
    }

    /// <summary>
    /// Blue Flame's Wall spawns a different area while Pure Flame is active; acid has no Pure Flame, so the
    /// copied Wall always spawns its normal area.
    /// </summary>
    private static void DropPureFlame(BuiltBlast blast)
    {
        if (!blast.Variants.TryGetValue(InfusionKey.Wall, out var wall))
        {
            return;
        }
        var run = wall.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>();
        run.Actions.Actions = run.Actions.Actions.SelectMany(action =>
            action is Conditional conditional && conditional.ConditionsChecker.Conditions.Any(c =>
                c is ContextConditionCasterHasFact has && has.m_Fact?.deserializedGuid.ToString() == PureFlameInfusionBuff)
                ? conditional.IfFalse.Actions
                : new[] { action }).ToArray();
        ElementCloner.Adopt(wall);
    }

    /// <summary>
    /// A kineticist with both progressions gains the composite: an entry in the game's CompositeBlastBuff,
    /// copied from Magma's (earth + fire) and repointed, which re-runs whenever a new element is gained.
    /// </summary>
    public static void AddCompositeConditional(string compositeFeature, string progressionA, string progressionB)
    {
        var buff = BlueprintTool.Get<BlueprintBuff>(CompositeBlastBuff);
        var actions = buff.GetComponent<AddFactContextActions>().Activated;
        var magma = actions.Actions.OfType<Conditional>().First(c =>
            c.IfTrue.Actions.OfType<ContextActionAddFeature>().Any(a => a.m_PermanentFeature?.deserializedGuid.ToString() == MagmaFeature));
        var copy = ElementCloner.Clone(magma);
        BlueprintCopier.RepointCopy(copy, new Dictionary<string, string>
        {
            [MagmaFeature] = compositeFeature,
            [EarthBlastProgression] = progressionA,
            [FireBlastProgression] = progressionB,
        });
        actions.Actions = actions.Actions.Append(copy).ToArray();
        ElementCloner.Adopt(buff);
    }

    // Expanded Element: taking acid a second time grants Caustic Blast, as fire twice grants Blue Flame.
    private const string SecondaryElementFire = "caa7edca64af1914d9e14785beb6a143";
    private const string ThirdElementFire = "56e2fc3abed8f2247a621ac37e75f303";
    private const string SecondaryElementSelection = "4204bc10b3d5db440b1f52f0c375848b";
    private const string ThirdElementSelection = "e2c1718828fc843479f18ab4d75ded86";

    public static void ConfigureExpandedElement()
    {
        var map = new Dictionary<string, string>
        {
            ["3d8d3d6678b901444a07984294a1bc24"] = Guids.AcidFocus, // ElementalFocusFire
            ["d4a2a75d01d1e77489ff692636a538bf"] = Guids.AcidKnightFocus,
            [BlueFlameFeature] = Guids.CausticBlastFeature,
            ["cbc88c4c166a0ce4a95375a0a721bd01"] = Guids.AcidBlastFeature, // FireBlastFeature
            [FireBlastProgression] = Guids.AcidBlastProgression,
            [SecondaryElementFire] = Guids.AcidSecondaryElement,
        };
        foreach (var (template, guid, name) in new[]
        {
            (SecondaryElementFire, Guids.AcidSecondaryElement, "SecondaryElementAcid"),
            (ThirdElementFire, Guids.AcidThirdElement, "ThirdElementAcid"),
        })
        {
            var element = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(template), name, guid);
            BlueprintCopier.Repoint(element, map, new Dictionary<string, string>());
            element.LevelEntries = element.LevelEntries
                .Select(e => Acid.Entry(e.Level, e.m_Features.Select(f => map.TryGetValue(f.deserializedGuid.ToString(), out var g) ? g : f.deserializedGuid.ToString()).ToArray()))
                .ToArray();
            Acid.SetText(element, "Acid.Focus.Name", "Acid.Focus.Description");
            BlueprintCopier.Finish(element);
        }
        FeatureSelectionConfigurator.For(SecondaryElementSelection).AddToAllFeatures(Guids.AcidSecondaryElement).Configure();
        FeatureSelectionConfigurator.For(ThirdElementSelection).AddToAllFeatures(Guids.AcidThirdElement).Configure();
        Acid.AddToUiGroup(Guids.AcidSecondaryElement, Guids.AcidThirdElement);
    }
}
