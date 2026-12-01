using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>
/// Acid's look: green-tinted copies of the water blast's projectiles and effects, so acid blasts look like
/// kinetic blasts. A copy whose tint fails keeps water's colours.
/// </summary>
internal static class AcidVisuals
{
    /// <summary>Acid green, as a hue (0 to 1). Every acid visual uses it.</summary>
    public const float Green = 0.28f;

    // Water blast sources.
    private const string WaterProjectile = "06e268d6a2b5a3a438c2dd52d68bfef6"; // Kinetic_WaterBlast00_Projectile
    private const string WaterLine = "f3566859ed1664543a18f1e235bc652c"; // Kinetic_WaterLine00
    private const string WaterCone = "0ebec8e9eddc29e4496e163822f68ba5"; // Kinetic_WaterBlastCone00_30Feet_Aoe
    private const string WaterWallFx = "b4dedddd430fced45be3ae71dae8c2d8"; // WallWaterBlastArea
    private const string WaterBladeFx = "d8f4e43bb516bf24cbe8e83e868df553"; // WaterKineticBladeEnchantment
    private const string WaterPrecastFx = "705bc7676de67a4449986d9c69876486"; // water blasts' caster effect, precast
    private const string WaterCastFx = "e05061bbc743af545b923c88662c9e65"; // and on cast

    /// <summary>Template projectile GUID -> acid projectile GUID, for every template acid blasts are built from.</summary>
    public static readonly Dictionary<string, string> Projectiles = new();

    /// <summary>Template effect asset id -> acid effect asset id.</summary>
    public static readonly Dictionary<string, string> Assets = new();

    public static string Wall { get; private set; }
    public static string Blade { get; private set; }

    /// <summary>Creates the tinted projectiles and effects. Runs before any acid blast is built.</summary>
    public static void Configure()
    {
        FxRecolor.TintedProjectile(WaterProjectile, Guids.AcidProjectile, Green);
        FxRecolor.TintedProjectile(WaterLine, Guids.AcidLineProjectile, Green);
        FxRecolor.TintedProjectile(WaterCone, Guids.AcidConeProjectile, Green);
        Wall = FxRecolor.Tinted(WaterWallFx, Green);
        Blade = FxRecolor.Tinted(WaterBladeFx, Green);
        string precast = FxRecolor.Tinted(WaterPrecastFx, Green);
        string cast = FxRecolor.Tinted(WaterCastFx, Green);

        // Fire Blast and Blue Flame.
        Projectiles["30a5f408ea9d163418c86a7107fc4326"] = Guids.AcidProjectile; // FireCommonProjectile00
        Projectiles["cd6fbf24b5f625245960c4b8e6f58292"] = Guids.AcidProjectile; // ArrowFire00 (ricochet)
        Projectiles["7172842b720c3534897ebda2e0624c2d"] = Guids.AcidLineProjectile; // FireLine00_Head (Torrent)
        Assets["098a29fefbbc4564281afa5a6887cd2c"] = Wall; // fire Wall
        Assets["98080b9ed84b7d845bc9549e99652048"] = Blade; // fire blade

        // Caster effects of every template (fire, Charged Water, water/Blizzard) and Deadly Earth (Acid Pool).
        foreach (var fx in new[] { "d45354c34bdaa254bb597ce5222f2973", "a0b5b95a9a139944c965c593a0a77ff7", WaterPrecastFx, "69a83b56c1265464f8626a2ab414364a" })
        {
            Assets[fx] = precast;
        }
        foreach (var fx in new[] { "16e01c58cc00371448191803fc1e9368", "4daa50efa21f9564fb3c5cd35d022cbf", WaterCastFx, "852b687aad7863e438c61339dd35d85d" })
        {
            Assets[fx] = cast;
        }
    }

    /// <summary>Maps a template's own effect (one with no water counterpart) to a tinted copy of itself.</summary>
    public static void TintInPlace(string templateAssetId) =>
        Assets[templateAssetId] = FxRecolor.Tinted(templateAssetId, Green);

    /// <summary>Maps another template projectile to one of the acid projectiles.</summary>
    public static void MapProjectile(string templateProjectile, string acidProjectile) =>
        Projectiles[templateProjectile] = acidProjectile;
}
