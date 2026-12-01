using System.Reflection;
using System.Text.RegularExpressions;
using KineticExpansions.Conduit;
using static KineticExpansions.Conduit.ConduitMath;

namespace KineticExpansions.Tests;

public class ConduitMathTests
{
    [Theory]
    [InlineData(7, 3, 5, 7)]
    [InlineData(10, 4, 7, 10)]
    [InlineData(3, 1, 2, 3)]
    [InlineData(1, 1, 1, 1)]
    public void Thresholds_RoundUp(int max, int scales, int wyrmfire, int ascendance)
    {
        Assert.Equal((scales, wyrmfire, ascendance), Thresholds(max));
    }

    [Theory]
    [InlineData(3, ConduitTier.None)]
    [InlineData(4, ConduitTier.Scales)]
    [InlineData(7, ConduitTier.Scales | ConduitTier.Wyrmfire)]
    [InlineData(10, ConduitTier.Scales | ConduitTier.Wyrmfire | ConduitTier.Ascendance)]
    [InlineData(12, ConduitTier.Scales | ConduitTier.Wyrmfire | ConduitTier.Ascendance)]
    public void ActiveTiers_Max10Level13(int burn, ConduitTier expected)
    {
        Assert.Equal(expected, ActiveTiers(burn, 10, 13));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(12)]
    [InlineData(13)]
    public void ActiveTiers_EachTierExactlyAtThresholdAndLevel(int level)
    {
        const int max = 10;
        var (scales, wyrmfire, ascendance) = Thresholds(max);
        for (int burn = 0; burn <= 15; burn++)
        {
            var tiers = ActiveTiers(burn, max, level);
            Assert.Equal(burn >= scales, tiers.HasFlag(ConduitTier.Scales));
            Assert.Equal(burn >= wyrmfire && level >= 7, tiers.HasFlag(ConduitTier.Wyrmfire));
            Assert.Equal(burn >= ascendance && level >= 13, tiers.HasFlag(ConduitTier.Ascendance));
        }
    }

    [Fact]
    public void ActiveTiers_NoBurnCapacity_NoTiers()
    {
        Assert.Equal(ConduitTier.None, ActiveTiers(0, 0, 20));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 2)]
    [InlineData(10, 5)]
    public void ScalesNaturalArmor_HalfBurn(int burn, int expected)
    {
        Assert.Equal(expected, ScalesNaturalArmor(burn));
    }

    [Theory]
    [InlineData(5, 3, 2)]
    [InlineData(2, 18, 2)]
    [InlineData(0, 10, 0)]
    [InlineData(3, 1, 0)]
    public void OverburnPenalty_NeverBelowOne(int over, int stat, int expected)
    {
        Assert.Equal(expected, OverburnPenalty(over, stat));
    }

    [Theory]
    [InlineData(13, 0, 3)]
    [InlineData(16, 2, 6)]
    public void AscendanceDice_PerFourLevelsPlusOver(int level, int over, int expected)
    {
        Assert.Equal(expected, AscendanceDice(level, over));
    }

    [Theory]
    [InlineData(3, 5, 3)]
    [InlineData(4, 2, 2)]
    [InlineData(2, 0, 0)]
    public void ReleaseShed_CappedByBurn(int spellLevel, int burn, int expected)
    {
        Assert.Equal(expected, ReleaseShed(spellLevel, burn));
    }

    [Theory]
    [InlineData(ConduitTier.None, 0, 0)]
    [InlineData(ConduitTier.Scales, 1, 1)]
    [InlineData(ConduitTier.Scales | ConduitTier.Wyrmfire, 2, 2)]
    [InlineData(ConduitTier.Scales | ConduitTier.Wyrmfire | ConduitTier.Ascendance, 5, 3)]
    public void SpellBonus_PerTierPlusAscendance(ConduitTier tiers, int casterLevel, int dc)
    {
        Assert.Equal((casterLevel, dc), SpellBonus(tiers));
    }

    [Fact]
    public void DerivedGuid_StableAndCaseInsensitive()
    {
        string a = DerivedGuid("Conduit.Colour", "8C6E5B3CF12F71E43949F52C41AE70A8");
        Assert.Equal(a, DerivedGuid("Conduit.Colour", "8c6e5b3cf12f71e43949f52c41ae70a8"));
        Assert.Matches("^[0-9a-f]{32}$", a);
    }

    [Fact]
    public void DerivedGuid_DiffersByPrefixAndSource()
    {
        string a = DerivedGuid("Conduit.Colour", "8c6e5b3cf12f71e43949f52c41ae70a8");
        Assert.NotEqual(a, DerivedGuid("Conduit.Scales", "8c6e5b3cf12f71e43949f52c41ae70a8"));
        Assert.NotEqual(a, DerivedGuid("Conduit.Colour", "8a7f100c02d0b254d8f5f3affc8ef386"));
    }

    [Fact]
    public void DerivedGuid_NeverCollidesWithFixedGuids()
    {
        var fixedGuids = typeof(Guids).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).ToHashSet();
        foreach (var prefix in new[] { "Conduit.Colour", "Conduit.Scales", "Conduit.Wyrmfire", "Conduit.Ascendance" })
        {
            foreach (var source in fixedGuids)
            {
                Assert.DoesNotContain(DerivedGuid(prefix, source), fixedGuids);
            }
        }
    }
}
