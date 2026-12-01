using System.Collections.Generic;
using KineticExpansions.Acid;

namespace KineticExpansions.Noxious;

/// <summary>The Noxious blasts, by the key their blueprints and table rows use.</summary>
public enum NoxiousBlastKey
{
    Noxious,
    Miasma,
    Venom,
}

/// <summary>Which infusions each Noxious blast gets (docs/superpowers/specs/2026-12-01-noxious-poison-design.md).</summary>
internal static class NoxiousInfusionTable
{
    public static ISet<InfusionKey> For(NoxiousBlastKey blast) => blast switch
    {
        // Earth Blast's common forms (no Torrent, as Earth Blast) plus Deadly Earth as poisoned ground.
        NoxiousBlastKey.Noxious => new HashSet<InfusionKey>
        {
            InfusionKey.ExtendedRange, InfusionKey.Spindle, InfusionKey.Wall, InfusionKey.KineticBlade,
            InfusionKey.ExplodingArrows, InfusionKey.DeadlyEarth,
        },
        // Sandstorm's common forms and its air side (Cloud, Cyclone, Pushing), none of earth's own.
        NoxiousBlastKey.Miasma => new HashSet<InfusionKey>
        {
            InfusionKey.ExtendedRange, InfusionKey.Spindle, InfusionKey.Wall, InfusionKey.Torrent,
            InfusionKey.KineticBlade, InfusionKey.ExplodingArrows, InfusionKey.Cloud, InfusionKey.Cyclone,
            InfusionKey.Pushing,
        },
        // An acid blast: acid's shared set.
        _ => AcidInfusionTable.For(AcidBlastKey.Acid),
    };
}
