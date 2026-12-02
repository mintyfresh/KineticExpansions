using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>
/// Noxious's look: earth's own projectiles and effects, tinted a sickly yellow-green. Miasma tints its
/// Sandstorm template's effects the same way.
/// </summary>
internal static class NoxiousVisuals
{
    /// <summary>Sickly yellow-green, as a hue (0 to 1).</summary>
    public const float Hue = 0.2f;

    public static readonly Dictionary<string, string> Projectiles = new();
    public static readonly Dictionary<string, string> Assets = new();

    public static void Configure()
    {
        FxRecolor.TintedProjectile("c28e153e8c212c1458ec2ee4092a794f", Guids.NoxiousProjectile, Hue); // Kinetic_EarthBlast00_Projectile
        FxRecolor.TintedProjectile("3751a263d0386ef45807e0111de1a5de", Guids.NoxiousSphereProjectile, Hue); // Kinetic_EarthSphere00_Projectile
        Projectiles["c28e153e8c212c1458ec2ee4092a794f"] = Guids.NoxiousProjectile;
        Projectiles["3751a263d0386ef45807e0111de1a5de"] = Guids.NoxiousSphereProjectile;
        foreach (var fx in new[]
        {
            "1f26aacd3ad314e4c820d4fe2ac3fd46", // Wall
            "11f5fe5f8ba029b49b5b04c40830e115", // Deadly Earth
            "30f3331e77343eb4f8f0bc51a0fcf454", // blade
            "69a83b56c1265464f8626a2ab414364a", "852b687aad7863e438c61339dd35d85d", // earth caster effects
        })
        {
            TintInPlace(fx);
        }
    }

    /// <summary>Maps a template effect to a copy of itself in Noxious's colour.</summary>
    public static void TintInPlace(string assetId) => Assets[assetId] = FxRecolor.Tinted(assetId, Hue);
}
