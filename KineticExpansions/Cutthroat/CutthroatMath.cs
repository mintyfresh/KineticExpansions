using System;

namespace KineticExpansions.Cutthroat;

/// <summary>How an off-hand charged blast's damage-dice rank config halves the main hand's dice.</summary>
public enum OffHandProgression
{
    Div2,
    AsIs,
    Multiply,
}

/// <summary>
/// Game-independent rules arithmetic for the Kinetic Cutthroat. Kept free of game types so the test project
/// can compile it directly.
/// </summary>
internal static class CutthroatMath
{
    /// <summary>
    /// Precision Overflow's sneak attack dice: one per point of burn, capped at a rogue's dice for the
    /// Cutthroat's kineticist level (1 at 1st, +1 every two levels, 10 at 19th).
    /// </summary>
    public static int PrecisionDice(int burn, int kineticistLevel) =>
        Math.Max(0, Math.Min(burn, (kineticistLevel + 1) / 2));

    /// <summary>Opportunist's Flow: the next infusion costs 1 less burn, 2 less from 11th level.</summary>
    public static int FlowDiscount(int kineticistLevel) => kineticistLevel >= 11 ? 2 : 1;

    /// <summary>Death by a Thousand Cuts: -1 attack and AC per stack, at most -5.</summary>
    public static int ThousandCutsPenalty(int stacks) => Math.Min(Math.Max(0, stacks), 5);

    /// <summary>
    /// Charged Steel works with light weapons only, never natural weapons, unarmed strikes or kinetic blades
    /// (which already carry their blast, so charging them would add it twice).
    /// </summary>
    public static bool QualifiesForChargedSteel(bool isLight, bool isNatural, bool isUnarmed, bool isKineticBlast) =>
        isLight && !isNatural && !isUnarmed && !isKineticBlast;

    /// <summary>
    /// Burn a charged sneak attack still owes this round: its full price (blast, metakinesis, and substance
    /// infusions when it carries them) less what this round's charged casts already paid. A round pays for its
    /// most expensive cast once, so turning on a substance infusion or metakinesis mid-round costs the difference.
    /// </summary>
    public static int ChargeCost(int total, int paidThisRound) => Math.Max(0, total - Math.Max(0, paidThisRound));

    /// <summary>
    /// A charged sneak attack's price. Owed: its burn (blast, metakinesis, and substance infusions when this hit
    /// carries them) less what this round already paid. Due: what is left after gathered power, which the game
    /// spends whenever burn is accepted, so it is used up exactly when something was owed.
    /// </summary>
    public static (int owed, int due) ChargeDue(int blast, int infusion, int metakinesis, bool substance, int gathered, int paidThisRound)
    {
        int owed = ChargeCost(Math.Max(0, blast) + (substance ? Math.Max(0, infusion) : 0) + Math.Max(0, metakinesis), paidThisRound);
        return (owed, Math.Max(0, owed - Math.Max(0, gathered)));
    }

    /// <summary>Kinetic Misdirection's Persuasion bonus: current burn, plus 2 with 10 or more ranks in Persuasion.</summary>
    public static int MisdirectionBonus(int burn, int persuasionRanks) =>
        Math.Max(0, burn) + (persuasionRanks >= 10 ? 2 : 0);

    /// <summary>Whether the cost fits within the burn the Cutthroat may still accept this round.</summary>
    public static bool CanCharge(int cost, int leftBurnThisRound) => cost <= leftBurnThisRound;

    /// <summary>
    /// Whether a charged sneak attack carries the active substance infusions: only the first of each attack
    /// action, and never an attack of opportunity.
    /// </summary>
    public static bool UseSubstance(bool isAttackOfOpportunity, bool substanceUsedThisAction) =>
        !isAttackOfOpportunity && !substanceUsedThisAction;


    /// <summary>
    /// A rogue-level rank config's value for a Kinetic Cutthroat, whose kineticist levels count as rogue levels.
    /// Summing configs add the kineticist levels; "highest class level" configs take rogue + kineticist when
    /// that is higher than what they found.
    /// </summary>
    public static int RogueRankForCutthroat(int original, int rogueLevel, int kineticistLevel, bool isMax) =>
        isMax ? Math.Max(original, rogueLevel + kineticistLevel) : original + kineticistLevel;

    /// <summary>
    /// Opportunist's Edge ends at the start of the Cutthroat's next turn. Only turn-based combat ticks at the
    /// unit's turn start; in real time the round tick runs on a timer unrelated to when Edge was used, so
    /// there the buff's own 1-round duration ends it instead.
    /// </summary>
    public static bool EdgeExpiresOnTick(bool turnBased, bool inCombat) => turnBased && inCombat;

    /// <summary>
    /// The off-hand rank config giving floor(main dice / 2), where main dice = blast rank x N:
    /// AsIs or x1 becomes Div2, x2 becomes AsIs, other xN become xN/2 (odd N rounds down; no blast uses one).
    /// </summary>
    public static (OffHandProgression progression, int step) OffHandRankStep(bool multiplyByModifier, int stepLevel)
    {
        if (!multiplyByModifier || stepLevel <= 1)
        {
            return (OffHandProgression.Div2, 0);
        }
        if (stepLevel == 2)
        {
            return (OffHandProgression.AsIs, 0);
        }
        return (OffHandProgression.Multiply, stepLevel / 2);
    }
}
