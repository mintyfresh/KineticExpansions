using KineticExpansions.Acid;
using KineticExpansions.Time;
using static KineticExpansions.Acid.InfusionKey;

namespace KineticExpansions.Tests;

public class TimeInfusionTableTests
{
    private static readonly InfusionKey[] Shared = { ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows };

    private static void AssertRow(TimeBlastKey blast, params InfusionKey[] extra) =>
        Assert.Equal(Shared.Concat(extra).OrderBy(x => x).ToList(), TimeInfusionTable.For(blast).OrderBy(x => x).ToList());

    [Fact] public void Temporal_SharedOnly() => AssertRow(TimeBlastKey.Temporal);
    [Fact] public void Paradox_SharedOnly() => AssertRow(TimeBlastKey.Paradox);
    [Fact] public void Erosion_GetsEarthExtras() => AssertRow(TimeBlastKey.Erosion, DeadlyEarth, Entangling, Bowling, Pushing);
    [Fact] public void Withering_GetsFireExtras() => AssertRow(TimeBlastKey.Withering, Burning, Eruption);
    [Fact] public void Entropic_SharedOnly() => AssertRow(TimeBlastKey.Entropic);
}
