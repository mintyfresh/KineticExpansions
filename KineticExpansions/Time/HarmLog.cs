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

/// <summary>
/// One creature's damage and heal rules still in progress, outermost first. A rule nested inside another counts
/// once, by itself. A heal nested inside a hit (a reaction to being hit) doesn't touch the log by itself: it is
/// netted into that hit, which logs its damage less the healing, or spends the excess if the healing was bigger.
/// </summary>
public sealed class HarmFrames
{
    private sealed class Frame
    {
        public int Before;
        public bool Heal;
        public int Nested;
    }

    private readonly Stack<Frame> frames = new();

    public bool IsEmpty => frames.Count == 0;

    /// <summary>A rule starts: the creature's HP damage now, and whether the rule is a heal.</summary>
    public void Push(int damageBefore, bool heal) => frames.Push(new Frame { Before = damageBefore, Heal = heal });

    /// <summary>A rule ends: the HP loss to log and the healing to spend, from this rule's own change.</summary>
    public (int Loss, int Spend) Pop(int damageAfter)
    {
        if (frames.Count == 0)
        {
            return (0, 0);
        }
        var frame = frames.Pop();
        int total = damageAfter - frame.Before;
        if (frames.Count > 0)
        {
            if (frame.Heal && !frames.Peek().Heal)
            {
                // Netted into the enclosing hit: its total includes this heal, and it isn't counted as nested.
                return (0, 0);
            }
            frames.Peek().Nested += total;
        }
        int own = total - frame.Nested;
        return own > 0 ? (own, 0) : (0, -own);
    }
}
