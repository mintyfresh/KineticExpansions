# Noxious Blast and Poison Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Earth's blast becomes a choice between Earth Blast and the new Noxious Blast (a piercing blast with a poison rider), with two Noxious composites (Miasma, Venom) and an Ascendant Element (Poison) mythic option that lets the character's poison through poison immunity.

**Architecture:** Reuses the acid machinery: `BlastCloner` builds Noxious, Miasma and Venom from Earth Blast, Sandstorm and Blue Flame; `BlastIntegration.Register` adds them to the game's lists; `FxRecolor` tints their visuals. An earth blast selection copied from water's replaces Earth Blast in every earth focus, and pre-built earth kineticists get Earth Blast picked for it. One shared poison buff carries the rider; two Harmony postfixes let an Ascendant (Poison) character's poison past the game's two poison-immunity checks.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony, xunit (net10.0) for pure logic.

**Spec:** `docs/superpowers/specs/2026-12-01-noxious-poison-design.md` (authority), on top of `docs/Blasts.md`. The acid implementation (`KineticExpansions/Acid`, `KineticExpansions/Blasts`) is the pattern for every blast task; research notes `.superpowers/acid-research.md` hold the base-game GUIDs it uses.

## Global Constraints

- Named blueprints get fixed GUIDs, generated once, in `KineticExpansions/Guids.cs`; per-infusion copies use `DerivedGuids.Of(...)` as acid does. Never regenerate a GUID.
- Files the test project links (`NoxiousMath.cs`, `NoxiousInfusionTable.cs`) contain no game types.
- Every name and description matches the base game's wording, formatting and glossary links exactly (read the template's text in `enGB.json`).
- Noxious: simple physical blast, piercing vs normal AC, simple *energy* damage scale (dice + half Con, no +1 per die). Earth's composites (Metal, Magma, Mud, Sandstorm, Sludge) still require Earth Blast.
- The poison: Fortitude negates; 1 Con damage per round for 3 rounds; one successful save ends it; any Noxious, Miasma or Venom hit refreshes it to 3 rounds; never more than 1 Con a round; the game's own poison stacking (half duration, +2 DC) is not used; it carries the Poison descriptor and uses `BuffPoisonStatDamage`.
- Venom: energy composite (touch AC, energy composite scale), half acid and half piercing; its −2 applies only to the save against that hit's poison. Miasma: the target plus every enemy within 5 ft (never allies); one Miasma blast gives each creature at most one poison save.
- Infusions: Noxious = Extended Range, Spindle, Wall, Kinetic Blade, Exploding Arrows, Deadly Earth. Miasma = Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Exploding Arrows, Cloud, Cyclone, Pushing. Venom = acid's shared set (Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Exploding Arrows, Corroding, Acid Pool).
- Ascendant Element (Poison) only bypasses poison immunity; immunity to ability damage is untouched.
- Only the poison buff carries the Poison descriptor. Noxious, Miasma and Venom themselves (bases, variants, areas, blade damage) must never carry it: poison immunity also blocks whole spells tagged Poison, so a tagged blast would lose its damage against immune creatures, not just its rider. Noxious and Miasma carry no element descriptor (as Earth Blast and Sandstorm); Venom carries Acid.
- Venom exists only when the acid element loaded (`Main.AcidReady`).
- A failure in one blast is logged and skips only that blast; a failure anywhere in this project never stops acid or the archetypes configuring.

## Review Focus

1. **An earth kineticist with no blast.** Any path that leaves the earth blast selection unresolved (a pre-built unit the fix missed, a level-up script) leaves a character without Earth Blast or Noxious. The load log must list every pre-built unit fixed and any earth kineticist it could not fix.
2. **Immunity bypass leaking.** The postfixes must clear immunity only when the effect's shared descriptors with the immunity are exactly Poison and its caster has Ascendant Element (Poison): not for disease, not for another caster's poison, not for other Ascendant choices.
3. **Poison refresh.** A second hit resets the 3 rounds without adding a second poison or raising the DC; a successful per-round save still ends it.
4. **Miasma's spread.** Allies are never poisoned, and one blast never forces two saves on one creature even through Cloud, Cyclone or Wall.
5. **Blast descriptors.** No Noxious, Miasma or Venom blueprint other than the poison buff carries the Poison descriptor; a demon must still take the blast's damage.
6. **Damage scale.** Noxious must not keep Earth Blast's +1 per die; Venom must target touch AC with energy composite damage.

---

### Task 1: Pure rules and the infusion table

**Files:**
- Create: `KineticExpansions/Noxious/NoxiousMath.cs`, `KineticExpansions/Noxious/NoxiousInfusionTable.cs`
- Modify: `KineticExpansions.Tests/KineticExpansions.Tests.csproj` (link both)
- Test: `KineticExpansions.Tests/NoxiousMathTests.cs`, `KineticExpansions.Tests/NoxiousInfusionTableTests.cs`

**Interfaces:**
- Produces: `enum NoxiousBlastKey { Noxious, Miasma, Venom }`; `static ISet<InfusionKey> NoxiousInfusionTable.For(NoxiousBlastKey)` (reusing acid's `InfusionKey`); `NoxiousMath`: `const int PoisonRounds = 3`, `const int ConPerRound = 1`, `const int VenomSavePenalty = -2`, `static int RoundsAfterHit(int remaining)` (always 3), `static int RoundsAfterTick(int remaining, bool saved)` (0 if saved, else remaining − 1, never below 0), `static bool MiasmaTargets(bool isEnemy, float distanceFeet, bool alreadySavedThisBlast)` (enemy, ≤ 5 ft, not yet saved against this blast).

- [ ] **Step 1: Write the failing tests:** `RoundsAfterHit` returns 3 from 0, 1, 2 and 3; `RoundsAfterTick(3,false)=2`, `(1,false)=0`, `(2,true)=0`, `(0,false)=0`; `MiasmaTargets(true,5,false)=true`, `(false,5,false)=false`, `(true,5.5f,false)=false`, `(true,0,true)=false`; `VenomSavePenalty == -2`. Table: one fact per blast asserting exactly the Global Constraints sets.
- [ ] **Step 2: Run to verify they fail** — `mise run test`, expected: compile errors (types not found).
- [ ] **Step 3: Implement both files** (namespace `KineticExpansions.Noxious`, no game types) and link them in the test csproj; the table file may reference `KineticExpansions.Acid.InfusionKey` because `AcidInfusionTable.cs` is linked too.
- [ ] **Step 4: Run to verify they pass** — `mise run test`, expected: all pass.
- [ ] **Step 5: Commit** — `git commit -m "Add Noxious rules and infusion table"`

---

### Task 2: The shared poison and its riders

**Files:**
- Create: `KineticExpansions/Noxious/NoxiousPoison.cs`
- Modify: `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

**Interfaces:**
- Consumes: `NoxiousMath`.
- Produces: `static void NoxiousPoison.Configure()`; `static ActionList NoxiousPoison.Rider()`, `VenomRider()`, `MiasmaRider()` (for `BlastSpec.Rider`); fixed GUIDs `Guids.NoxiousPoisonBuff`, `Guids.TypeIdApplyNoxiousPoison`.

- [ ] **Step 1:** The poison buff: Poison descriptor, `BuffPoisonStatDamage` (Stat Constitution, Value 1, Ticks 3, SuccesfullSaves 1, Fortitude) with the kineticist DC, stacking Replace. Read the decompiled `BuffPoisonStatDamage` to confirm tick and save fields; set `NoEffectOnFirstTick` to match "1 Con per round for 3 rounds".
- [ ] **Step 2:** A custom `ContextAction` `ApplyNoxiousPoison` (TypeId `Guids.TypeIdApplyNoxiousPoison`) with `SavePenalty` (int): rolls the Fortitude save against the kineticist DC with the penalty; on failure applies the buff, or, if the target already has it, resets its remaining ticks to `NoxiousMath.RoundsAfterHit` without a second buff or a DC change. Immunity is left to the game: applying goes through the normal buff path so the immunity components (and Task 6's bypass) decide.
- [ ] **Step 3:** `Rider()` = the action with penalty 0; `VenomRider()` = penalty −2; `MiasmaRider()` = the action on the target and on each creature passing `NoxiousMath.MiasmaTargets` around it, recording creatures already given a save in this cast (keyed by the ability context) so one blast gives each at most one.
- [ ] **Step 4: Build** — `mise run build`, expected success. **Commit** — `git commit -m "Add Noxious poison"`

---

### Task 3: Noxious Blast

**Files:**
- Create: `KineticExpansions/Noxious/Noxious.cs`, `KineticExpansions/Noxious/NoxiousBlasts.cs`, `KineticExpansions/Noxious/NoxiousVisuals.cs`
- Modify: `KineticExpansions/Main.cs` (`NoxiousReady`, configured after acid and before the archetypes; its late step before theirs), `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

**Interfaces:**
- Consumes: `BlastCloner`, `BlastIntegration`, `FxRecolor`, `NoxiousInfusionTable`, `NoxiousPoison.Rider`.
- Produces: `static Dictionary<NoxiousBlastKey, BuiltBlast> NoxiousBlasts.Built`; `NoxiousBlasts.Build(key, spec, grantedBy)` (as `AcidBlasts.Build`: build, conditionals, register, all in one try); fixed GUIDs `NoxiousBlastBase`, `NoxiousBlastFeature`, `NoxiousBlastProgression`, `NoxiousKineticBladeFeature`, tinted projectile GUIDs.

- [ ] **Step 1:** `NoxiousVisuals`: tinted copies (hue ~0.2, a sickly yellow-green; constant `NoxiousVisuals.Hue`) of Earth Blast's projectiles, Wall and blade effects, mapped as acid maps fire's. Read the Earth Blast variants' projectile and FX ids from the dump.
- [ ] **Step 2:** Build Noxious with `BlastCloner` from Earth Blast (base `e53f34fb268a7964caf1566afb82dadd`, feature `7f5f82c1108b961459c9884a0fa0f5c4`): damage → physical piercing; rider `NoxiousPoison.Rider`; then change the damage scale to the simple energy formula on the base, every variant, areas and the blade damage: the `DamageBonus` rank config's progression becomes `Div2`, and each `ContextActionDealDamage` bonus uses `Rank(DamageBonus)` instead of `Shared(Damage)` (compare Fire Blast's, research note section 1 "Damage scaling"). Add this as a `BlastSpec` hook if the cloner has none.
- [ ] **Step 3:** `NoxiousBlastProgression`: copy of `EarthBlastProgression` (`d945ac76fc6a06e44b890252824db30a`) repointed to Noxious's feature and blade feature (as acid's progression is copied from fire's).
- [ ] **Step 4: Build and test** — `mise run build && mise run test`, expected success. **Commit** — `git commit -m "Add Noxious Blast"`

---

### Task 4: Earth becomes a choice

**Files:**
- Create: `KineticExpansions/Noxious/EarthChoice.cs`
- Modify: `KineticExpansions/Noxious/Noxious.cs`, `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

**Interfaces:**
- Produces: fixed GUID `Guids.EarthBlastSelection`.

- [ ] **Step 1:** `EarthBlastSelection`: copy of `WaterBlastSelection` (`53a8c2f3543147b4d913c6de0c57c7e8`) with `m_AllFeatures` = [EarthBlastProgression, NoxiousBlastProgression]; text copied from water's selection with earth's names.
- [ ] **Step 2:** In the level entries of `ElementalFocusEarth` (`c6816ad80a3df9c4ea7d3b012b06bacd`, level 1), `KineticKnightElementalFocusEarth` (`d2a93ab18fcff8c419b03a2c3d573606`, level 1), `SecondaryElementEarth` (`956b65effbf37e5419c13100ab4385a3`, level 7) and `ThirdElementEarth` (`c43d9c2d23e56fb428a4eb60da9ba1cb`, level 15), replace `EarthBlastProgression` with the selection (replace the entry objects, never mutate shared lists in place). Metal (granted by Expanded Element earth's trigger) must also require Earth Blast: add the `EarthBlastFeature` condition to that trigger.
- [ ] **Step 3: Pre-built units.** These blueprints' `AddClassLevels.Selections` pick an earth focus: `Units/NPC/Commoners/Duergars/FeatureLists/DuergarKineticist13_FeatureList`, the three `Demodand Tarry` kineticists, `Units/Pregens/StartGame/Prebuilds/PrebuildKineticistFeatureList`, and the two `Test_Pregens/ForQA/KineticistBase*` (read their GUIDs from the GUID index). For each earth focus picked (primary, Expanded Element 7 or 15, Kinetic Knight), add a `SelectionEntry` for `EarthBlastSelection` choosing `EarthBlastProgression`, as water units carry one for `WaterBlastSelection`. Log each unit fixed; log any listed unit not found.
- [ ] **Step 4: Build** — `mise run build`. **Commit** — `git commit -m "Make earth's blast a choice"`

---

### Task 5: Miasma and Venom

**Files:**
- Create: `KineticExpansions/Noxious/NoxiousComposites.cs`
- Modify: `KineticExpansions/Blasts/BlastSpec.cs` (a damage rewrite splitting energy into an energy half and a physical half), `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

- [ ] **Step 1: Miasma**: template Sandstorm (base `b93e1f0540a4fa3478a6b47ae3816f32`, feature `af70dce0745f91f4b8aa99a98620e45b`); both halves become piercing (one physical piercing action); rider `MiasmaRider`; table row Miasma; granted by Noxious + Air Blast (`NoxiousBlastProgression` + `AirBlastProgression`); Sandstorm's visuals tinted with `NoxiousVisuals.Hue`.
- [ ] **Step 2: Venom** (only if `Main.AcidReady`): template Blue Flame (as Searing Acid), fire split into an acid half and a physical piercing half (new `DamageRewrite.SplitPhysical(from, energy, physical form)`); descriptor Acid; rider `VenomRider`; table row Venom; granted by Noxious + Acid Blast; acid's visuals.
- [ ] **Step 3: Build** — `mise run build`. **Commit** — `git commit -m "Add Miasma and Venom"`

---

### Task 6: Ascendant Element (Poison)

**Files:**
- Create: `KineticExpansions/Noxious/AscendantPoison.cs`
- Modify: `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

- [ ] **Step 1:** Feature `Guids.AscendantElementPoison`: a copy of `AscendantElementAcid` (`d808baf783a063e4d84a1aaadbdd1cb7`) without its `AscendantElement` component; name and description in the base game's style ("Choose one energy type…" text adapted to poison); added to `AscendantElementSelection` (`535d4e5d8a5664f4797560c280941782`).
- [ ] **Step 2:** Two Harmony postfixes:
  - `UnitPartSpellResistance.CanApply(SpellImmunity, AbilityData, UnitEntityData caster, SpellDescriptor?, BlueprintAbility)`: when the result is true, the immunity is a spell-descriptor immunity, the effect's descriptors shared with the immunity's are exactly Poison, and `caster` has `AscendantElementPoison`, return false.
  - `BuffDescriptorImmunity.IsImmune(MechanicsContext)`: the same rule with `Descriptor` and `context.SpellDescriptor` and `context.MaybeCaster`.
  Read both methods in the decompiled source first; keep each postfix to that single rule.
- [ ] **Step 3: Build** — `mise run build`. **Commit** — `git commit -m "Add Ascendant Element (Poison)"`

---

### Task 7: Documentation

- [ ] README: Noxious, Miasma, Venom and Ascendant Element (Poison) in player terms, describing the mod as it is. `docs/Blasts.md` status line: Noxious built. **Commit** — `git commit -m "Document Noxious and poison"`

---

## In-game checklist (Toybox)

- A new earth kineticist chooses Earth Blast or Noxious; Expanded Element earth offers the same choice; Metal only with Earth Blast.
- An existing earth save keeps Earth Blast; the Kineticist pregen and the Duergar and Demodand kineticists have Earth Blast; the load log lists them.
- Noxious deals piercing at the energy scale; its poison does 1 Con a round for 3 rounds, ends on a save, refreshes on a new hit without stacking.
- Demons resist the poison until Ascendant Element (Poison); undead and constructs never take the Con damage.
- Miasma never poisons allies and gives one save per creature per blast; Venom targets touch AC.
