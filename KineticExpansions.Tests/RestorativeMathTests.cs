using KineticExpansions.Chirurgeon;

namespace KineticExpansions.Tests;

public class RestorativeMathTests
{
    [Theory]
    [InlineData(5, 0)]
    [InlineData(6, 2)]
    [InlineData(10, 2)]
    [InlineData(11, 4)]
    [InlineData(15, 4)]
    [InlineData(16, 6)]
    [InlineData(20, 6)]
    public void HealingBufferSize_IsTwiceInternalBuffer(int level, int expected)
    {
        Assert.Equal(expected, RestorativeMath.HealingBufferSize(level));
    }

    [Theory]
    [InlineData(0, 4, 0, 0)]
    [InlineData(3, 2, 2, 1)]
    [InlineData(1, 5, 1, 0)]
    [InlineData(2, 0, 0, 2)]
    public void SplitBurn_PaysFromPoolFirst(int cost, int pool, int fromPool, int fromBurn)
    {
        Assert.Equal((fromPool, fromBurn), RestorativeMath.SplitBurn(cost, pool));
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(10, 7, 1)]
    [InlineData(12, 6, 2)]
    public void LingeringSplit_KnownValues(int rolled, int now, int perRound)
    {
        Assert.Equal((now, perRound), RestorativeMath.LingeringSplit(rolled));
    }

    [Fact]
    public void LingeringSplit_NeverCreatesOrLosesHealing()
    {
        for (int rolled = 0; rolled <= 200; rolled++)
        {
            var (now, perRound) = RestorativeMath.LingeringSplit(rolled);
            Assert.Equal(rolled, now + 3 * perRound);
            Assert.True(now >= rolled / 2, $"rolled {rolled}: now {now} is less than half");
        }
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 1)]
    [InlineData(8, 2)]
    [InlineData(20, 5)]
    public void WardingRounds_AtLeastOneRound(int level, int expected)
    {
        Assert.Equal(expected, RestorativeMath.WardingRounds(level));
    }

    [Theory]
    [InlineData(10, 4, false, false, 10)]
    [InlineData(10, 4, true, false, 15)]
    [InlineData(11, 4, true, false, 16)]
    [InlineData(10, 4, false, true, 24)]
    [InlineData(10, 4, true, true, 29)]
    public void MetamagicHeal_EmpowerMaximizeOnD6(int rolled, int dice, bool empower, bool maximize, int expected)
    {
        Assert.Equal(expected, RestorativeMath.MetamagicHeal(rolled, dice, empower, maximize));
    }

    [Theory]
    [InlineData(5, 1, false, 5)]
    [InlineData(5, 2, false, 10)]
    [InlineData(5, 1, true, 2)]
    [InlineData(5, 2, true, 5)]
    public void HealDice_AppliesMultiplierThenHalf(int rank, int multiplier, bool half, int expected)
    {
        Assert.Equal(expected, RestorativeMath.HealDice(rank, multiplier, half));
    }
}
