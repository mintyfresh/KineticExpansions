using KineticExpansions.Noxious;

namespace KineticExpansions.Tests;

public class NoxiousMathTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RoundsAfterHit_AlwaysResetsToThree(int remaining) =>
        Assert.Equal(3, NoxiousMath.RoundsAfterHit(remaining));

    [Theory]
    [InlineData(3, false, 2)]
    [InlineData(1, false, 0)]
    [InlineData(2, true, 0)]
    [InlineData(0, false, 0)]
    public void RoundsAfterTick_CountsDown_OrEndsOnSave(int remaining, bool saved, int expected) =>
        Assert.Equal(expected, NoxiousMath.RoundsAfterTick(remaining, saved));

    [Theory]
    [InlineData(true, 5f, false, true)]
    [InlineData(false, 5f, false, false)]   // never allies
    [InlineData(true, 5.5f, false, false)]  // beyond 5 feet
    [InlineData(true, 0f, true, false)]     // already saved against this blast
    public void MiasmaTargets_EnemiesWithin5Ft_OncePerBlast(bool enemy, float feet, bool saved, bool expected) =>
        Assert.Equal(expected, NoxiousMath.MiasmaTargets(enemy, feet, saved));

    [Fact]
    public void Poison_Is1ConPerRoundFor3Rounds_VenomSaveAtMinus2()
    {
        Assert.Equal(3, NoxiousMath.PoisonRounds);
        Assert.Equal(1, NoxiousMath.ConPerRound);
        Assert.Equal(-2, NoxiousMath.VenomSavePenalty);
    }
}
