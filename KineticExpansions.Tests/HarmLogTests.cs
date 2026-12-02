using KineticExpansions.Time;
using Xunit;

namespace KineticExpansions.Tests;

public class HarmLogTests
{
    [Fact]
    public void SumSince_counts_only_entries_at_or_after_since()
    {
        var log = new HarmLog();
        log.Add(10, 5);
        log.Add(20, 7);
        Assert.Equal(7, log.SumSince(20, 100));
        Assert.Equal(12, log.SumSince(0, 100));
    }

    [Fact]
    public void SumSince_is_clamped_to_missing_hp()
    {
        var log = new HarmLog();
        log.Add(10, 20);
        Assert.Equal(8, log.SumSince(0, 8));
        Assert.Equal(0, log.SumSince(0, 0));
    }

    [Fact]
    public void Spend_takes_newest_losses_first()
    {
        var log = new HarmLog();
        log.Add(10, 30);
        log.Add(20, 20);
        log.Spend(15);
        Assert.Equal(5, log.SumSince(20, 100));
        Assert.Equal(35, log.SumSince(0, 100));
    }

    [Fact]
    public void Spend_beyond_window_reaches_older_entries_then_stops_at_zero()
    {
        var log = new HarmLog();
        log.Add(10, 5);
        log.Add(20, 5);
        log.Spend(100);
        Assert.True(log.IsEmpty);
    }

    [Fact]
    public void Add_ignores_non_positive_amounts()
    {
        var log = new HarmLog();
        log.Add(10, 0);
        log.Add(10, -3);
        Assert.True(log.IsEmpty);
    }

    [Fact]
    public void Prune_drops_entries_older_than_cutoff()
    {
        var log = new HarmLog();
        log.Add(10, 5);
        log.Add(30, 6);
        log.Prune(20);
        Assert.Equal(6, log.SumSince(0, 100));
    }

    // Spec example (option A): lost 20 recently, 30 older; a capped heal of 15 leaves 5.
    [Fact]
    public void Spec_example_second_heal_capped_at_remaining_recent_harm()
    {
        var log = new HarmLog();
        log.Add(1, 30);
        log.Add(100, 20);
        log.Spend(System.Math.Min(15, log.SumSince(100, 50)));
        Assert.Equal(5, log.SumSince(100, 35));
    }
}
