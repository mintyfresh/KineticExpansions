using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>
/// Acid's look: green-tinted copies of the water blast's projectiles and effects, so acid blasts look like
/// kinetic blasts. Each falls back to an existing acid spell asset if its copy can't be made.
/// </summary>
internal static class AcidVisuals
{
    /// <summary>Acid green, as a hue (0 to 1). Every acid visual uses it.</summary>
    public const float Green = 0.28f;

    // Water blast sources and acid spell fallbacks.
    private const string WaterProjectile = "06e268d6a2b5a3a438c2dd52d68bfef6"; // Kinetic_WaterBlast00_Projectile
    private const string WaterLine = "f3566859ed1664543a18f1e235bc652c"; // Kinetic_WaterLine00
    private const string WaterCone = "0ebec8e9eddc29e4496e163822f68ba5"; // Kinetic_WaterBlastCone00_30Feet_Aoe
    private const string WaterWallFx = "b4dedddd430fced45be3ae71dae8c2d8"; // WallWaterBlastArea
    private const string WaterBladeFx = "d8f4e43bb516bf24cbe8e83e868df553"; // WaterKineticBladeEnchantment
    private const string AcidSplashProjectile = "d8abd128c02331a45a4f250a62722e8b"; // AcidCommonProjectile00
    private const string AcidLine = "33af0c7694f8d734397bd03e6d4b72f1"; // AcidLine00
    private const string AcidCone = "155104dfdc285f3449610e625fa85729"; // AcidCone30Feet00
    private const string AcidPitFx = "d47c78bf00c9f2048bd4b8880c105b40";
    private const string CorrosiveBladeFx = "bfafef74d59950242915a8e294e6fac0";

    /// <summary>Template projectile GUID -> acid projectile GUID, for every template acid blasts are built from.</summary>
    public static readonly Dictionary<string, string> Projectiles = new();

    /// <summary>Template effect asset id -> acid effect asset id.</summary>
    public static readonly Dictionary<string, string> Assets = new();

    /// <summary>Creates the tinted projectiles. Runs before any acid blast is built.</summary>
    public static void Configure()
    {
        FxRecolor.TintedProjectile(WaterProjectile, Guids.AcidProjectile, Green, AcidSplashProjectile);
        FxRecolor.TintedProjectile(WaterLine, Guids.AcidLineProjectile, Green, AcidLine);
        FxRecolor.TintedProjectile(WaterCone, Guids.AcidConeProjectile, Green, AcidCone);

        // Fire Blast and Blue Flame.
        Projectiles["30a5f408ea9d163418c86a7107fc4326"] = Guids.AcidProjectile; // FireCommonProjectile00
        Projectiles["cd6fbf24b5f625245960c4b8e6f58292"] = Guids.AcidProjectile; // ArrowFire00 (ricochet)
        Projectiles["7172842b720c3534897ebda2e0624c2d"] = Guids.AcidLineProjectile; // FireLine00_Head (Torrent)
        Assets["098a29fefbbc4564281afa5a6887cd2c"] = FxRecolor.Tinted(WaterWallFx, Green, AcidPitFx); // fire Wall
        Assets["98080b9ed84b7d845bc9549e99652048"] = FxRecolor.Tinted(WaterBladeFx, Green, CorrosiveBladeFx); // fire blade
    }

    /// <summary>Maps a template's own effect (one with no water counterpart) to a tinted copy of itself.</summary>
    public static void TintInPlace(string templateAssetId) =>
        Assets[templateAssetId] = FxRecolor.Tinted(templateAssetId, Green, templateAssetId);

    /// <summary>Maps another template projectile to one of the acid projectiles.</summary>
    public static void MapProjectile(string templateProjectile, string acidProjectile) =>
        Projectiles[templateProjectile] = acidProjectile;
}
