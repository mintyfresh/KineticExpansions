# Time Element Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add Time as a full kineticist element: Temporal Blast (untyped, slows), its defense Temporal Blur, the Accelerate, Rewind and Foresight utility talents, a bonus-feat talent, and the Paradox, Erosion, Withering and (KEE) Entropic composites.

**Architecture:** Exactly the acid pattern. `BlastCloner` copies Fire Blast, Blue Flame and Magma into Time's blasts with direct (untyped) damage; the element pieces are copies of fire's, repointed; `BlastIntegration` adds everything to the game's lists; `FxRecolor` tints air's effects violet. Temporal Blur copies Searing Flesh's burn stacking with a miss-chance effect. Rewind keeps a per-unit record of HP lost since the unit's last turn.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony, xunit (net10.0).

**Spec:** `docs/superpowers/specs/2026-12-01-time-element-design.md` (authority), on top of `docs/Blasts.md` ("Air: Temporal Blast" rules). Pattern code: `KineticExpansions/Acid` (element, composites, Caustic Hide, bonus feats, visuals) and `KineticExpansions/Noxious` (riders, AfterCopy damage scale). GUIDs for base-game templates: `.superpowers/acid-research.md`.

## Global Constraints

- Fixed GUIDs in `Guids.cs` for named blueprints; derived (`DerivedGuids.Of`) for per-infusion copies. Never regenerate.
- Linked test files (`TimeMath.cs`, `TimeInfusionTable.cs`) contain no game types.
- Text matches the base game's wording, formatting and glossary links exactly; kineticists of Time are "chronokineticists".
- Untyped damage is `DamageType.Direct`. Temporal: energy blast, touch AC, simple energy dice only (no Con). Paradox: composite dice, no Con. Withering: ½ fire, ½ direct. Erosion: physical bludgeoning, ignores damage reduction. Entropic (KEE): ½ negative energy, ½ direct, ignores energy resistance.
- Riders (Will/Fortitude at the standard kineticist DC, refreshing, not stacking): Temporal — Will or slowed (`Buffs/Slowed` 488e53ede2802ff4da9372c6a494fb66) 1 round; Paradox — Will or staggered (`Buffs/Staggered` df3950af5a783bd4d91ab73eb8fa0fd3) 1 round; Withering — Fortitude or fatigued (`Buffs/Fatigued` e6f2fc5d73d88064583cb828801212f4) 3 rounds.
- Temporal Blur: 2nd level (4th for Kinetic Knight); miss chance 10% + 5% per burn invested, burn capped at 7 (max 45%).
- Spatial Rewind (10th, requires Rewind, no extra burn): Rewind also teleports its user back to where it stood at the end of its previous turn (no attacks of opportunity; nearest free point if blocked; real time: position at the last round boundary).
- Talents need Temporal Blast: Foresight (no level requirement, passive, +2 insight on initiative and on AC against attacks of opportunity); Accelerate (6th, burn 1, standard action, haste on self for 1 round per kineticist level, using `Spells/Level3/HasteBuff` 03464790f40c3c24aa684b57155f3280); Rewind (8th, burn 2, swift action, once per round, heals HP lost since the end of the user's last turn, then clears the record).
- Class skill Knowledge (Arcana); Skilled Kineticist gets a Time buff on Knowledge (Arcana).
- Bonus-feat talent: Improved Initiative (797f25d709f559546b29e7bcb181cc74), Combat Reflexes (0f8939ae6f220984e8fb568abbdfba95), Dodge (97e216dbb46ae3c4faef90cf6bbe6fd5), Mobility (2a6091b97ad940943b46262600eaeaeb), Lightning Reflexes (15e7da6645a7f3d41bdad7c8c4b9de1e).
- Time can't be a Chirurgeon's first element (blacklist, as acid). Entropic only when KEE's void blasts exist; Time changes nothing about air.
- One blast's failure skips only that blast; a failure in Time never stops acid, Noxious or the archetypes.

## Review Focus

1. **Direct damage end to end:** every variant, area, ricochet branch and blade damage of Temporal and Paradox deals direct damage with no Con bonus; Withering's direct half likewise; tooltips (cached damage info) agree.
2. **Rewind's record** (HP and, for Spatial Rewind, position): damage from any source between the end of the user's turn and its use is counted once; healing is capped at missing HP; using Rewind clears it; a new turn end resets it; temporary HP loss and non-HP damage (ability damage) are not counted.
3. **Riders refresh, never stack:** slowed/staggered/fatigued from repeated hits refresh duration without stacking.
4. **Expanded Element (Time):** only a Time-first (or Kinetic Knight Time) kineticist gets Paradox; a Time-second kineticist gets Temporal Blast only.
5. **Erosion ignores damage reduction but not energy resistance; Entropic ignores energy resistance on its negative half but nothing else.**

---

### Task 1: Pure rules and the infusion table

**Files:** Create `KineticExpansions/Time/TimeMath.cs`, `KineticExpansions/Time/TimeInfusionTable.cs`; modify the test csproj (link both); tests `KineticExpansions.Tests/TimeMathTests.cs`, `TimeInfusionTableTests.cs`.

**Interfaces:** `enum TimeBlastKey { Temporal, Paradox, Erosion, Withering, Entropic }`; `ISet<InfusionKey> TimeInfusionTable.For(TimeBlastKey)`; `TimeMath.BlurMissChance(int burnInvested)` (10 + 5·min(burn,7)); `TimeMath.ForesightBonus` = 2; `TimeMath.RewindRecord` pure state helpers: `int AfterDamage(int recorded, int hpLost)` (adds, never negative), `int Heal(int recorded, int missingHp)` (min of the two, never negative), `int AfterUse` = 0, `int AfterTurnEnd` = 0.

- [ ] **Step 1: Failing tests:** `BlurMissChance(0)=10, (1)=15, (7)=45, (9)=45`; `AfterDamage(5,3)=8, (0,-2)=0`; `Heal(12,8)=8, (4,20)=4, (0,10)=0`; table rows — Temporal and Paradox `{ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows}`, Erosion those plus `{DeadlyEarth, Entangling, Bowling, Pushing}`, Withering those plus `{Burning, Eruption}`, Entropic the shared set only.
- [ ] **Step 2: Run** `mise run test` → compile errors.
- [ ] **Step 3: Implement** (namespace `KineticExpansions.Time`, no game types; reuse acid's `InfusionKey`).
- [ ] **Step 4: Run** `mise run test` → all pass. **Commit** — `git commit -m "Add Time rules and infusion table"`

---

### Task 2: Temporal Blast and the element

**Files:** Create `KineticExpansions/Time/Time.cs`, `TimeBlasts.cs`, `TimeVisuals.cs`, `TimeRiders.cs`; modify `Main.cs` (`TimeReady`, after Noxious, before the archetypes), `Guids.cs`, `LocalizedStrings.json`, `Chirurgeon/ChirurgeonElements.cs` (Time focus blacklisted, guarded on existence).

- [ ] **Step 1: Visuals** (`TimeVisuals`, hue constant, violet ~0.78): tinted copies of air's projectile (`WindProjectile00` e093b08cd4cafe946962b339faf2310a), line (`Kinetic_AirBlastLine00` 03689858955c6bf409be06f35f09946a), wall FX (4ffc8d2162a215e44a1a728752b762eb), blade FX (19d9b36b62efe1448b00630ec53db58c) and caster FX (a0b5b95a9a139944c965c593a0a77ff7, 4daa50efa21f9564fb3c5cd35d022cbf); mapped from fire's and Blue Flame's ids as `AcidVisuals` maps them.
- [ ] **Step 2: Riders** (`TimeRiders`): Will-or-slowed (1 round), Will-or-staggered (1 round), Fortitude-or-fatigued (3 rounds), each a saving throw then `ApplyBuff` with a fixed duration, which refreshes rather than stacks (the condition buffs' stacking is Replace/Prolong — read each and use the refresh pattern from `RefreshBuffEndTime` if not).
- [ ] **Step 3: Temporal Blast** with `BlastCloner` from Fire Blast: damage → `Direct` (no energy type), bonus removed (a rewrite setting `BonusValue` to 0 and an `AfterCopy` that leaves rank configs alone), descriptor none, rider slow, table row Temporal.
- [ ] **Step 4: Element** (copies of fire's, repointed, as `Acid.ConfigureElement`): class skills (Knowledge (Arcana)), blast progression, focus and Kinetic Knight focus (level 1 progression + class skills; Temporal Blur at 2 / 4, added in Task 3), and their selection entries added last. Time icon and text ("chronokineticists").
- [ ] **Step 5: Build and test**; **commit** — `git commit -m "Add Time element and Temporal Blast"`

---

### Task 3: Temporal Blur

**Files:** Create `KineticExpansions/Time/TemporalBlur.cs`; modify `Time.cs`, `Guids.cs`, `LocalizedStrings.json`.

- [ ] **Step 1:** Copy Searing Flesh's five blueprints as `CausticHide` does. Remove the retaliation trigger; add a miss chance for attacks against the owner equal to `TimeMath.BlurMissChance(rank − 1)` (use the game's attacker miss-chance component, `SetAttackerMissChance`, with a computed value; read it first). Prerequisite Temporal Blast or its blade feature.
- [ ] **Step 2:** Add to the Time focus (2) and Knight focus (4). **Build, test, commit** — `git commit -m "Add Temporal Blur"`

---

### Task 4: Time composites and Expanded Element

**Files:** Create `KineticExpansions/Time/TimeComposites.cs`; modify `Blasts/BlastSpec.cs` (a rewrite turning energy into `Direct`, and splits to `Direct`), `Guids.cs`, `LocalizedStrings.json`.

- [ ] **Step 1: Paradox** — Blue Flame, all damage `Direct`, no bonus, rider staggered; granted by Expanded Element (Time) — `SecondaryElementTime`/`ThirdElementTime` copied from fire's with Blue Flame → Paradox (trigger only when Time or Knight Time is the first element). Drop Pure Flame's wall branch.
- [ ] **Step 2: Withering** — Blue Flame split half fire, half `Direct` (fire half keeps the Con/2 bonus, direct half none), rider fatigued; granted by Temporal + Fire Blast progressions.
- [ ] **Step 3: Erosion** — Magma, both halves physical bludgeoning, damage reduction ignored on its damage actions (the `DealDamage` flag or a damage-reduction-ignoring setting; read `ContextActionDealDamage` and `BaseDamage.IgnoreReduction` to pick the one that skips DR but not energy resistance); granted by Temporal + **Earth Blast** progressions (Noxious doesn't count).
- [ ] **Step 4: Entropic** (late, KEE only, as Decay): Magma, halves negative energy and `Direct`, energy resistance ignored on the negative half; granted by Temporal + either KEE void blast.
- [ ] **Step 5: Build, test, commit** — `git commit -m "Add Time composites"`

---

### Task 5: Time talents and bonus feats

**Files:** Create `KineticExpansions/Time/TimeTalents.cs`, `KineticExpansions/Time/RewindRecord.cs`, `KineticExpansions/Time/TimeBonusFeats.cs`; modify `Guids.cs`, `LocalizedStrings.json`.

- [ ] **Step 1: Foresight:** a wild talent feature (prerequisite Temporal Blast, no level) with +2 insight to initiative and an AC bonus against attacks of opportunity (`ACBonusAgainstAttackOfOpportunity`); added to `WildTalentSelection` and DLC5 `ExtraWildTalentSelection`.
- [ ] **Step 2: Accelerate:** a wild talent (6th, prerequisite Temporal Blast) granting a self-targeted ability: standard action, `AbilityKineticist` wild talent burn 1, applies the haste buff for 1 round per kineticist level.
- [ ] **Step 3: Rewind:** a wild talent (8th, prerequisite Temporal Blast) granting a feature with a `RewindRecord` component that adds HP damage taken (`RuleDealDamage` on the owner as target, HP actually lost, temporary HP excluded) through `TimeMath.AfterDamage`, resets at the end of the owner's turn (turn-based: turn end; real time: the round tick), and a swift-action ability (burn 2, once per round via a 1-round cooldown buff) that heals `TimeMath.Heal(record, missing HP)` and clears the record.
- [ ] **Step 3b: Spatial Rewind:** a wild talent (10th, prerequisite the Rewind talent) that makes Rewind also teleport its user to the position recorded at the end of its previous turn (recorded alongside the HP record and reset with it: turn end in turn-based, round tick in real time). Use the game's teleport (as Blade from the Shadows / Dimension Door: no attacks of opportunity); if the spot is blocked, the nearest free point. Rewind's ability checks for this talent and moves only then.
- [ ] **Step 4: Bonus feats:** "Kineticist Bonus Feat — Time", copies of fire's four selections (as `AcidBonusFeats`) mapped Iron Will → Dodge, Improved Iron Will → Mobility, Dazzling Display → Combat Reflexes, Dreadful Carnage → Lightning Reflexes, Persuasive → Improved Initiative; added to the wild talent selections last.
- [ ] **Step 5: Skilled Kineticist:** a Time buff (Knowledge (Arcana)) copied from `SkilledKineticistAirBuff` (50d6b5b795c1e59418d3ad720a0e4004) with the skill changed, and focus entries mapping Time foci to it; Gather Power and Elemental Engine entries as acid (`BlastIntegration.RegisterFocus`), gather power using tinted copies of air's (633f147eb1567274e9ed4d4150d79d78, 0ddc64a1dc3bbf84c8d6aa33cf2b8607).
- [ ] **Step 6: Build, test, commit** — `git commit -m "Add Time talents and bonus feats"`

---

### Task 6: Documentation

- [ ] README: the Time element in player terms. `docs/Blasts.md` status line: Time built (as its own element, per the design). **Commit** — `git commit -m "Document the Time element"`

## In-game checklist (Toybox)

- Time as first element, at 7 and 15, and for Kinetic Knight; Time twice grants Paradox.
- Temporal and Paradox damage ignores resistance; slowed/staggered/fatigued riders; Erosion ignores DR; Withering half fire.
- Temporal Blur miss chance rises with invested burn.
- Accelerate hastes for 1 round per level; Rewind restores this round's lost HP and only once per round; with Spatial Rewind it also returns you to last turn's end position; Foresight bonuses.
- Bonus feat talent offers its five feats; Skilled Kineticist gives Knowledge (Arcana).
- The Conduit can't take Time; the Chirurgeon can't take Time first; with and without KEE.
