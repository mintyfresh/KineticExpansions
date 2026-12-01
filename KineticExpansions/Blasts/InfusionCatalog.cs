using KineticExpansions.Acid;

namespace KineticExpansions.Blasts;

/// <summary>The game's blueprints for each infusion a new blast can get.</summary>
internal static class InfusionCatalog
{
    /// <summary>Form infusion features: a blast offers the form when its base has a variant shown only with this feature.</summary>
    public static readonly IReadOnlyDictionary<string, InfusionKey> FormFeatures = new Dictionary<string, InfusionKey>
    {
        ["cb2d9e6355dd33940b2bef49e544b0bf"] = InfusionKey.ExtendedRange,
        ["c4f4a62a325f7c14dbcace3ce34782b5"] = InfusionKey.Spindle,
        ["c684335918896ce4ab13e96cec929796"] = InfusionKey.Wall,
        ["2aad85320d0751340a0786de073ee3d5"] = InfusionKey.Torrent,
        ["7c8ded7015114e4086b3dbdd16388b29"] = InfusionKey.ExplodingArrows,
        ["3c53ee4965a13d74e81b37ae34f0861b"] = InfusionKey.Cloud,
        ["f2fa7541f18b8af4896fbaf9f2a21dfe"] = InfusionKey.Cyclone,
        ["061f5d7e659432b478668b70f6d4caae"] = InfusionKey.DeadlyEarth,
        ["00f8e4b846c367141afcd133f4a1c816"] = InfusionKey.Eruption,
        ["b5852e8287f12d34ca6f84fcc7019f07"] = InfusionKey.Spray,
        [Guids.AcidPoolFeature] = InfusionKey.AcidPool,
    };

    /// <summary>The form infusion feature for a key (the reverse of <see cref="FormFeatures"/>).</summary>
    public static string FormFeature(InfusionKey key) => FormFeatures.First(e => e.Value == key).Key;

    /// <summary>Substance infusions: the feature (prerequisite list of blast features) and the buff (lists of blast bases).</summary>
    public static readonly IReadOnlyDictionary<InfusionKey, (string Feature, string Buff)> Substances =
        new Dictionary<InfusionKey, (string, string)>
        {
            [InfusionKey.Burning] = ("228ec37705a5e5240be3ff5622c4476f", "74f5184d9bf809c419d040a1639cbe1b"),
            [InfusionKey.Entangling] = ("607539d018d03454aaac0a2c1522f7ac", "738120aad01eedb4f891eca5b784646a"),
            [InfusionKey.Bowling] = ("b3bd080eed83a9940abd97e4aa2a7341", "918b2524af5c3f647b5daa4f4e985411"),
            [InfusionKey.Pushing] = ("fbb97f35a41b71c4cbc36c5f3995b892", "f795bede8baefaf4d9d7f404ede960ba"),
            [InfusionKey.Corroding] = (Guids.CorrodingFeature, Guids.CorrodingBuff),
        };

    /// <summary>Grappling's buff lists the Wall, Cloud and Deadly Earth variant abilities rather than blast bases.</summary>
    public const string GrapplingBuff = "f69a66c0feaa4374b8ca2732ee91a373";
}
