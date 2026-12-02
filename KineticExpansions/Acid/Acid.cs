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
        AcidInfusions.RegisterVariants();
        // Before any blast: registering a blast appends it to Corroding's and Acid Pool's lists.
        CausticHide.Configure();
        AcidInfusions.Configure();
        if (AcidBlasts.Build(AcidBlastKey.Acid, AcidBlasts.AcidBlast) == null)
        {
            throw new InvalidOperationException("Acid Blast failed to build, so the acid element is skipped");
        }
        // Each composite is built, wired and registered in its own error catcher (AcidBlasts.Build).
        AcidComposites.ConfigureEnergy();
        AcidComposites.ConfigurePhysical();
        ConfigureElement();
        AcidComposites.ConfigureExpandedElement();
        AcidBonusFeats.Configure();
        BlastIntegration.RegisterFocus(FocusMap(AcidGatherPowerFx.Configure()), FocusLists);

        // Last, once everything above succeeded: acid becomes selectable.
        FeatureSelectionConfigurator.For(ElementalFocusSelection).AddToAllFeatures(Guids.AcidFocus).Configure();
        FeatureSelectionConfigurator.For(KnightFocusSelection).AddToAllFeatures(Guids.AcidKnightFocus).Configure();
        // Expanded Element (Acid) only when Caustic, what it grants, was built.
        if (AcidBlasts.Built.ContainsKey(AcidBlastKey.Caustic))
        {
            AcidComposites.AddToElementSelections();
        }
        else
        {
            Main.Log.Warning("Acid: Caustic Blast is missing, so Expanded Element (Acid) isn't offered");
        }
        FeatureSelectionConfigurator.For(ExpandedDefense).AddToAllFeatures(Guids.CausticHide).Configure();
        AcidBonusFeats.AddToSelections();
        AddToUiGroup(Guids.AcidFocus, Guids.AcidKnightFocus, Guids.AcidSecondaryElement, Guids.AcidThirdElement);
    }

    private const string ExpandedDefense = "d741f298dfae8fc40b4615aaf83b6548";

    // Blueprints keyed off the element focus: Gather Power I to III, Skilled Kineticist, Elemental Engine 7 and 13.
    private static readonly string[] FocusLists =
    {
        "e6b8b31e1f8c524458dc62e8a763cfb1", "3a2bfdc8bf74c5c4aafb97591f6e4282", "82eb0c274eddd8849bb89a8e6dbc65f8",
        "56b70109d78b0444cb3ad04be3b1ee9e",
        "fd30841e0ede46769708367be0c01a49", "0e245032368c4cb9bc1a3251c669acf8",
    };

    /// <summary>
    /// Fire's focus entries become acid's: the foci, Gather Power's fire visuals become acid's, and Elemental
    /// Engine's fire effects become its acid effects. Skilled Kineticist keeps fire's bonus (both have Lore (Nature)).
    /// </summary>
    private static Dictionary<string, string> FocusMap(bool acidGatherPower) => new()
    {
        [ElementalFocusFire] = Guids.AcidFocus,
        [KnightFocusFire] = Guids.AcidKnightFocus,
        // Gather Power: acid's tinted buffs, or water's if they couldn't be made.
        ["3bcf793f91cbd104280efe590d6e4d0c"] = acidGatherPower ? Guids.AcidGatherPowerBuff : AcidGatherPowerFx.WaterBuff,
        ["63b8e8e8a453d874aa379428a089fc1f"] = acidGatherPower ? Guids.AcidGatherPowerBuffEmpowered : AcidGatherPowerFx.WaterBuffEmpowered,
        ["c0dec27b46ce44ef85d408929562b8d2"] = "e21db619021a46069ea35fa219de871c", // Elemental Engine 7: acid
        ["ea2d962dcb7343e5b92a4bf680e2fd9c"] = "38d3b79d394640bba73d4c645600370c", // Elemental Engine 13: acid
    };

    /// <summary>Steps that need other mods' content (KEE). Runs before the archetypes' late steps.</summary>
    public static void ConfigureLate()
    {
        // KEE's blast features (blueprints.txt, KEE 3.3.2). Decay needs a void blast, Rot the wood blast.
        const string gravityBlast = "969553ee365642bf9389604cf52b6035";
        const string negativeBlast = "b8d46890ceaa4b6c878d9cce68894ff4";
        const string woodBlast = "b8d12c67c67a44c383382b5e62b4460d";
        const string magmaBase = "8c25f52fce5113a4491229fd1265fc3c";
        const string magmaFeature = "408b25c6d9f223b41b935e6ec550e88d";
        bool Has(string guid) => BlueprintTool.TryGet<BlueprintFeature>(guid, out _);

        var voidBlasts = new[] { gravityBlast, negativeBlast }.Where(Has).ToList();
        if (voidBlasts.Count > 0)
        {
            // Either void blast with acid grants it; the copied conditional won't grant it twice.
            AcidBlasts.Build(AcidBlastKey.Decay, () => AcidComposites.Physical("Decay", AcidBlastKey.Decay,
                magmaBase, magmaFeature, Guids.DecayBlastBase, Guids.DecayBlastFeature, Guids.DecayKineticBladeFeature,
                Kingmaker.Enums.Damage.DamageEnergyType.Fire) with
            {
                // Half acid, half negative energy: Magma's fire half becomes acid, its bludgeoning half negative.
                Damage = DamageRewrite.Energy(Kingmaker.Enums.Damage.DamageEnergyType.Fire, Kingmaker.Enums.Damage.DamageEnergyType.Acid)
                    .Then(DamageRewrite.PhysicalToEnergy(Kingmaker.Enums.Damage.DamageEnergyType.NegativeEnergy)),
            }, voidBlasts.Select(blast => (Guids.AcidBlastProgression, blast)).ToArray());
        }
        if (Has(woodBlast))
        {
            AcidBlasts.Build(AcidBlastKey.Rot, () => AcidComposites.Physical("Rot", AcidBlastKey.Rot,
                magmaBase, magmaFeature, Guids.RotBlastBase, Guids.RotBlastFeature, Guids.RotKineticBladeFeature,
                Kingmaker.Enums.Damage.DamageEnergyType.Fire), (Guids.AcidBlastProgression, woodBlast));
        }
        Main.Log.Log($"Acid: KEE composites {(voidBlasts.Count > 0 || Has(woodBlast) ? "built" : "skipped (KEE not found)")}");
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
            // Caustic Hide at 2nd level, 4th for Kinetic Knight, as Searing Flesh.
            focus.LevelEntries = new[] { Entry(1, Guids.AcidBlastProgression, Guids.AcidClassSkills), Entry(guid == Guids.AcidKnightFocus ? 4 : 2, Guids.CausticHide) };
            SetText(focus, "Acid.Focus.Name", "Acid.Focus.Description");
            BlueprintCopier.Finish(focus);
        }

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
