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
using BlueprintCore.Actions.Builder.BasicEx;
using BlueprintCore.Actions.Builder.ContextEx;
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

    // Physical composite templates and their progressions.
    private const string WaterBlastProgression = "e4027e0fec48e8048a172c6627d4eba9";
    private const string AirBlastProgression = "6f1d86ae43adf1049834457ce5264003";
    private const string EntanglingEffectBuff = "23ae079877c3326419d015daebf447db";

    /// <summary>Sludge, Corrosive Tide and Acid Storm: half physical, half acid.</summary>
    public static void ConfigurePhysical()
    {
        // Every projectile becomes acid's; lines and the Spray cone become acid's line and cone; Wall and
        // blade effects reuse acid's tinted water ones; Deadly Earth and Cloud tint their own effect.
        foreach (var projectile in new[] { "e3954fb66cad910408998a29a38fd926", "bc49ca6e75929ff469711761c36229b1", "76678c1d607067b4f9e035d54ec08f67" })
        {
            AcidVisuals.MapProjectile(projectile, Guids.AcidProjectile);
        }
        foreach (var line in new[] { "568fede5d2d440146b58c76645588ecd", "9f395f5ccfc3b8a44b62e2ec3a36fb52", "ab5cc0b286c3e8d4db125954b874f34a" })
        {
            AcidVisuals.MapProjectile(line, Guids.AcidLineProjectile);
        }
        AcidVisuals.MapProjectile("7c469bab1991217479dcfd9d110e48b2", Guids.AcidConeProjectile);
        foreach (var wall in new[] { "8685f62931b2d8941bf2bfbd0dcf948c", "65aff92dafa2d7348b3df7f02c2e4bd1", "18b2fffb9234ff948b264e5482044824" })
        {
            AcidVisuals.Assets[wall] = AcidVisuals.Assets["098a29fefbbc4564281afa5a6887cd2c"];
        }
        foreach (var blade in new[] { "2491c436c44e98744b220e2a352454bc", "f04f564365ca488428a7e87ca21230b4", "6abb9f012f5eb8845855eeaf0cd651a9" })
        {
            AcidVisuals.Assets[blade] = AcidVisuals.Assets["98080b9ed84b7d845bc9549e99652048"];
        }
        AcidVisuals.TintInPlace("fc81af45e81426e4f9772ef5b4a53bb0"); // Deadly Earth (Magma)
        AcidVisuals.TintInPlace("da2fe32ed4e64c948965127b89524ddc"); // Cloud (Blizzard)

        if (AcidBlasts.Build(AcidBlastKey.Sludge, () => Physical("Sludge", AcidBlastKey.Sludge,
                "8c25f52fce5113a4491229fd1265fc3c", MagmaFeature, Guids.SludgeBlastBase, Guids.SludgeBlastFeature, Guids.SludgeKineticBladeFeature,
                DamageEnergyType.Fire) with { Rider = SludgeRider }) != null)
        {
            AddCompositeConditional(Guids.SludgeBlastFeature, EarthBlastProgression, Guids.AcidBlastProgression);
        }
        if (AcidBlasts.Build(AcidBlastKey.CorrosiveTide, () => Physical("CorrosiveTide", AcidBlastKey.CorrosiveTide,
                "4e2e066dd4dc8de4d8281ed5b3f4acb6", "9b7bf2754e2012e4dac135fd6c782fac", Guids.CorrosiveTideBlastBase, Guids.CorrosiveTideBlastFeature, Guids.CorrosiveTideKineticBladeFeature,
                DamageEnergyType.Electricity) with { Rider = CorrosiveTideRider }) != null)
        {
            AddCompositeConditional(Guids.CorrosiveTideBlastFeature, WaterBlastProgression, Guids.AcidBlastProgression);
        }
        if (AcidBlasts.Build(AcidBlastKey.AcidStorm, () => Physical("AcidStorm", AcidBlastKey.AcidStorm,
                "16617b8c20688e4438a803effeeee8a6", "52292a32bb5d0ab45a86621bac2c4c9a", Guids.AcidStormBlastBase, Guids.AcidStormBlastFeature, Guids.AcidStormKineticBladeFeature,
                DamageEnergyType.Cold)) != null)
        {
            AddCompositeConditional(Guids.AcidStormBlastFeature, AirBlastProgression, Guids.AcidBlastProgression);
        }
    }

    /// <summary>A physical composite whose energy half (<paramref name="energy"/>) becomes acid.</summary>
    internal static BlastSpec Physical(string key, AcidBlastKey table, string templateBase, string templateFeature,
        string baseGuid, string featureGuid, string bladeFeatureGuid, DamageEnergyType energy) => new(
        Key: key,
        TemplateBase: templateBase,
        TemplateFeature: templateFeature,
        BaseGuid: baseGuid,
        FeatureGuid: featureGuid,
        BladeFeatureGuid: bladeFeatureGuid,
        Infusions: AcidInfusionTable.For(table),
        Damage: DamageRewrite.Energy(energy, DamageEnergyType.Acid),
        Descriptor: SpellDescriptor.Acid,
        Projectiles: AcidVisuals.Projectiles,
        Assets: AcidVisuals.Assets,
        IconSource: AcidSplashIcon);

    /// <summary>Sludge: Reflex or entangled for 1 round (the Entangling infusion's effect).</summary>
    private static ActionList SludgeRider() =>
        BlueprintCore.Actions.Builder.ActionsBuilder.New().SavingThrow(Kingmaker.EntitySystem.Stats.SavingThrowType.Reflex,
            onResult: BlueprintCore.Actions.Builder.ActionsBuilder.New().ConditionalSaved(
                failed: BlueprintCore.Actions.Builder.ActionsBuilder.New().ApplyBuff(EntanglingEffectBuff, BlueprintCore.Utils.Types.ContextDuration.Fixed(1)))).Build();

    /// <summary>Corrosive Tide: Reflex or pushed 5 feet.</summary>
    private static ActionList CorrosiveTideRider() =>
        BlueprintCore.Actions.Builder.ActionsBuilder.New().SavingThrow(Kingmaker.EntitySystem.Stats.SavingThrowType.Reflex,
            onResult: BlueprintCore.Actions.Builder.ActionsBuilder.New().ConditionalSaved(
                failed: BlueprintCore.Actions.Builder.ActionsBuilder.New().Push(5, provokeAttackOfOpportunity: false))).Build();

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
