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

    [Theory]
    [InlineData(5, 3, 8)]
    [InlineData(0, -2, 0)] // healing never lowers the record
    public void RewindAfterDamage_AddsHpLost(int recorded, int lost, int expected) =>
        Assert.Equal(expected, TimeMath.AfterDamage(recorded, lost));

    [Theory]
    [InlineData(12, 8, 8)] // capped at missing HP
    [InlineData(4, 20, 4)]
    [InlineData(0, 10, 0)]
    public void RewindHeal_RecordCappedAtMissingHp(int recorded, int missing, int expected) =>
        Assert.Equal(expected, TimeMath.Heal(recorded, missing));

    [Fact]
    public void RewindRecord_ClearsOnUseAndTurnEnd()
    {
        Assert.Equal(0, TimeMath.AfterUse);
        Assert.Equal(0, TimeMath.AfterTurnEnd);
    }
}
