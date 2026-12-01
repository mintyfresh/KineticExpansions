# Draconic Conduit Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add the Draconic Conduit Kineticist archetype. It is a Charisma-based kineticist whose burn powers draconic bloodline tiers, with a small spontaneous spellbook that sheds burn and four draconic infusions.

**Architecture:** The bloodline and element pairings, the blasts that deal each energy, and each dragon's wings and breath shape are all discovered from blueprints at load time. That way, elements and dragon bloodlines added by other mods are supported automatically. Burn-driven state lives in a serialized `UnitPartConduit` and is driven by `IKineticistBurnValueHandler`. Overburn is a small set of Harmony patches on `UnitPartKineticist`. Pure rules arithmetic lives in `ConduitMath`, with xunit tests.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony, and xunit (net10.0) for the pure logic.

**Spec:** `docs/Archetypes.md`, section "Draconic Conduit". Research notes with every GUID and code location are in `.superpowers/conduit-research.md`; read them first.

## Global Constraints

- Same as the Chirurgeon:
  - Build with `mise run build`, test with `mise run test`.
  - GUIDs we choose go in `KineticExpansions/Guids.cs` and are never regenerated.
  - Every custom component class carries `[TypeId(Guids.TypeIdX)]`.
  - Game GUIDs go in `GameRefs.cs`; icon sources go in `Icons.cs`.
- **Text:** all player-facing text goes in `LocalizedStrings.json` under `Conduit.*` keys. It must match base-game WotR text exactly in language, style and formatting, with no LLM tropes. Read the closest base-game strings in `enGB.json` first. Archetype descriptions are flavour only. Features start "At Nth level, a draconic conduit …". Infusions use the header block. Names use the em dash pattern where the game does (for example "Sorcerous Surge — 1st Level").
- **Icons:** every blueprint gets an icon reused from a base-game blueprint with a matching effect, via `Icons.Of`.
- **Load-time discovery:** blueprints whose set depends on discovered content (one per bloodline or per energy) get deterministic GUIDs from `ConduitMath.DerivedGuid(prefix, sourceGuid)`. These derived GUIDs must never change for a given prefix and source.

## Decisions made with the user (2026-12-01)

- **Pairing is discovered, not hard-coded.**
  - An element's energies are the energy types dealt by the energy blasts it grants at level 1.
  - A dragon's energy is read from its bloodline arcana.
  - A colour is offered only alongside first elements that share its energy.
  - An element with no matching colour cannot be the Conduit's first element.
  - With base content this gives the spec's table (fire: red, gold and brass; air: blue and bronze; water: white and silver). Earth is excluded. Acid colours stay blocked (acid pairing is deferred). KEE's Wood, Void and Aether are excluded.
- **Burn:** the normal kineticist per-round burn limit applies. "Accept freely" only means the Conduit can accept burn, unlike Overwhelming Soul.
- **Draconic Release:** a free-action toggle. While it is on, the first Conduit spell cast each round sheds burn equal to the spell's level, over-max burn first.
- **Sorcerous Surge:** four toggles, I to IV, each spending a slot of that level.
- **Entangling Infusion:** its Constitution-based secondary DC is left unchanged.
- **3rd-level bloodline spell:** Dispel Magic. WotR has no Fly spell; the spec says to verify the spells against the bloodline blueprints.

## Rulings taken in this plan (flag in review)

- **Wyrmfire, Breath Burst, Wyrm's Mantle, Sorcerous Surge and Frightful Blast apply to every kineticist blast that deals the bloodline energy.** That set is discovered by scanning blast bases' damage; for fire it includes Blue Flame, Magma, Steam and Plasma. Physical-only blasts are excluded.
- **Overburn's +Cha uses a temporary-buff modifier** that `BonusWithoutTemp` ignores. Max burn is also a resource snapshot, refreshed only on rest or restore. Together these keep Overburn from raising the ceiling.
- **"Undead" for Overburn's −Wis means the character has `NegativeEnergyAffinity`,** consistent with the Chirurgeon.

## Review Focus

1. **Burn falling below a threshold mid-combat** (through Draconic Release) must end that tier's benefit and its cost on the same change, including the Scales and Wyrmfire penalties. Test: `ActiveTiers` for every burn from 0 to max+5, at levels 1, 7 and 13.
2. **The Ascendance damage tick must never fire outside combat:** no camp, dialogue, cutscene or rest. Over-max burn and its stat changes must clear when combat ends. In-game check in Task 5.
3. **Overburn stat floors:** Con or Wis never drops below 1 from Overburn, and its Cha bonus never raises max burn. Test: `OverburnPenalty(over: 5, stat: 3) == 2`.
4. **Save, load, level-up and respec while a tier or over-max burn is active** must restore a consistent state. `UnitPartConduit` is serialized, and tiers are recomputed from burn when facts activate. In-game check in Task 4.
5. **Level 1 picks a first element and a colour together.** The colour list must reflect the element chosen in the same level-up, and changing the element choice must invalidate a mismatched colour. In-game check in Task 3.

---

### Task 1: Conduit math and derived GUIDs

**Files:**
- Create: `KineticExpansions/Conduit/ConduitMath.cs`
- Create: `KineticExpansions.Tests/ConduitMathTests.cs`
- Modify: `KineticExpansions.Tests/KineticExpansions.Tests.csproj` (link `ConduitMath.cs`)

**Interfaces** (namespace `KineticExpansions.Conduit`, `internal static class ConduitMath`, no game types):
- `(int scales, int wyrmfire, int ascendance) Thresholds(int maxBurn)`: `ceil(max/3)`, `ceil(2*max/3)`, `max`.
- `[Flags] enum Tier { None = 0, Scales = 1, Wyrmfire = 2, Ascendance = 4 }`
- `Tier ActiveTiers(int burn, int maxBurn, int kineticistLevel)`: Scales from level 1, Wyrmfire from 7 and Ascendance from 13, each only while `burn >= threshold`. If `maxBurn <= 0`, returns `None`.
- `int ScalesNaturalArmor(int burn)`: `burn / 2`.
- `int OverburnPenalty(int over, int statValue)`: `Math.Clamp(over, 0, Math.Max(0, statValue - 1))`.
- `int AscendanceDice(int kineticistLevel, int over)`: `kineticistLevel / 4 + Math.Max(0, over)`.
- `int AscendanceBlastDice(int kineticistLevel)`: `kineticistLevel / 4`.
- `int ReleaseShed(int spellLevel, int burn)`: `Math.Clamp(spellLevel, 0, Math.Max(0, burn))`.
- `(int casterLevel, int dc) SpellBonus(Tier tiers)`: +1 caster level and +1 DC per active tier, plus 2 more caster levels while Ascendance is active.
- `string DerivedGuid(string prefix, string sourceGuid)`: MD5 of `"KineticExpansions:" + prefix + ":" + sourceGuid.ToLowerInvariant()`, formatted as 32 lowercase hex characters.

- [ ] **Step 1: Write the failing tests.**
  - `Thresholds`: 7→(3,5,7), 10→(4,7,10), 3→(1,2,3), 1→(1,1,1).
  - `ActiveTiers`:
    - max 10, level 13: burn 3→None, 4→Scales, 7→Scales|Wyrmfire, 10→all three, 12→all three.
    - The same burns at level 6 never include Wyrmfire or Ascendance.
    - At level 12, never Ascendance.
    - Review Focus 1: a theory over burn 0..15 asserting that each tier is active exactly when `burn >= its threshold` and the level gate is met.
  - `ScalesNaturalArmor`: 0→0, 5→2, 10→5.
  - `OverburnPenalty`: (5,3)→2, (2,18)→2, (0,10)→0, (3,1)→0.
  - `AscendanceDice`: (13,0)→3, (16,2)→6.
  - `ReleaseShed`: (3,5)→3, (4,2)→2, (2,0)→0.
  - `SpellBonus`: None→(0,0), Scales→(1,1), Scales|Wyrmfire→(2,2), all three→(5,3).
  - `DerivedGuid`:
    - stable for the same inputs, ignoring case
    - matches `^[0-9a-f]{32}$`
    - different for a different prefix or source
    - never equal to any constant in `Guids`
- [ ] **Step 2:** `mise run test`. Expected: compile failure.
- [ ] **Step 3:** Implement `ConduitMath`.
- [ ] **Step 4:** `mise run test` passes, and `mise run build` succeeds.
- [ ] **Step 5:** Commit: `Add Conduit math and derived GUIDs`

### Task 2: Discovery of elements, bloodlines and energy blasts

**Files:**
- Create: `KineticExpansions/Conduit/DraconicPairing.cs` (pure)
- Create: `KineticExpansions/Conduit/DraconicCatalog.cs` (game side)
- Create: `KineticExpansions.Tests/DraconicPairingTests.cs`
- Modify: the test `.csproj` (link `DraconicPairing.cs`)

**Interfaces:**
- Pure: `internal static class DraconicPairing` with `IReadOnlyDictionary<string, IReadOnlyList<string>> Compute(IReadOnlyDictionary<string, IReadOnlyCollection<string>> elementEnergies, IReadOnlyDictionary<string, string> bloodlineEnergy)`.
  - It maps bloodline id to the element ids it can pair with.
  - Energies are compared case-insensitively.
  - A bloodline with no matching element is omitted.
- Pure: `IReadOnlyCollection<string> AllowedElements(...)` returns the elements that appear in any pairing.
- Game: `internal sealed record DiscoveredBloodline(string ProgressionGuid, string Energy, bool IsCone, string WingsBuffGuid, string Name)`.
- Game: `internal static class DraconicCatalog`:
  - `IReadOnlyList<DiscoveredBloodline> Bloodlines`
  - `IReadOnlyDictionary<string, IReadOnlyCollection<string>> ElementEnergies` (first-element focus GUID → energies)
  - `IReadOnlyDictionary<string, IReadOnlyList<string>> BlastBasesByEnergy` (energy → kineticist blast base GUIDs)
  - `void Discover()`

- [ ] **Step 1: Write the failing `DraconicPairingTests`**, using string ids:
  - fire{Fire}, water{Cold}, air{Electricity}, earth{}, wood{PositiveEnergy}
  - red/gold/brass Fire, blue/bronze Electricity, white/silver Cold, black/green/copper Acid
  - Expected: red/gold/brass → [fire], blue/bronze → [air], white/silver → [water], and no entry for the acid colours.
  - `AllowedElements` = {fire, water, air}.
  - Adding element `swamp{Acid}` makes black/green/copper → [swamp].
- [ ] **Step 2:** Run the tests and watch them fail. **Step 3:** Implement. **Step 4:** Run them and watch them pass.
- [ ] **Step 5: Implement `DraconicCatalog.Discover()`:**
  - **Elements:** walk `ElementalFocusSelection` (1f3a15a3ae8a5524ab8b97f469bf4e3d) `AllFeatures`. For each focus progression, follow features granted at level 1 (progression level entries, selections' `AllFeatures`, `AddFacts`) down to abilities with `AbilityKineticist`. Collect the `DamageType.Energy` of every `ContextActionDealDamage` whose `DamageType.Type == Energy`.
  - **Bloodlines:** every progression in `SorcererBloodlineSelection` (24bef8d1bee12274686f6da6ccbc8914) that has a feature with a `DraconicBloodlineArcana` component, at any depth.
    - Energy comes from the arcana's `SpellDescriptor`: Fire→Fire, Acid→Acid, Cold→Cold, Electricity→Electricity. A descriptor we can't map is logged and skipped.
    - `IsCone` comes from its breath ability's `AbilityDeliverProjectile.Type`/length, or from `AbilityTargetsAround`.
    - `WingsBuffGuid` comes from the feature that `AddFacts` an activatable ability in group `Wings`.
    - `Name` is the progression's display name.
  - **Blast bases by energy:** every `BlueprintAbility` with `AbilityVariants` whose variants carry `AbilityKineticist`, keyed by the energies its main variant deals (Kineticist blast bases from the `AddKineticistPart` blast list on `BurnFeature` 57e3577a0eb53294e9d7cc649d5239a3, plus KEE's when present).
  - Log one summary line: `Conduit discovery: N elements, M bloodlines, K pairings`.
- [ ] **Step 6:** `mise run build` and `mise run test`.
- [ ] **Step 7:** Commit: `Add Conduit element and bloodline discovery`

### Task 3: Archetype shell, Mind Over Matter, Draconic Burn, colour selection

**Files:**
- Create: `KineticExpansions/Conduit/Conduit.cs`, `KineticExpansions/Conduit/ConduitBurn.cs`, `KineticExpansions/Conduit/ConduitBloodlines.cs`
- Modify: `KineticExpansions/Main.cs`, `Guids.cs`, `GameRefs.cs`, `Icons.cs`, `LocalizedStrings.json`

**Interfaces:**
- `internal static class Conduit` with `public static void Configure()`, called from the `BlueprintsCache.Init` postfix, and `public static void ConfigureLate()`, called from the `StartGameLoader.LoadAllJson` postfix.
  - Mark that postfix `[HarmonyPriority(Priority.Last)]` and keep `[HarmonyAfter("KineticistElementsExpanded")]`, so content from other mods exists before discovery runs.
  - Call `ConfigureLate()` only if `Configure()` succeeded.
- `Guids`: `ConduitArchetype`, `ConduitBurnFeature`, `ConduitMaxBurnResource`, `ConduitBurnBuff`, `ConduitMindOverMatter`, `ConduitColourSelection`.
- Derived: one colour feature per discovered bloodline, `DerivedGuid("Conduit.Colour", bloodline.ProgressionGuid)`.

- [ ] **Step 1:** `ConduitBurn.Configure()` copies `PsychokineticistBurnFeature`'s pattern (research notes, "Burn") into `ConduitBurnFeature`:
  - `AddKineticistPart` with MainStat Charisma, `m_MaxBurn = ConduitMaxBurnResource`, and the base `BurnPerRoundResource`.
    - `ConduitMaxBurnResource` is base 3 + Charisma.
    - Copy the blast, gather-power and buff lists from `BurnFeature`'s own `AddKineticistPart` at configure time, so that blasts other mods add to that list carry over.
  - `AddAbilityResources` for both resources, matching `BurnFeature`.
  - `AddKineticistBurnValueChangedTrigger` applying `ConduitBurnBuff`: −1 Will save per burn, rank from `BurnNumberProperty`. It does not apply `BurnEffectBuff`, so burn has no HP cost.
  - `ConduitMindOverMatter` is a text-only feature, like Overwhelming Soul's.
- [ ] **Step 2:** `Conduit.ConfigureArchetype()`:
  - Level 1: remove `BurnFeature`; add `ConduitBurnFeature`, `ConduitMindOverMatter` and `ConduitColourSelection`.
  - Keep Elemental Overflow.
  - Leave the levels 4/8/12/16 entries to Task 6.
- [ ] **Step 3:** `ConduitBloodlines.ConfigureLate()`:
  - Run `DraconicCatalog.Discover()` and `DraconicPairing.Compute`.
  - For each paired bloodline, create a colour feature named after the bloodline (for example "Red Dragon"), with prerequisites `PrerequisiteFeature` of each paired element focus, group Any.
  - Add the colour features to `ConduitColourSelection`.
  - Add `PrerequisiteNoArchetype(Conduit)` to every element focus progression that is not in `AllowedElements`.
  - Store the chosen colour's `DiscoveredBloodline` in a lookup keyed by colour-feature GUID for later tasks: `ConduitBloodlines.ByColourFeature`.
- [ ] **Step 4:** `mise run build`, `mise run test`.
- [ ] **Step 5:** In-game checks (Review Focus 5):
  - Level 1 offers only fire, air and water first; earth is shown as unavailable.
  - Picking fire offers only red, gold and brass.
  - Going back and switching to water swaps the colour list.
  - There is no HP penalty from burn, and the Will penalty applies.
  - Charisma drives blast damage and DCs.
- [ ] **Step 6:** Commit: `Add Conduit archetype, burn and colours`

### Task 4: Bloodline tiers

**Files:**
- Create: `KineticExpansions/Conduit/UnitPartConduit.cs`, `KineticExpansions/Conduit/ConduitTiers.cs`, `KineticExpansions/Conduit/ConduitTierEffects.cs`
- Modify: `Conduit.cs`, `Guids.cs`, `Icons.cs`, `LocalizedStrings.json`

**Interfaces:**
- `public class UnitPartConduit`, deriving from the same base type as `UnitPartKineticist` (check it in the decompiled source), with these serialized fields:
  - `[JsonProperty] public int FrozenMaxBurn` (0 when not ascendant)
  - `[JsonProperty] public ConduitMath.Tier Tiers`
  - `[JsonProperty] public string ColourFeature`
  - `[JsonProperty] public bool ReleaseUsedThisRound`
- `[TypeId] public class ConduitTierController : UnitFactComponentDelegate, IKineticistBurnValueHandler`. It goes on `ConduitBurnFeature` and does the following:
  - It calls `Recompute()` on every burn change and in `OnActivate`/`OnPostLoad`, which also cover loading a save, level-up and respec.
  - Max burn is `FrozenMaxBurn` while ascendant, otherwise `UnitPartKineticist.MaxBurn`.
  - It applies or removes one tier buff per tier for the character's bloodline energy, with no duration.
  - It sets `FrozenMaxBurn` when Ascendance begins and clears it when Ascendance ends.
- Tier buffs per energy use derived GUIDs `DerivedGuid("Conduit.Scales"|"Conduit.Wyrmfire"|"Conduit.Ascendance", energy)`. Each tier buff carries a custom `[TypeId] ConduitBurnScaledBonus` component that reads current burn and re-applies its stat modifiers on burn change:
  - **Scales:** natural armor +`ScalesNaturalArmor(burn)`, Persuasion −burn, and `AddDamageResistanceEnergy(energy, 10)`.
  - **Wyrmfire:** Fortitude −burn, plus `DraconicBloodlineArcana` with `SpellsOnly = false` and the descriptor for the energy, giving +1 per die on blasts and spells of that energy.
  - **Ascendance:**
    - the colour's wings buff (from the catalog), applied as a child buff
    - a frightful presence aura modelled on the Form of the Dragon III area (research notes): Will save or shaken, DC from `ContextCalculateAbilityParamsBasedOnClass` (Kineticist, `UseKineticistMainStat`)
    - `AddEnergyDamageImmunity(energy)`, plus sleep, paralysis and fear immunity modelled on Power of Wyrms (research notes)
    - +`AscendanceBlastDice` d6 energy damage on that energy's blasts (an `AddKineticistInfusionDamageTrigger` over `BlastBasesByEnergy[energy]`)
    - enables Overburn (Task 5)
- [ ] **Step 1:** Implement the tier controller and buffs. The `ConduitMath` tests from Task 1 cover the tier arithmetic; no new pure logic.
- [ ] **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - Each tier turns on at its threshold and off below it, benefits and costs together (Review Focus 1).
  - Wyrmfire adds +1 per die to fire blasts and fire spells.
  - Ascendance gives wings, the aura and the immunities.
  - Save and reload with Wyrmfire active restores it (Review Focus 4).
- [ ] **Step 4:** Commit: `Add Conduit bloodline tiers`

### Task 5: Overburn and the Ascendance damage tick

**Files:**
- Create: `KineticExpansions/Conduit/OverburnPatch.cs`, `KineticExpansions/Conduit/ConduitCombat.cs`
- Modify: `ConduitTiers.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- **Harmony patches,** active only when `UnitPartConduit.Tiers` has Ascendance:
  - A postfix on `UnitPartKineticist.LeftBurn` getter returns a large value, so only the per-round limit applies.
  - A prefix on `UnitPartKineticist.AcceptBurn(int, AbilityData)` mirrors the original without the `min(MaxBurn, …)` clamp. Use the `UnitPartKineticistBurnHolder.CurrentBurn` setter and raise the same events.
- **`OverburnBuff`** (`Guids.ConduitOverburnBuff`), rank = over-max burn:
  - +rank Charisma, using a temporary-buff modifier descriptor that `BonusWithoutTemp` ignores (verify which descriptors `CalculatePermanentValueWithoutTempBuffs` skips).
  - −`OverburnPenalty` Constitution, or Wisdom if the character has `NegativeEnergyAffinity`.
- **`ConduitCombat`:** a global subscriber registered in `Main.Load` with `EventBus.Subscribe`.
  - `IUnitNewCombatRoundHandler.HandleNewCombatRound(unit)`: if ascendant and `unit.IsInCombat`, deal `AscendanceDice(level, over)` d6 of the bloodline energy to itself, with `IgnoreImmunities` and `IgnoreReduction` on the damage (`BaseDamage`).
  - `IUnitCombatHandler.HandleUnitLeaveCombat(unit)`: heal over-max burn with `UnitPartKineticist.HealBurn(over)`. Overburn ends with it.
- [ ] **Step 1:** Implement.
- [ ] **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks (Review Focus 2 and 3):
  - Burn can go above max only during Ascendance.
  - The burn display shows, for example, 12/10.
  - Damage ticks at turn start in combat, in both turn-based and real-time.
  - No tick in camp, in dialogue, or after combat.
  - Leaving combat clears over-max burn and its stat changes.
  - Con stops at 1.
  - Max burn does not rise.
- [ ] **Step 4:** Commit: `Add Overburn and Ascendance damage`

### Task 6: Spellcasting

**Files:**
- Create: `KineticExpansions/Conduit/ConduitSpellbook.cs`
- Modify: `Conduit.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- `Guids`: `ConduitSpellbook`, `ConduitSpellsKnownTable`, `ConduitBloodlineSpells`, `TypeIdConduitSpellBonus`.
- **Spellbook:** spontaneous, CastingAttribute Charisma.
  - `m_SpellsPerDay` = `PaladinSpellLevels` (9aed4803e424ae8429c392d8fbfb88ff), CasterLevelModifier −3.
  - `m_SpellList` = `AlchemistSpellList` (f60d0cd93edc65c42ad31e34a905fb2f). This book does not carry `IsAlchemistSpellbook`.
  - `m_SpellsKnown` = a new table indexed by caster level (class level −3), giving one known spell at each spell level from the caster level where its paladin slot count first becomes ≥ 0: caster levels 1, 4, 7 and 10 (kineticist 4, 7, 10 and 13) for spell levels 1 to 4.
- **Archetype:** `SetReplaceSpellbook(ConduitSpellbook)`. At levels 4, 8, 12 and 16, remove `WildTalentSelection`; add the spellbook feature at 4.
- **`ConduitBloodlineSpells`:** `AddKnownSpell` for the Kineticist class with Mage Armor (1), Resist Energy (2), Dispel Magic (3) and Fear (4). GUIDs are in the research notes.
- **`[TypeId] ConduitSpellBonus : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateAbilityParams>`:** for spells cast from `ConduitSpellbook`, add `SpellBonus(tiers)` caster level and DC. Put it on `ConduitBurnFeature`.
- [ ] **Step 1:** Implement.
- [ ] **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - At kineticist level 4 the Conduit has a Charisma spellbook, knows Mage Armor and picks one alchemist 1st-level spell.
  - Slots match a paladin's.
  - Each tier adds +1 caster level and +1 DC, and Ascendance adds +2 more caster levels.
- [ ] **Step 4:** Commit: `Add Conduit spellcasting`

### Task 7: Draconic Release

**Files:**
- Create: `KineticExpansions/Conduit/DraconicRelease.cs`
- Modify: `Conduit.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- `Guids`: `DraconicReleaseFeature`, `DraconicReleaseAbility` (an activatable, free, off by default), `DraconicReleaseBuff`, `TypeIdDraconicReleaseTrigger`.
- **`[TypeId] DraconicReleaseTrigger : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleCastSpell>`** on the toggle buff. When a spell from `ConduitSpellbook` is cast and `ReleaseUsedThisRound` is false, it heals `ReleaseShed(spellLevel, burn)` burn with `HealBurn` and sets the flag.
  - Over-max burn is shed first; `HealBurn` reduces from the top, so this needs no special code.
  - `ConduitCombat.HandleNewCombatRound` clears the flag.
- **Archetype:** add `DraconicReleaseFeature` at level 4.
- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - With the toggle on, casting a 2nd-level spell sheds 2 burn once per round, and tiers drop accordingly.
  - With the toggle off, nothing is shed.
- [ ] **Step 4:** Commit: `Add Draconic Release`

### Task 8: Draconic infusions

**Files:**
- Create: `KineticExpansions/Conduit/ConduitInfusions.cs`
- Modify: `Conduit.cs`, `Guids.cs`, `Icons.cs`, `LocalizedStrings.json`

**Interfaces:**
- **Infusion features** join `InfusionSelection` and are gated by `PrerequisiteArchetypeLevel(Conduit)`:

| Infusion | Type | Level | Burn | Applies to |
| --- | --- | --- | --- | --- |
| Sorcerous Surge I–IV | Substance (4 toggles in one custom group, via `ActivatableGroupPatch`) | 3 | 0 | `BlastBasesByEnergy[energy]` |
| Breath Burst | Form | 5 | 2 | variants under each of those bases (derived GUIDs per base) |
| Frightful Blast | Substance | 5 | 1 | those bases |
| Wyrm's Mantle | Form | 9 | 2 | variants under those bases |

- **Sorcerous Surge N:**
  - Toggle restriction: the caster has an unspent Conduit slot of level N.
  - On blast damage (`AddKineticistInfusionDamageTrigger`): spend one level-N slot, then deal +N d6 of bloodline energy, or N d8 ignoring resistance (not immunity) during Ascendance.
- **Breath Burst:**
  - Cone colours: a 20-ft burst within 60 ft.
  - Line colours: a 120-ft line.
  - Reflex half.
  - During Ascendance: +50% area, and allies are excluded (as Selective).
  - Damage reuses the source blast's damage, read from its main ability. Build new action instances; never share them.
- **Frightful Blast:** on a failed Will save, shaken for 1d4 rounds. During Ascendance: frightened on a failed save, shaken for 1 round on a successful one.
- **Wyrm's Mantle:** no damage. An ally gains the caster's current Scales natural armor and resist 10 of the bloodline energy for 1 round per level. During Ascendance: resist 20 and fear immunity.
- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - Each infusion's burn, effect and Ascendance upgrade.
  - Surge spends the right slot and is unavailable without one.
  - Breath Burst's shape follows the colour.
- [ ] **Step 4:** Commit: `Add Conduit infusions`
