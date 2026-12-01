using System;

namespace KineticExpansions.Noxious;

/// <summary>
/// Game-independent rules for Noxious's poison. Kept free of game types so the test project can compile it.
/// </summary>
internal static class NoxiousMath
{
    /// <summary>The poison lasts 3 rounds.</summary>
    public const int PoisonRounds = 3;

    /// <summary>It deals 1 Constitution damage each round.</summary>
    public const int ConPerRound = 1;

    /// <summary>Venom's penalty on the save against being poisoned by its hit.</summary>
    public const int VenomSavePenalty = -2;

    /// <summary>A new hit resets the poison to its full 3 rounds; it never stacks.</summary>
    public static int RoundsAfterHit(int remaining) => PoisonRounds;

    /// <summary>A round of poison: one successful save ends it, otherwise one round passes.</summary>
    public static int RoundsAfterTick(int remaining, bool saved) => saved ? 0 : Math.Max(0, remaining - 1);

    /// <summary>Miasma spreads to enemies within 5 feet that haven't already saved against this blast.</summary>
    public static bool MiasmaTargets(bool isEnemy, float distanceFeet, bool alreadySavedThisBlast) =>
        isEnemy && distanceFeet <= 5f && !alreadySavedThisBlast;
}
