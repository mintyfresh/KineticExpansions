# Kinetic Cutthroat Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add the Kinetic Cutthroat Kineticist archetype: light-weapon blasts (Charged Steel), burn-scaled sneak attack (Precision Overflow), Opportunist's Flow, rogue talents and six charged-attack infusions.

**Architecture:**
- **Charged Steel** is one toggle per known blast, like the game's Kinetic Blade toggles. Its buff watches the owner's weapon attacks; on a qualifying hit it casts a "charged damage" ability built from that blast's own blade-damage ability, the way Kinetic Blade does, so damage type, spell resistance and substance infusions all follow the blast.
- **Precision Overflow** is a live, burn-driven sneak-attack bonus, using the same pattern as the Conduit's `BurnScaledStatBonus`.
- **Sneak-attack prerequisites:** a flag feature satisfies the stat checks. The feature checks are rewritten in place at load time, including other mods' feats and talents.
- **Discovery at load:** every blast-, infusion- and talent-dependent set is found from blueprints after other mods have loaded, as for the Conduit.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony, xunit (net10.0) for pure logic.

**Spec:** `docs/Archetypes.md`, section "Kinetic Cutthroat". Read the research notes with every GUID and code location first: `.superpowers/cutthroat-research.md`.

## Global Constraints

- **Same as the earlier archetypes:**
  - Build with `mise run build` and test with `mise run test`.
  - Fixed GUIDs go in `Guids.cs`, never regenerated.
  - Discovered sets use `ConduitMath.DerivedGuid(prefix, source)`. Move it to a shared `KineticExpansions/DerivedGuids.cs` in Task 1, keeping the exact algorithm so the Conduit's GUIDs don't change.
  - Every custom component class carries `[TypeId(Guids.TypeIdX)]`.
  - Icons come from `Icons.Of`.
  - Each archetype's late step runs only if its early step succeeded (`Main` pattern).
- **Text:** player-facing text goes in `LocalizedStrings.json` under `Cutthroat.*` keys. It must match base-game WotR text exactly, with no LLM tropes:
  - Read the closest base-game strings in `enGB.json` first.
  - Header labels use a non-breaking space after the colon.
  - Features start "At Nth level, a kinetic cutthroat …".
- **Compatibility:**
  - Never charge or touch `WeaponCategory.KineticBlast` weapons (Kinetic Blade, and Kinetic Duelist's off-hand blade).
  - Never use `KineticBladeEnableBuff` or the blade-activated marker.
  - Harmony patches must chain (no full method replacement).

## Decisions made with the user (2026-12-01)

- **Sneak-attack feature prerequisites:** every `PrerequisiteFeature(SneakAttack)` found at load becomes "Sneak Attack or the Cutthroat flag", keeping its group. This includes other mods' feats and talents. Stat prerequisites use `ReplaceStatForPrerequisites` on the flag feature.
- **Fan of Knives** works with any Charged Steel weapon. It is a custom ranged attack with the wielded weapon, which never leaves the hand; WotR has no thrown daggers.
- **Composite burn:** composite blasts' burn for Charged Steel is paid once per round, on the first charged hit.
- **Attacks of opportunity:** Charged Steel never charges them. Only Opportunist's Edge does, until the start of your next turn.
- **Opportunist's Edge** is a swift action.

## Rulings taken in this plan (flag in review)

- **Also removed:** the Cutthroat removes `Supercharge` at 11, because it's part of Gather Power, as Sharpshooter does. It also removes `ElementalOverflowBonusFeature` at 3, because Elemental Overflow is granted at "every level" and the class progression also lists that level-3 entry directly.
- **Rogue level for scaling:** kineticist level counts as rogue level for prerequisites through `ClassLevelsForPrerequisites` (Rogue ← Kineticist) on the flag feature. For scaling, the Kineticist class is added to the class lists of every rank config that counts Rogue levels, in the facts reachable from `RogueTalentSelection`. Rogue-based DC calculators are replaced with a version that counts Rogue + Kineticist levels.
- **The six infusions need an active Charged Steel toggle and a qualifying weapon in hand.** Their attacks are ordinary weapon attacks that Charged Steel then charges.
- **Infusion exclusions are discovered:**
  - Kinetic Blade, Extended Range, Blade Whirlwind, and every infusion in `InfusionSelection` whose prerequisites require Kinetic Blade or Extended Range.
  - That covers base-game Cloud, Deadly Earth, Eruption and Fragmentation, DarkCodex's Kinetic Whip and Blade Rush, and KEE's Many Throw.
  - Whip Hurricane is excluded the same way if a mod adds it.

## Review Focus

1. **Kinetic Blade / KineticBlast-category weapons must never be charged.** Otherwise a blade user (vanilla or Kinetic Duelist) gets the blast twice. Test the weapon predicate (Task 1).
2. **Attacks of opportunity** are charged only while Opportunist's Edge is active. Edge must last through enemy turns and end at the start of the Cutthroat's next turn. Check in game.
3. **Precision Overflow at 0 burn:** sneak attack dice fall to 0, but every feat and talent requiring sneak attack must stay active and selectable. This covers `FeatureCollection.CheckStatPrerequisitesAndUpdate` disabling owned features on stat changes. Check in game after resting.
4. **Composite burn:** it is paid once per round. When it can't be paid (per-round limit reached), the hit simply isn't charged: no error and no free blast. Test `ChargeCost` (Task 1); check in game.
5. **Off-hand dice:** half, rounded down, for simple and composite blasts. Test: `OffHandRankStep` for AsIs and ×2 composites (Task 1).

---

### Task 1: Cutthroat math, weapon predicate, shared derived GUIDs

**Files:**
- Create: `KineticExpansions/DerivedGuids.cs` (moved from `ConduitMath.DerivedGuid`; ConduitMath keeps a forwarding method or callers switch over)
- Create: `KineticExpansions/Cutthroat/CutthroatMath.cs`, `KineticExpansions.Tests/CutthroatMathTests.cs`
- Modify: the test `.csproj` (link both new files) and the Conduit callers

**Interfaces** (`internal static class CutthroatMath`, no game types):
- `int PrecisionDice(int burn, int kineticistLevel)`: `min(burn + burn / 2, kineticistLevel)`, never below 0.
- `int FlowDiscount(int kineticistLevel)`: 2 from level 11, else 1.
- `int ThousandCutsPenalty(int stacks)`: `min(stacks, 5)`.
- `bool QualifiesForChargedSteel(bool isLight, bool isNatural, bool isUnarmed, bool isKineticBlast)`: light and not natural, not unarmed and not a kinetic blast.
- `int ChargeCost(int blastBurnCost, bool alreadyPaidThisRound)`: 0 if already paid, else the blast's burn (0 for simple blasts).
- `bool CanCharge(int cost, int leftBurnThisRound)`: `cost <= leftBurnThisRound`.
- `enum OffHandProgression { Div2, AsIs, Multiply }` and `(OffHandProgression progression, int step) OffHandRankStep(bool multiplyByModifier, int stepLevel)`: how the off-hand clone's DamageDice rank config gets floor(main dice / 2), where main dice = blast rank × N:
  - AsIs, or ×1 → Div2.
  - ×2 → AsIs.
  - Any other ×N → Multiply with step N / 2 (integer division). An odd N above 1 therefore rounds the multiplier down; no base or KEE blast uses one.
- `int OffHandDice(int mainHandDice)`: `mainHandDice / 2`.

- [ ] **Step 1: Write the failing tests:**
  - `PrecisionDice`: (0,10)→0, (1,10)→1, (2,10)→3, (5,10)→7, (8,10)→10 (capped), (8,20)→12.
  - `FlowDiscount`: 10→1, 11→2.
  - `ThousandCutsPenalty`: 0→0, 3→3, 9→5.
  - `QualifiesForChargedSteel`: light weapon → true. Any of natural, unarmed or kinetic blast → false (Review Focus 1). Not light → false.
  - `ChargeCost`: (0,false)→0, (2,false)→2, (2,true)→0.
  - `CanCharge`: (2,1)→false, (2,2)→true, (0,0)→true (Review Focus 4).
  - `OffHandDice`: 5→2, 10→5, 1→0, 0→0 (Review Focus 5).
  - `OffHandRankStep`: (false,0)→(Div2,0), (true,1)→(Div2,0), (true,2)→(AsIs,0), (true,4)→(Multiply,2).
  - `DerivedGuid`: unchanged results for a fixed known input, so Conduit GUIDs can't drift. Pin the current value of `DerivedGuid("Conduit.Colour", "8c6e5b3cf12f71e43949f52c41ae70a8")`.
- [ ] **Step 2:** Run the tests and watch them fail. **Step 3:** Implement. **Step 4:** Run them and watch them pass, then build.
- [ ] **Step 5:** Commit: `Add Cutthroat math and shared derived GUIDs`

### Task 2: Archetype shell, progression, proficiencies, sneak flag, infusion exclusions

**Files:**
- Create: `KineticExpansions/Cutthroat/Cutthroat.cs` (`Configure()`, `ConfigureLate()`, `ConfigureArchetype()`) and `KineticExpansions/Cutthroat/CutthroatInfusionExclusions.cs`
- Modify: `Main.cs` (a `CutthroatReady` flag, and wiring in both postfixes), `Guids.cs`, `GameRefs.cs`, `Icons.cs`, `LocalizedStrings.json`

**Interfaces:**
- `Guids`: `CutthroatArchetype`, `CutthroatProficiencies`, `CutthroatSneakFlag`.
- **`CutthroatSneakFlag`**, a hidden feature, carries:
  - `ReplaceStatForPrerequisites(OldStat = SneakAttack, Policy = SpecificNumber, SpecificNumber = 1)`
  - `ClassLevelsForPrerequisites(FakeClass = Rogue 299aa766dee3cbf4790da4efb8c72484, ActualClass = Kineticist, Modifier = 1)`
- **Archetype entries:**
  - Remove at 1: `InfusionSelection`, `GatherPowerAbilitiesFeature`, `ElementalOverflowProgression`.
  - Remove `ElementalOverflowBonusFeature` at 3, and `Supercharge` at 11.
  - Remove `WildTalentSelection` at 2, 6, 10, 14 and 18; add `RogueTalentSelection` (c074a5d615200494b8f2a9c845799d93) at the same levels.
  - Add `AdvanceTalents` (a33b99f95322d6741af83e9381b2391c) at 10.
  - Add at 1: `CutthroatProficiencies` (AddProficiencies Kukri, Shortsword, Starknife; dagger is already simple), `CutthroatSneakFlag`, and the Task 4–5 features once they exist.
- **Exclusions (late):** add `PrerequisiteNoArchetype(Cutthroat)` to:
  - `KineticBladeInfusion`, `ExtendedRangeInfusion` and `BladeWhirlwindInfusion`;
  - every `InfusionSelection` entry whose prerequisites (`PrerequisiteFeature` or `PrerequisiteFeaturesFromList`) reference either of the first two.
  - Log the excluded list.
- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - Rogue talents are offered at 2, 6, 10, 14 and 18, with advanced talents from 10.
  - No Gather Power, Elemental Overflow or Supercharge.
  - Kinetic Blade, Extended Range and the infusions that depend on them aren't offered.
  - Kukri, short sword and starknife proficiency.
- [ ] **Step 4:** Commit: `Add Cutthroat archetype shell`

### Task 3: Sneak-attack prerequisites and rogue-level scaling (late)

**Files:**
- Create: `KineticExpansions/Cutthroat/CutthroatRogueCompat.cs`, and `KineticExpansions/Cutthroat/RogueOrCutthroatParams.cs` (custom params calculator)
- Modify: `Cutthroat.cs` (ConfigureLate), `Guids.cs`

**Interfaces:**
- **Prerequisite rewrite:** walk every `BlueprintFeatureSelection` reachable from the roots. The roots are:
  - `RogueTalentSelection`, `SlayerTalentSelection2` (04430ad24988baa4daa0bcd4f1c7d118) and `SlayerTalentSelection10` (913b9cf25c9536949b43a2651b7ffb66)
  - the basic, combat and mythic feat and ability selections (look up their GUIDs in `blueprints.zip`)
  - `BasicFeatSelection`, `MythicFeatSelection` and `MythicAbilitySelection` (the late step runs after other mods have added to them)
  - For each reached feature, replace each `PrerequisiteFeature` whose `m_Feature` is SneakAttack (9b9eac6709e1c084cb18c3a366e0ec87) with `PrerequisiteFeaturesFromList([SneakAttack, CutthroatSneakFlag], Amount = 1)`, copying `Group`, `CheckInProgression` and `HideInUI`.
  - Also rewrite `ArcaneTricksterClass`'s Sneak Attack prerequisite only if it's a feature check (it's a stat check, already covered by the flag).
  - Log the count.
- **Rogue-level scaling:** in the facts reachable from `RogueTalentSelection`'s entries (features, their `AddFacts`, buffs applied by their abilities):
  - append Kineticist to the `m_Class` list of every `ContextRankConfig` whose list contains Rogue;
  - replace every `ContextCalculateAbilityParamsBasedOnClass` with `m_CharacterClass == Rogue` by `[TypeId] RogueOrCutthroatParams`. It copies the original's fields and uses Rogue level plus Kineticist level when the caster has `CutthroatSneakFlag`.
- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - A level-2 Cutthroat with 0 burn can take Crippling Strike and Master Strike, but not Uncanny Dodge.
  - At level 4 it can take Uncanny Dodge.
  - Accomplished Sneak Attacker stays active after rest (Review Focus 3).
  - A rogue character is unchanged.
- [ ] **Step 4:** Commit: `Let Cutthroat qualify for sneak attack talents`

### Task 4: Precision Overflow and Opportunist's Flow

**Files:**
- Create: `KineticExpansions/Cutthroat/PrecisionOverflow.cs` and `KineticExpansions/Cutthroat/OpportunistsFlow.cs`
- Modify: `Cutthroat.cs`, `Guids.cs`, `LocalizedStrings.json`, `Icons.cs`

**Interfaces:**
- `Guids`: `PrecisionOverflowFeature`, `TypeIdPrecisionOverflowBonus`, `OpportunistsFlowFeature`, `OpportunistsFlowBuff`, `TypeIdOpportunistsFlowTrigger`.
- **`[TypeId] PrecisionOverflowBonus : UnitFactComponentDelegate, IKineticistBurnValueHandler, IOwnerGainLevelHandler`:** a `SneakAttack` stat modifier (UntypedStackable) of `PrecisionDice(burn, kineticistLevel)`, re-applied on burn change and on level gain.
- **`[TypeId] OpportunistsFlowTrigger : UnitFactComponentDelegate<Data>, IInitiatorRulebookHandler<RuleAttackRoll>, ITickEachRound`:**
  - On the first `IsSneakAttack` hit each round (the flag is saved component data and cleared each round), apply `OpportunistsFlowBuff`.
  - `OpportunistsFlowBuff` carries `AddKineticistBurnModifier(BurnType = Infusion, Value = -FlowDiscount(level), RemoveBuffOnAcceptBurn = true, appliableTo = every kineticist blast base)`. It is permanent until used, and has a rank-free refresh. For the level-dependent value, use two buff variants (−1 and −2) chosen at apply time.
- **Archetype:** add both features at 1.
- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - Sneak attack dice follow burn (0 at rest, 3 at 2 burn), capped at kineticist level.
  - The first sneak attack each round makes the next infusion cost 1 less (2 from level 11), once.
- [ ] **Step 4:** Commit: `Add Precision Overflow and Opportunist's Flow`

### Task 5: Charged Steel

**Files:**
- Create: `KineticExpansions/Cutthroat/ChargedSteel.cs` (blueprints) and `KineticExpansions/Cutthroat/ChargedSteelStrike.cs` (component)
- Modify: `Cutthroat.cs`, `Guids.cs`, `LocalizedStrings.json`, `Icons.cs`

**Interfaces:**
- `Guids`: `ChargedSteelFeature`, `ChargedSteelPaidBuff`, `OpportunistsEdgeBuff` (created here so the strike can check it), `TypeIdChargedSteelStrike`, `TypeIdQualifyingWeaponRestriction`.
- **Per discovered blast base** (the `AddKineticistPart.Blasts` list on `BurnFeature`, re-read late) that has a blade-damage variant (an `AbilityVariants` entry with `AbilityDeliveredByWeapon`), with derived GUIDs:
  - `DerivedGuid("Cutthroat.ChargedDamage", base)` and `DerivedGuid("Cutthroat.ChargedDamageOffHand", base)`. These are clones of the blade-damage ability's components with `UseWeaponDamageModifiers = false`. The off-hand clone's DamageDice rank is halved (Div2 progression on AsIs; for ×N composites, a step chosen per `CutthroatMath`). Parent: the blast base.
  - `DerivedGuid("Cutthroat.ChargedSteelToggle", base)` and `DerivedGuid("Cutthroat.ChargedSteelBuff", base)`. One toggle per blast, all in one exclusive custom activatable group (handled by `ActivatableGroupPatch`), Free and off by default, shown only when the owner has the blast's feature. Grant them through `AddFeatureIfHasFact(blastFeature → toggle)` on `ChargedSteelFeature`, as Kinetic Blade does.
- **`[TypeId] ChargedSteelStrike : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleAttackWithWeapon>`** on each toggle buff. Fields: the blast base and the two damage abilities. In `OnEventDidTrigger`:
  1. Skip unless:
     - the attack hit;
     - the weapon qualifies (`QualifiesForChargedSteel` from `weapon.Blueprint.Type`: IsLight, IsNatural, IsUnarmed, Category == KineticBlast);
     - it isn't an attack of opportunity, unless `OpportunistsEdgeBuff` is on.
  2. The cost is `ChargeCost(base's main blast BlastBurnCost, owner has ChargedSteelPaidBuff)`. If it's > 0:
     - if `!CanCharge(cost, LeftBurnThisRound)`, return;
     - otherwise `AcceptBurn` and apply `ChargedSteelPaidBuff` for 1 round.
  3. Pick the off-hand ability when `weapon == SecondaryHand.MaybeWeapon`, else the main.
  4. Trigger `RuleCastSpell(new AbilityData(damage, owner){ ConvertedFrom = owner's blast base AbilityData }, target)` and set the result's context `AttackRoll` to the rule's attack roll, as `KineticistController.TryHandleKineticBladeAttack` does. Substance infusions and SR then follow the blast. Sneak attack applies to the weapon attack itself.
- **`[TypeId] QualifyingWeaponRestriction`** (`IAbilityRestriction`): the primary weapon qualifies. Used by the Task 6 infusions.
- **Archetype:** add `ChargedSteelFeature` at 1.
- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks:
  - A dagger hit with Fire Charged Steel adds the fire blast's dice and Con-based bonus, and the combat log shows fire damage.
  - The off-hand dagger adds half the dice.
  - Kinetic Blade isn't charged (Review Focus 1).
  - A composite costs burn once per round, and doesn't charge when burn is unavailable (Review Focus 4).
  - Burning Infusion applies on a charged hit.
  - An attack of opportunity isn't charged without Edge (Review Focus 2).
- [ ] **Step 4:** Commit: `Add Charged Steel`

### Task 6: Cutthroat infusions

**Files:**
- Create: `KineticExpansions/Cutthroat/CutthroatInfusions.cs`, plus `KineticExpansions/Cutthroat/FanOfKnivesAttack.cs` and `KineticExpansions/Cutthroat/ThousandCutsTrigger.cs`
- Modify: `Cutthroat.cs`, `Guids.cs`, `LocalizedStrings.json`, `Icons.cs`

**Interfaces:** each infusion is a feature in `InfusionSelection`, gated by `PrerequisiteArchetypeLevel(Cutthroat, level)` and `PrerequisiteClassLevel`. It grants one ability with:
- `AbilityKineticist(infusionBurnCost = burn)`
- `QualifyingWeaponRestriction`
- `AbilityCasterHasFacts` of any Charged Steel toggle buff (a fact list built late)

| Infusion | Level | Burn | Ability |
| --- | --- | --- | --- |
| Feint | 1 | 1 | Standard action, melee reach. Runs `FeintAbility`'s (1bb6f0b196aa457ba80bdb312dc64952) Bluff check; on success applies `FeintBuffEnemyAC` (4cf41187a0764c51b86ce1f28df7de97) for the next attack. Then `ContextActionMeleeAttack`. A 1-round `FeintBuffEnemyAC` is removed after the attack (`AddInitiatorAttackWithWeaponTrigger` pattern from the Feint feat) |
| Fan of Knives | 3 | 1 | Standard action. Up to 3 enemies within 30 ft, picked by `AbilityTargetsAround` around a 30-ft point, capped at 3, nearest first. `[TypeId] FanOfKnivesAttack : ContextAction` triggers `RuleAttackWithWeapon(caster, target, primaryHand weapon)` with `Reason = Context` and `ExtraAttack`, as `ContextActionMeleeAttack.RunAttackRule` does. The weapon is never unequipped |
| Shadowstep Strike | 5 | 2 | Standard action. `AbilityCustomTeleportation` with range = caster speed (`AbilityTargetRangeRestriction` from movement). Applies a one-attack `ImpromptuSneakAttack` buff, as `DarkLurkerBladeFromShadowsSneakBuff` 6b54158fe24d4e97924863ab6d2f9a6b does, then `ContextActionMeleeAttack` |
| Opportunist's Edge | 7 | 1 | **Swift** action, Personal. Applies `OpportunistsEdgeBuff` until the start of the caster's next turn: a buff removed by the caster's own round tick (an `ITickEachRound`-driven removal via a feature component). The strike checks the buff (Task 5) |
| Whirling Steel | 9 | 3 | Standard action, Personal. `AbilityTargetsAround(10 ft, Enemy)` + `ContextActionMeleeAttack`, as `BladeWhirlwindAbility` (80f10dc9181a0f64f97a9f7ac9f47d65) does |
| Death by a Thousand Cuts | 13 | 3 | Full-round. `ContextActionMeleeAttack(FullAttack = true)`. A `[TypeId] ThousandCutsTrigger` on a 1-round caster buff counts hits on each target; each hit after the first on a target applies a stacking (Rank, max 5) −1 attack / −1 AC buff on it, lasting until the end of the caster's next turn (2 rounds) |

- [ ] **Step 1:** Implement. **Step 2:** `mise run build`, `mise run test`.
- [ ] **Step 3:** In-game checks: each infusion's burn, action type, targets and effect.
  - Fan of Knives hits 3 targets with the dagger still in hand.
  - Shadowstep's attack is a sneak attack.
  - Edge charges attacks of opportunity on enemy turns and ends at your turn start.
  - The Thousand Cuts penalty stacks to −5.
- [ ] **Step 4:** Commit: `Add Cutthroat infusions`
