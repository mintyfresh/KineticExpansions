# Temporal Healing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make Time a Kinetic Chirurgeon healing element whose Restorative blasts rewind recent harm, capped by a shared per-creature log of recent HP loss that the Rewind talent also uses.

**Architecture:** A pure `HarmLog` (game-independent, unit-tested) holds stamped HP losses. A `UnitPartRecentHarm` stores one per creature; a single global `RecentHarmListener` writes losses on `RuleDealDamage` and spends them on `RuleHealDamage`, and records Chirurgeon turn starts. Time's blasts join the Chirurgeon's `HealingBlast` list with a `Temporal` flag on `RestorativeHeal` that applies the cap; Rewind reads the same log.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony, xunit (net10.0 test project linking pure files).

**Spec:** `docs/superpowers/specs/2026-12-02-temporal-healing-design.md` (on top of `docs/Archetypes.md` and `docs/Blasts.md`).

## Global Constraints

- GUIDs: generate each once with a fresh random GUID, add to `KineticExpansions/Guids.cs`; never regenerate or reuse.
- Player-facing text matches base-game wording and formatting; read `enGB.json` style before writing (memory `match-base-game-text-style.md`).
- Restorative heals must never deal damage (archetype safety invariant).
- Pure arithmetic lives in game-independent files linked into `KineticExpansions.Tests` via `<Compile Include ... Link>`.
- Commit messages: one line, at most 50 characters, no trailers.
- Build `mise run build`; tests `mise run test`.
- Must load with and without KEE; a Time blast that failed to build gets no Restorative version.

## Review Focus

1. A Temporal heal after an ordinary heal in the same round: the ordinary heal must have spent the newest losses first, so the Temporal heal can't reach older damage.
2. A save made mid-fight and reloaded: the log and the Chirurgeon's turn stamps survive (saved), and an older save with the old `RewindRecordData.Recorded` field still loads.
3. Lingering Mend with Time: the owed part is spent at cast and its later ticks don't spend again; a second Temporal heal can't rewind the owed part.
4. Mending Wave with Time: each ally is capped by its own log; an ally with nothing to rewind gets 0 HP but still gets Warding.
5. A creature with an empty log after pruning has its part removed (no growth across a long session).

These are game-runtime behaviours with no pure seam beyond `HarmLog` (Task 1 pins newest-first spending, clamping and pruning); the final reviewer checks each deliberately, and in-game testing covers the rest.

---

### Task 1: HarmLog (pure log arithmetic)

**Files:**
- Create: `KineticExpansions/Time/HarmLog.cs`
- Modify: `KineticExpansions.Tests/KineticExpansions.Tests.csproj` (link `../KineticExpansions/Time/HarmLog.cs`)
- Test: `KineticExpansions.Tests/HarmLogTests.cs`

**Interfaces:**
- Produces: `internal sealed class HarmLog` with
  - `List<HarmEntry> Entries` (public field, JSON-serialisable); `public struct HarmEntry { public long Stamp; public int Amount; }`
  - `void Add(long stamp, int amount)` — ignores `amount <= 0`.
  - `int SumSince(long since, int missingHp)` — sum of entries with `Stamp >= since`, clamped to `[0, missingHp]`.
  - `void Spend(int amount)` — removes `amount` from the newest entries first (partially reducing the last one touched).
  - `void Prune(long olderThan)` — drops entries with `Stamp < olderThan`.
  - `bool IsEmpty`.
- Produces: `internal static class HarmLogMath` constants: `public const long HistoryTicks = 18 * TimeSpan.TicksPerSecond;` (three rounds of game time, so a window reaching back to the Chirurgeon's previous turn start always fits) and `public const long RealTimeWindowTicks = 12 * TimeSpan.TicksPerSecond;` (two rounds).

- [ ] **Step 1: Write the failing tests** (`HarmLogTests`)

```csharp
[Fact] public void SumSince_counts_only_entries_at_or_after_since()
{ var log = new HarmLog(); log.Add(10, 5); log.Add(20, 7); Assert.Equal(7, log.SumSince(20, 100)); Assert.Equal(12, log.SumSince(0, 100)); }

[Fact] public void SumSince_is_clamped_to_missing_hp()
{ var log = new HarmLog(); log.Add(10, 20); Assert.Equal(8, log.SumSince(0, 8)); Assert.Equal(0, log.SumSince(0, 0)); }

[Fact] public void Spend_takes_newest_losses_first()
{ var log = new HarmLog(); log.Add(10, 30); log.Add(20, 20); log.Spend(15); Assert.Equal(5, log.SumSince(20, 100)); Assert.Equal(35, log.SumSince(0, 100)); }

[Fact] public void Spend_beyond_window_reaches_older_entries_then_stops_at_zero()
{ var log = new HarmLog(); log.Add(10, 5); log.Add(20, 5); log.Spend(100); Assert.True(log.IsEmpty); }

[Fact] public void Add_ignores_non_positive_amounts()
{ var log = new HarmLog(); log.Add(10, 0); log.Add(10, -3); Assert.True(log.IsEmpty); }

[Fact] public void Prune_drops_entries_older_than_cutoff()
{ var log = new HarmLog(); log.Add(10, 5); log.Add(30, 6); log.Prune(20); Assert.Equal(6, log.SumSince(0, 100)); }

// Spec example (option A): lost 20 recently, 30 older; a capped heal of 15 leaves 5.
[Fact] public void Spec_example_second_heal_capped_at_remaining_recent_harm()
{ var log = new HarmLog(); log.Add(1, 30); log.Add(100, 20); log.Spend(Math.Min(15, log.SumSince(100, 50))); Assert.Equal(5, log.SumSince(100, 35)); }
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test KineticExpansions.Tests --filter "FullyQualifiedName~HarmLogTests"`
Expected: build FAIL, `HarmLog` not found.

- [ ] **Step 3: Implement `HarmLog`, `HarmEntry`, `HarmLogMath` in `KineticExpansions/Time/HarmLog.cs`** (no game types; `using System; using System.Collections.Generic;`). Entries stay in insertion order (stamps are non-decreasing).

- [ ] **Step 4: Run tests to verify they pass**

Run: `mise run test`
Expected: all pass (170 + new).

- [ ] **Step 5: Commit**

```bash
git add KineticExpansions/Time/HarmLog.cs KineticExpansions.Tests/
git commit -m "Add the recent-harm log"
```

### Task 2: Recent-harm part and listener; Rewind on the log

**Files:**
- Create: `KineticExpansions/Time/RecentHarm.cs` (`UnitPartRecentHarm`, `RecentHarmListener`, static `RecentHarm` helpers)
- Modify: `KineticExpansions/Time/RewindRecord.cs` (drop `Recorded` and frames; add `Since` stamp)
- Modify: `KineticExpansions/Main.cs:30` (subscribe the listener)
- Modify: `KineticExpansions/Time/TimeMath.cs` (remove `AfterDamage`, `AfterUse`, `AfterTurnEnd` if no longer used, with their tests)

**Interfaces:**
- Consumes: Task 1 `HarmLog`, `HarmLogMath`.
- Produces:
  - `public class UnitPartRecentHarm : UnitPart` with `[JsonProperty] public HarmLog Log = new();` and `[JsonProperty] public long PreviousTurnStart = -1, CurrentTurnStart = -1;` (turn stamps used only for Chirurgeons).
  - `internal static class RecentHarm`:
    - `long Now` → `Game.Instance.TimeController.GameTime.Ticks`.
    - `int Rewindable(UnitEntityData target, long since)` → prunes, then `Log.SumSince(max(since, Now - HistoryTicks), target.Damage)`; 0 when no part.
    - `void Spend(UnitEntityData target, int amount)` → spends and removes the part when empty and no turn stamps are worth keeping (`CurrentTurnStart < Now - HistoryTicks`).
    - `long ChirurgeonWindowStart(UnitEntityData caster)` → turn-based (`CombatController.IsInTurnBasedCombat() && caster.IsInCombat`): `PreviousTurnStart`, or `Now - HistoryTicks` when it is `-1` or older than that; otherwise `Now - RealTimeWindowTicks`.
    - `HashSet<BlueprintBuff> NonSpendingHealSources` — heals whose `SourceFact.Blueprint` is in this set don't spend (Task 4 adds the Temporal Lingering Mend buff).
  - `internal sealed class RecentHarmListener : IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleHealDamage>, ITurnBasedModeHandler` — one instance, subscribed in `Main.Load` beside `ConduitCombat`.
  - `RewindRecordData.Since` (`[JsonProperty] long`), set in `Reset()`; `RewindRecord.Use` heals `RecentHarm.Rewindable(Owner, Data.Since)`.

- [ ] **Step 1: Implement `RecentHarm.cs`.**
  - Damage: per target, a `Stack<DamageFrame>` kept in the listener (a `Dictionary<UnitEntityData, Stack<DamageFrame>>`, entries removed when their stack empties) moves Rewind's nested-damage logic here unchanged: `OnEventAboutToTrigger` pushes `Before = target.Damage`; `OnEventDidTrigger` pops, `own = total - Nested`, adds `own` at `Now` to `target.Ensure<UnitPartRecentHarm>().Log` (only when `own > 0`), passes `total` up to the enclosing frame. Prune on every write.
  - Heal: `AboutToTrigger` stores `target.Damage`; `DidTrigger` spends `before - target.Damage` unless `evt.SourceFact?.Blueprint` is in `NonSpendingHealSources`. Use a stack for heals too (heals can nest in damage handlers).
  - `HandleTurnStarted(unit)`: when the unit has `Guids.RestorativeBlastFeature`, shift `CurrentTurnStart` into `PreviousTurnStart` and set `CurrentTurnStart = Now`. Other `ITurnBasedModeHandler` members are empty.
  - Remove the part (`unit.Remove<UnitPartRecentHarm>()`) when its log is empty and its turn stamps are older than `HistoryTicks`.

- [ ] **Step 2: Rewire `RewindRecord`.** Remove `Recorded`, `Frames`, `DamageFrame` handling and the `ITargetRulebookHandler<RuleDealDamage>` interface; keep the turn-end and round-tick resets, which now set `Data.Since = RecentHarm.Now` plus the position. `Use` heals `RecentHarm.Rewindable(Owner, Data.Since)` (the heal rule spends it through the listener); with no record yet (`Since == 0` after an old save), use `Now - RealTimeWindowTicks`. Keep `DamageFrame` (moved into `RecentHarm.cs`).
  - Ruling to ledger: old saves' `Recorded` JSON property is ignored by Newtonsoft (no migration needed).

- [ ] **Step 3: Remove now-unused `TimeMath` members and their tests; build and test.**

Run: `mise run build && mise run test`
Expected: Build succeeded; all tests pass.

- [ ] **Step 4: Commit**

```bash
git add -A
git commit -m "Track recent harm for every creature"
```

### Task 3: Time as a Chirurgeon healing element

**Files:**
- Modify: `KineticExpansions/Chirurgeon/ChirurgeonElements.cs` (stop blocking `Guids.TimeFocus`; keep acid)
- Modify: `KineticExpansions/Chirurgeon/HealingBlasts.cs` (add `TimeHealing()`; `HealingBlast` gains `bool Temporal = false`)
- Modify: `KineticExpansions/Chirurgeon/HealingFormInfusions.cs` (pass `Temporal` into every `RestorativeHeal` it builds)
- Modify: `KineticExpansions/Chirurgeon/ChirurgeonKee.cs` (add Entropic like `AcidRot()`)
- Modify: `KineticExpansions/Guids.cs` (7 GUIDs per Time blast: base, ability, 5 forms, for Temporal, Paradox, Erosion, Withering, Entropic)
- Modify: `KineticExpansions/LocalizedStrings.json` (`Chirurgeon.Restorative.<Name>.Name/Description` for the five)

**Interfaces:**
- Consumes: `TimeBlasts.Built[TimeBlastKey]` (`BuiltBlast.Feature`, `.Plain`), `Main.TimeReady`.
- Produces: `HealingBlast` record with trailing `bool Temporal = false`; `RestorativeHeal.Temporal` public field (Task 4 fills in behaviour; this task sets it). Restorative names: `Temporal`, `Paradox`, `Erosion`, `Withering`, `Entropic`. All use `HealsWhom.Both`.

- [ ] **Step 1: Add the GUIDs and the five `HealingBlast` entries.** `TimeHealing()` yields Temporal, Paradox, Erosion, Withering when `Main.TimeReady` and present in `TimeBlasts.Built` (feature GUID from `built.Feature.AssetGuid`, ability from `built.Plain.AssetGuid`), `HealsWhom.Both`, `Temporal: true`. `HealingBlasts.Configure` concatenates it after `AcidHealing()`. Entropic goes in `ChirurgeonKee` beside `AcidRot()` (`Main.TimeReady && TimeBlasts.Built.TryGetValue(TimeBlastKey.Entropic, ...)`); its burn and metamagic targets are appended by the existing loop.
- [ ] **Step 2: Text.** Name: "Restorative Temporal Blast" etc. Description: as the existing Restorative descriptions (read `Chirurgeon.Restorative.Water.Description` and match it), saying it heals any creature but never more than the hit points the target lost since the start of your previous turn. Update `Chirurgeon.RestorativeBlast.Description`/`DescriptionKee` only if they list healing elements.
- [ ] **Step 3: Unblock Time in `ChirurgeonElements`.**
- [ ] **Step 4: Build and test.** Run: `mise run build && mise run test`. Expected: Build succeeded; all pass. `BlueprintCheck` has nothing new to report (it runs at load, check in-game).
- [ ] **Step 5: Commit** `git commit -m "Make Time a Chirurgeon healing element"`

### Task 4: The Temporal cap in RestorativeHeal

**Files:**
- Modify: `KineticExpansions/Chirurgeon/RestorativeHeal.cs`
- Modify: `KineticExpansions/Chirurgeon/HealingFormInfusions.cs` (a `TemporalLingeringMendBuff`, copy of `LingeringMendBuff` configuration under a new GUID)
- Modify: `KineticExpansions/Chirurgeon/RestorativeMath.cs` + `KineticExpansions.Tests/RestorativeMathTests.cs`
- Modify: `KineticExpansions/Guids.cs` (`TemporalLingeringMendBuff`)

**Interfaces:**
- Consumes: Task 2 `RecentHarm.Rewindable`, `RecentHarm.Spend`, `RecentHarm.ChirurgeonWindowStart`, `RecentHarm.NonSpendingHealSources`; Task 3 `RestorativeHeal.Temporal`.
- Produces: `RestorativeMath.TemporalHeal(int rolled, int rewindable) => Math.Max(0, Math.Min(rolled, rewindable))`.

- [ ] **Step 1: Failing test**

```csharp
[Theory]
[InlineData(15, 20, 15)]
[InlineData(30, 20, 20)]
[InlineData(10, 0, 0)]
[InlineData(-1, 5, 0)]
public void TemporalHeal_is_the_roll_capped_by_rewindable_harm(int rolled, int rewindable, int expected)
    => Assert.Equal(expected, RestorativeMath.TemporalHeal(rolled, rewindable));
```

- [ ] **Step 2: Run** `dotnet test KineticExpansions.Tests --filter "FullyQualifiedName~RestorativeMathTests"` — Expected: build FAIL, `TemporalHeal` missing.
- [ ] **Step 3: Implement.** In `RunAction`, after Empower/Maximize: when `Temporal`, `total = TemporalHeal(total, RecentHarm.Rewindable(target, RecentHarm.ChirurgeonWindowStart(caster)))`. Lingering: heal `now` (the listener spends it), then `RecentHarm.Spend(target, perRound * LingeringRounds)` and apply `TemporalLingeringMendBuff` (in `NonSpendingHealSources`, registered when the buff is configured) instead of `LingeringMendBuff`. Substance riders: when `Temporal`, Bolstering uses the capped `total`; others keep the roll. Warding applies regardless. A capped total of 0 heals nothing but still runs riders.
- [ ] **Step 4: Run** `mise run build && mise run test` — Expected: Build succeeded; all pass.
- [ ] **Step 5: Commit** `git commit -m "Cap Temporal healing by recent harm"`

### Task 5: Docs

**Files:** `docs/Archetypes.md` (Chirurgeon element table: Time row "Temporal, Paradox, Erosion, Withering, Entropic (KEE) | Any creature, never more than it lost since the start of your previous turn | Base mod"; first-element line includes Time; cap rules under Restorative Blast), `docs/Blasts.md` (Temporal-healing and first-element amendments move to built; open questions answered), `README.md` (Chirurgeon section; Time's Archetypes line), and the Rewind talent text in `LocalizedStrings.json` if it promises that other healing doesn't reduce it.

- [ ] **Step 1: Edit the docs to describe the mod as it is** (README: no implementation details, not a changelog).
- [ ] **Step 2: Run** `mise run build && mise run test` — Expected: pass.
- [ ] **Step 3: Commit** `git commit -m "Document Temporal healing"`
