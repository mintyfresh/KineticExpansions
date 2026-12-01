using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes.Selection;
using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>
/// Kineticist Bonus Feat — Acid: the wild talent every element has that grants a bonus feat from a themed list.
/// Fire's is four selections that swap each base feat for its upgrade once taken (Iron Will to Improved Iron
/// Will, Dazzling Display to Dreadful Carnage); acid's are copies with the same shape. Acid blinds, sickens and
/// eats through armor: Improved and Greater Dirty Trick, Improved and Greater Sunder, and Toughness.
/// </summary>
internal static class AcidBonusFeats
{
    private static readonly (string Fire, string Acid)[] Selections =
    {
        ("4d14baf0ee4da2a4cb05fb4312921ee4", Guids.AcidBonusFeat),
        ("0e0207491a09a9e428409c4a1b2871a3", Guids.AcidBonusFeat1),
        ("cd107bf355f84b64f9f472ca288c208b", Guids.AcidBonusFeat2),
        ("0213c0c9062203540bd0365cbde44b99", Guids.AcidBonusFeat3),
    };

    private const string WildTalentSelection = "5c883ae0cd6d7d5448b7a420f51f8459";
    private const string ExtraWildTalentSelection = "0f73730cf1b44ee882671e55d5f6e471";

    public static void Configure()
    {
        var map = new Dictionary<string, string>
        {
            ["3d8d3d6678b901444a07984294a1bc24"] = Guids.AcidFocus, // ElementalFocusFire
            ["caa7edca64af1914d9e14785beb6a143"] = Guids.AcidSecondaryElement,
            ["56e2fc3abed8f2247a621ac37e75f303"] = Guids.AcidThirdElement,
            ["d4a2a75d01d1e77489ff692636a538bf"] = Guids.AcidKnightFocus,
            ["175d1577bb6c9a04baf88eec99c66334"] = "ed699d64870044b43bb5a7fbe3f29494", // Iron Will -> Improved Dirty Trick
            ["3ea2215150a1c8a4a9bfed9d9023903e"] = "52c6b07a68940af41b270b3710682dc7", // Improved Iron Will -> Greater Dirty Trick
            ["bcbd674ec70ff6f4894bb5f07b6f4095"] = "9719015edcbf142409592e2cbaab7fe1", // Dazzling Display -> Improved Sunder
            ["fc37b70e3d064a147a3a99db4a86ee12"] = "54d824028117e884a8f9356c7c66149b", // Dreadful Carnage -> Greater Sunder
            ["86d93a5891d299d4983bdc6ef3987afd"] = "d09b20029e9abfe4480b356c92095623", // Persuasive -> Toughness
        };
        foreach (var (fire, acid) in Selections)
        {
            var source = BlueprintTool.Get<BlueprintFeatureSelection>(fire);
            var copy = BlueprintCopier.Copy(source, source.name.Replace("Fire", "Acid"), acid);
            BlueprintCopier.Repoint(copy, map, new Dictionary<string, string>());
            Acid.SetText(copy, "Acid.BonusFeat.Name", "Acid.BonusFeat.Description");
            BlueprintCopier.Finish(copy);
        }
    }

    /// <summary>Offers the talent wherever fire's is offered. Run last, with acid's other selection entries.</summary>
    public static void AddToSelections()
    {
        var all = Selections.Select(s => (Blueprint<Kingmaker.Blueprints.BlueprintFeatureReference>)s.Acid).ToArray();
        FeatureSelectionConfigurator.For(WildTalentSelection).AddToAllFeatures(all).Configure();
        FeatureSelectionConfigurator.For(ExtraWildTalentSelection).AddToAllFeatures(all).Configure();
    }
}
