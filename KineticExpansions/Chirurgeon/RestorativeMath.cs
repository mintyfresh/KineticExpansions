using System;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Game-independent arithmetic for the Kinetic Chirurgeon. Kept free of game types so the
/// test project can compile it directly.
/// </summary>
internal static class RestorativeMath
{
    /// <summary>Healing Buffer pool: twice tabletop Internal Buffer (1/2/3 at 6/11/16).</summary>
    public static int HealingBufferSize(int kineticistLevel)
    {
        if (kineticistLevel >= 16) return 6;
        if (kineticistLevel >= 11) return 4;
        if (kineticistLevel >= 6) return 2;
        return 0;
    }

    /// <summary>Splits a burn cost between the Healing Buffer pool (spent first) and real burn.</summary>
    public static (int fromPool, int fromBurn) SplitBurn(int cost, int pool)
    {
        int fromPool = Math.Min(cost, Math.Max(0, pool));
        return (fromPool, cost - fromPool);
    }

    /// <summary>
    /// Lingering Mend: about half now, the rest as equal fast healing over 3 rounds. Any remainder
    /// that does not divide into 3 rounds is healed immediately, so the total always equals the roll.
    /// </summary>
    public static (int now, int perRound) LingeringSplit(int rolled)
    {
        int perRound = (rolled - rolled / 2) / 3;
        return (rolled - 3 * perRound, perRound);
    }

    /// <summary>Warding lasts 1 round per 4 kineticist levels, never less than 1 round.</summary>
    public static int WardingRounds(int kineticistLevel) => Math.Max(1, kineticistLevel / 4);

    /// <summary>
    /// Applies Empower (x1.5) and Maximize (6 per d6) to a rolled d6 heal. Both together give the maximum
    /// plus half the rolled amount, as in Pathfinder.
    /// </summary>
    public static int MetamagicHeal(int rolled, int dice, bool empower, bool maximize)
    {
        int max = dice * 6;
        if (maximize)
        {
            return empower ? max + rolled / 2 : max;
        }
        return empower ? rolled + rolled / 2 : rolled;
    }

    /// <summary>Number of d6 a healing variant rolls: blast dice only, no Con bonus.</summary>
    public static int HealDice(int blastRank, int diceMultiplier, bool half)
    {
        int dice = blastRank * diceMultiplier;
        return half ? dice / 2 : dice;
    }
}
