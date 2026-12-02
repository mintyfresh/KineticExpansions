# Cutthroat rework: sneak attacks carry the blast

## Why

Play testing found the Kinetic Cutthroat overpowered, with a vague class fantasy. It added blast damage to
every light-weapon hit and also had 1.5 × burn sneak dice. The rework makes the Cutthroat a sneak attacker
whose kinetic power shows up through its sneak attacks, not as a rider on every hit.

## What changes

**Precision Overflow.** Sneak attack dice = current burn (was 1.5 × burn). The cap is what a rogue of the
Cutthroat's kineticist level would have: ⌈kineticist level ÷ 2⌉, so 1d6 at 1st, 2d6 at 3rd and 10d6 at 19th
(was kineticist level).

**Charged Steel.** While a blast toggle is on, every sneak attack die deals the active blast's damage instead
of weapon-typed precision damage. Hits without a sneak attack get nothing extra. With no toggle on, sneak
attack is ordinary precision damage.

- The converted dice are blast damage, **not precision**. Critical hits don't multiply them, and
  precision-only effects don't apply to them. Creatures immune to sneak attack still take none, because no
  sneak attack happens.
- **Extra sneak dice** from feats and other classes apply, and they're converted too. The rogue-level cap
  limits only Precision Overflow's own dice. This covers dice added to the sneak attack stat (such as
  Accomplished Sneak Attacker or rogue levels) and separate sneak damage blocks added by other features.
  Flat per-die sneak bonuses aren't dice and are dropped, like the blast's flat bonus.
- **Off hand:** full sneak dice, converted the same way. The half-dice off-hand copy goes away.
- **Substance infusions** apply to the first charged sneak attack of each attack action, meaning once per
  full attack and once for a single attack or a charge.
- **Metakinesis** works with the converted dice: an active Empower or Maximize toggle applies to them, and so
  does any blast metamagic another mod adds (for example a Heighten that raises rider DCs). The game already
  applies metakinesis to the charged-damage ability, because that ability counts as part of its blast. The
  build must keep that working, with the dice count set from sneak dice in a way metamagic still scales.
  Quicken has no effect, because a charged hit isn't an action.
- Kept as they are: one toggle per known blast (with the toggle-grant, auto-use and naming fixes),
  light weapons only, attacks of opportunity charged only during Opportunist's Edge, spell resistance and
  blast riders such as Temporal's Will save.

## Approaches

- **A. Retype the sneak dice in place**, inside the weapon's damage roll. One damage line per hit, but the
  blast's own effects (riders, spell resistance, substance infusions, burn) would have to be rebuilt by
  hand, and other mods' blasts would get none of them.
- **B. Strip the sneak dice from the weapon hit and cast the blast's Charged Steel damage ability with that
  many dice.** Reuses the cast-on-hit machinery the play test confirmed, so riders, spell resistance,
  substance infusions, burn and other mods' blasts keep working. The combat log shows weapon damage and
  blast damage as two lines.

**Chosen: B** ("B is fine for now").

## Claude's calls (not discussed; correct any)

- The dice count comes only from burn and the cap. A composite blast changes the damage type but doesn't
  double the dice.
- The blast's flat damage bonus (half the kineticist's main stat) isn't added to the converted dice.
- Burn: simple blasts cost 0 and composites cost their 2 burn, paid once per round on the first charged
  sneak attack. That's the current once-per-round rule, now applied to sneak attacks only. Substance
  infusion burn is paid when the substance version is cast. Metakinesis burn is part of that same
  once-per-round payment, so a Maximize toggle maximizes every charged sneak attack that round for one
  payment, as composite burn works today.
- "Attack action" for the substance rule: a full attack, a single attack, a charge, or one of the
  Cutthroat's infusion attacks. A charged attack of opportunity during Opportunist's Edge uses the plain
  version.
- The removed sneak dice are counted after the game's own sneak attack modifiers (such as Knife Master's die
  size), so other features that change sneak dice keep working. Whether a changed die size carries over to
  the blast dice is left to the builder.
- The prerequisite rule stays as it is: prerequisites that ask for sneak attack dice count the Cutthroat's
  kineticist level as its dice.

## Left to the builder

- Hooking the point where the game adds sneak dice (`RulePrepareDamage`), removing them from the weapon
  damage and casting the charged-damage ability sized by those dice, without double counting.
- Building the plain (no substance infusion) charged-damage version and choosing which version to cast.
- Updating `docs/Archetypes.md` (Charged Steel, Precision Overflow, the Opportunist's Flow note on 0 dice,
  the infusion table's "charged attack" wording) and the in-game descriptions to match.
- Updating `CutthroatMath` and its tests: the new dice formula; the off-hand and old cost helpers removed or
  adjusted.
