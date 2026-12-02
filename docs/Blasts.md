# WotR Kineticist Blasts

Dec 1, 2026 · @Minty

Status: Acid, Noxious (with Ascendant Element (Poison)) and Temporal are built, not yet playtested. Temporal was built as its own element, Time, rather than an air blast (design and decisions: `docs/superpowers/specs/2026-12-01-acid-element-design.md`, `docs/superpowers/specs/2026-12-01-noxious-poison-design.md`, `docs/superpowers/specs/2026-12-01-time-element-design.md`). The remaining archetype amendments are planned.

## Overview

This module adds Acid as a new Kineticist element. It ships inside the Kineticist archetypes mod (same project and DLL), not as a separate mod.

- **Why:** acid is the only energy type kineticists lack among WotR's ten dragon colours. Adding it unlocks black, green and copper for the Draconic Conduit, completing all ten, and gives kineticists more element variety.
- **Contents:** one simple blast, a defense, two element infusions, a basic utility talent and six composite blasts (two only when KEE is installed). It also gives Earth a second simple blast, Noxious, with two composites, and adds a Poison option to Ascendant Element. Air gains a third simple blast, Temporal, with four composites and three utility talents.
- **Optional dependency:** Kineticist Elements Expanded (KEE), for the Void and Wood pairings.

## Acid element kit

Acid has one simple blast, by design; the debuff angle lives in its Corroding infusion instead of a second blast.

| Talent | Type | Burn | Effect |
| --- | --- | --- | --- |
| Acid Blast | Simple blast (energy) | 0 | Acid damage against touch AC, using the standard simple energy blast formula |
| Caustic Hide | Elemental defense | Standard defense burn | Acid resistance that rises with burn invested; melee attackers take acid damage |
| Corroding | Substance infusion | 2 | Fortitude negates; target takes a stacking −2 AC penalty, max −6, for 1 round per kineticist level |
| Acid Pool | Form infusion | 2 | A 10 ft radius hazard zone at blast range for 1 round per 3 kineticist levels; creatures starting their turn inside take half blast dice |
| Basic utility (name TBD) | Basic utility | 0 | Minor or cosmetic, matching the other elements' basic utility talents |

- **Caustic Hide:** model the burn investment on Searing Flesh and Flesh of Stone. Starting values: acid resistance 5, +5 per burn invested; attackers take 1d6 acid per 4 kineticist levels.
- Save DCs use the standard kineticist formula.

### Open questions

- Minimum levels for Corroding and Acid Pool: match the nearest base-game element infusions.
- The basic utility talent's name and effect.
- The element's two bonus class skills.
- Whether acid gets any element-specific utility talents beyond the basic one.

## Composite blasts

All composites cost the standard composite burn and deal standard composite damage for their type. Caustic Blast is acid's signature composite, with a party-wide benefit in the same spirit as Blue Flame piercing spell resistance.

| Elements | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Acid + Acid | Caustic Blast | Energy | Acid | Dissolution (below) |
| Acid + Earth | Sludge Blast | Physical | ½ bludgeoning, ½ acid | Reflex or entangled for 1 round |
| Acid + Water | Corrosive Tide | Physical | ½ bludgeoning, ½ acid | Reflex or pushed 5 ft |
| Acid + Fire | Searing Acid | Energy | ½ fire, ½ acid | None |
| Acid + Air | Acid Storm | Physical | ½ piercing, ½ acid | None |
| Acid + Void (KEE) | Decay Blast | Physical | ½ acid, ½ negative | None |
| Acid + Wood (KEE) | Rot Blast | Physical | ½ bludgeoning, ½ acid | None |

- **Dissolution:** after the hit's damage resolves, the target's resistance to every energy type drops by 5 (by 10 from kineticist level 15) until the end of the caster's next turn. It does not stack with itself. Because it applies after damage, Caustic Blast itself still meets the target's full acid resistance.
- **Aether:** no acid composite, matching tabletop, where aether pairs with almost nothing. Aether's boosts apply to acid blasts under their normal rules.
- Rider saves use the standard kineticist DC.

## Earth: Noxious Blast and poison

Earth gains a second simple blast, Noxious, with two composites, and Ascendant Element gains a Poison option so poison can get through the immunity most WotR enemies have.

### Noxious Blast

- **Element:** earth, chosen at Elemental Focus alongside Earth Blast, as water offers water or cold.
- **Damage:** physical piercing against normal AC, at the simple *energy* blast scale (no +1 per die), so it is weaker than Earth Blast to pay for its rider.
- **Rider (poison):** Fortitude negates. On a failure the target is poisoned for 1 Con damage per round for 3 rounds; one successful save ends it. Reapplying refreshes the duration and does not stack.
- Against poison-immune targets (demons, undead, constructs) the piercing damage still applies; only the rider fails.
- Integrate it everywhere Acid Blast is integrated (infusions, metakinesis, kinetic blade, gather power). Existing earth composites, including Metal Blast, keep requiring Earth Blast.

### Noxious composites

These require the Noxious blast specifically, as Blizzard requires the cold blast.

| Blasts | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Noxious + Air Blast | Miasma Blast | Physical | Piercing | Noxious poison applies to the target and every creature within 5 ft of it, each saving separately |
| Noxious + Acid Blast | Venom Blast | Energy | ½ acid, ½ piercing | Noxious poison, save at −2 |

### Ascendant Element (Poison)

- A new option in the base Ascendant Element mythic selection.
- **Effect:** poison effects the character creates ignore immunity to poison. This covers Noxious, Miasma and Venom riders and any other poison effect sourced from the character (for example KEE's Toxic infusions).
- **Implementation:** WotR implements poison immunity as immunity to the poison descriptor. Patch that immunity check to skip when the effect's caster has this option; confirm the exact component in ILSpy. The patch must not affect other Ascendant Element choices.

## Air: Temporal Blast

Air gains a third simple blast, Temporal: untyped damage with a slow rider. Time is a blast option within the air element, not a separate element, so it needs no new defense, focus entry or class skills.

### Temporal Blast

- **Element:** air, chosen like Air Blast and Electric Blast.
- **Damage:** ranged touch, untyped, at the simple energy blast scale with dice only (no ½ Con bonus). Ignoring resistance is worth about one mythic feat in WotR, so the drawback is kept proportional.
- **Rider:** Will negates; otherwise slowed for 1 round. It does not stack; repeat hits refresh the duration.
- Integrate it everywhere Acid Blast is integrated.

### Time utility talents

Air utility talents that require the Temporal blast.

| Talent | Burn | Effect |
| --- | --- | --- |
| Accelerate | 1 | Haste on yourself for 1 round per kineticist level |
| Rewind | 2 | Immediately regain the HP you lost since the end of your last turn |
| Foresight | 0 (passive) | +2 insight bonus on initiative and on AC against attacks of opportunity |

### Temporal composites

These require the Temporal blast specifically.

| Blasts | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Temporal + Temporal | Paradox Blast | Energy | Untyped, composite dice, no Con bonus | Will or staggered for 1 round (instead of slowed) |
| Temporal + Earth Blast | Erosion Blast | Physical | Bludgeoning | Ignores damage reduction |
| Temporal + Fire Blast | Withering Blast | Energy | ½ fire, ½ untyped | Fortitude or fatigued for 3 rounds |
| Temporal + Void (KEE) | Entropic Blast | Physical | ½ negative, ½ untyped | Ignores energy resistance |

### Open questions

- Minimum levels for Accelerate, Rewind and Foresight.
- Whether Foresight's bonus should scale with level.

## Integration

Acid must behave everywhere like a base-game element, so every list that enumerates elements or blasts needs it added.

- **Element selection:** primary Elemental Focus, Expanded Element at 7 and 15, and any second or third focus selection.
- **Universal infusions and metakinesis:** add Acid Blast and every acid composite to the blast lists of Kinetic Blade, Kinetic Whip, Extended Range and the other universal form and substance infusions, plus Empower, Maximize, Quicken and Composite Specialization.
- **Kinetic blade weapons:** one kinetic blade variant per acid blast, as the base elements have.
- **Gather power:** acid visual effect.

### Other mods

- **KEE:** register Decay Blast and Rot Blast only when KEE's Void and Wood features are found at load time.
- Universal infusions added by other mods (for example Kinetic Duelist) will not list acid automatically; that is out of scope for this module.

## Amendments to the archetypes spec

The archetypes spec is frozen and describes the archetypes as built. These amendments apply on top of it and take precedence where they differ. Most of the new content is picked up by the archetypes' load-time discovery; only the rules below change behaviour.

### Handled by discovery (no archetype code changes)

- **Draconic Conduit:** the Acid element grants Acid Blast (an acid energy blast) at 1st level, so discovery pairs it with black, green and copper dragons. This answers the archetypes spec's open question on acid colours: acid is its own element, not a water-family blast. Every acid composite counts as a bloodline-energy blast for an acid Conduit; Searing Acid also counts for a fire Conduit.
- **Kinetic Cutthroat:** a blast with no blade version gets no Charged Steel toggle, so the blade versions this spec asks for are required, for Acid, Noxious, Temporal and every new composite.
- **Kinetic Chirurgeon:** a composite qualifies if either blast is a healing element, so Corrosive Tide (acid + water) and Rot Blast (acid + wood, KEE) get Restorative versions that heal living creatures. This is intended.

### Rule changes

| Archetype | Amendment |
| --- | --- |
| Kinetic Chirurgeon | Temporal is a healing element. Its Restorative version, **Rewind**, rewinds harm: it heals any creature type (living, undead, construct) but never more than the HP the target lost since the start of the Chirurgeon's previous turn. Composites containing Temporal (Paradox, Erosion, Withering, Entropic) get Rewind versions with the same cap. Rewind works with Metahealing and the healing infusions |
| Kinetic Chirurgeon | An air Chirurgeon may take Temporal or Electric as its first blast; plain air blast needs one of them already |
| Kinetic Chirurgeon | Acid and Noxious are not healing elements; their composites qualify only through a healing partner, as above |
| All | A target saves against a given blast rider (slow, poison, entangle, push, stagger, fatigue) at most once per round from the same source. Without this, a Cutthroat's many charged hits or Whirling Steel give the target several chances per round to be slowed |

### Build gotchas

- **Load order:** the blasts module must register all its blueprints before the archetypes' discovery runs, or discovery will miss them.
- **Conduit pairing on air:** air now grants Temporal, an untyped energy blast, at 1st level. Discovery must ignore untyped energy so air still pairs only with electricity dragons.
- **GUIDs:** new blasts get fixed GUIDs in the constants file. Archetype blueprints derived from them (Charged Steel toggles, Restorative and Rewind versions) take their GUIDs from these, so never regenerate them.

## Implementation notes

Build this in the archetypes mod's project, using the same toolchain, Linux setup and conventions as its spec.

- **Template:** KEE's public source is the reference for adding a whole element (it adds Wood and Void). Follow its patterns for element focus registration, per-infusion blast variants, burn costs and gather power effects.
- **Base-game reference:** Fire is the closest analogue for an energy element with an energy composite (Blue Flame); copy its blueprint structure for Acid Blast and Caustic Blast.
- **Visuals:** reuse existing acid effects and icons (for example Acid Splash and Acid Arrow projectiles) rather than new assets.
- **Order:** build Acid Blast and its integration first, then composites, then the defense and infusions; the Draconic Conduit colour support comes last.
- **GUIDs:** add to the shared constants file; never regenerate.
- **Testing:** unit tests for rules arithmetic (mise run test); then with Toybox, check each acid blast against every universal infusion, check that Dissolution's resistance drop appears in the combat log, and test with and without KEE installed.
