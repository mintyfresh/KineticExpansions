using KineticExpansions.Blasts;

namespace KineticExpansions.Time;

/// <summary>Time's look: air's projectiles and effects, tinted violet, mapped onto the fire-based templates.</summary>
internal static class TimeVisuals
{
    /// <summary>Violet, as a hue (0 to 1).</summary>
    public const float Hue = 0.78f;

    public static readonly Dictionary<string, string> Projectiles = new();
    public static readonly Dictionary<string, string> Assets = new();

    public static void Configure()
    {
        FxRecolor.TintedProjectile("e093b08cd4cafe946962b339faf2310a", Guids.TimeProjectile, Hue); // WindProjectile00
        FxRecolor.TintedProjectile("03689858955c6bf409be06f35f09946a", Guids.TimeLineProjectile, Hue); // Kinetic_AirBlastLine00
        string wall = FxRecolor.Tinted("4ffc8d2162a215e44a1a728752b762eb", Hue); // WallAirBlastArea
        string blade = FxRecolor.Tinted("19d9b36b62efe1448b00630ec53db58c", Hue); // AirKineticBladeEnchantment
        string precast = FxRecolor.Tinted("a0b5b95a9a139944c965c593a0a77ff7", Hue); // air caster effects
        string cast = FxRecolor.Tinted("4daa50efa21f9564fb3c5cd35d022cbf", Hue);

        // Fire Blast and Blue Flame (Temporal, Paradox, Withering).
        foreach (var projectile in new[] { "30a5f408ea9d163418c86a7107fc4326", "cd6fbf24b5f625245960c4b8e6f58292", "e72b90d2ddaae204297120233a74b236" })
        {
            Projectiles[projectile] = Guids.TimeProjectile;
        }
        foreach (var line in new[] { "7172842b720c3534897ebda2e0624c2d", "798cd7f47c65e794bba6d7f696b6ef87" })
        {
            Projectiles[line] = Guids.TimeLineProjectile;
        }
        Assets["098a29fefbbc4564281afa5a6887cd2c"] = wall; // fire Wall
        Assets["0d7292baf0315aa468c04307a64ad006"] = wall; // Blue Flame Wall
        Assets["98080b9ed84b7d845bc9549e99652048"] = blade; // fire blade
        Assets["fafefd27475150f499b5c7275a851f2f"] = blade; // Blue Flame blade
        Assets["d45354c34bdaa254bb597ce5222f2973"] = precast;
        Assets["16e01c58cc00371448191803fc1e9368"] = cast;

        // Magma (Erosion, Entropic).
        Projectiles["e3954fb66cad910408998a29a38fd926"] = Guids.TimeProjectile; // Kinetic_Magma00_Projectile
        Projectiles["568fede5d2d440146b58c76645588ecd"] = Guids.TimeLineProjectile; // Kinetic_MagmaLine00
        Assets["8685f62931b2d8941bf2bfbd0dcf948c"] = wall; // Magma Wall
        Assets["2491c436c44e98744b220e2a352454bc"] = blade; // Magma blade
        Assets["fc81af45e81426e4f9772ef5b4a53bb0"] = FxRecolor.Tinted("fc81af45e81426e4f9772ef5b4a53bb0", Hue); // Deadly Earth (Magma)
    }
}
