# Acid Element Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add Acid as a full Kineticist element (Acid Blast, six composites plus two with KEE, Caustic Hide, Corroding, Acid Pool), integrated into every base-game kineticist list, with the archetypes picking it up.

**Architecture:** A reusable blast cloner copies a base-game template blast (Fire, Blue Flame, Magma, Charged Water, Blizzard) blueprint by blueprint, keeping only the variants an explicit per-blast infusion table allows, and rewrites damage, descriptor, projectiles, names and parent links. A separate integration step appends each built blast to the game's lists. Everything except Decay and Rot is built in the early configure step, before the archetypes; Decay and Rot are built in the late step when KEE is present.

**Tech Stack:** C# net472, BlueprintCore 2.8.7, Harmony, xunit (net10.0) for pure logic.

**Spec:** `docs/superpowers/specs/2026-12-01-acid-element-design.md` (authority for this project), on top of `docs/Blasts.md`. Research notes with every GUID, component and field: `.superpowers/acid-research.md` (base game; read sections 1 to 6 and 10 before Task 2) and `.superpowers/kee-research.md` (KEE GUIDs; Task 9).

## Global Constraints

- Named acid blueprints get fixed GUIDs, generated once, in `KineticExpansions/Guids.cs`. Never regenerate any GUID.
- Per-infusion copies get GUIDs from `DerivedGuids.Of("Acid.Variant", $"{blastKey}:{templateGuid}")` (and the same pattern with other prefixes for areas and blade pieces), so they are stable across loads.
- Files the test project links (`AcidMath.cs`, `AcidInfusionTable.cs`) contain no game types.
- Every name and description matches the base game's wording, formatting and glossary links exactly. Read the template blueprint's text in `enGB.json` and adapt it; never invent a new style. No em dashes in descriptions unless the base-game text has one.
- Levels and burn: Corroding substance, 6th level, burn 2. Acid Pool form, 8th level, burn 2. Composites cost the standard composite burn (2).
- Corroding: Fortitude negates; −2 AC per stack, at most −6 (3 stacks), 1 round per kineticist level.
- Acid Pool: 10 ft radius at blast range, 1 round per 3 kineticist levels (minimum 1), creatures starting their turn inside take half the blast's dice as acid.
- Caustic Hide: acid resistance 5 + 5 × burn invested, at most 7 burn invested, cleared on rest; melee attackers take 1d6 acid per 4 kineticist levels (minimum 1d6); 2nd level from the acid focus, 4th for Kinetic Knight.
- Dissolution: after a Caustic Blast hit, every energy resistance −5 (−10 from kineticist level 15), never below 0, immunities untouched, until the end of the caster's next turn, not stacking with itself.
- Riders use the standard kineticist DC: Sludge Reflex or entangled 1 round; Corrosive Tide Reflex or pushed 5 ft.
- Acid visuals are green-tinted copies of the water blast's, made by `FxRecolor` (Task 2); if a tint fails, that visual falls back to the existing acid spell asset in the `AcidVisuals` table, and the game never shows a missing effect.
- KEE is optional. Decay and Rot exist only when KEE's Void and Wood features are found; nothing else may reference them otherwise.
- A failure building one acid blast is logged and skips that blast only; a failure anywhere in acid never stops the archetypes configuring.
- Base-game lists are only ever appended to, never edited or reordered, and an entry is never appended twice.

## Review Focus

1. **Cloned variants keeping the template's `m_Parent`.** A variant still parented to FireBlastBase gets fire's substance infusions and burn modifiers: Burning on Acid Blast. Every copied ability must have `m_Parent` set explicitly to the acid base (research section 10 lists base-game parent bugs that must not be copied).
2. **The ricochet layer.** Every energy blast has a second damage action for the Kinetic Ricochet bounce (DeliverEffectLayer ≠ 0). Both must be rewritten to acid, or bounces deal fire.
3. **Variant set drift.** Acid Blast must not get Fan of Flames, Detonation or Eruption from its Fire template, and Caustic must not get Pure Flame's wall. Only the table's infusions plus the plain blast and blade damage are copied.
4. **No KEE.** With KEE absent, nothing references Decay or Rot, the Chirurgeon has no Restorative Rot, and the load log shows no errors.
5. **A character who already has one element and gains acid at 7 or 15.** CompositeBlastBuff only re-runs when re-added; taking a second element re-adds it, so Searing Acid, Sludge and the others must appear then. Same-element Caustic comes from the Expanded Element trigger.

Each of these is checked by a step in the owning task (log assertions and the in-game checklist).

---

### Task 1: Pure rules and the infusion table

**Files:**
- Create: `KineticExpansions/Acid/AcidMath.cs`, `KineticExpansions/Acid/AcidInfusionTable.cs`
- Modify: `KineticExpansions.Tests/KineticExpansions.Tests.csproj` (link both files)
- Test: `KineticExpansions.Tests/AcidMathTests.cs`, `KineticExpansions.Tests/AcidInfusionTableTests.cs`

**Interfaces:**
- Produces: `enum AcidBlastKey { Acid, Caustic, Sludge, CorrosiveTide, SearingAcid, AcidStorm, Decay, Rot }`; `enum InfusionKey { ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows, Corroding, AcidPool, DeadlyEarth, Entangling, Bowling, Pushing, Spray, Burning, Eruption, Cloud, Cyclone }`; `static IReadOnlySet<InfusionKey> AcidInfusionTable.For(AcidBlastKey blast)`; `static int AcidMath.CausticHideResistance(int burnInvested)`; `static int AcidMath.CausticHideDice(int kineticistLevel)`; `static int AcidMath.CorrodingPenalty(int stacks)`; `static int AcidMath.DissolutionAmount(int kineticistLevel)`; `static int AcidMath.Dissolve(int resistance, int amount)`; `static int AcidMath.AcidPoolRounds(int kineticistLevel)`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Theory]
[InlineData(0, 5)] [InlineData(1, 10)] [InlineData(7, 40)] [InlineData(9, 40)] // capped at 7 invested
public void CausticHideResistance_Is5Plus5PerBurn(int burn, int expected) => Assert.Equal(expected, AcidMath.CausticHideResistance(burn));

[Theory] [InlineData(1, 1)] [InlineData(4, 1)] [InlineData(8, 2)] [InlineData(20, 5)]
public void CausticHideDice_OnePer4Levels_Min1(int level, int expected) => Assert.Equal(expected, AcidMath.CausticHideDice(level));

[Theory] [InlineData(0, 0)] [InlineData(1, -2)] [InlineData(3, -6)] [InlineData(5, -6)]
public void CorrodingPenalty_Minus2PerStack_Cap6(int stacks, int expected) => Assert.Equal(expected, AcidMath.CorrodingPenalty(stacks));

[Theory] [InlineData(1, 5)] [InlineData(14, 5)] [InlineData(15, 10)] [InlineData(20, 10)]
public void DissolutionAmount_5Then10At15(int level, int expected) => Assert.Equal(expected, AcidMath.DissolutionAmount(level));

[Theory] [InlineData(10, 5, 5)] [InlineData(3, 5, 0)] [InlineData(0, 10, 0)]
public void Dissolve_NeverBelowZero(int res, int amount, int expected) => Assert.Equal(expected, AcidMath.Dissolve(res, amount));

[Theory] [InlineData(1, 1)] [InlineData(3, 1)] [InlineData(6, 2)] [InlineData(20, 6)]
public void AcidPoolRounds_OnePer3Levels_Min1(int level, int expected) => Assert.Equal(expected, AcidMath.AcidPoolRounds(level));
```

`AcidInfusionTableTests`: one `[Fact]` per row of the spec's table asserting the exact set, with the shared set `{ExtendedRange, Spindle, Wall, Torrent, KineticBlade, ExplodingArrows, Corroding, AcidPool}` plus: Acid and Caustic nothing; Sludge `{DeadlyEarth, Entangling, Bowling, Pushing}`; CorrosiveTide `{Spray, Pushing}`; SearingAcid `{Burning, Eruption}`; AcidStorm `{Cloud, Cyclone, Pushing}`; Decay and Rot nothing. Use `Assert.Equal(expected.OrderBy(x => x), actual.OrderBy(x => x))`.

- [ ] **Step 2: Run to verify they fail**

Run: `mise run test`
Expected: compile errors, `AcidMath` / `AcidInfusionTable` not found.

- [ ] **Step 3: Implement both files** (namespace `KineticExpansions.Acid`, `internal static class`, no game types) **and link them in the test csproj** the way `CutthroatMath.cs` is linked.

- [ ] **Step 4: Run to verify they pass**

Run: `mise run test`
Expected: PASS, all previous tests still green.

- [ ] **Step 5: Commit** — `git commit -m "Add acid rules and infusion table"`

---

### Task 2: Blast cloner and FX recolour

**Files:**
- Create: `KineticExpansions/Blasts/BlastSpec.cs`, `KineticExpansions/Blasts/BlastCloner.cs`, `KineticExpansions/Blasts/InfusionCatalog.cs`, `KineticExpansions/Blasts/FxRecolor.cs`

**Interfaces:**
- Consumes: `ElementCloner.Clone`, `ElementCloner.Adopt`, `DerivedGuids.Of`, `InfusionKey` (Task 1).
- Produces:
  - `sealed record BlastSpec(string Key, string TemplateBase, string BaseGuid, string FeatureGuid, string BladeFeatureGuid, string DisplayNameKey, string DescriptionKey, IReadOnlySet<InfusionKey> Infusions, Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> Damage, SpellDescriptor Descriptor, IReadOnlyDictionary<string, string> Projectiles, string Icon, Func<ActionList, ActionList>? Rider = null)`.
  - `sealed record BuiltBlast(BlastSpec Spec, BlueprintFeature Feature, BlueprintAbility Base, BlueprintAbility Plain, BlueprintAbility BladeDamage, BlueprintBuff BladeBuff, BlueprintAbility BladeBurnAbility, BlueprintFeature BladeFeature, IReadOnlyDictionary<InfusionKey, BlueprintAbility> Variants, IReadOnlyList<BlueprintAbilityAreaEffect> Areas)`.
  - `static BuiltBlast BlastCloner.Build(BlastSpec spec)`.
  - `static class InfusionCatalog` mapping each `InfusionKey` to its game blueprints: infusion feature GUID, and for form infusions how to recognise the template variant (by its `AbilityShowIfCasterHasFact.m_UnitFact`); for substance infusions the buff and feature GUIDs (research section 4 tables).

- [ ] **Step 1: Write `InfusionCatalog`** with the GUIDs from research section 4 (form: feature GUIDs on line "Infusion feature GUIDs"; substance: feature / buff pairs in the substance table). Kinetic Blade and the plain blast are not variants recognised by infusion feature: the plain blast is the template's ability whose `AbilityShowIfCasterHasFact` is absent and that isn't the blade damage; blade damage is the variant with `AbilityDeliveredByWeapon`.

- [ ] **Step 2: Implement `BlastCloner.Build`.** For the template base (`spec.TemplateBase`):
  - Create the acid base (`spec.BaseGuid`), copying the template base's fields and components except `AbilityVariants`, which is built once with the final variant list (never replace it after first access; research section 10).
  - For each template variant: keep it only if it is the plain blast, the blade damage, or its infusion feature maps to an `InfusionKey` in `spec.Infusions`. Clone it (`DerivedGuids.Of("Acid.Variant", $"{spec.Key}:{templateVariantGuid}")`), set `m_Parent` to the acid base explicitly, rewrite every `ContextActionDealDamage` in every action list (both ricochet branches) through `spec.Damage`, set `SpellDescriptorComponent` to `spec.Descriptor`, rewrite `AbilityKineticist.CachedDamageInfo` to the new damage types, swap projectiles through `spec.Projectiles` (template asset GUID → acid asset GUID), apply `spec.Rider` to the run action when given, set icon and display name (see Step 3), then `ElementCloner.Adopt`.
  - For variants that spawn an area (Wall, Deadly Earth, Cloud): clone the area (`DerivedGuids.Of("Acid.Area", …)`), apply the same damage rewrite inside it, and repoint the spawn action and `AbilityKineticist.CachedDamageSource`.
  - Clone the blade chain (weapon, enchantment, toggle, buff, burn ability, blade feature; `DerivedGuids.Of("Acid.Blade", $"{spec.Key}:{templateGuid}")`, blade feature uses `spec.BladeFeatureGuid`) and repoint all five links listed in research section 10.
  - Create the blast feature (`spec.FeatureGuid`) as the template's feature is built: `AddFeatureIfHasFact(base, Not)` granting the base, plus `AddFeatureIfHasFact(KineticBladeInfusion → blade feature)` for composites.
  - Wrap nothing in try/catch here; the caller isolates failures.

- [ ] **Step 2b: `FxRecolor`** (`KineticExpansions/Blasts/FxRecolor.cs`): `static string FxRecolor.Tinted(string sourceAssetId, Color tint)` returns a new, stable asset id (derived from source id and tint) for a green-tinted copy of that prefab, and `static string FxRecolor.TintedProjectile(string sourceProjectileGuid, string newGuid, Color tint)` creates a `BlueprintProjectile` copy whose view points at a tinted prefab. Copies are made lazily: a Harmony prefix on `ResourcesLibrary`'s resource lookup creates the copy the first time its id is requested (load the source prefab, `Instantiate` an inactive copy, `DontDestroyOnLoad`, tint every `ParticleSystem` start colour and gradient, every renderer's material colour and tint properties on cloned materials, and every `Light`), then caches it in the loaded-resource table so it is never unloaded. If the source can't be loaded or the copy fails, log once and return the source prefab unchanged. Acid's tint is one constant, `AcidVisuals.Green`.

- [ ] **Step 3: Names.** For each copied variant, look up the template variant's display name in `enGB.json`, write the acid equivalent into `LocalizedStrings.json` under `Acid.{spec.Key}.{InfusionKey}.Name` (and description), and reference those keys. Match the template's wording exactly with the element word swapped.

- [ ] **Step 4: Build**

Run: `mise run build`
Expected: Build succeeded, 0 warnings.

- [ ] **Step 5: Commit** — `git commit -m "Add blast cloner and FX recolour"`

---

### Task 3: Acid element and Acid Blast

**Files:**
- Create: `KineticExpansions/Acid/Acid.cs`, `KineticExpansions/Acid/AcidBlasts.cs`, `KineticExpansions/Acid/AcidVisuals.cs`
- Modify: `KineticExpansions/Guids.cs`, `KineticExpansions/GameRefs.cs`, `KineticExpansions/Main.cs`, `KineticExpansions/LocalizedStrings.json`

**Interfaces:**
- Consumes: `BlastCloner.Build`, `AcidInfusionTable.For`.
- Produces: `static class Acid` with `Configure()` (early) and `ConfigureLate()` (late), `Main.AcidReady`; `static Dictionary<AcidBlastKey, BuiltBlast> AcidBlasts.Built`; fixed GUIDs `Guids.AcidFocus`, `AcidKnightFocus`, `AcidBlastProgression`, `AcidBlastFeature`, `AcidBlastBase`, `AcidKineticBladeFeature`, `AcidClassSkills`, `AcidSecondaryElement`, `AcidThirdElement` (Task 5 uses the last two).

- [ ] **Step 1: Generate fixed GUIDs** for every named blueprint in this task and add them to `Guids.cs` under a `// Acid element` heading.
- [ ] **Step 2: Build Acid Blast** with `BlastCloner.Build`: template FireBlastBase `83d5873f306ac954cad95b6aeeeb2d8c`, energy damage rewritten to `Energy Acid`, descriptor Acid, icon from Acid Splash. Visuals are green-tinted copies of the water blast's (`AcidVisuals`, see below).
- [ ] **Step 2b: `AcidVisuals`** (`KineticExpansions/Acid/AcidVisuals.cs`): the tint and the visual map every acid `BlastSpec` uses, all built with `FxRecolor`:

  | Acid visual | Tinted copy of (water blast) | Fallback if the tint fails |
  | --- | --- | --- |
  | Blast, Extended Range, Spindle, Exploding Arrows and ricochet projectile | Kinetic_WaterBlast00_Projectile `06e268d6a2b5a3a438c2dd52d68bfef6` | AcidCommonProjectile00 `d8abd128c02331a45a4f250a62722e8b` |
  | Torrent line | Kinetic_WaterLine00 `f3566859ed1664543a18f1e235bc652c` | AcidLine00 `33af0c7694f8d734397bd03e6d4b72f1` |
  | Spray cone (Corrosive Tide) | Kinetic_WaterBlastCone00_30Feet_Aoe `0ebec8e9eddc29e4496e163822f68ba5` | AcidCone30Feet00 `155104dfdc285f3449610e625fa85729` |
  | Wall area | WallWaterBlastArea FX `b4dedddd430fced45be3ae71dae8c2d8` | AcidPitArea `d47c78bf00c9f2048bd4b8880c105b40` |
  | Kinetic blade glow | WaterKineticBladeEnchantment WeaponFxPrefab `d8f4e43bb516bf24cbe8e83e868df553` | Corrosive enchant FX `bfafef74d59950242915a8e294e6fac0` |
  | Deadly Earth and Cloud areas (composites) | the template composite's own area FX, tinted | the template's FX untinted |

  The tinted projectile blueprints get fixed GUIDs in `Guids.cs`. Every template projectile on a cloned variant maps to the row for its form.
- [ ] **Step 3: Build the element:** `AcidClassSkills` (Lore Nature), `AcidBlastProgression` (copy FireBlastProgression: L1 the feature, AddFacts CompositeBlastBuff, AddFeatureIfHasFact(KineticBladeInfusion → acid blade feature)), `AcidFocus` (copy ElementalFocusFire: L1 progression + class skills, L2 Caustic Hide is added in Task 7; keep PrerequisiteNoArchetype(BloodKineticist); drop the fire body-FX AddEquipmentEntity), `AcidKnightFocus` (copy KineticKnightElementalFocusFire). Append the focus to ElementalFocusSelection and the knight focus to KineticKnightElementalFocusSelection (research section 3), and both to KineticistProgression's UI group.
- [ ] **Step 4: Wire into `Main`:** `AcidReady = Run("Acid element", Acid.Acid.Configure)` before the three archetypes; `Acid.ConfigureLate` in the late postfix, first, gated on `AcidReady`. Inside `Configure`, build each acid blast in its own try/catch that logs `Acid: no {key}: {e}` and continues.
- [ ] **Step 5: Build and run tests**

Run: `mise run build && mise run test`
Expected: Build succeeded; tests pass.

- [ ] **Step 6: Commit** — `git commit -m "Add acid element and Acid Blast"`

---

### Task 4: Integrate acid blasts into the game's lists

**Files:**
- Create: `KineticExpansions/Blasts/BlastIntegration.cs`
- Modify: `KineticExpansions/Acid/Acid.cs`

**Interfaces:**
- Consumes: `BuiltBlast`, `InfusionCatalog`.
- Produces: `static void BlastIntegration.Register(BuiltBlast blast)` (appends, never duplicates, logs one line per list touched); `static void BlastIntegration.RegisterFocus(string focus, string knightFocus)`.

- [ ] **Step 1: `Register`** appends `blast.Base` (and blade pieces where stated) to, per research section 5:
  - `AddKineticistPart.m_Blasts` on BurnFeature, OverwhelmingSoulBurnFeature, PsychokineticistBurnFeature, DarkElementalistBurnFeature.
  - The six metakinesis buffs: `AddKineticistBurnModifier.m_AppliableTo` and `AutoMetamagic.Abilities`, both the base and `blast.BladeBurnAbility`.
  - `KineticBladeInfusion`: `AddFeatureIfHasFact(base → blast.BladeFeature)`.
  - `BladeWhirlwindAbility`: `AbilityCasterHasFacts.m_Facts` gets `blast.BladeBuff`.
  - Cluster, Chain and Armor-Piercing arrow buffs and `ChannelersRodBuff` whitelist.
  - For each substance `InfusionKey` in `blast.Spec.Infusions` (Burning, Entangling, Bowling, Pushing): the buff's `m_AbilityList` and `m_AppliableTo`, and append the blast feature to the feature's existing `PrerequisiteFeaturesFromList` (never add a new prerequisite component).
  - For each form `InfusionKey`: append the blast feature to the infusion feature's existing prerequisite list (Torrent's `Group Any` list included).
  - Grappling: its buff lists get `blast.Variants[Wall]` (and DeadlyEarth / Cloud variants when present).
- [ ] **Step 2: `RegisterFocus`**: Gather Power buffs I to III get an acid branch applying the water gather-power FX buffs (Task 11 swaps in tinted copies); Elemental Engine 7 and 13 map the acid focus to `ElementalEngineAdditionalEffectsAcid7` `e21db619021a46069ea35fa219de871c` / `Acid13` `38d3b79d394640bba73d4c645600370c`; SkilledKineticistBuff maps the acid focus to the fire skill buff.
- [ ] **Step 3: Call** `Register` for every built acid blast and `RegisterFocus` once, inside `Acid.Configure`, after building.
- [ ] **Step 4: Build**, then add a log summary `Acid: built {n} blasts, {v} variants, {l} list entries` and check it reads sensibly when deployed.

Run: `mise run build`
Expected: Build succeeded.

- [ ] **Step 5: Commit** — `git commit -m "Integrate acid blasts into kineticist lists"`

---

### Task 5: Energy composites, Dissolution and Expanded Element

**Files:**
- Create: `KineticExpansions/Acid/AcidComposites.cs`, `KineticExpansions/Acid/Dissolution.cs`
- Modify: `KineticExpansions/Acid/AcidBlasts.cs`, `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

**Interfaces:**
- Consumes: `BlastCloner.Build`, `BlastIntegration.Register`, `AcidMath.DissolutionAmount`, `AcidMath.Dissolve`.
- Produces: `static void AcidComposites.AddCompositeConditional(string compositeFeature, string progressionA, string progressionB)` (appends to CompositeBlastBuff `cb30a291c75def84090430fbf2b5c05e` Activated, with the not-already-has guard, as research section 2 shows); Dissolution buff GUID `Guids.DissolutionBuff`.

- [ ] **Step 1: Caustic Blast**: template BlueFlameBlastBase `d29186edb20be6449b23660b39435398`; acid damage; table row Caustic (drops Pure Flame and fire forms automatically); its plain variant and every form variant applies the Dissolution buff to the target after damage.
- [ ] **Step 2: Dissolution**: a buff (1 round, until end of caster's next turn; re-applying replaces, never stacks) whose component lowers every energy resistance on its owner by `AcidMath.DissolutionAmount(caster kineticist level)` through `AcidMath.Dissolve`, so it never goes below 0 and never touches immunity. Find where the game applies `AddDamageResistanceEnergy` values (decompiled `Kingmaker.UnitLogic.FactLogic.AddDamageResistanceEnergy` and the damage-reduction unit part) and reduce there with a Harmony postfix gated on the buff's presence.
- [ ] **Step 3: Searing Acid**: template Blue Flame; each damage action becomes two `Half=true` energy actions, Fire and Acid; descriptor Fire | Acid; table row SearingAcid. Composite conditional: FireBlastProgression + AcidBlastProgression.
- [ ] **Step 4: Expanded Element**: `AcidSecondaryElement` and `AcidThirdElement` copied from SecondaryElementFire / ThirdElementFire (research section 2): ActivateTrigger granting the Caustic feature when the character has AcidFocus or AcidKnightFocus; L7 / L15 AcidBlastProgression. Append to SecondatyElementalFocusSelection and ThirdElementalFocusSelection.
- [ ] **Step 5: Build** — `mise run build`, expected success.
- [ ] **Step 6: Commit** — `git commit -m "Add Caustic and Searing Acid blasts"`

---

### Task 6: Physical composites

**Files:**
- Modify: `KineticExpansions/Acid/AcidComposites.cs`, `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

- [ ] **Step 1: Sludge Blast**: template Magma `8c25f52fce5113a4491229fd1265fc3c`; fire half → acid half; rider: Reflex save, on failure `EntanglingInfusionEffectBuff` `23ae079877c3326419d015daebf447db` for 1 round; table row Sludge (Deadly Earth area cloned too); conditional EarthBlastProgression + AcidBlastProgression.
- [ ] **Step 2: Corrosive Tide**: template Charged Water `4e2e066dd4dc8de4d8281ed5b3f4acb6`; electricity half → acid; rider Reflex, on failure `ContextActionPush` 5 ft (no attack of opportunity); table row CorrosiveTide; conditional WaterBlastProgression + AcidBlastProgression.
- [ ] **Step 3: Acid Storm**: template Blizzard `16617b8c20688e4438a803effeeee8a6`; cold half → acid; no rider; table row AcidStorm (Cloud area cloned); conditional AirBlastProgression + AcidBlastProgression.
- [ ] **Step 4: Build** — `mise run build`, expected success.
- [ ] **Step 5: Commit** — `git commit -m "Add Sludge, Corrosive Tide and Acid Storm"`

---

### Task 7: Caustic Hide

**Files:**
- Create: `KineticExpansions/Acid/CausticHide.cs`
- Modify: `KineticExpansions/Acid/Acid.cs` (focus L2, knight focus L4), `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

- [ ] **Step 1:** Feature, ability, buff, effect feature and resource modelled on Searing Flesh (research section 7): resource max 7, ability spends 1 and accepts 1 burn, buff stacks and is removed on rest, effect feature rank = 1 + stacks. Effect: `AddDamageResistanceEnergy` Acid with value `AcidMath.CausticHideResistance(rank − 1)` (recalculated on facts change); melee hit trigger without Searing Flesh's weapon-category filter dealing `AcidMath.CausticHideDice(level)` d6 acid to the attacker. Prerequisite: acid blast feature or acid blade feature, as Searing Flesh's.
- [ ] **Step 2:** Add to `AcidFocus` level 2 and `AcidKnightFocus` level 4.
- [ ] **Step 3: Build and test** — `mise run build && mise run test`, expected success.
- [ ] **Step 4: Commit** — `git commit -m "Add Caustic Hide"`

---

### Task 8: Corroding and Acid Pool

**Files:**
- Create: `KineticExpansions/Acid/AcidInfusions.cs`
- Modify: `KineticExpansions/Blasts/BlastCloner.cs` (custom variant hook), `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

- [ ] **Step 1: Corroding**: feature (6th level, prerequisite list of every acid blast feature, joins InfusionSelection), activatable in the substance infusion group, buff with `AddKineticistInfusionDamageTrigger` (trigger on direct damage) and `AddKineticistBurnModifier` (Infusion, 2) listing every acid base. On damage: Fortitude save; on failure apply a Rank-stacking penalty buff (3 ranks, −2 AC untyped stackable per rank) for kineticist-level rounds, refreshing its end time on every application.
- [ ] **Step 2: Acid Pool**: feature (8th level), and a form variant on every acid blast built from the blast's Deadly Earth-style lingering area pattern (clone DeadlyEarthEarthBlastAbility and its area as the template): area FX AcidPitArea `d47c78bf00c9f2048bd4b8880c105b40`, radius 10 ft, duration `AcidMath.AcidPoolRounds`, round-start damage = half the blast's dice as acid, infusion burn 2, gated by `AbilityShowIfCasterHasFact(AcidPool feature)`. Add it through a `BlastSpec` hook so composites built later also get it.
- [ ] **Step 3: Build** — `mise run build`, expected success.
- [ ] **Step 4: Commit** — `git commit -m "Add Corroding and Acid Pool"`

---

### Task 9: KEE composites and archetype hooks

**Files:**
- Modify: `KineticExpansions/Acid/Acid.cs` (`ConfigureLate`), `KineticExpansions/Chirurgeon/HealingBlasts.cs`, `KineticExpansions/Chirurgeon/ChirurgeonKee.cs`, `KineticExpansions/Chirurgeon/ChirurgeonElements.cs`, `KineticExpansions/Guids.cs`, `KineticExpansions/LocalizedStrings.json`

- [ ] **Step 1: Decay and Rot** in `Acid.ConfigureLate`, only when KEE's features exist (GUIDs in kee-research.md section 7): Decay template Magma with halves acid + negative; Rot template Magma with halves bludgeoning + acid. Composite conditionals: Decay when the character has acid and either KEE Gravity or Negative blast; Rot with KEE Wood blast. `Register` each. This runs before every archetype's late step.
- [ ] **Step 2: Chirurgeon**: add Corrosive Tide to `HealingBlasts.BaseGame` (heals living; fixed GUIDs for its Restorative base, ability and five forms) and Rot to `ChirurgeonKee`'s list. Add `PrerequisiteNoArchetype(Chirurgeon)` to the acid focus in `ChirurgeonElements`, as fire and earth have.
- [ ] **Step 3: Conduit check**: nothing to code. Confirm the late log line for Conduit pairings now lists black, green and copper with acid.
- [ ] **Step 4: Build and test** — `mise run build && mise run test`, expected success.
- [ ] **Step 5: Commit** — `git commit -m "Add KEE acid composites and archetype hooks"`

---

### Task 10: Documentation

**Files:**
- Modify: `README.md`, `docs/Archetypes.md` (the Conduit open question), `docs/Blasts.md` (status line only)

- [ ] **Step 1:** README: add Acid to what the mod contains, in player terms, describing the mod as it is (not a changelog). Archetypes.md: the acid colour open question becomes answered. Blasts.md: mark Acid as built.
- [ ] **Step 2: Commit** — `git commit -m "Document the acid element"`

---

### Task 11: Acid gather-power visual

**Files:**
- Create: `KineticExpansions/Acid/AcidGatherPowerFx.cs` (uses `FxRecolor` from Task 2)
- Modify: `KineticExpansions/Blasts/BlastIntegration.cs` (acid branch uses the new buffs)

- [ ] **Step 1:** Create acid gather-power buffs (I, and Empowered for II and III) copied from the water ones (`8a59a1b6f3db18e4d831623718706a03`, `68c1e339205d6c14e902aeb4c7ee2d2c`), with their FX pointed at `FxRecolor.Tinted(...)` copies of the water FX (Task 2). Switch the acid branch in the Gather Power buffs to them.
- [ ] **Step 2:** If the tinted copies can't be made, the buffs keep the untinted water FX (`FxRecolor`'s own fallback), and the load log says so.
- [ ] **Step 3: Build** — `mise run build`, expected success.
- [ ] **Step 4: Commit** — `git commit -m "Add acid gather power visual"`

---

## In-game checklist (Toybox)

- Acid appears as a first element, at 7 and 15, and for Kinetic Knight; taking it twice grants Caustic.
- Acid Blast and each composite offer exactly their table's forms; no Fan of Flames on Acid Blast; Burning only on Searing Acid among acid blasts.
- Bounced (Kinetic Ricochet) acid hits deal acid.
- Dissolution's resistance drop shows in the combat log and never stacks.
- Corroding stacks to −6; Acid Pool damages at turn start; Caustic Hide resistance grows with invested burn.
- An acid Conduit can pick black, green and copper; a Cutthroat gets Charged Steel for acid; a Chirurgeon heals with Corrosive Tide.
- Acid blasts, Torrent, Wall, the blade and Gather Power look acid green; any visual that falls back to an acid spell asset is named in the load log.
- With and without KEE; the load log shows no errors.
