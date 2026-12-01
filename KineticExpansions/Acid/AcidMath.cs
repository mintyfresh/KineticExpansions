using System;

namespace KineticExpansions.Acid;

/// <summary>
/// Game-independent rules arithmetic for the acid element. Kept free of game types so the test project can
/// compile it directly.
/// </summary>
internal static class AcidMath
{
    /// <summary>Most burn Caustic Hide can hold, as Searing Flesh's resource.</summary>
    public const int CausticHideMaxBurn = 7;

    /// <summary>Caustic Hide's acid resistance: 5, plus 5 per point of burn invested (at most 7).</summary>
    public static int CausticHideResistance(int burnInvested) =>
        5 + 5 * Math.Min(Math.Max(0, burnInvested), CausticHideMaxBurn);

    /// <summary>Caustic Hide's retaliation: 1d6 acid per 4 kineticist levels, at least 1d6.</summary>
    public static int CausticHideDice(int kineticistLevel) => Math.Max(1, kineticistLevel / 4);

    /// <summary>Corroding Infusion: −2 AC per stack, at most −6.</summary>
    public static int CorrodingPenalty(int stacks) => -2 * Math.Min(Math.Max(0, stacks), 3);

    /// <summary>Dissolution: resistances drop by 5, by 10 from kineticist level 15.</summary>
    public static int DissolutionAmount(int kineticistLevel) => kineticistLevel >= 15 ? 10 : 5;

    /// <summary>A resistance lowered by Dissolution, never below 0.</summary>
    public static int Dissolve(int resistance, int amount) => Math.Max(0, resistance - amount);

    /// <summary>Acid Pool lasts 1 round per 3 kineticist levels, at least 1 round.</summary>
    public static int AcidPoolRounds(int kineticistLevel) => Math.Max(1, kineticistLevel / 3);
}
