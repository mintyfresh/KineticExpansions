using KineticExpansions.Acid;
using static KineticExpansions.Acid.InfusionKey;

namespace KineticExpansions.Tests;

public class AcidInfusionTableTests
{
    private static readonly InfusionKey[] Shared =
        { ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows, Corroding, AcidPool };

    private static void AssertRow(AcidBlastKey blast, params InfusionKey[] extra)
    {
        var expected = Shared.Concat(extra).OrderBy(x => x).ToList();
        Assert.Equal(expected, AcidInfusionTable.For(blast).OrderBy(x => x).ToList());
    }

    [Fact] public void Acid_SharedOnly() => AssertRow(AcidBlastKey.Acid);
    [Fact] public void Caustic_SharedOnly() => AssertRow(AcidBlastKey.Caustic);
    [Fact] public void Sludge_GetsEarthExtras() => AssertRow(AcidBlastKey.Sludge, DeadlyEarth, Entangling, Bowling, Pushing);
    [Fact] public void CorrosiveTide_GetsWaterExtras() => AssertRow(AcidBlastKey.CorrosiveTide, Spray, Pushing);
    [Fact] public void SearingAcid_GetsFireExtras() => AssertRow(AcidBlastKey.SearingAcid, Burning, Eruption);
    [Fact] public void AcidStorm_GetsAirExtras() => AssertRow(AcidBlastKey.AcidStorm, Cloud, Cyclone, Pushing);
    [Fact] public void Decay_SharedOnly() => AssertRow(AcidBlastKey.Decay);
    [Fact] public void Rot_SharedOnly() => AssertRow(AcidBlastKey.Rot);
}
