using KineticExpansions.Time;

namespace KineticExpansions.Tests;

public class TimeMathTests
{
    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 15)]
    [InlineData(7, 45)]
    [InlineData(9, 45)] // at most 7 burn invested
    public void BlurMissChance_10Plus5PerBurn_Max45(int burn, int expected) =>
        Assert.Equal(expected, TimeMath.BlurMissChance(burn));

    [Fact]
    public void ForesightBonus_IsFlat2() => Assert.Equal(2, TimeMath.ForesightBonus);
}
