using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace KineticExpansions.Time;

/// <summary>One HP loss: when it happened (game-time ticks) and how much is still unspent.</summary>
public struct HarmEntry
{
    [JsonProperty] public long Stamp;
    [JsonProperty] public int Amount;
}

/// <summary>
/// A creature's recent HP losses, oldest first. Healing spends the newest losses first, so whatever is left is
/// always the oldest harm. Game-independent so the test project can compile it. Saved with the game, whose
/// serializer is opt-in: every saved member needs [JsonProperty].
/// </summary>
public sealed class HarmLog
{
    [JsonProperty] public List<HarmEntry> Entries = new();

    public bool IsEmpty => Entries.Count == 0;

    /// <summary>Records a loss. Stamps never go backwards, so entries stay oldest first.</summary>
    public void Add(long stamp, int amount)
    {
        if (amount > 0)
        {
            Entries.Add(new HarmEntry { Stamp = stamp, Amount = amount });
        }
    }

    /// <summary>The losses at or after <paramref name="since"/>, never more than the creature is missing.</summary>
    public int SumSince(long since, int missingHp)
    {
        int sum = 0;
        foreach (var entry in Entries)
        {
            if (entry.Stamp >= since)
            {
                sum += entry.Amount;
            }
        }
        return Math.Max(0, Math.Min(sum, missingHp));
    }

    /// <summary>Healing: removes <paramref name="amount"/> from the newest losses first.</summary>
    public void Spend(int amount)
    {
        for (int i = Entries.Count - 1; i >= 0 && amount > 0; i--)
        {
            var entry = Entries[i];
            int taken = Math.Min(entry.Amount, amount);
            amount -= taken;
            entry.Amount -= taken;
            if (entry.Amount == 0)
            {
                Entries.RemoveAt(i);
            }
            else
            {
                Entries[i] = entry;
            }
        }
    }

    /// <summary>Forgets losses older than <paramref name="olderThan"/>.</summary>
    public void Prune(long olderThan) => Entries.RemoveAll(e => e.Stamp < olderThan);
}

/// <summary>How much history the log keeps, and the real-time window, in game-time ticks.</summary>
internal static class HarmLogMath
{
    /// <summary>Three rounds: a window reaching back to the start of a Chirurgeon's previous turn always fits.</summary>
    public const long HistoryTicks = 18 * TimeSpan.TicksPerSecond;

    /// <summary>Real time: since the start of the previous round, two rounds at most.</summary>
    public const long RealTimeWindowTicks = 12 * TimeSpan.TicksPerSecond;

    /// <summary>One round of game time.</summary>
    public const long RoundTicks = 6 * TimeSpan.TicksPerSecond;

    /// <summary>
    /// Prunes the log to the kept history and says whether the record holds nothing worth keeping: no recent loss,
    /// and no turn start (a Chirurgeon's) within the kept history.
    /// </summary>
    public static bool Expired(HarmLog log, long currentTurnStart, long now)
    {
        log.Prune(now - HistoryTicks);
        return log.IsEmpty && currentTurnStart < now - HistoryTicks;
    }
}
