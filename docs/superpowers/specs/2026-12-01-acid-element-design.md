# Acid Element: Design

Dec 1, 2026 · project 1 of 4 from `docs/Blasts.md`

## Intent

Add Acid as a full Kineticist element in the KineticExpansions mod. The main reason is to complete the Draconic Conduit: acid is the only dragon energy kineticists lack, so black, green and copper dragons can't be chosen today. Acid should also stand on its own as another element choice for any kineticist.

`docs/Blasts.md` is the source of truth for the acid kit's rules ("Acid element kit", "Composite blasts", "Integration", and the acid parts of "Amendments to the archetypes spec"). This document records the decisions made on top of it and how it will be built. Where the two differ, this document wins for project 1.

The four projects, in order: **1. Acid (this document)**, 2. Noxious and Ascendant Element (Poison), 3. Temporal and the time talents, 4. the remaining archetype amendments (Rewind, and saving against a rider once per round).

## Goals

- Acid works everywhere a base-game element works: Elemental Focus (primary, second and third), Expanded Element at 7 and 15, Kinetic Knight's element focus, composite blasts, every form and substance infusion its elements allow (see "Element membership"), metakinesis, Kinetic Blade, Kinetic Sharpshooter's arrow infusions, other archetypes' burn rules, kineticist headgear, and Gather Power visuals.
- The full acid kit from `docs/Blasts.md`: Acid Blast, Caustic Hide, Corroding, Acid Pool, and the seven composites (Caustic, Sludge, Corrosive Tide, Searing Acid, Acid Storm, and with KEE Decay and Rot).
- The Draconic Conduit can pair acid with black, green and copper dragons.
- The other archetypes pick acid up: the Cutthroat gets Charged Steel for every acid blast through its discovery, and the Chirurgeon gets Restorative versions of Corrosive Tide and Rot.
- Machinery that projects 2 and 3 (Noxious, Temporal) reuse to add their blasts.

## Non-goals

- Noxious, Temporal, Ascendant Element (Poison), Rewind and the once-per-round rider saves (projects 2 to 4).
- Acid versions of other mods' universal infusions (for example Kinetic Duelist or DarkCodex), as `docs/Blasts.md` already rules out.
- Enemy AI that uses acid blasts.
- New art. Visuals reuse existing acid effects and icons.

## Anti-goals

These would make the build a failure even if acid works:

- Acid appearing in an element-specific list, for example Burning Infusion (fire only) or Fire's Fury.
- Saves breaking: any acid blueprint whose GUID changes between loads.
- Any change to how the existing elements behave.
- An acid failure at load taking down the three archetypes, or one bad acid blast taking down the others.

## Decisions

### Made with the user

- **Order:** four separate projects, Acid first.
- **Corroding** is a 6th-level infusion. The base game's other burn-2 substance infusions sit at 4 to 6 (Entangling 4, Foxfire and Synaptic 6), and a −6 AC debuff lasting minutes is at the strong end.
- **Acid Pool** is an 8th-level infusion. Torrent and Eruption are burn-2 forms at 6, but hit once; a pool that keeps damaging is closer to Deadly Earth (12th, burn 4) at half strength.
- **Class skill:** Lore (Nature) only, as fire and air.
- **No basic utility talent.** WotR's Basic Geokinesis and Basic Hydrokinesis are empty placeholders, and fire and air have none.
- **No acid-specific utility talents** in this project.
- **"Everywhere"** covers every kineticist list in the base game: form and substance infusions, metakinesis, Kinetic Blade, Kinetic Sharpshooter's arrow infusions, other archetypes' burn rules, Kinetic Knight's element focus and kineticist headgear. It excludes enemy AI and other mods' infusions.
- **Approach A (below)**: acid is built by copying a template element's blueprints at load.

### Corroding and Acid Pool

Both are acid-element infusions, available only with acid blasts (as Burning Infusion is only for fire).

- **Corroding:** substance, 6th level, burn 2. Fortitude negates (standard kineticist DC). On a failure the target takes −2 AC, stacking to −6, for 1 round per kineticist level.
- **Acid Pool:** form, 8th level, burn 2. A 10 ft radius zone at blast range lasting 1 round per 3 kineticist levels. A creature starting its turn inside takes half the blast's dice as acid damage.

### Caustic Hide

The acid defense, modelled on Searing Flesh and Flesh of Stone. Acid resistance 5, +5 per point of burn invested. Melee attackers take 1d6 acid damage per 4 kineticist levels. Burn invested is capped the same way as Searing Flesh's (my call).

### Dissolution (Caustic Blast)

After a Caustic Blast hit's damage resolves, the target's resistance to every energy type drops by 5 (by 10 from kineticist level 15) until the end of the caster's next turn. It doesn't stack with itself. Caustic Blast itself still meets the target's full acid resistance.

- "Every energy type" means every energy resistance the game has, not only the classic five (my call).
- A resistance never drops below 0, and immunities are untouched (my call).

## Approaches

### A. Copy a template element at load (chosen)

Each acid blast is built by copying the matching base-game blast blueprint by blueprint: its blast feature, progression, base ability and every per-infusion variant, its Kinetic Blade weapon pieces and its composite wiring. The copy then gets acid's damage types, riders, names, icons and projectiles.

Each acid blast then joins the game's lists according to the elements it belongs to, the way base-game composites do (see "Element membership").

- **Why chosen:** acid behaves exactly like a base-game element, including any infusion a future patch adds. Noxious and Temporal reuse the same machinery. It matches how the archetypes already discover content at load.
- **Trade-off:** acid inherits the template's quirks, and a wrong list match could put acid somewhere odd. The load log lists every list touched and every variant built, so this can be checked.

### B. Build each piece by hand (not chosen)

Code builds each infusion's acid variant explicitly, as KEE does, and patches a hand-kept list of lists. Every blueprint is spelled out, but it is several times the code, misses anything not on the list, and has to be written again for Noxious and Temporal.

### Ruled out

Building on KEE's element framework: KEE is an optional dependency, so acid can't require it.

## How it is built

### Templates

| Acid blast | Type | Template (by structure) |
| --- | --- | --- |
| Acid Blast | Simple energy | Fire Blast |
| Caustic Blast | Composite energy (acid + acid) | Blue Flame |
| Searing Acid | Composite energy (fire + acid) | Blue Flame, with half its damage fire |
| Sludge, Corrosive Tide, Acid Storm, Decay, Rot | Composite physical | The closest base-game physical composite (see "Left to the builder") |

The template gives structure only. Damage types, dice, riders, saves, burn and prerequisites come from `docs/Blasts.md` and this document.

### Element membership (decided with the user)

Acid follows the base game's rule for which infusions a blast gets: a composite gets the element infusions of both its parent elements, as Magma gets fire's Eruption and earth's Deadly Earth, and Burning Infusion covers Magma and Plasma.

| Acid blast | Belongs to |
| --- | --- |
| Acid Blast, Caustic Blast | Acid |
| Sludge Blast | Acid, earth |
| Corrosive Tide | Acid, water |
| Searing Acid | Acid, fire |
| Acid Storm | Acid, air |
| Decay Blast (KEE) | Acid, void |
| Rot Blast (KEE) | Acid, wood |

- **Every acid blast** gets the infusions any element can use (for example Extended Range, Spindle, Wall, Torrent, Kinetic Blade, Bleeding, Grappling, Gut-Wrenching, Vampiric), plus acid's own Corroding and Acid Pool.
- **A composite also gets its partner element's infusions:** Sludge gets earth's (Deadly Earth, Entangling, Bowling and so on), Corrosive Tide gets water's (Spray, Pushing), Searing Acid gets fire's (Burning, Dazzling, Flash, Eruption, Fan of Flames and so on), Acid Storm gets air's (Cloud, Cyclone), and Decay and Rot get void's and wood's.
- **Plain Acid Blast and Caustic get no other element's infusions.** A variant the template has only because of its own element (Fire Blast's Fan of Flames, Eruption, Detonation) is not copied to Acid Blast.
- **Metakinesis, archetype burn rules, Kinetic Sharpshooter's arrow infusions and headgear** list every blast, so every acid blast joins them.

How an infusion's element membership is read (from its prerequisites and blast lists) is left to the builder, but the result must match the base game: for any base-game blast, the rule must give exactly the infusions that blast has today. Every list touched is logged, so it can be checked against this.

### Element selection

Acid gets its own entries in every element selection the base elements appear in: primary Elemental Focus, the second and third element selections (Expanded Element), Kinetic Knight's focus, and the composite blast wiring. Taking acid twice unlocks Caustic Blast, as fire twice unlocks Blue Flame.

### Load order and failure isolation

- Acid Blast, Caustic, Searing Acid, Sludge, Corrosive Tide, Acid Storm, Caustic Hide, Corroding and Acid Pool are created in the early configure step.
- Decay and Rot are created in the late step, only when KEE's Void and Wood are found.
- Adding acid blasts to the game's lists runs in the late step, before every archetype's discovery, so the archetypes see the finished acid blasts.
- Each acid blast is built separately: one that fails is logged and skipped, and the others still load. A failure in acid never stops the archetypes from configuring.

### GUIDs

- Named acid blueprints (each blast's feature, progression and base ability, Caustic Hide, Corroding, Acid Pool, the element focus entries) get fixed GUIDs in `Guids.cs`.
- Blueprints copied per infusion get GUIDs derived from the acid blast and the template blueprint they were copied from, using the existing `DerivedGuids.Of`, so they are the same on every load.

### Text

All names and descriptions follow the base game's wording and formatting exactly, deriving each variant's name the way the base game names that variant for fire.

### Archetype effects

- **Draconic Conduit:** the existing discovery pairs acid with black, green and copper dragons, since the Acid element grants an acid energy blast at 1st level. Every acid composite is a bloodline-energy blast for an acid Conduit; Searing Acid also counts for a fire Conduit.
- **Kinetic Cutthroat:** every acid blast must have a blade-damage variant so Charged Steel finds it.
- **Kinetic Chirurgeon:** Corrosive Tide (acid + water) and Rot (acid + wood, KEE) get Restorative versions, healing living creatures. The Chirurgeon's Restorative blasts are a fixed list, not discovered, so both need entries added (Rot only with KEE). Acid is not a healing element, so it gets the same "can't be a Chirurgeon's first element" rule as fire and earth.

## Testing

- **Unit tests** for the pure rules: Caustic Hide's resistance by burn, Corroding's stacking and cap, Dissolution's amount by level and its floor at 0, and the membership rule (given a blast's elements and an infusion's elements, does the blast get it), including a check that it reproduces the base game's blast/infusion pairs.
- **Load log:** acid blasts built, variants per blast, lists touched, and any failures.
- **In game with Toybox:** each acid blast with every infusion it should get and metakinesis; Dissolution's resistance drop in the combat log; Corroding and Acid Pool; Caustic Hide; an acid Conduit with each acid colour; a Cutthroat charging an acid blast; a Chirurgeon healing with Corrosive Tide; with and without KEE.

## Left to the builder

- The template for each physical composite. Prefer the base-game composite whose rider and shape is closest (for example one that already entangles or pushes).
- Projectiles and icons, chosen from existing acid assets such as Acid Splash and Acid Arrow.
- Code structure, as long as the template-copy machinery can be reused for Noxious and Temporal.
