# Cutthroat Sneak-Attack Charged Steel Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rework the Kinetic Cutthroat so sneak dice equal burn (rogue-capped) and Charged Steel turns sneak attack dice into the active blast's damage, instead of adding blast damage to every hit.

**Architecture:** Precision Overflow keeps adding to the SneakAttack stat with a new formula. Charged Steel's toggle buff stops reacting to every weapon hit. Instead it hooks `RulePrepareDamage`, the point where the game adds the sneak dice. It removes the sneak damage from the weapon hit and casts the blast's charged-damage ability with that many d6, setting the dice count directly on the cast's context. The cast is marked as coming from the blast (`ConvertedFrom`) only for the first charged sneak attack of each attack action, which is what lets substance infusion effects fire. Metakinesis matches through the ability's parent, so it applies to every cast.

**Tech Stack:** C# net472 UMM mod, BlueprintCore 2.8.7, publicized Assembly-CSharp; xunit (net10.0) for game-independent math.

**Spec:** `docs/superpowers/specs/2026-12-01-cutthroat-sneak-charged-steel-design.md`. Also update the archetype source of truth, `docs/Archetypes.md` (Kinetic Cutthroat section).

## Global Constraints

- Sneak dice = burn, capped at ⌈kineticist level ÷ 2⌉ (rogue progression: 1 at 1st, 2 at 3rd, 10 at 19th). The cap limits only Precision Overflow's own dice.
- Extra sneak dice from feats and other classes apply, and all of them are converted. That covers dice added to the SneakAttack stat (for example Accomplished Sneak Attacker or rogue levels) and separate sneak damage blocks added by `AdditionalSneakDamageOnHit`.
- Converted dice are blast damage, **not precision**: crits don't multiply them, and the blast's flat damage bonus isn't added. A composite doesn't double them.
- Off hand: full sneak dice, converted like the main hand.
- Substance infusions: first charged sneak attack of each attack action only. A charged attack of opportunity (Opportunist's Edge) never uses them.
- Burn: the blast's cost (simple 0, composite 2) plus active metakinesis, paid once per round on the first charged sneak attack. Substance infusion burn is paid only with a substance-version cast. If the cost can't be paid, the sneak attack stays ordinary precision damage.
- Metakinesis (Empower, Maximize, other mods' blast metamagic) applies to the converted dice.
- GUIDs: never reuse or regenerate. Any new derived GUID uses a new `DerivedGuids.Of` prefix.
- `CutthroatMath.cs` stays free of game types (the test project compiles it).

## Review Focus

1. **Sneak attack with no toggle on:** must stay ordinary precision sneak damage with no blast cast. Covered by the Task 2 in-game check (step 6a).
2. **Burn can't be paid** (a composite blast at 1st level with 1 burn left): the sneak dice must stay as precision damage, not vanish. Covered by Task 2 step 6d.
3. **Non-qualifying weapon** (rapier, kinetic blade, unarmed) with a sneak attack: no conversion. Covered by step 6e.
4. **Several sneak hits in one full attack with a substance infusion on:** only the first gets the substance effect, and its burn is paid once. Covered by Task 1's `UseSubstance` tests and step 6c.
5. **Extra sneak dice from a feat or another class:** they must be converted too, and a separate sneak damage block must not survive as precision damage beside the blast. Covered by Task 2 step 6g.

---

### Task 1: Cutthroat math

**Files:**
- Modify: `KineticExpansions/Cutthroat/CutthroatMath.cs`
- Test: `KineticExpansions.Tests/CutthroatMathTests.cs`

**Interfaces:**
- Produces: `CutthroatMath.PrecisionDice(int burn, int kineticistLevel) -> int` (new formula, same signature); `CutthroatMath.UseSubstance(bool isAttackOfOpportunity, bool substanceUsedThisAction) -> bool`; `CutthroatMath.PlainCost(int total, int infusionPart) -> int`. Removes `OffHandDice`. Keeps `OffHandProgression` and `OffHandRankStep` (still used by `Acid/AcidInfusions.cs`), `ChargeCost` and `CanCharge`.

- [ ] **Step 1: Rewrite the tests**

In `CutthroatMathTests.cs`, replace `PrecisionDice_OneAndAHalfPerBurnCappedAtLevel` with `PrecisionDice_OnePerBurnCappedAtRogueDice`, using these cases (burn, level, expected): (0,1,0), (1,1,1), (3,1,1), (2,3,2), (5,3,2), (4,8,4), (6,8,4), (9,19,9), (20,20,10), (-1,5,0). Delete `OffHandDice_HalfRoundedDown`. Add:

```csharp
[Theory]
[InlineData(false, false, true)]
[InlineData(false, true, false)]
[InlineData(true, false, false)]
[InlineData(true, true, false)]
public void UseSubstance_FirstNonOpportunityAttackOnly(bool aoo, bool used, bool expected) =>
    Assert.Equal(expected, UseSubstance(aoo, used));

[Theory]
[InlineData(3, 1, 2)]
[InlineData(2, 0, 2)]
[InlineData(1, 2, 0)]
public void PlainCost_DropsInfusionBurn(int total, int infusion, int expected) =>
    Assert.Equal(expected, PlainCost(total, infusion));
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test KineticExpansions.Tests --filter "FullyQualifiedName~CutthroatMathTests"`
Expected: compile failure (`UseSubstance` and `PlainCost` don't exist).

- [ ] **Step 3: Implement the math in `CutthroatMath.cs`**

`PrecisionDice` = min(max(burn, 0), (kineticistLevel + 1) / 2). Delete `OffHandDice`. Add `UseSubstance` (`!isAttackOfOpportunity && !substanceUsedThisAction`) and `PlainCost` (`Math.Max(0, total - infusionPart)`), with doc comments that cite the design.

- [ ] **Step 4: Run the tests to verify they pass**

Run: `mise run test`
Expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add KineticExpansions/Cutthroat/CutthroatMath.cs KineticExpansions.Tests/CutthroatMathTests.cs
git commit -m "Cutthroat sneak dice equal burn, capped at rogue dice"
```

### Task 2: Charged Steel converts sneak dice

**Files:**
- Modify: `KineticExpansions/Cutthroat/ChargedSteel.cs` (`BuildBlast`, `ChargedDamage`)
- Modify: `KineticExpansions/Cutthroat/ChargedSteelStrike.cs` (`ChargedSteelStrike`)

**Interfaces:**
- Consumes: `CutthroatMath.UseSubstance`, `PlainCost`, `ChargeCost`, `CanCharge` (Task 1).
- Produces: `ChargedSteelStrike` with fields `m_Blast` and `m_Damage` (`BlueprintAbilityReference`), implementing `IInitiatorRulebookHandler<RulePrepareDamage>` and `IInitiatorRulebookHandler<RuleAttackWithWeapon>`. The toggle-grant, auto-use clearing (`OnActivate`) and `Skip` logging are kept.

- [ ] **Step 1: Build one charged-damage copy per blast in `ChargedSteel.cs`**

In `BuildBlast`, drop the off-hand copy (the `Cutthroat.ChargedDamageOffHand` GUID and the second `ChargedDamage` call) and pass `m_Damage` (the main copy) to the buff. In `ChargedDamage`, remove the `offHand` parameter and its rank rewrite, and change the copy so that:
- the `ContextRankConfig` with `m_Type == AbilityRankType.DamageDice` is **not** added (the dice count is set per cast);
- every `ContextActionDealDamage` found by `DamageActions` gets `Value.BonusValue = 0` (an int `ContextValue`, `ValueType.Simple`), `IgnoreCritical = true`, and keeps `UseWeaponDamageModifiers = false`;
- `Value.DiceType` stays as the blast's (d6), and `Value.DiceCountValue` stays a `Rank(DamageDice)` value, so metamagic still scales it.

Keep the plain-variant burn (`PlainBlastBurn`) and the `AbilityKineticist` rewrite.

- [ ] **Step 2: Replace the hit handler in `ChargedSteelStrike.cs`**

Remove the `OnEventDidTrigger(RuleAttackWithWeapon)` charging logic and the off-hand selection. Add:
- **Attack-action tracking** (non-serialized fields `object currentAction; bool substanceUsed`). In `OnEventAboutToTrigger(RuleAttackWithWeapon evt)`, compute the key `evt.Reason.Context as AbilityExecutionContext` (Cutthroat infusion attacks such as Fan of Knives set `Reason = Context`). When it's non-null and differs from `currentAction`, or when it's null and `evt.IsFirstAttack`, set `currentAction` to the key (or to `evt`) and set `substanceUsed = false`.
- **`OnEventDidTrigger(RulePrepareDamage evt)`**: get the weapon attack from `evt.ParentRule.Reason.Rule as RuleAttackWithWeapon`, falling back to `evt.ParentRule.AttackRoll?.RuleAttackWithWeapon`. Return silently when there's no weapon attack or no damage with `Sneak == true` in the bundle. Otherwise apply the existing checks in order, each logged with `Skip`: weapon `Qualifies`; attack of opportunity without Opportunist's Edge; kineticist part and known blast. Then:
  1. `bool substance = CutthroatMath.UseSubstance(attack.IsAttackOfOpportunity, substanceUsed)`, where `attack` is the weapon attack found above.
  2. `var data = new AbilityData(m_Damage.Get(), Owner.Descriptor) { ConvertedFrom = substance ? blast.Data : null }`.
  3. Cost: `var burn = AbilityKineticist.CalculateAbilityBurnCost(data)`, `total = burn?.Total ?? 0`. When not `substance`, `total = CutthroatMath.PlainCost(total, infusion part)`, where the infusion part is `InfusionBase + InfusionIncrease` (the same fields `OpportunistsFlowDiscount` reads). Apply `ChargeCost`/`CanCharge` and the paid-this-round buff as today. If it can't be paid, `Skip` and return, leaving the sneak dice as precision damage.
  4. Read `dice` = the **sum** of `Dice.Rolls` over **every** damage chunk with `Sneak == true`. The game's main sneak chunk already includes extra dice that feats and other classes add to the SneakAttack stat, and features such as `AdditionalSneakDamageOnHit` add their own separate chunks. Then remove them all with `ParentRule.DamageBundle.Remove(d => d.Sneak)`. Always cast d6 dice; a changed sneak die size (Knife Master) isn't carried over.
  5. `var cast = new RuleCastSpell(data, evt.Target)`, then `cast.Context[AbilityRankType.DamageDice] = dice`, then `Rulebook.Trigger(cast)`. Afterwards set `cast.Result.Context.AttackRoll = attack.AttackRoll` as today.
  6. If `substance`, set `substanceUsed = true`. Log one line: `charged {n}d6 sneak … (substance yes/no, burn {cost})`.

- [ ] **Step 3: Build**

Run: `mise run build`
Expected: `Build succeeded.`, 0 errors. If `DamageBundle.Remove` or `BaseDamage.Dice` aren't reachable through `ParentRule.DamageBundle`, check the members with `ilspycmd -t Kingmaker.RuleSystem.Rules.Damage.DamageBundle` / `BaseDamage` and adjust.

- [ ] **Step 4: Run the unit tests**

Run: `mise run test`
Expected: all pass.

- [ ] **Step 5: Deploy**

Run: `mise run deploy`
Expected: `Deployed Release build to …`

- [ ] **Step 6: In-game check (human play test; read `Player.log` and `combatLog.txt` afterwards)**

The tester needs a Cutthroat with burn, a light weapon and a flanking ally or a flat-footed target.
a. Toggle off, sneak attack: the combat log shows the weapon damage plus precision sneak dice. No `Charged Steel: … charged` line.
b. Temporal toggle on, 2 burn, sneak attack: the weapon damage has no sneak part. A separate Temporal damage line shows 2d6 with no flat bonus, the Will save rider fires, and the log line says `charged 2d6`.
c. Substance infusion on, full attack with two sneak hits: only the first log line says `substance yes`, and burn rises once.
d. A composite blast at 1st level with only 1 burn allowed per round: `Skip … burn 2 can't be paid`, and the sneak dice stay as precision damage.
e. Rapier sneak attack: no conversion (`Skip … not a light weapon`).
f. Maximize metakinesis on: the converted dice deal the maximum (6 per die).
g. Accomplished Sneak Attacker (or a rogue level) added through Toybox, 2 burn: the log line says `charged 3d6`, and no precision sneak damage remains on the weapon hit.

- [ ] **Step 7: Commit**

```bash
git add KineticExpansions/Cutthroat/ChargedSteel.cs KineticExpansions/Cutthroat/ChargedSteelStrike.cs
git commit -m "Charged Steel turns sneak attack dice into blast damage"
```

### Task 3: Text and spec

**Files:**
- Modify: `KineticExpansions/LocalizedStrings.json`
- Modify: `docs/Archetypes.md` (Kinetic Cutthroat section)

- [ ] **Step 1: Update the game text**

Rewrite these keys to match the design, keeping the existing `{g|Encyclopedia:…}` tag style:
- `Cutthroat.PrecisionOverflow.Description`: sneak dice equal current burn, up to 1 + 1 per two kineticist levels after 1st (as a rogue).
- `Cutthroat.ChargedSteel.Description`: while a blast is active, sneak attack dice with a light weapon (either hand) deal the blast's damage instead of precision damage. Crits don't multiply them. Substance infusions apply once per attack action, and metakinesis applies. Burn is the blast's cost plus metakinesis, once per round. Attacks of opportunity are converted only during Opportunist's Edge.
- `Cutthroat.Archetype.Description`: say the Cutthroat's blasts flow through its sneak attacks.
- Infusion descriptions that say "charged attack" (Feint, Fan of Knives, Shadowstep Strike, Whirling Steel) and `Cutthroat.OpportunistsEdge*`: keep "charged", but make sure nothing promises blast damage on every hit.

- [ ] **Step 2: Update `docs/Archetypes.md`**

In the Kinetic Cutthroat section: replace the Precision Overflow formula with `\min(\text{burn}, \lceil \text{kineticist level} / 2 \rceil)`. Rewrite the Charged Steel bullets to match the design (conversion, not precision, off hand full, substance once per attack action, metakinesis, burn). Update the 0-dice note and the "Changes from the original spec" list (Charged Steel now converts sneak dice instead of adding to every hit, per play-test feedback on 2026-12-01).

- [ ] **Step 3: Build and check the JSON loads**

Run: `mise run build && python3 -c "import json;json.load(open('KineticExpansions/LocalizedStrings.json'))"`
Expected: build succeeds and the JSON parses.

- [ ] **Step 4: Commit**

```bash
git add KineticExpansions/LocalizedStrings.json docs/Archetypes.md
git commit -m "Describe sneak-attack Charged Steel in game text and spec"
```
