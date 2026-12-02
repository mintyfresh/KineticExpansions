using System.Collections.Generic;
using System.Linq;
using KineticExpansions.Acid;

namespace KineticExpansions.Time;

/// <summary>The Time blasts, by the key their blueprints and table rows use.</summary>
public enum TimeBlastKey
{
    Temporal,
    Paradox,
    Erosion,
    Withering,
    Entropic,
}

/// <summary>
/// Which infusions each Time blast gets: the forms any element can use, plus a composite's partner element's
/// extras as acid's table does. Time has no element infusions of its own.
/// </summary>
internal static class TimeInfusionTable
{
    private static readonly InfusionKey[] Shared =
    {
        InfusionKey.ExtendedRange, InfusionKey.Spindle, InfusionKey.Wall, InfusionKey.Torrent,
        InfusionKey.KineticBlade, InfusionKey.ExplodingArrows,
    };

    public static ISet<InfusionKey> For(TimeBlastKey blast) => new HashSet<InfusionKey>(Shared.Concat(blast switch
    {
        TimeBlastKey.Erosion => new[] { InfusionKey.DeadlyEarth, InfusionKey.Entangling, InfusionKey.Bowling, InfusionKey.Pushing },
        TimeBlastKey.Withering => new[] { InfusionKey.Burning, InfusionKey.Eruption },
        _ => new InfusionKey[0],
    }));
}
