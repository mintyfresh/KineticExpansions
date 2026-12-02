# WotR Kineticist Blasts

Dec 1, 2026 · @Minty · Updated Dec 1, 2026 to match what was built

## Overview

This module adds new kineticist elements and blasts. It ships inside the Kineticist archetypes mod (same project and DLL), not as a separate mod.

| Part | Contents | Status |
| --- | --- | --- |
| Acid element | One simple blast, a defense, two element infusions, a bonus-feat talent and seven composites (two only with KEE) | Built, not yet playtested |
| Noxious | A second earth blast, two composites, and Ascendant Element (Poison) | Built, not yet playtested |
| Time element | One simple blast, a defense, four utility talents, a bonus-feat talent and four composites (one only with KEE) | Built, not yet playtested |
| Archetype amendments | Temporal healing for the Kinetic Chirurgeon; at most one rider save per round | Temporal healing built, not yet playtested; rider saves planned |

- **Why acid:** acid is the only energy type kineticists lack among WotR's ten dragon colours. Adding it unlocks black, green and copper for the Draconic Conduit, completing all ten, and gives kineticists more element variety.
- **Optional dependency:** Kineticist Elements Expanded (KEE), for the Void and Wood pairings.

Each section describes the content as built. Its "Changes from the original spec" list records every point where the build differs from the first version of this document, and why. The detailed decisions are in `docs/superpowers/specs/2026-12-01-acid-element-design.md`, `docs/superpowers/specs/2026-12-01-noxious-poison-design.md` and `docs/superpowers/specs/2026-12-01-time-element-design.md`.

## Acid element kit

Acid is chosen like a base-game element: as a first element, at 7th and 15th level (Expanded Element), or by a Kinetic Knight. Its kineticists are oxykineticists (Greek *oxys*, sharp or sour). Its class skill is Lore (Nature).

| Talent | Type | Level | Burn | Effect |
| --- | --- | --- | --- | --- |
| Acid Blast | Simple blast (energy) | — | 0 | Acid damage against touch AC, using the standard simple energy blast formula |
| Caustic Hide | Elemental defense | 2 (Kinetic Knight 4) | Invested | Acid resistance 5, +5 per burn invested (at most 7 burn, so 40); melee attackers take 1d6 acid per 4 kineticist levels |
| Corroding | Substance infusion | 6 | 2 | Fortitude negates; the target takes a stacking −2 AC penalty, at most −6, for 1 round per kineticist level; each new stack refreshes the duration |
| Acid Pool | Form infusion | 8 | 2 | A 10 ft radius pool at blast range for 1 round per 3 kineticist levels (minimum 1); creatures starting their turn inside take half the blast's dice as acid |
| Kineticist Bonus Feat — Acid | Utility | — | 0 | A bonus feat from Improved and Greater Dirty Trick, Improved and Greater Sunder, and Toughness |

- Save DCs use the standard kineticist formula.
- Acid is not a healing element: it can't be a Kinetic Chirurgeon's first element.
- **Visuals:** green-tinted copies of the water blast's projectiles, Torrent line, Wall and blade glow; Gather Power uses a green-tinted copy of water's effect.

### Changes from the original spec

- **Levels settled:** Corroding at 6 (the base game's burn-2 substances sit at 4 to 6), Acid Pool at 8 (stronger than a one-hit burn-2 form, weaker than Deadly Earth).
- **No basic utility talent:** WotR's basic utility talents are empty placeholders, and fire and air have none.
- **One class skill, Lore (Nature),** as fire and air, instead of two.
- **No acid-specific utility talents.**
- **A bonus-feat talent added,** as every base element has one.
- **Caustic Hide's retaliation** hits any melee attacker, not only natural and unarmed attacks as Searing Flesh does.

## Composite blasts

All composites cost the standard composite burn and deal standard composite damage for their type. Taking acid twice (Expanded Element) grants Caustic Blast.

| Elements | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Acid + Acid | Caustic Blast | Energy | Acid | Dissolution (below) |
| Acid + Earth | Sludge Blast | Physical | ½ bludgeoning, ½ acid | Reflex or entangled for 1 round |
| Acid + Water | Corrosive Tide | Physical | ½ bludgeoning, ½ acid | Reflex or pushed 5 ft |
| Acid + Fire | Searing Acid | Energy | ½ fire, ½ acid | None |
| Acid + Air | Acid Storm | Physical | ½ piercing, ½ acid | None |
| Acid + Void (KEE) | Decay Blast | Physical | ½ acid, ½ negative | None |
| Acid + Wood (KEE) | Rot Blast | Physical | ½ bludgeoning, ½ acid | None |

- **Dissolution:** after the hit's damage resolves, the target's resistance to every energy type drops by 5 (by 10 from kineticist level 15) until the end of the caster's next turn. It never lowers a resistance below 0, never affects immunity, and doesn't stack with itself. Caustic Blast itself still meets the target's full acid resistance.
- **Infusions per acid blast:** every acid blast gets Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Exploding Arrows, Corroding and Acid Pool. Composites also get their partner element's own infusions, hand-picked as the base game picks them for its composites:

| Acid blast | Extra infusions | Modelled on |
| --- | --- | --- |
| Acid Blast, Caustic | None | Fire Blast, Blue Flame |
| Sludge | Deadly Earth, Entangling, Bowling, Pushing | Magma, Mud |
| Corrosive Tide | Spray, Pushing | Charged Water |
| Searing Acid | Burning, Eruption | Magma, Plasma |
| Acid Storm | Cloud, Cyclone, Pushing | Blizzard, Sandstorm |
| Decay, Rot (KEE) | None | KEE's own composites |

- Searing Acid counts as fire too, so Fire's Fury and Elemental Focus (Fire) apply to it, as to Magma and Steam.
- Riders also apply to kinetic blade hits (and so to the Kinetic Cutthroat's Charged Steel).
- **Aether:** no acid composite, matching tabletop. Aether's boosts apply to acid blasts under their normal rules.
- Rider saves use the standard kineticist DC.

### Changes from the original spec

- **Infusion lists are a fixed table,** not "the partner element's infusions": the base game hand-picks each composite's infusions (Steam has no Burning, Plasma has no Eruption), so no rule reproduces them.
- **Bleeding, Gut-Wrenching and Vampiric are not shared infusions;** they belong to the Blood Kineticist only.

## Earth: Noxious Blast and poison

Earth gains a second simple blast, Noxious, with two composites, and Ascendant Element gains a Poison option so poison can get through the immunity most WotR enemies have.

### Noxious Blast

- **Element:** earth. An earth kineticist chooses Earth Blast or Noxious when taking earth (primary focus, Kinetic Knight, and Expanded Element at 7 and 15), as a water kineticist chooses water or cold. Pre-built earth kineticists (the Kineticist pregen and earth NPCs) pick Earth Blast.
- **Damage:** physical piercing against normal AC, at the simple *energy* blast scale (dice plus half Con, no +1 per die), so it is weaker than Earth Blast to pay for its rider.
- **Rider (poison):** Fortitude negates. On a failure the target is poisoned: 1 Con damage per round for 3 rounds; one successful save ends it. It is the game's own poison mechanics with the Poison descriptor, so Neutralize Poison and poison save bonuses work against it. Any Noxious, Miasma or Venom hit resets it to 3 rounds; it never stacks.
- Against poison-immune targets (demons, undead, constructs) the piercing damage still applies; only the rider fails, and an immune creature doesn't roll a save.
- **Infusions:** Extended Range, Spindle, Wall, Kinetic Blade, Exploding Arrows, and Deadly Earth (poisoned ground). No Torrent, as Earth Blast has none.
- Existing earth composites, including Metal Blast, keep requiring Earth Blast. Metal is granted once the character has Earth Blast and has taken earth twice.

### Noxious composites

These require the Noxious blast specifically, as Blizzard requires the cold blast.

| Blasts | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Noxious + Air Blast | Miasma Blast | Physical | Piercing | Noxious poison on the target and every enemy within 5 ft of it, each saving separately, at most once per blast; allies are never poisoned |
| Noxious + Acid Blast | Venom Blast | Energy | ½ acid, ½ piercing | Noxious poison, save at −2 on that hit |

- Miasma's infusions: Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Exploding Arrows, Cloud, Cyclone, Pushing. Venom's: acid's shared set.
- No Noxious blast carries the Poison descriptor (only the poison does), so poison immunity never blocks a blast's damage.

### Ascendant Element (Poison)

- A new option in the base Ascendant Element mythic selection.
- **Effect:** poison effects the character creates ignore immunity to poison. This covers the Noxious, Miasma and Venom riders and any other poison effect sourced from the character. As with the game's other Ascendant Element choices, only that immunity is ignored: an effect that is also, say, a disease is still blocked by disease immunity, and undead and constructs, immune to ability damage, still take no Con damage.

### Changes from the original spec

- **Earth's blast is a choice** at every earth focus, with pre-built earth kineticists fixed to keep Earth Blast; Expanded Element (earth) no longer grants Earth Blast outright (water's doesn't either).
- **Venom is an energy composite** (touch AC), as the original table said.
- **Miasma spares allies and gives one save per creature per blast;** the original allowed every creature nearby and repeated saves.
- **Noxious gets Deadly Earth** among earth's own infusions, read as poisoned ground; the others (Fragmentation, Bowling, Entangling, Pushing) aren't offered.

## Time element

Temporal is its own element, Time, not an air blast. Time is chosen like a base-game element: as a first element, at 7th and 15th level, or by a Kinetic Knight. Its kineticists are chronokineticists. Its class skill is Knowledge (Arcana).

### Temporal Blast

- **Damage:** ranged touch, untyped (the game's direct damage, which ignores resistance, damage reduction and energy immunity), at the simple energy blast scale with dice only (no Con bonus).
- **Rider:** Will negates; otherwise slowed for 1 round. Repeat hits refresh the duration and don't stack.
- **Infusions:** Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Exploding Arrows. Time has no element infusions of its own.

### Defense and talents

| Talent | Type | Level | Burn | Action | Effect |
| --- | --- | --- | --- | --- | --- |
| Temporal Blur | Elemental defense | 2 (Kinetic Knight 4) | Invested | — | Attacks against you have a 10% miss chance, +5% per burn invested (at most 7 burn, so 45%) |
| Foresight | Utility | — | 0 (passive) | — | +2 insight bonus on initiative and +2 bonus to AC against attacks of opportunity |
| Accelerate | Utility | 6 | 1 | Standard | Haste on yourself for 1 round per kineticist level |
| Rewind | Utility | 8 | 2 | Swift, once per round | Regain the HP you lost since the end of your last turn and haven't recovered since |
| Spatial Rewind | Utility | 10 (requires Rewind) | 0 | — | Rewind also returns you to where you stood at the end of your last turn, as a teleport (no attacks of opportunity; the nearest free point if that spot is taken) |
| Kineticist Bonus Feat — Time | Utility | — | 0 | — | A bonus feat from Dodge (then Mobility), Combat Reflexes, Lightning Reflexes and Improved Initiative |

- The utility talents need Temporal Blast (Spatial Rewind needs Rewind) and are taken as normal wild talents, so Foresight can be the first one at 2nd level.
- **Rewind's record** counts HP actually lost, not temporary HP or ability damage. In turn-based combat it covers the time since the end of your last turn; in real time, and for a creature outside a turn-based fight, it covers the time since the last round boundary. It is the same record of recent harm that the Chirurgeon's Temporal healing uses: any healing in that time, from any source, spends it, newest losses first, so lost HP is never restored twice.
- Skilled Kineticist gives a chronokineticist its bonus on Knowledge (Arcana).
- **Visuals:** violet-tinted copies of air's effects.
- Time is a healing element for the Kinetic Chirurgeon (see the amendments) and pairs with no dragon in the Draconic Conduit.

### Temporal composites

These require Temporal Blast. Taking Time twice (Expanded Element, when Time was the first element) grants Paradox.

| Blasts | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Temporal + Temporal | Paradox Blast | Energy | Untyped, composite dice, no Con bonus | Will or staggered for 1 round |
| Temporal + Earth Blast | Erosion Blast | Physical | Bludgeoning | Ignores damage reduction |
| Temporal + Fire Blast | Withering Blast | Energy | ½ fire, ½ untyped | Fortitude or fatigued for 3 rounds |
| Temporal + Void (KEE) | Entropic Blast | Physical | ½ negative, ½ untyped | Ignores energy resistance |

- Erosion needs Earth Blast specifically, not Noxious. Withering counts as fire, as Searing Acid does.
- Composites get their partner element's infusions as acid's do: Erosion earth's (Deadly Earth, Entangling, Bowling, Pushing), Withering fire's (Burning, Eruption).

### Changes from the original spec

- **Time is its own element,** not a third air blast (the user's decision). That adds a focus, Expanded Element, a defense (Temporal Blur), a class skill, a bonus-feat talent and Gather Power visuals, and leaves air unchanged.
- **Talent levels and actions settled:** Foresight a normal wild talent with no level requirement, Accelerate 6th (standard action), Rewind 8th (swift, once per round). Foresight doesn't scale.
- **Spatial Rewind added** (the user's addition).

## Integration

Every new blast behaves like a base-game blast, so every list that enumerates blasts includes it:

- **Element selection:** primary Elemental Focus, Expanded Element at 7 and 15, and Kinetic Knight's focus.
- **Infusions and metakinesis:** the form and substance infusions in each blast's table, Empower, Maximize and Quicken, Kinetic Blade and Blade Whirlwind, Kinetic Sharpshooter's arrow infusions, Channeler's Rod, and other archetypes' burn rules.
- **Kinetic blade weapons:** one per blast, as the base elements have.
- **Gather Power, Elemental Engine and Skilled Kineticist** entries for each new element.

### Other mods

- **KEE:** Decay, Rot and Entropic exist only when KEE's Void and Wood features are found at load time.
- Infusions added by other mods (for example Kinetic Duelist or DarkCodex) don't list the new blasts.

## Amendments to the archetypes spec

These amendments apply on top of `docs/Archetypes.md` and take precedence where they differ.

### Handled by discovery (built)

- **Draconic Conduit:** the Acid element pairs with black, green and copper dragons. Every acid composite counts as a bloodline-energy blast for an acid Conduit; Searing Acid also counts for a fire Conduit. Time deals no energy damage, so it pairs with no dragon.
- **Kinetic Cutthroat:** every new blast has a blade version, so each gets a Charged Steel toggle.
- **Kinetic Chirurgeon:** a composite qualifies if either blast is a healing element, so Corrosive Tide (acid + water) and Rot (acid + wood, KEE) have Restorative versions that heal living creatures. Acid can't be a Chirurgeon's first element; Noxious is an earth blast, and earth can't be either.

### Temporal healing (built)

Time is a healing element for the Kinetic Chirurgeon, and can be its first element. Temporal Blast, Paradox, Erosion, Withering and (with KEE) Entropic gain Restorative versions, named like the others (Restorative Temporal Blast, and so on).

- **Rewinds harm:** it heals any creature type (living, undead, construct), but never more than the HP the target lost since the start of the Chirurgeon's previous turn (in real time, since the start of the previous round). The window never reaches back more than three rounds.
- **The record is spent:** every creature keeps a short record of the HP it lost recently. Any healing, from any source, spends that record, newest losses first, and a Temporal heal can only restore what is left of it. So a second Temporal heal, or one after a Cure spell, can't reach older damage. The Rewind talent uses the same record.
- Only real HP counts, not temporary HP or ability damage.
- **With the Chirurgeon's other features:** Empower and Maximize apply to the roll before the cap. Mending Wave caps each ally by its own record. Lingering Mend spends its whole capped amount when cast, and its later healing doesn't spend it again. Bolstering's temporary HP is half the capped amount. Warding, Purging Flow, the Restorative infusion, Second Breath (uncapped), Healing Buffer and Metahealing work as for every element.
- The air rule is unchanged: plain air blast still needs electric blast first. Time is its own element, so it doesn't affect it.
- Design: `docs/superpowers/specs/2026-12-02-temporal-healing-design.md`.

#### Changes from the original spec

- **Named Restorative Temporal Blast,** not Rewind, which is now a Time utility talent.
- **Time is a first element in its own right,** not an air blast an air Chirurgeon takes first.
- **Healing spends the record,** and outside healing does too, so Temporal healing only ever undoes recent harm.

### Rule changes (planned)

| Archetype | Amendment |
| --- | --- |
| All | A target saves against a given blast rider (slow, poison, entangle, push, stagger, fatigue) at most once per round from the same source. Without this, a Cutthroat's many charged hits or Whirling Steel give the target several chances per round to be slowed |

## Implementation notes

Built in the archetypes mod's project, using the same toolchain, Linux setup and conventions as its spec.

- **Approach:** each new blast is copied at load from a base-game template blast (Fire Blast, Blue Flame, Earth Blast, Magma, Charged Water, Blizzard, Sandstorm) blueprint by blueprint, keeping only the infusion versions its table allows, then rewritten (damage, descriptor, visuals, text). Element pieces (focus, Expanded Element, defense, bonus-feat talent) are copies of fire's or Searing Flesh's.
- **Visuals:** tinted copies of base-game effects, made at load (water's for acid, earth's for Noxious, air's for Time); a copy whose tint fails keeps the original colours.
- **GUIDs:** named blueprints have fixed GUIDs in the shared constants file; per-infusion copies have GUIDs derived from their template and blast, stable across loads. Never regenerate either.
- **Failure isolation:** a blast that fails to build is logged and skipped; an element becomes selectable only once everything it needs has built.
- **Testing:** unit tests for rules arithmetic and infusion tables (`mise run test`); then with Toybox, each blast against its infusions, each rider, Dissolution in the combat log, Rewind across a save and load, and with and without KEE installed.
