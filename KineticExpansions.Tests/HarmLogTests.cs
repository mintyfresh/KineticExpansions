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

    // The game saves with an opt-in contract (only [JsonProperty] members), so the log must mark what it saves.
    private sealed class OptInResolver : Newtonsoft.Json.Serialization.DefaultContractResolver
    {
        protected override System.Collections.Generic.IList<Newtonsoft.Json.Serialization.JsonProperty> CreateProperties(
            System.Type type, Newtonsoft.Json.MemberSerialization memberSerialization) =>
            base.CreateProperties(type, Newtonsoft.Json.MemberSerialization.OptIn);
    }

    [Fact]
    public void Log_survives_a_save_with_the_games_opt_in_contract()
    {
        var log = new HarmLog();
        log.Add(10, 5);
        log.Add(20, 7);
        var settings = new Newtonsoft.Json.JsonSerializerSettings { ContractResolver = new OptInResolver() };
        var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<HarmLog>(Newtonsoft.Json.JsonConvert.SerializeObject(log, settings), settings);
        Assert.Equal(7, loaded.SumSince(20, 100));
        Assert.Equal(12, loaded.SumSince(0, 100));
    }

    // A creature's record is dropped once its losses and turn stamps are older than the kept history.
    [Fact]
    public void Expired_prunes_and_reports_a_record_with_nothing_worth_keeping()
    {
        long now = 100 * HarmLogMath.HistoryTicks;
        var log = new HarmLog();
        log.Add(now - HarmLogMath.HistoryTicks - 1, 5);
        Assert.True(HarmLogMath.Expired(log, currentTurnStart: -1, now));
        Assert.True(log.IsEmpty);
    }

    [Fact]
    public void Expired_keeps_a_record_with_a_recent_loss_or_turn_start()
    {
        long now = 100 * HarmLogMath.HistoryTicks;
        var recentLoss = new HarmLog();
        recentLoss.Add(now - 1, 5);
        Assert.False(HarmLogMath.Expired(recentLoss, currentTurnStart: -1, now));
        Assert.False(HarmLogMath.Expired(new HarmLog(), currentTurnStart: now - 1, now));
    }

    // HarmFrames: one creature's damage and heal rules in progress. Pop gives the HP loss to log and the healing to spend.
    [Fact]
    public void Frames_plain_hit_logs_its_loss()
    {
        var frames = new HarmFrames();
        frames.Push(0, heal: false);
        Assert.Equal((20, 0), frames.Pop(20));
        Assert.True(frames.IsEmpty);
    }

    [Fact]
    public void Frames_plain_heal_spends_what_it_healed()
    {
        var frames = new HarmFrames();
        frames.Push(30, heal: true);
        Assert.Equal((0, 5), frames.Pop(25));
    }

    [Fact]
    public void Frames_heal_inside_a_hit_is_netted_into_the_hit()
    {
        var frames = new HarmFrames();
        frames.Push(0, heal: false);         // the hit starts
        frames.Push(20, heal: true);         // a reaction heals 5 mid-hit
        Assert.Equal((0, 0), frames.Pop(15)); // the heal doesn't touch the log by itself
        Assert.Equal((15, 0), frames.Pop(15)); // the hit logs 20 - 5
    }

    [Fact]
    public void Frames_heal_bigger_than_its_hit_spends_the_excess()
    {
        var frames = new HarmFrames();
        frames.Push(10, heal: false);        // 10 older damage; the hit deals 20
        frames.Push(30, heal: true);         // a reaction heals 25 mid-hit
        Assert.Equal((0, 0), frames.Pop(5));
        Assert.Equal((0, 5), frames.Pop(5)); // net 5 healed beyond the hit: spends older harm
    }

    [Fact]
    public void Frames_hit_inside_a_hit_counts_once()
    {
        var frames = new HarmFrames();
        frames.Push(0, heal: false);
        frames.Push(10, heal: false);
        Assert.Equal((5, 0), frames.Pop(15));
        Assert.Equal((20, 0), frames.Pop(25));
    }

    [Fact]
    public void Frames_hit_inside_a_heal_counts_once()
    {
        var frames = new HarmFrames();
        frames.Push(30, heal: true);
        frames.Push(30, heal: false);
        Assert.Equal((5, 0), frames.Pop(35));
        Assert.Equal((0, 15), frames.Pop(20));
    }

    [Fact]
    public void Frames_pop_without_push_does_nothing()
    {
        Assert.Equal((0, 0), new HarmFrames().Pop(10));
    }
}
