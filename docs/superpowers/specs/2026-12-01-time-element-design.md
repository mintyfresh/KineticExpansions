# Time Element and Temporal Blast: Design

Dec 1, 2026 · project 3 of 4 from `docs/Blasts.md`

## Intent

Add Temporal Blast, an untyped blast with a slow rider, its three time utility talents and four composites. `docs/Blasts.md` ("Air: Temporal Blast") put Temporal inside air; **the user decided Temporal is its own element, Time**, instead. This document records that change and everything an element needs that the spec didn't cover. `docs/Blasts.md` remains the source for the blast, talents and composites' rules; where this document differs (the element), it wins. It reuses the acid machinery (`docs/superpowers/specs/2026-12-01-acid-element-design.md`; code in `KineticExpansions/Blasts`, `KineticExpansions/Acid`).

## Goals

- Time works like a base-game element: primary Elemental Focus, Expanded Element at 7 and 15, Kinetic Knight's focus, composites, every list acid joins.
- Temporal Blast, Paradox, Erosion, Withering, and Entropic (KEE only).
- The time utility talents Accelerate, Rewind and Foresight.
- The element's own pieces: defense (Temporal Blur), class skill, bonus-feat talent, gather-power visual.

## Non-goals

- The Chirurgeon's Rewind restorative blasts and the once-per-round rider saves (project 4). The Chirurgeon simply treats Time like any non-healing element here: it cannot be a Chirurgeon's first element.
- Air is not changed: its blast choice, Expanded Element and composites stay as in the base game.

## Anti-goals

- Time changing anything about air or any base element.
- Untyped damage being blocked by energy resistance or immunity (that is its point), or Temporal's untyped energy making Time pair with a dragon in the Conduit.

## Decisions

### Made with the user

- **Time is its own element** (not an air blast). Its kineticists are chronokineticists.
- **Class skill:** Knowledge (Arcana).
- **Defense, Temporal Blur** (2nd level; 4th for Kinetic Knight, as Searing Flesh): attacks against the kineticist have a 10% miss chance, +5% per point of burn invested, at most 45% (7 burn invested, Searing Flesh's cap).
- **Talent levels:** Foresight has no level requirement (a normal wild talent, so it can be the first wild talent at 2nd level), Accelerate 6th, Rewind 8th. All three need Temporal Blast.
- **Actions:** Accelerate is a standard action. Rewind is a swift action, usable once per round, and using it clears the record of HP lost, so a second use before the turn ends heals nothing.
- **Bonus-feat talent (Kineticist Bonus Feat — Time):** Improved Initiative, Combat Reflexes, Dodge, Mobility, Lightning Reflexes, in acid's upgrade-swapping shape where the list has prerequisite chains (Dodge → Mobility).
- **Visuals:** tinted copies of air's effects in violet.
- **Expanded Element (Time)** at 7 and 15 grants Paradox when Time was the first element, as fire twice grants Blue Flame.
- **Approach:** the acid machinery (template copy at load); building by hand and making Time an air variant are ruled out.

### From `docs/Blasts.md`, kept

- **Temporal Blast:** simple energy blast, ranged touch, untyped damage at the simple energy scale with dice only (no ½ Con). Rider: Will negates, otherwise slowed for 1 round; repeat hits refresh the duration and don't stack.
- **Accelerate** (burn 1, standard action): haste on yourself for 1 round per kineticist level.
- **Rewind** (burn 2, swift action, once per round): regain the HP you lost since the end of your last turn; the record then resets.
- **Spatial Rewind** (added by the user; 10th level, requires Rewind, no extra burn): upgrades Rewind so it also returns you to where you stood at the end of your previous turn, as a teleport (no attacks of opportunity; nearest free point if that spot is blocked). In real time the position is the one at the last round boundary.
- **Foresight** (0 burn, passive): +2 insight bonus on initiative and on AC against attacks of opportunity. It does not scale (the spec's open question, settled at no scaling).
- **Composites** (standard composite burn and damage for their type; they require Temporal Blast):

| Blasts | Name | Type | Damage | Rider |
| --- | --- | --- | --- | --- |
| Temporal + Temporal | Paradox Blast | Energy | Untyped, composite dice, no Con | Will or staggered for 1 round (instead of slowed) |
| Temporal + Earth Blast | Erosion Blast | Physical | Bludgeoning | Ignores damage reduction |
| Temporal + Fire Blast | Withering Blast | Energy | ½ fire, ½ untyped | Fortitude or fatigued for 3 rounds |
| Temporal + Void (KEE) | Entropic Blast | Physical | ½ negative, ½ untyped | Ignores energy resistance |

## How it is built

- **Untyped damage** is the game's `Direct` damage type, which ignores resistance, damage reduction and energy immunity.
- **Templates:** Temporal from Fire Blast (energy, touch AC), its damage rewritten to direct with no bonus; Paradox and Withering from Blue Flame (Withering split half fire, half direct); Erosion and Entropic from Magma (Erosion both halves bludgeoning with damage reduction ignored; Entropic half negative energy, half direct, with energy resistance ignored on its negative half).
- **Element pieces** copied from fire's: focus, Kinetic Knight focus, blast progression, class skills, Expanded Element (7 and 15), Gather Power and Elemental Engine entries (Elemental Engine maps to fire's effects). Skilled Kineticist gets a new Time buff giving its bonus on Knowledge (Arcana), Time's element skill (my call; acid reused fire's only because both use Lore (Nature)).
- **Chirurgeon:** Time joins its list of elements that can't be a first element, as acid did. **Conduit:** its discovery already counts only energy damage, so Time pairs with no dragon without new code.
- **Infusions:** Temporal and Paradox get the forms any element can use (Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Exploding Arrows); composites get their partner's extras as acid's table did (Erosion: earth's Deadly Earth, Entangling, Bowling, Pushing; Withering: fire's Burning, Eruption; Entropic: none, as KEE composites). Time has no element infusions of its own.
- **Temporal Blur:** Searing Flesh's five-blueprint pattern; the effect gives a concealment-style miss chance scaling with the effect's rank.
- **Rewind** tracks HP lost on the kineticist since the end of its last turn (a small per-unit record reset at each turn end) and heals that amount.
- **Conduit:** its element discovery must ignore untyped (direct) energy, so Time pairs with no dragon.
- **GUIDs:** fixed in `Guids.cs` for named blueprints, derived for per-infusion copies, as acid.

## Testing

- **Unit tests:** Temporal Blur's miss chance by burn (10, 15 … 45, capped), the infusion table, Rewind's HP-lost accounting (damage since turn end, reset at turn end, never negative), and Foresight's fixed bonus.
- **In game:** Time selectable as first element, at 7/15 and for Kinetic Knight; Temporal deals untyped damage that resistance doesn't reduce; slow, stagger and fatigue riders; Erosion ignores DR; Accelerate hastes; Rewind restores this round's lost HP; Foresight's bonuses; the Conduit can't pick Time; with and without KEE.

## Left to the builder

- Icons, the violet hue, and the exact miss-chance component.
- How Rewind's record is stored, within the turn-end reset rule.
