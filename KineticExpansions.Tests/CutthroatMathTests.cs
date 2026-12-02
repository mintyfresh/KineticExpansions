using KineticExpansions.Cutthroat;
using static KineticExpansions.Cutthroat.CutthroatMath;

namespace KineticExpansions.Tests;

public class CutthroatMathTests
{
    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(3, 1, 1)]
    [InlineData(2, 3, 2)]
    [InlineData(5, 3, 2)]
    [InlineData(4, 8, 4)]
    [InlineData(6, 8, 4)]
    [InlineData(9, 19, 9)]
    [InlineData(20, 20, 10)]
    [InlineData(-1, 5, 0)]
    public void PrecisionDice_OnePerBurnCappedAtRogueDice(int burn, int level, int expected)
    {
        Assert.Equal(expected, PrecisionDice(burn, level));
    }

    [Theory]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    public void FlowDiscount_TwoFromEleventh(int level, int expected)
    {
        Assert.Equal(expected, FlowDiscount(level));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(9, 5)]
    public void ThousandCutsPenalty_CapsAtFive(int stacks, int expected)
    {
        Assert.Equal(expected, ThousandCutsPenalty(stacks));
    }

    [Theory]
    [InlineData(true, false, false, false, true)]
    [InlineData(true, true, false, false, false)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, false, false, true, false)]
    [InlineData(false, false, false, false, false)]
    public void QualifiesForChargedSteel_LightRealWeaponsOnly(bool light, bool natural, bool unarmed, bool kineticBlast, bool expected)
    {
        Assert.Equal(expected, QualifiesForChargedSteel(light, natural, unarmed, kineticBlast));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(2, 0, 2)]
    [InlineData(2, 2, 0)]
    [InlineData(4, 2, 2)]
    [InlineData(2, 4, 0)]
    public void ChargeCost_PaysOnlyWhatThisRoundHasNotYetPaid(int total, int paidThisRound, int expected)
    {
        Assert.Equal(expected, ChargeCost(total, paidThisRound));
    }

    [Theory]
    [InlineData(2, 1, false)]
    [InlineData(2, 2, true)]
    [InlineData(0, 0, true)]
    public void CanCharge_WithinRoundLimit(int cost, int left, bool expected)
    {
        Assert.Equal(expected, CanCharge(cost, left));
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    public void UseSubstance_FirstNonOpportunityAttackOnly(bool aoo, bool used, bool expected) =>
        Assert.Equal(expected, UseSubstance(aoo, used));

    [Theory]
    [InlineData(false, 0, OffHandProgression.Div2, 0)]
    [InlineData(true, 1, OffHandProgression.Div2, 0)]
    [InlineData(true, 2, OffHandProgression.AsIs, 0)]
    [InlineData(true, 4, OffHandProgression.Multiply, 2)]
    public void OffHandRankStep_HalvesMainDice(bool multiply, int step, OffHandProgression progression, int newStep)
    {
        Assert.Equal((progression, newStep), OffHandRankStep(multiply, step));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void EdgeExpiresOnTick_OnlyAtTurnStartInTurnBasedCombat(bool turnBased, bool inCombat, bool expected)
    {
        Assert.Equal(expected, EdgeExpiresOnTick(turnBased, inCombat));
    }

    [Theory]
    [InlineData(0, 0, 7, false, 7)]   // pure Cutthroat 7: counts as rogue 7
    [InlineData(3, 3, 7, false, 10)]  // rogue 3 / Cutthroat 7 multiclass: rogue levels plus kineticist levels
    [InlineData(3, 3, 7, true, 10)]   // "highest class level" configs: rogue + kineticist beats rogue alone
    [InlineData(9, 3, 4, true, 9)]    // ...but never lowers a higher value the config already found
    [InlineData(2, 0, 0, false, 2)]   // no kineticist levels: unchanged
    public void RogueRankForCutthroat_CountsKineticistLevelsAsRogue(int original, int rogue, int kineticist, bool isMax, int expected)
    {
        Assert.Equal(expected, RogueRankForCutthroat(original, rogue, kineticist, isMax));
    }

    [Fact]
    public void DerivedGuid_UnchangedFromConduit()
    {
        Assert.Equal("d3d6bae835880e3d9164f6d2acba8af1", DerivedGuids.Of("Conduit.Colour", "8c6e5b3cf12f71e43949f52c41ae70a8"));
    }

    // (blast, infusion, metakinesis, substance, gathered, paid) -> (owed before gathered power, due after it)
    [Theory]
    [InlineData(0, 0, 0, true, 0, 0, 0, 0)]   // simple blast, nothing active: free, no gathered power spent
    [InlineData(2, 0, 0, true, 0, 0, 2, 2)]   // composite: its 2 burn
    [InlineData(2, 0, 0, true, 2, 0, 2, 0)]   // gathered power 2 covers a composite's burn
    [InlineData(0, 1, 0, true, 1, 0, 1, 0)]   // 1-burn substance infusion, gathered power 1: free
    [InlineData(0, 1, 0, false, 1, 0, 0, 0)]  // the same infusion not carried this hit: nothing owed, power kept
    [InlineData(0, 1, 2, true, 1, 0, 3, 2)]   // substance and Maximize, gathered power 1
    [InlineData(0, 0, 2, true, 0, 2, 0, 0)]   // Maximize already paid this round
    [InlineData(0, 1, 2, true, 1, 2, 1, 0)]   // turning a substance on after paying for Maximize: power covers it
    public void ChargeDue_GatheredPowerLowersWhatThisHitStillOwes(int blast, int infusion, int metakinesis, bool substance,
        int gathered, int paid, int owed, int due) =>
        Assert.Equal((owed, due), ChargeDue(blast, infusion, metakinesis, substance, gathered, paid));

    // Kinetic Misdirection: current burn on Persuasion checks, burn + 2 with 10 or more ranks.
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 4, 3)]
    [InlineData(3, 9, 3)]
    [InlineData(3, 10, 5)]
    [InlineData(0, 12, 2)]
    [InlineData(-1, 0, 0)]
    public void MisdirectionBonus_BurnPlusTwoFromTenRanks(int burn, int ranks, int expected) =>
        Assert.Equal(expected, MisdirectionBonus(burn, ranks));
}
