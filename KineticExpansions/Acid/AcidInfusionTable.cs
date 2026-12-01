using System.Collections.Generic;
using System.Linq;

namespace KineticExpansions.Acid;

/// <summary>The acid blasts, by the key their blueprints and table rows use.</summary>
public enum AcidBlastKey
{
    Acid,
    Caustic,
    Sludge,
    CorrosiveTide,
    SearingAcid,
    AcidStorm,
    Decay,
    Rot,
}

/// <summary>The form and substance infusions an acid blast can get.</summary>
public enum InfusionKey
{
    ExtendedRange,
    Spindle,
    Wall,
    Torrent,
    KineticBlade,
    ExplodingArrows,
    Corroding,
    AcidPool,
    DeadlyEarth,
    Entangling,
    Bowling,
    Pushing,
    Spray,
    Burning,
    Eruption,
    Cloud,
    Cyclone,
}

/// <summary>
/// Which infusions each acid blast gets. The base game hand-picks each composite's infusions rather than
/// giving it both parents' sets, so acid does the same, modelled on the closest base-game composites.
/// </summary>
internal static class AcidInfusionTable
{
    private static readonly InfusionKey[] Shared =
    {
        InfusionKey.ExtendedRange, InfusionKey.Spindle, InfusionKey.Wall, InfusionKey.Torrent,
        InfusionKey.KineticBlade, InfusionKey.ExplodingArrows, InfusionKey.Corroding, InfusionKey.AcidPool,
    };

    private static readonly Dictionary<AcidBlastKey, InfusionKey[]> Extras = new()
    {
        [AcidBlastKey.Sludge] = new[] { InfusionKey.DeadlyEarth, InfusionKey.Entangling, InfusionKey.Bowling, InfusionKey.Pushing },
        [AcidBlastKey.CorrosiveTide] = new[] { InfusionKey.Spray, InfusionKey.Pushing },
        [AcidBlastKey.SearingAcid] = new[] { InfusionKey.Burning, InfusionKey.Eruption },
        [AcidBlastKey.AcidStorm] = new[] { InfusionKey.Cloud, InfusionKey.Cyclone, InfusionKey.Pushing },
    };

    public static ISet<InfusionKey> For(AcidBlastKey blast) =>
        new HashSet<InfusionKey>(Shared.Concat(Extras.TryGetValue(blast, out var extra) ? extra : new InfusionKey[0]));
}
