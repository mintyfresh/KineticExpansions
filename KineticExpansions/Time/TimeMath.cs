using System;

namespace KineticExpansions.Time;

/// <summary>
/// Game-independent rules for the Time element. Kept free of game types so the test project can compile it.
/// </summary>
internal static class TimeMath
{
    /// <summary>Most burn Temporal Blur can hold, as Searing Flesh's resource.</summary>
    public const int BlurMaxBurn = 7;

    /// <summary>Foresight's insight bonus on initiative and on AC against attacks of opportunity.</summary>
    public const int ForesightBonus = 2;

    /// <summary>Temporal Blur: 10% miss chance, +5% per point of burn invested (at most 7), so at most 45%.</summary>
    public static int BlurMissChance(int burnInvested) => 10 + 5 * Math.Min(Math.Max(0, burnInvested), BlurMaxBurn);

    /// <summary>Rewind's record after the creature loses HP (healing never lowers it).</summary>
    public static int AfterDamage(int recorded, int hpLost) => Math.Max(0, recorded + Math.Max(0, hpLost));

    /// <summary>What Rewind heals: the HP recorded, but never more than the creature is missing.</summary>
    public static int Heal(int recorded, int missingHp) => Math.Max(0, Math.Min(recorded, missingHp));

    /// <summary>Using Rewind clears the record.</summary>
    public const int AfterUse = 0;

    /// <summary>The record starts again at the end of each of the creature's turns.</summary>
    public const int AfterTurnEnd = 0;
}
