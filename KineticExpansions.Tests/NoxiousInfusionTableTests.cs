using KineticExpansions.Acid;
using KineticExpansions.Noxious;
using static KineticExpansions.Acid.InfusionKey;

namespace KineticExpansions.Tests;

public class NoxiousInfusionTableTests
{
    private static void AssertRow(NoxiousBlastKey blast, params InfusionKey[] expected) =>
        Assert.Equal(expected.OrderBy(x => x).ToList(), NoxiousInfusionTable.For(blast).OrderBy(x => x).ToList());

    [Fact]
    public void Noxious_CommonFormsPlusDeadlyEarth_NoTorrent() =>
        AssertRow(NoxiousBlastKey.Noxious, ExtendedRange, Spindle, Wall, KineticBlade, ExplodingArrows, DeadlyEarth);

    [Fact]
    public void Miasma_CommonFormsWithTorrent_PlusAirsCloudCyclonePushing() =>
        AssertRow(NoxiousBlastKey.Miasma, ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows, Cloud, Cyclone, Pushing);

    [Fact]
    public void Venom_AcidsSharedSet() =>
        AssertRow(NoxiousBlastKey.Venom, ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows, Corroding, AcidPool);
}
