# Kinetic Chirurgeon Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add the Kinetic Chirurgeon Kineticist archetype: ally-only healing versions of healing-element blasts, its healing infusions, Metahealer and Healing Buffer.

**Architecture:** Every healing-element blast gets its own new "Restorative" base ability, separate from the damage blast. That keeps metakinesis, burn modifiers and substance infusions targetable at healing abilities alone. Form infusions are variants of each Restorative base. Substance infusions are toggles that the heal action reads. Two custom components carry the logic that blueprints can't express: `RestorativeTarget`, a condition that decides who the heal affects, and `RestorativeHeal`, an action that does the heal math and the substance riders. The arithmetic lives in a pure static class with unit tests. A Harmony patch on `AbilityKineticist` lets Healing Buffer pay burn.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony (game's `0Harmony.dll`), xunit on net10.0 for the pure-logic tests.

**Spec:** `docs/Archetypes.md`, section "Kinetic Chirurgeon". Read it alongside this plan.

## Global Constraints

- Platform: Unity Mod Manager mod in C#, net472, built with `mise run build` on Linux. No Windows or Visual Studio steps.
- BlueprintCore `WW-Blueprint-Core` 2.8.7, merged by `KineticExpansions/ILRepack.targets` (already set up).
- Must load cleanly alongside Kineticist Elements Expanded (KEE), DarkCodex and Kinetic Duelist.
- KEE is optional. Detect it at load time and skip the wood/positive parts when it's absent.
- GUIDs: generate each one once (`uuidgen | tr -d -`), store it as a `const string` in `KineticExpansions/Guids.cs`, and never regenerate or reuse one.
- Every custom component class (condition, action, unit-fact component) carries `[TypeId(Guids.X)]` with its own GUID, so it serializes into saves.
- All user-facing text goes in `KineticExpansions/LocalizedStrings.json` under `Chirurgeon.*` keys. It must match base-game WotR text exactly in language, style and formatting, with no LLM tropes (user requirement, 2026-12-01). Read the closest base-game strings in `Wrath_Data/StreamingAssets/Localization/enGB.json` first. Archetype descriptions are flavour only. Features open with "At Nth level, a kinetic chirurgeon …". Blasts and infusions use the header block (Element / Type / Level / Burn / Associated Blasts / Saving Throw) followed by second-person text and `{g|…}` glossary links.

## Decisions made with the user (2026-12-01), beyond the spec

- WotR has no Internal Buffer. **Healing Buffer replaces the level-6 `WildTalentSelection`.** Its pool holds 2 burn at kineticist level 6, 4 at 11 and 6 at 16, and refills on rest. It pays burn automatically, before normal burn, but only for Restorative abilities.
- **Only healing-element blasts get a Restorative version.** A composite blast counts if either of its blasts is a healing element.
  - Heals the living: Water, Cold, Ice, Blizzard, Steam, Mud, and with KEE also Wood, Positive, Verdant, Autumn, Spring, Summer and Winter.
  - Heals undead and constructs (Galvanic): Electric, Thunderstorm.
  - Heals both: Charged Water.
  - No Restorative version: fire, earth, plain air, and composites without a healing element (for example Plasma, Magma, Sandstorm).
- The air first element must lead to electric blast. Plain air blast gets a Chirurgeon-only prerequisite that the character already has electric blast.

## Decision taken in this plan (flag in review)

- **Metakinesis Master (level 19) is replaced by Metahealer Master.** The base feature grants cheaper damage metakinesis, which would break the spec's "damage blasts get no metakinesis" rule.

## Reference GUIDs (game blueprints)

| Name | GUID |
| --- | --- |
| KineticistClass | 42a455d9ec1ad924d889272429eb8391 |
| InfusionSelection | 58d6f8e9eea63f6418b107ce64f315ea |
| WildTalentSelection | 5c883ae0cd6d7d5448b7a420f51f8459 |
| ElementalFocusSelection (Kineticist) | 1f3a15a3ae8a5524ab8b97f469bf4e3d |
| ElementalFocusWater / ElementalFocusAir | 7ab8947ce2e19c44a9edcf5fd1466686 / 2bd0d44953a536f489082534c48f8e31 |
| AirBlastProgression | 6f1d86ae43adf1049834457ce5264003 |
| KineticBlastFeature (dice rank) | 93efbde2764b5504e98e6824cab3d27c |
| KineticHealerFeature | 3ef666973adfa8f40af6c0679bd98ba5 |
| MetakinesisEmpower / Maximized / Quicken Feature | 70322f5a2a294e54a9552f77ee85b0a7 / 0306bc7c6930a5c4b879c7dea78208c2 / 4bb9d2328a3fdca419243d6116b337ac |
| MetakinesisMaster (selection) | 8c33002186eb2fd45a140eed1301e207 |
| MetakinesisEmpower / Maximized / Quicken Buff (templates) | f5f3aa17dd579ff49879923fb7bc2adb / 870d7e67e97a68f439155bdf465ea191 / f690edc756b748e43bba232e0eabd004 |
| RestorationLesser / Restoration / RestorationGreater | e84fc922ccf952943b5240293669b171 / f2115ac1148256b4ba20788f7e966830 / fafd77c6bfa85c04ba31fdc1c962c914 |
| BreathOfLifeTouch | cbd03c874e39e6c4795fe0093544f2a2 |
| NegativeEnergyAffinity (the game's "is undead" fact for healing) | d5ee498e19722854198439629c1841a5 |
| ConstructType | fd389783027d63343b4a5634bd81645f |

Healing blasts in the base game (blast feature → main blast ability):

| Blast | Feature | Ability | Heals |
| --- | --- | --- | --- |
| Water | 560887b5187098b428364de03e628b53 | e3f41966c2d662a4e9582a0497621c46 | Living |
| Cold | ce625487d909b154c9305e60e4fc7d60 | f6d32ecd20ebacb4e964e2ece1c70826 | Living |
| Electric | c2c28b6f6f000314eb35fff49bb99920 | 24f26ac07d21a0e4492899085d1302f6 | UndeadOrConstruct |
| Ice | a8cc34ca1a5e55a4e8aa5394efe2678e | 519e36decde7c964d87c2ffe4d3d8459 | Living |
| Blizzard | 52292a32bb5d0ab45a86621bac2c4c9a | 27f582dcef8206142b01e27ad521e6a4 | Living |
| Steam | 29e4076127a404e4ab1cde7e967e1047 | 08eb2ade31670b843879d8841b32d629 | Living |
| Mud | 6e33cde96209b5a4f9596a6e509de532 | 3236a9e26e23b364e8951ee9e92554e8 | Living |
| ChargedWater | 9b7bf2754e2012e4dac135fd6c782fac | 40681ea748d98f54ba7f5dc704507f39 | Both |
| Thunderstorm | 295080cf4691df9438f58ff5ce79ee65 | fc432e7a63f5a3545a93118af13bcb89 | UndeadOrConstruct |

KEE (from `blueprints.txt` in KEE 3.3.2; all heal Living):

| Blast | Feature | Ability |
| --- | --- | --- |
| Wood | b8d12c67c67a44c383382b5e62b4460d | 97e5b81c049147418ab2faa05c45d19e |
| Positive | e61724bb0727488f97b84164590846cd | 54beb778985445a0a89113ede52b313d |
| Verdant | 46703587324247a08bc45992f77c8b16 | 2862a629a1ad4ddb9439d287cbb2a48d |
| Autumn | 47d82c872f87444bbe7a109fa086ba87 | b2a2f0376759441cba623407b094b14b |
| Spring | 7b74373443c145a4b08e71c2bd8d5699 | 0e8eef22108d45849f46e8bb512f1148 |
| Summer | 133df13895884033b4e77b595c48ce68 | 2e838c456419460c9e50a50a4b9d3daa |
| Winter | b8cb2c99f1194de5af1109835ce7645b | cab7dca922f94e3d971ce6b076b23750 |

KEE's element choice: `ElementalFocusWood` 738e456aa18543a88027e4e8459d3b87. KEE's Harmony ID is `KineticistElementsExpanded`. KEE creates its blueprints in a postfix on `StartGameLoader.LoadAllJson`.

How to look things up: `blueprints.zip` in `$WrathPath` holds JSON for every game blueprint. Decompile with `ilspycmd -t <Type> "$WrathPath/Wrath_Data/Managed/Assembly-CSharp.dll"`. `AbilityKineticist` is `Kingmaker.UnitLogic.Class.Kineticist.AbilityKineticist`.

## Review Focus

1. **Warding at kineticist levels 1 to 3.** "1 round per 4 levels" works out to 0 rounds there, but the buff should last at least 1 round. Test: `WardingRounds(1) == 1` (Task 1).
2. **A heal on an ineligible target**: water on an undead or Lich ally, electric on a living ally, or a Mending Wave that catches a mix. It must heal nothing, never deal damage, and apply no riders (temporary HP, saves bonus, restoration). In-game check in Tasks 3 and 5.
3. **Healing Buffer edge cases**: an empty pool, a pool bigger than the cost, a 0-burn cast, and a damage blast cast while the pool has burn in it. Tests: `SplitBurn(0, 4) == (0, 0)`, `SplitBurn(3, 2) == (2, 1)`, `SplitBurn(1, 5) == (1, 0)` (Task 1). In-game, a damage blast must not use the pool (Task 7).
4. **Lingering Mend on tiny rolls** must not create or lose HP. Tests: `LingeringSplit(1) == (1, 0)` and, for every roll from 0 to 200, `now + 3 * perRound == rolled` (Task 1).
5. **Blasts gained after level 1** (expanded element or a composite at 7 and later) must gain their Restorative version on the same level-up. In-game check in Task 3: level a water Chirurgeon from 6 to 7, take air, and confirm that Restorative Electric and Restorative Charged Water appear.

---

### Task 1: Pure logic and unit-test project

**Files:**
- Create: `KineticExpansions/Chirurgeon/RestorativeMath.cs`
- Create: `KineticExpansions.Tests/KineticExpansions.Tests.csproj`, `KineticExpansions.Tests/RestorativeMathTests.cs`, `KineticExpansions.Tests/GuidsTests.cs`
- Modify: `KineticExpansions.slnx` (add the test project), `mise.toml` (add a `test` task: `dotnet test KineticExpansions.Tests`), `CLAUDE.md` (document `mise run test`)

**Interfaces:**
- Produces (namespace `KineticExpansions.Chirurgeon`, `internal static class RestorativeMath`, no game types). `InternalsVisibleTo` isn't needed, because the test project compiles these files from source:
  - `int HealingBufferSize(int kineticistLevel)`: 0 below level 6, 2 from 6 to 10, 4 from 11 to 15, 6 from 16.
  - `(int fromPool, int fromBurn) SplitBurn(int cost, int pool)`
  - `(int now, int perRound) LingeringSplit(int rolled)`: `perRound = (rolled - rolled / 2) / 3`, `now = rolled - 3 * perRound`.
  - `int WardingRounds(int kineticistLevel)`: `Math.Max(1, kineticistLevel / 4)`.
  - `int HealDice(int blastRank, int diceMultiplier, bool half)`: `blastRank * diceMultiplier`, halved and rounded down when `half` is true.

- [ ] **Step 1:** Create the test project: net10.0 xunit (`dotnet new xunit`). Its `.csproj` compiles `../KineticExpansions/Chirurgeon/RestorativeMath.cs` and `../KineticExpansions/Guids.cs` through `<Compile Include=... Link=...>`, and has no reference to the mod project, because the mod needs game assemblies.
- [ ] **Step 2: Write the failing tests** in `RestorativeMathTests.cs`:
  - `HealingBufferSize`: 5→0, 6→2, 10→2, 11→4, 15→4, 16→6, 20→6
  - `SplitBurn`: (0,4)→(0,0), (3,2)→(2,1), (1,5)→(1,0), (2,0)→(0,2)
  - `LingeringSplit`: 1→(1,0), 10→(7,1), 12→(6,2), and a theory over 0..200 asserting `now + 3*perRound == rolled` and `now >= rolled / 2`
  - `WardingRounds`: 1→1, 3→1, 4→1, 8→2, 20→5
  - `HealDice`: (5,1,false)→5, (5,2,false)→10, (5,1,true)→2, (5,2,true)→5

  In `GuidsTests.cs`, use reflection over the `const string` fields of `Guids`: every value matches `^[0-9a-f]{32}$`, and no two values are equal.
- [ ] **Step 3:** Run `mise run test`. Expected: compile failure, because `RestorativeMath` doesn't exist yet.
- [ ] **Step 4:** Implement `RestorativeMath` with the signatures above.
- [ ] **Step 5:** Run `mise run test` (all pass) and `mise run build` (succeeds).
- [ ] **Step 6:** Commit: `Add Chirurgeon math and unit-test project`

### Task 2: Archetype shell, element restriction, Kinetic Healer and startup self-check

**Files:**
- Create: `KineticExpansions/Chirurgeon/Chirurgeon.cs`, `KineticExpansions/Chirurgeon/ChirurgeonElements.cs`, `KineticExpansions/BlueprintCheck.cs`
- Modify: `KineticExpansions/Main.cs` (call `Chirurgeon.Configure()` and then `BlueprintCheck.Run()` in the `BlueprintsCache.Init` postfix), `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

**Interfaces:**
- Produces: `internal static class Chirurgeon` with `public static void Configure()`. Later tasks add calls inside it, in the order Elements, HealingBlasts, Infusions, Metahealer, HealingBuffer, Archetype last. Also `internal static void ConfigureArchetype()`, which later tasks extend with progression entries.
- Produces: `Guids.ChirurgeonArchetype`.
- Don't replace `ElementalFocusSelection`. Every base infusion has `PrerequisiteFeature(ElementalFocusSelection)`, and every blast base has `AbilityShowIfCasterHasFact(ElementalFocusSelection)`. Restrict the choices with prerequisites on the focus progressions instead, the way Sharpshooter excludes infusions.
- Produces: `internal static class BlueprintCheck` with `public static void Run()`. It reads every `const string` in `Guids` that isn't a `TypeId` and logs `Main.Log.Error` for any GUID that doesn't resolve to a blueprint (`BlueprintTool.TryGet`). It logs a single summary line, `Blueprint check: N ok, M missing`.

- [ ] **Step 1:** `ChirurgeonElements.Configure()` adds `PrerequisiteNoArchetype(KineticistClass, ChirurgeonArchetype)` to `ElementalFocusFire` (3d8d3d6678b901444a07984294a1bc24) and `ElementalFocusEarth` (c6816ad80a3df9c4ea7d3b012b06bacd). These are the first-element progressions only; the `SecondaryElement*` and `ThirdElement*` blueprints stay untouched, so Expanded Element remains unrestricted.
- [ ] **Step 2:** Same method: add a component group `Any` to `AirBlastProgression` with two members. One is `PrerequisiteNoArchetype(KineticistClass, ChirurgeonArchetype)`. The other is `PrerequisiteFeature(ElectricBlastFeature)`. Check the existing prerequisites on `AirBlastProgression` in `blueprints.zip` first, and make sure they keep group `All` so their behaviour is unchanged.
- [ ] **Step 3:** `ConfigureArchetype()` creates the archetype with `ArchetypeConfigurator`, a name, and a description written from the spec's Chirurgeon intro. Level 1: remove `InfusionSelection` and add `KineticHealerFeature`.
- [ ] **Step 4:** Implement `BlueprintCheck.Run()` and wire it into `Main`.
- [ ] **Step 5:** Run `mise run build` and `mise run test`. Expected: both pass.
- [ ] **Step 6:** In-game, after `mise run deploy` (needs UMM and Toybox):
  - The UMM log shows `Blueprint check: N ok, 0 missing`.
  - A new Kineticist can choose Kinetic Chirurgeon, and the level-1 element choice offers only Water and Air (Fire and Earth are shown as unavailable).
  - The Chirurgeon can still pick base infusions at level 3, and its damage blasts still show on the action bar.
  - At level 7, Expanded Element still offers all four elements.
  - Choosing Air offers only Electric Blast.
  - Kinetic Healer is on the character sheet.
  - A non-Chirurgeon Kineticist can still pick Air Blast.
- [ ] **Step 7:** Commit: `Add Chirurgeon archetype shell and elements`

### Task 3: Restorative Blast (heal condition, heal action, per-blast bases)

**Files:**
- Create: `KineticExpansions/Chirurgeon/RestorativeTarget.cs`, `KineticExpansions/Chirurgeon/RestorativeHeal.cs`, `KineticExpansions/Chirurgeon/HealingBlasts.cs`
- Modify: `Chirurgeon.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- Produces: `public enum HealsWhom { Living, UndeadOrConstruct, Both }`.
- Produces: `[TypeId] public class RestorativeTarget : ContextCondition` with field `public HealsWhom Mode`. A target counts as undead or construct if it has `NegativeEnergyAffinity` or `ConstructType`, and as living otherwise. `Both` always passes, and dead targets fail.
- Produces: `[TypeId] public class RestorativeHeal : ContextAction` with fields:
  - `public int DiceMultiplier`
  - `public bool Half`
  - `public bool Lingering`

  It reads the caster's `KineticBlastFeature` rank and rolls `RestorativeMath.HealDice(...)` d6 with no bonus. It heals through `RuleHealDamage`, so the combat log shows the heal. Task 4 fills in `Lingering`; Task 5 adds the riders inside this action, using the rolled amount.
- Produces: `internal sealed record HealingBlast(string Name, string BlastFeature, string BlastAbility, HealsWhom Heals, bool FromKee)` and `internal static IReadOnlyList<HealingBlast> HealingBlasts.BaseGame`, filled from the table above.
- Produces: `internal static void HealingBlasts.Create(HealingBlast blast)`. For each blast it creates:
  - `Restorative<Name>BlastBase`, an `AbilityVariants` base.
  - `Restorative<Name>BlastAbility`, the plain variant.

  Each blast needs four GUIDs in `Guids`: `Restorative<Name>Base`, `Restorative<Name>Ability`, and one slot each for Task 4 and Task 5 (see their Interfaces).
- Produces: `IReadOnlyList<string> HealingBlasts.AllRestorativeBases` and `HealingBlasts.AllRestorativeAbilities` (every base and variant GUID created so far). Tasks 5, 6 and 7 use these lists.
- Produces: `Guids.RestorativeBlastFeature`.

- [ ] **Step 1:** Implement `RestorativeTarget` and `RestorativeHeal`, and give each its own `TypeId` GUID.
- [ ] **Step 2:** Implement `HealingBlasts.Create`. The plain variant copies three things from the source blast's main ability:
  - its `AbilityKineticist.BlastBurnCost`
  - its `DiceMultiplier`, which is the `DamageDice` `ContextRankConfig`'s `m_StepLevel` when `m_Progression == MultiplyByModifier`, else 1
  - its icon

  Set range Close, `CanTargetEnemies=false`, `CanTargetFriends=true`, `CanTargetSelf=true`, `CanTargetPoint=false`, `EffectOnAlly=Helpful` and `NotOffensive=true`. Actions: `Conditional(RestorativeTarget{Mode=blast.Heals}) → RestorativeHeal{DiceMultiplier}`. Copy `AbilityKineticist` from the source too, with `InfusionBurnCost=0`.
- [ ] **Step 3:** Create `RestorativeBlastFeature` with `ReapplyOnLevelUp=true`. For each blast, add one `AddFeatureIfHasFact(checkedFact: blast.BlastFeature, feature: Restorative<Name>BlastBase)`.
- [ ] **Step 4:** In `ConfigureArchetype()`, add `RestorativeBlastFeature` at level 1.
- [ ] **Step 5:** `mise run build`, `mise run test`.
- [ ] **Step 6:** In-game:
  - A level-1 water Chirurgeon has Restorative Water Blast, which can't target enemies.
  - Healing an ally heals Nd6 at kineticist level N with no Con bonus, the burn cost is 0, and the combat log shows the heal.
  - On an undead ally (a Lich-path PC, or a summoned skeleton) it heals 0 and deals no damage.
  - Review Focus 5: level 6→7, take air, and confirm that Restorative Electric (heals undead only) and Restorative Charged Water (heals both, 2 burn, double dice) appear.
  - `Blueprint check: …, 0 missing`.
- [ ] **Step 7:** Commit: `Add Restorative Blast healing variants`

### Task 4: Healing form infusions

**Files:**
- Create: `KineticExpansions/Chirurgeon/HealingFormInfusions.cs`
- Modify: `HealingBlasts.cs` (add the form variants to each base), `RestorativeHeal.cs` (Lingering), `Chirurgeon.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- Consumes: `HealingBlasts.Create`, `RestorativeTarget`, `RestorativeHeal`, `RestorativeMath.LingeringSplit`.
- Produces: an infusion feature GUID for each of Lifeline, MendingWave, LingeringMend, PurgingFlow and SecondBreath (`Guids.<Infusion>Infusion`), plus `Guids.LingeringMendBuff`. Each blast gets one variant GUID per infusion (`Guids.Restorative<Name><Infusion>`). Generate these with a small loop in a scratch script and paste them in as constants. Don't compute them at runtime.

| Infusion | Min level | Burn (`InfusionBurnCost`) | Variant behaviour |
| --- | --- | --- | --- |
| Lifeline | 1 | 1 | Plain heal, `Range=Custom`, 120 ft |
| Mending Wave | 5 | 2 | Targets a point in Close range. `AbilityTargetsAround`, 20 ft radius, allies only. `RestorativeHeal{Half=true}`. Hidden while the caster has `RestorativeGreaterBuff` (Task 5 adds this check) |
| Lingering Mend | 7 | 1 | `RestorativeHeal{Lingering=true}`: heal `now` immediately, then apply `LingeringMendBuff` for 3 rounds, giving fast healing equal to `perRound` |
| Purging Flow | 9 | 2 | Heal, then remove the first condition present in spec order: sickened, nauseated, fatigued, staggered. Use a `Conditional` chain on spell descriptors with `ContextActionRemoveBuffsByDescriptor` |
| Second Breath | 13 | 4 | Use the `AbilityTargetBreathOfLife` component from `BreathOfLifeTouch` (recently-dead targets only). Actions: `RestorativeTarget` check, then `ContextActionBreathOfLife` only. Never copy the spell's undead damage branch |

- [ ] **Step 1:** Infusion features join `InfusionSelection` (add them to its list) with these components:
  - `PrerequisiteArchetypeLevel(KineticistClass, ChirurgeonArchetype, minLevel)`
  - `PrerequisiteClassLevel(KineticistClass, minLevel)`
  - group `KineticBlastInfusion`, copied from Sharpshooter's `ChainArrowsInfusion`

  Each variant shows only when the caster has its infusion feature (`AbilityShowIfCasterHasFact`).
- [ ] **Step 2:** Implement `Lingering` in `RestorativeHeal`. `LingeringMendBuff` takes the fast-healing amount from the buff's context value (set its rank to `perRound`).
- [ ] **Step 3:** `mise run build`, `mise run test`.
- [ ] **Step 4:** In-game, with Toybox:
  - Each infusion appears in the infusion selection only for a Chirurgeon at its minimum level.
  - Each variant has the right range, area, burn and effect.
  - Mending Wave doesn't heal the enemies in its radius, and heals undead allies only from Galvanic blasts.
  - Second Breath can target only an ally dead for 1 round or less.
- [ ] **Step 5:** Commit: `Add Chirurgeon healing form infusions`

### Task 5: Healing substance infusions

**Files:**
- Create: `KineticExpansions/Chirurgeon/HealingSubstanceInfusions.cs`
- Modify: `RestorativeHeal.cs` (riders), `HealingBlasts.cs` (Restorative tier actions, and Mending Wave's Greater-tier block), `Chirurgeon.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- Produces for each of Bolstering, Warding, RestorativeLesser, Restorative and RestorativeGreater:
  - a feature `Guids.<X>Infusion`
  - an activatable ability `Guids.<X>Ability`
  - a toggle buff `Guids.<X>Buff`

  Also produces `Guids.WardingEffectBuff`, `Guids.BolsteringTempHpBuff`, and the custom activatable group described in Step 1.

| Infusion | Min level | Burn | Effect on any Restorative heal that passed `RestorativeTarget` |
| --- | --- | --- | --- |
| Bolstering | 1 | 1 | Temporary HP equal to half the rolled heal (the amount rolled, not the amount actually restored) |
| Warding | 1 | 1 | `WardingEffectBuff` (+2 to all saves) for `RestorativeMath.WardingRounds(kineticist level)` rounds |
| Restorative (Lesser) | 3 | 1 | Runs a copy of `RestorationLesser`'s `AbilityEffectRunAction` actions |
| Restorative | 9 | 2 | Copy of `Restoration`'s actions |
| Restorative (Greater) | 15 | 4 | Copy of `RestorationGreater`'s actions. Not available to Mending Wave |

- [ ] **Step 1:** Put the toggles in their own `ActivatableAbilityGroup`, so one healing substance and one damage substance can be active together. Use an unused `ActivatableAbilityGroup` value cast from an int, and record why in a code comment. The three Restorative tiers are mutually exclusive inside that group, with group weight 1 each. Each toggle buff carries `AddKineticistBurnModifier(BurnType=Infusion, Value=burn, m_AppliableTo=HealingBlasts.AllRestorativeBases)`.
- [ ] **Step 2:** In `RestorativeHeal`, after a successful heal, apply Bolstering and Warding if the caster has their buffs. Restorative tiers are `Conditional(ContextConditionCasterHasFact(<tier buff>))` blocks that hold the copied spell actions. They're appended to each variant's action list inside the `RestorativeTarget` conditional, read from the spell blueprints at configure time.
- [ ] **Step 3:** Add `AbilityCasterHasNoFacts(RestorativeGreaterBuff)` to every Mending Wave variant.
- [ ] **Step 4:** `mise run build`, `mise run test`.
- [ ] **Step 5:** In-game:
  - Each toggle raises the burn of Restorative abilities only. A damage blast's burn is unchanged.
  - Bolstering gives temporary HP of half the rolled heal.
  - Warding lasts 1 round at level 1 (Review Focus 1).
  - Lesser Restorative removes ability damage the way Lesser Restoration does.
  - Mending Wave is unusable while Greater is on.
  - Healing an ineligible target applies no riders (Review Focus 2).
- [ ] **Step 6:** Commit: `Add Chirurgeon healing substance infusions`

### Task 6: Metahealer

**Files:**
- Create: `KineticExpansions/Chirurgeon/Metahealer.cs`
- Modify: `Chirurgeon.cs` (`ConfigureArchetype`), `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- Consumes: `HealingBlasts.AllRestorativeBases`, `HealingBlasts.AllRestorativeAbilities`.
- Produces: for each of Empower, Maximize and Quicken:
  - `Guids.Metahealer<X>Feature`, `Guids.Metahealer<X>Ability`, `Guids.Metahealer<X>Buff`
  - the cheaper versions `Guids.Metahealer<X>CheaperAbility` and `Guids.Metahealer<X>CheaperBuff`
  - `Guids.MetahealerMaster<X>`

  Also produces `Guids.MetahealerMasterSelection`.

- [ ] **Step 1:** Clone each base metakinesis feature, ability and buff, including the cheaper ones, with these changes:
  - On `AutoMetamagic`, set `Abilities = AllRestorativeAbilities` and keep `m_AllowedAbilities = KineticistBlast`. `AutoMetamagic.ShouldApplyTo` checks `Abilities`.
  - On `AddKineticistBurnModifier`, set `m_AppliableTo = AllRestorativeBases`.

  Keep the base burn values.
- [ ] **Step 2:** Edit the archetype:
  - At 5, 9 and 13, remove `MetakinesisEmpowerFeature`, `MetakinesisMaximizedFeature` and `MetakinesisQuickenFeature`, and add the matching Metahealer features.
  - At 19, remove `MetakinesisMaster` and add `MetahealerMasterSelection`. It mirrors Metakinesis Master: each pick grants the cheaper healing ability and removes the matching Metahealer feature.
- [ ] **Step 3:** `mise run build`, `mise run test`.
- [ ] **Step 4:** In-game, at level 13:
  - The Chirurgeon has the three Metahealer toggles and no base metakinesis toggles.
  - Empowered Restorative heals ×1.5 and costs +1 burn.
  - Damage blasts can't be empowered by any means.
- [ ] **Step 5:** Commit: `Add Metahealer for Chirurgeon`

### Task 7: Healing Buffer

**Files:**
- Create: `KineticExpansions/Chirurgeon/HealingBuffer.cs`, `KineticExpansions/Chirurgeon/HealingBufferPatch.cs`
- Modify: `Chirurgeon.cs`, `Guids.cs`, `LocalizedStrings.json`

**Interfaces:**
- Consumes: `RestorativeMath.HealingBufferSize`, `RestorativeMath.SplitBurn`, `HealingBlasts.AllRestorativeAbilities` (look this up as a `HashSet<BlueprintGuid>`).
- Produces: `Guids.HealingBufferResource`, `Guids.HealingBufferFeature`.

- [ ] **Step 1:** `HealingBufferResource` is an `AbilityResource` sized by kineticist level per `HealingBufferSize`, using a custom level progression: base 0, +2 at 6, 11 and 16. It refills on rest. `HealingBufferFeature` adds the resource.
- [ ] **Step 2:** Write two Harmony patches in `HealingBufferPatch.cs`:
  - A postfix on `AbilityKineticist.CalculateCost(AbilityData)`: for a Restorative ability, subtract the remaining pool from the result.
  - A prefix on `AbilityKineticist.Spend(AbilityData)` that runs only for a Restorative ability. It computes `total` with `CalculateBurnCost(ability).Total`, uses `SplitBurn(total, pool)`, spends `fromPool` from the resource, and calls `caster.AcceptBurn(fromBurn, ability)`. It then raises `IKineticistAcceptBurnHandler` with the accepted burn, exactly as the original does, and returns `false`. For every other ability it returns `true`, leaving the game's Sharpshooter quiver path untouched.
- [ ] **Step 3:** Edit the archetype: at level 6, remove `WildTalentSelection` and add `HealingBufferFeature`.
- [ ] **Step 4:** `mise run build`, `mise run test`.
- [ ] **Step 5:** In-game:
  - At level 6 the Chirurgeon gets no wild talent, and the pool shows 2.
  - A 2-burn Restorative Charged Water empties the pool and adds no burn.
  - A damage blast never draws from the pool (Review Focus 3).
  - Resting refills the pool.
  - At 11 the pool is 4.
- [ ] **Step 6:** Commit: `Add Chirurgeon Healing Buffer`

### Task 8: KEE integration

**Files:**
- Create: `KineticExpansions/Chirurgeon/ChirurgeonKee.cs`
- Modify: `KineticExpansions/Main.cs` (a second patch), `HealingBlasts.cs` (a `Kee` list), `Guids.cs`

**Interfaces:**
- Consumes: `HealingBlasts.Create`, plus the lists from Tasks 5 to 7 (append to them before those blueprints are built, or patch the built blueprints' lists afterwards).
- Produces: `HealingBlasts.Kee`, holding the seven KEE blasts from the table above. Each gets the same set of GUIDs as a base-game blast.

- [ ] **Step 1:** In `Main`, add a postfix on `StartGameLoader.LoadAllJson` marked `[HarmonyAfter("KineticistElementsExpanded")]` that calls `ChirurgeonKee.Configure()`. If `ElementalFocusWood` doesn't resolve, it logs `KEE not found, skipping wood/positive` and returns.
- [ ] **Step 2:** `ChirurgeonKee.Configure()` does the following:
  - Adds `PrerequisiteNoArchetype(KineticistClass, ChirurgeonArchetype)` to KEE's `ElementalFocusAether` (6aa8a023fc1d4dadb6c27cc01b7bf48d; KEE's file has this GUID partly in uppercase) and `ElementalFocusVoid` (8993ff38adce4d758e9f48cc010b930f). Wood (`ElementalFocusWood`) stays available.
  - Creates the KEE Restorative blasts and their form variants, and adds them to `RestorativeBlastFeature`.
  - Appends their bases and abilities to every list built in Tasks 5 to 7: the substance burn modifiers, Metahealer's `AutoMetamagic` and burn modifiers, and the Healing Buffer set.
  - Re-runs `BlueprintCheck.Run()`.
- [ ] **Step 3:** `mise run build`, `mise run test`.
- [ ] **Step 4:** In-game:
  - Without KEE, the log shows the skip line and the game loads normally.
  - With KEE: a Chirurgeon can take Wood first but not Aether or Void, Restorative Wood and Positive appear, and Metahealer and the healing substances apply to them.
  - KEE's own non-Chirurgeon wood still works.
  - Repeat with DarkCodex and Kinetic Duelist installed.
- [ ] **Step 5:** Commit: `Add KEE support for Chirurgeon`
