using KineticExpansions.Acid;

namespace KineticExpansions.Tests;

public class AcidMathTests
{
    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 10)]
    [InlineData(7, 40)]
    [InlineData(9, 40)] // capped at 7 invested
    public void CausticHideResistance_Is5Plus5PerBurn(int burn, int expected) =>
        Assert.Equal(expected, AcidMath.CausticHideResistance(burn));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(8, 2)]
    [InlineData(20, 5)]
    public void CausticHideDice_OnePer4Levels_Min1(int level, int expected) =>
        Assert.Equal(expected, AcidMath.CausticHideDice(level));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, -2)]
    [InlineData(3, -6)]
    [InlineData(5, -6)]
    public void CorrodingPenalty_Minus2PerStack_Cap6(int stacks, int expected) =>
        Assert.Equal(expected, AcidMath.CorrodingPenalty(stacks));

    [Theory]
    [InlineData(1, 5)]
    [InlineData(14, 5)]
    [InlineData(15, 10)]
    [InlineData(20, 10)]
    public void DissolutionAmount_5Then10At15(int level, int expected) =>
        Assert.Equal(expected, AcidMath.DissolutionAmount(level));

    [Theory]
    [InlineData(10, 5, 5)]
    [InlineData(3, 5, 0)]
    [InlineData(0, 10, 0)]
    public void Dissolve_NeverBelowZero(int resistance, int amount, int expected) =>
        Assert.Equal(expected, AcidMath.Dissolve(resistance, amount));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(6, 2)]
    [InlineData(20, 6)]
    public void AcidPoolRounds_OnePer3Levels_Min1(int level, int expected) =>
        Assert.Equal(expected, AcidMath.AcidPoolRounds(level));
}
