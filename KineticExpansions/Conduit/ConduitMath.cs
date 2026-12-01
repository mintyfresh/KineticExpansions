using System;
using System.Security.Cryptography;
using System.Text;

namespace KineticExpansions.Conduit;

/// <summary>Draconic bloodline tiers active at the current burn. Public: it is saved in UnitPartConduit.</summary>
[Flags]
public enum ConduitTier
{
    None = 0,
    Scales = 1,
    Wyrmfire = 2,
    Ascendance = 4,
}

/// <summary>
/// Game-independent rules arithmetic for the Draconic Conduit. Kept free of game types so the test
/// project can compile it directly.
/// </summary>
internal static class ConduitMath
{
    private const int WyrmfireLevel = 7;
    private const int AscendanceLevel = 13;

    /// <summary>Burn needed for each tier: a third, two thirds and all of max burn, rounded up.</summary>
    public static (int scales, int wyrmfire, int ascendance) Thresholds(int maxBurn) =>
        (CeilDiv(maxBurn, 3), CeilDiv(2 * maxBurn, 3), maxBurn);

    /// <summary>Tiers active at this burn: each needs its burn threshold and its unlock level.</summary>
    public static ConduitTier ActiveTiers(int burn, int maxBurn, int kineticistLevel)
    {
        if (maxBurn <= 0)
        {
            return ConduitTier.None;
        }
        var (scales, wyrmfire, ascendance) = Thresholds(maxBurn);
        var tiers = ConduitTier.None;
        if (burn >= scales) tiers |= ConduitTier.Scales;
        if (burn >= wyrmfire && kineticistLevel >= WyrmfireLevel) tiers |= ConduitTier.Wyrmfire;
        if (burn >= ascendance && kineticistLevel >= AscendanceLevel) tiers |= ConduitTier.Ascendance;
        return tiers;
    }

    public static int ScalesNaturalArmor(int burn) => Math.Max(0, burn) / 2;

    /// <summary>Overburn's Con (or Wis) penalty: one per point over max, never taking the stat below 1.</summary>
    public static int OverburnPenalty(int over, int statValue) =>
        Math.Min(Math.Max(0, over), Math.Max(0, statValue - 1));

    /// <summary>Ascendance's turn-start damage dice: 1d6 per 4 kineticist levels plus 1d6 per point over max.</summary>
    public static int AscendanceDice(int kineticistLevel, int over) => AscendanceBlastDice(kineticistLevel) + Math.Max(0, over);

    /// <summary>Ascendance's extra blast damage dice: 1d6 per 4 kineticist levels.</summary>
    public static int AscendanceBlastDice(int kineticistLevel) => Math.Max(0, kineticistLevel) / 4;

    /// <summary>Burn shed by Draconic Release: the spell's level, but no more than the burn there is.</summary>
    public static int ReleaseShed(int spellLevel, int burn) => Math.Min(Math.Max(0, spellLevel), Math.Max(0, burn));

    /// <summary>Conduit spell bonuses: +1 caster level and +1 DC per active tier; Ascendance adds 2 more caster levels.</summary>
    public static (int casterLevel, int dc) SpellBonus(ConduitTier tiers)
    {
        int count = 0;
        if (tiers.HasFlag(ConduitTier.Scales)) count++;
        if (tiers.HasFlag(ConduitTier.Wyrmfire)) count++;
        if (tiers.HasFlag(ConduitTier.Ascendance)) count++;
        int casterLevel = count + (tiers.HasFlag(ConduitTier.Ascendance) ? 2 : 0);
        return (casterLevel, count);
    }

    /// <summary>
    /// A stable blueprint GUID for something generated per discovered source (a bloodline, an energy).
    /// The same prefix and source always give the same GUID, so saves keep working.
    /// </summary>
    public static string DerivedGuid(string prefix, string source)
    {
        using var md5 = MD5.Create();
        byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes($"KineticExpansions:{prefix}:{source.ToLowerInvariant()}"));
        var text = new StringBuilder(32);
        foreach (byte b in hash)
        {
            text.Append(b.ToString("x2"));
        }
        return text.ToString();
    }

    private static int CeilDiv(int value, int divisor) => (value + divisor - 1) / divisor;
}
