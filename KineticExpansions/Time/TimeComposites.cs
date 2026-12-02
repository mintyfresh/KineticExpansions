using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using KineticExpansions.Acid;
using KineticExpansions.Blasts;

namespace KineticExpansions.Time;

/// <summary>Time's composites (Paradox, Withering, Erosion, Entropic) and Expanded Element (Time).</summary>
internal static class TimeComposites
{
    private const string BlueFlameBase = "d29186edb20be6449b23660b39435398";
    private const string BlueFlameFeature = "89dfce413170db049b0386fff333e9e1";
    private const string MagmaBase = "8c25f52fce5113a4491229fd1265fc3c";
    private const string MagmaFeature = "408b25c6d9f223b41b935e6ec550e88d";
    private const string FireBlastProgression = "fbed3ca8c0d89124ebb3299ccf68c439";
    private const string EarthBlastProgression = "d945ac76fc6a06e44b890252824db30a";

    public static void Configure()
    {
        // Paradox (Time twice): Blue Flame's shape, all untyped, composite dice, no Con; Will or staggered.
        var paradox = TimeBlasts.Build(TimeBlastKey.Paradox, () => Spec("Paradox", TimeBlastKey.Paradox, BlueFlameBase, BlueFlameFeature,
            Guids.ParadoxBlastBase, Guids.ParadoxBlastFeature, Guids.ParadoxKineticBladeFeature,
            TimeBlasts.EnergyToDirect(DamageEnergyType.Fire), TimeVisuals.Projectiles, TimeVisuals.Assets) with { Rider = TimeRiders.Stagger });
        AcidComposites.DropPureFlame(paradox);
        ConfigureExpandedElement(offered: paradox != null);

        // Withering (with fire): half fire (with its Con/2), half untyped (dice only); Fortitude or fatigued. Tagged
        // fire, as Magma and Steam are, so Fire's Fury and Elemental Focus (Fire) apply; fire immunity is energy
        // immunity, so a fire-immune creature still takes the untyped half.
        var withering = TimeBlasts.Build(TimeBlastKey.Withering, () => Spec("Withering", TimeBlastKey.Withering, BlueFlameBase, BlueFlameFeature,
            Guids.WitheringBlastBase, Guids.WitheringBlastFeature, Guids.WitheringKineticBladeFeature,
            TimeBlasts.SplitDirect(DamageEnergyType.Fire, DamageEnergyType.Fire), TimeVisuals.Projectiles, TimeVisuals.Assets) with { Rider = TimeRiders.Fatigue, Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fire },
            (Guids.TemporalBlastProgression, FireBlastProgression));
        AcidComposites.DropPureFlame(withering);

        // Erosion (with Earth Blast, not Noxious): Magma's shape, all bludgeoning, ignoring damage reduction.
        var erosion = TimeBlasts.Build(TimeBlastKey.Erosion, () => Spec("Erosion", TimeBlastKey.Erosion, MagmaBase, MagmaFeature,
            Guids.ErosionBlastBase, Guids.ErosionBlastFeature, Guids.ErosionKineticBladeFeature,
            DamageRewrite.PhysicalForm(PhysicalDamageForm.Bludgeoning).Then(FireToBludgeoning), TimeVisuals.Projectiles, TimeVisuals.Assets),
            (Guids.TemporalBlastProgression, EarthBlastProgression));
        IgnoreReduction(erosion, physical: true, energy: null);
    }

    /// <summary>Entropic (with a KEE void blast): half negative energy ignoring energy resistance, half untyped.</summary>
    public static void ConfigureLate()
    {
        var voidBlasts = new[] { "969553ee365642bf9389604cf52b6035", "b8d46890ceaa4b6c878d9cce68894ff4" } // KEE Gravity, Negative
            .Where(g => BlueprintTool.TryGet<BlueprintFeature>(g, out _)).ToList();
        if (voidBlasts.Count == 0)
        {
            Main.Log.Log("Time: no Entropic Blast (KEE not found)");
            return;
        }
        var entropic = TimeBlasts.Build(TimeBlastKey.Entropic, () => Spec("Entropic", TimeBlastKey.Entropic, MagmaBase, MagmaFeature,
            Guids.EntropicBlastBase, Guids.EntropicBlastFeature, Guids.EntropicKineticBladeFeature,
            TimeBlasts.EnergyToDirect(DamageEnergyType.Fire).Then(DamageRewrite.PhysicalToEnergy(DamageEnergyType.NegativeEnergy)), TimeVisuals.Projectiles, TimeVisuals.Assets),
            voidBlasts.Select(b => (Guids.TemporalBlastProgression, b)).ToArray());
        IgnoreReduction(entropic, physical: false, energy: DamageEnergyType.NegativeEnergy);
    }

    private static BlastSpec Spec(string key, TimeBlastKey table, string templateBase, string templateFeature, string baseGuid, string featureGuid,
        string bladeGuid, Func<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealDamage, IEnumerable<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealDamage>> damage,
        IReadOnlyDictionary<string, string> projectiles, IReadOnlyDictionary<string, string> assets) => new(
        Key: key,
        TemplateBase: templateBase,
        TemplateFeature: templateFeature,
        BaseGuid: baseGuid,
        FeatureGuid: featureGuid,
        BladeFeatureGuid: bladeGuid,
        Infusions: TimeInfusionTable.For(table),
        Damage: damage,
        Descriptor: default,
        Projectiles: projectiles,
        Assets: assets,
        IconSource: TimeBlasts.TimeIcon);

    // Magma's fire half becomes bludgeoning for Erosion.
    private static IEnumerable<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealDamage> FireToBludgeoning(Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealDamage action) =>
        new[] { action.DamageType?.Type == DamageType.Energy && action.DamageType.Energy == DamageEnergyType.Fire ? DamageRewrite.WithPhysical(action, PhysicalDamageForm.Bludgeoning) : action };

    /// <summary>Puts the reduction-ignoring component on the composite's feature, which every holder of the blast has.</summary>
    private static void IgnoreReduction(BuiltBlast blast, bool physical, DamageEnergyType? energy)
    {
        if (blast == null)
        {
            return;
        }
        blast.Feature.SetComponents(blast.Feature.ComponentsArray.Append(new IgnoreReductionForBlast
        {
            m_Base = blast.Base.ToReference<BlueprintAbilityReference>(),
            Physical = physical,
            HasEnergy = energy.HasValue,
            Energy = energy ?? default,
        }).ToArray());
        blast.Feature.OnEnable();
    }

    // Expanded Element (Time): taking Time again grants Paradox when Time was the first element.
    private const string SecondaryElementFire = "caa7edca64af1914d9e14785beb6a143";
    private const string ThirdElementFire = "56e2fc3abed8f2247a621ac37e75f303";

    /// <param name="offered">Whether Expanded Element (Time) can be chosen: only when Paradox, what it grants, was built.</param>
    private static void ConfigureExpandedElement(bool offered)
    {
        var map = new Dictionary<string, string>
        {
            ["3d8d3d6678b901444a07984294a1bc24"] = Guids.TimeFocus, // ElementalFocusFire
            ["d4a2a75d01d1e77489ff692636a538bf"] = Guids.TimeKnightFocus,
            [BlueFlameFeature] = Guids.ParadoxBlastFeature,
            ["cbc88c4c166a0ce4a95375a0a721bd01"] = Guids.TemporalBlastFeature, // FireBlastFeature
            [FireBlastProgression] = Guids.TemporalBlastProgression,
            [SecondaryElementFire] = Guids.TimeSecondaryElement,
        };
        foreach (var (template, guid, name) in new[]
        {
            (SecondaryElementFire, Guids.TimeSecondaryElement, "SecondaryElementTime"),
            (ThirdElementFire, Guids.TimeThirdElement, "ThirdElementTime"),
        })
        {
            var element = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(template), name, guid);
            BlueprintCopier.Repoint(element, map, new Dictionary<string, string>());
            element.LevelEntries = element.LevelEntries
                .Select(e => Acid.Acid.Entry(e.Level, e.m_Features.Select(f => map.TryGetValue(f.deserializedGuid.ToString(), out var g) ? g : f.deserializedGuid.ToString()).ToArray()))
                .ToArray();
            Time.SetText(element, "Time.Focus.Name", "Time.Focus.Description");
            BlueprintCopier.Finish(element);
        }
        if (!offered)
        {
            Main.Log.Warning("Time: Paradox Blast is missing, so Expanded Element (Time) isn't offered");
            return;
        }
        Time.MakeSelectable.Add(() =>
        {
            FeatureSelectionConfigurator.For("4204bc10b3d5db440b1f52f0c375848b").AddToAllFeatures(Guids.TimeSecondaryElement).Configure();
            FeatureSelectionConfigurator.For("e2c1718828fc843479f18ab4d75ded86").AddToAllFeatures(Guids.TimeThirdElement).Configure();
            Acid.Acid.AddToUiGroup(Guids.TimeSecondaryElement, Guids.TimeThirdElement);
        });
    }
}

/// <summary>
/// On a composite's feature: that blast's damage of the given kind ignores reduction (Erosion: physical damage
/// ignores damage reduction; Entropic: its negative energy ignores energy resistance), as the game's Ascendant
/// Element marks its energy's damage.
/// </summary>
[TypeId(Guids.TypeIdIgnoreReductionForBlast)]
public class IgnoreReductionForBlast : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateDamage>
{
    public BlueprintAbilityReference m_Base;
    public bool Physical;
    public bool HasEnergy;
    public DamageEnergyType Energy;

    public void OnEventAboutToTrigger(RuleCalculateDamage evt)
    {
        var ability = evt.Reason?.Context?.SourceAbility;
        if (ability == null || (ability.AssetGuid != m_Base.deserializedGuid && ability.Parent?.AssetGuid != m_Base.deserializedGuid))
        {
            return;
        }
        foreach (var damage in evt.DamageBundle)
        {
            if ((Physical && damage is PhysicalDamage) || (HasEnergy && damage is EnergyDamage energy && energy.EnergyType == Energy))
            {
                damage.IgnoreReduction = true;
            }
        }
    }

    public void OnEventDidTrigger(RuleCalculateDamage evt)
    {
    }
}
