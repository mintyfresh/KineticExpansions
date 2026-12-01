# Acid Element: Design

Dec 1, 2026 · project 1 of 4 from `docs/Blasts.md`

## Intent

Add Acid as a full Kineticist element in the KineticExpansions mod. The main reason is to complete the Draconic Conduit: acid is the only dragon energy kineticists lack, so black, green and copper dragons can't be chosen today. Acid should also stand on its own as another element choice for any kineticist.

`docs/Blasts.md` is the source of truth for the acid kit's rules ("Acid element kit", "Composite blasts", "Integration", and the acid parts of "Amendments to the archetypes spec"). This document records the decisions made on top of it and how it will be built. Where the two differ, this document wins for project 1.

The four projects, in order: **1. Acid (this document)**, 2. Noxious and Ascendant Element (Poison), 3. Temporal and the time talents, 4. the remaining archetype amendments (Rewind, and saving against a rider once per round).

## Goals

- Acid works everywhere a base-game element works: Elemental Focus (primary, second and third), Expanded Element at 7 and 15, Kinetic Knight's element focus, composite blasts, the form and substance infusions in "Infusions per acid blast", metakinesis, Kinetic Blade, Kinetic Sharpshooter's arrow infusions, other archetypes' burn rules, and Gather Power visuals. Kineticist headgear needs nothing: the live headgear features work with any blast.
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

The acid defense, modelled on Searing Flesh and Flesh of Stone. Acid resistance 5, +5 per point of burn invested. Melee attackers take 1d6 acid damage per 4 kineticist levels. Burn invested is capped the same way as Searing Flesh's (my call). Gained at 2nd level from the acid focus, at 4th for Kinetic Knight, as Searing Flesh is. See "Other calls" for how it is built.

### Dissolution (Caustic Blast)

After a Caustic Blast hit's damage resolves, the target's resistance to every energy type drops by 5 (by 10 from kineticist level 15) until the end of the caster's next turn. It doesn't stack with itself. Caustic Blast itself still meets the target's full acid resistance.

- "Every energy type" means every energy resistance the game has, not only the classic five (my call).
- A resistance never drops below 0, and immunities are untouched (my call).

## Approaches

### A. Copy a template element at load (chosen)

Each acid blast is built by copying the matching base-game blast blueprint by blueprint: its blast feature, progression, base ability and every per-infusion variant, its Kinetic Blade weapon pieces and its composite wiring. The copy then gets acid's damage types, riders, names, icons and projectiles.

Each acid blast then joins the game's lists according to its row in "Infusions per acid blast".

- **Why chosen:** acid behaves exactly like a base-game element. Noxious and Temporal reuse the same machinery. It matches how the archetypes already discover content at load.
- **Trade-off:** acid inherits the template's quirks. The load log lists every list touched and every variant built, so this can be checked.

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
| Sludge Blast | Composite physical (½ bludgeoning, ½ acid) | Magma |
| Corrosive Tide | Composite physical (½ bludgeoning, ½ acid) | Charged Water (the only water-partner composite with Spray) |
| Acid Storm | Composite physical (½ piercing, ½ acid) | Blizzard (piercing half, has Cloud and Cyclone) |
| Decay Blast (KEE) | Composite physical (½ acid, ½ negative) | Magma |
| Rot Blast (KEE) | Composite physical (½ bludgeoning, ½ acid) | Magma |

No base-game composite has a rider, so Sludge's entangle (the Entangling infusion's effect buff, 1 round) and Corrosive Tide's push (5 ft) are added inside a Reflex save.

The template gives structure only. Damage types, dice, riders, saves, burn and prerequisites come from `docs/Blasts.md` and this document.

### Infusions per acid blast (decided with the user)

The base game doesn't give a composite the union of its parents' infusions: each composite gets a hand-picked set (Steam has no Burning, Plasma has no Eruption). No rule reproduces those picks, so acid uses an explicit table, modelled on the closest base-game composites.

**Shared set, every acid blast:** Extended Range, Spindle, Wall, Torrent, Kinetic Blade (and so Blade Whirlwind), Exploding Arrows, plus acid's own Corroding and Acid Pool. Grappling works through the Wall variant, as in the base game.

| Acid blast | Gets, besides the shared set | Modelled on |
| --- | --- | --- |
| Acid Blast, Caustic Blast | Nothing more | Fire Blast, Blue Flame |
| Sludge Blast (acid + earth) | Deadly Earth, Entangling, Bowling, Pushing | Magma, Mud |
| Corrosive Tide (acid + water) | Spray, Pushing | Charged Water |
| Searing Acid (acid + fire) | Burning, Eruption | Magma, Plasma |
| Acid Storm (acid + air) | Cloud, Cyclone, Pushing | Blizzard, Sandstorm |
| Decay Blast, Rot Blast (KEE) | Nothing more | KEE gives its own composites none of the partner element's extras |

- Bleeding, Gut-Wrenching and Vampiric are Blood Kineticist infusions (water and blood blasts only), not shared ones, so acid doesn't get them.
- Metakinesis, archetype burn rules, Kinetic Sharpshooter's Cluster, Chain and Armor-Piercing arrows, Blade Whirlwind and Channeler's Rod list every blast, so every acid blast joins them.
- Base-game lists are never changed except to append acid entries.

### Other calls

- **Searing Acid** carries both the fire and acid descriptors, so Fire's Fury and Elemental Focus (Fire) apply to it as they do to Magma and Steam. Every acid blast carries the acid descriptor, so Elemental Focus (Acid) raises its DCs.
- **Caustic Hide** takes its resistance from Flesh of Stone's pattern (acid resistance 5 + 5 × burn invested) and its burn stacking from Searing Flesh's (invest up to 7 burn, cleared on rest). Its retaliation hits any melee attacker, not only natural weapons as Searing Flesh does. Resistances from different sources don't stack in WotR, so it won't add to Resist Energy.
- **Elemental Engine** maps an acid focus to the game's existing acid engine effects.
- **Skilled Kineticist** gives an acid kineticist the same bonus as fire, since both have Lore (Nature) as their element skill.
- **Blast visuals (decided with the user):** acid blasts use green-tinted copies of the water blast's projectiles, Torrent line, Wall and blade glow, so they look like kinetic blasts. If a tint fails, that visual falls back to an existing acid spell asset (Acid Splash, Acid Line, Acid Pit, the Corrosive enchantment).
- **Gather Power visual (decided with the user):** a recoloured copy of the water gather-power effect, tinted acid green at load. If the recolour looks poor in game, acid falls back to reusing the earth or water effect unchanged. Built last.

### Element selection

Acid gets its own entries in every element selection the base elements appear in: primary Elemental Focus, the second and third element selections (Expanded Element), Kinetic Knight's focus, and the composite blast wiring. Taking acid twice unlocks Caustic Blast, as fire twice unlocks Blue Flame.

### Load order and failure isolation

- Acid Blast, Caustic, Searing Acid, Sludge, Corrosive Tide, Acid Storm, Caustic Hide, Corroding and Acid Pool are created in the early configure step.
- Decay and Rot are created in the late step, only when KEE's Void and Wood are found.
- Acid blasts are added to the game's lists in the same early step, so they are in place before every archetype configures and before any archetype's discovery. Decay and Rot join the lists in the late step, before the archetypes' late steps.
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

- **Unit tests** for the pure rules: Caustic Hide's resistance by burn, Corroding's stacking and cap, Dissolution's amount by level and its floor at 0, and the infusion table (each acid blast's infusions match "Infusions per acid blast" exactly).
- **Load log:** acid blasts built, variants per blast, lists touched, and any failures.
- **In game with Toybox:** each acid blast with every infusion it should get and metakinesis; Dissolution's resistance drop in the combat log; Corroding and Acid Pool; Caustic Hide; an acid Conduit with each acid colour; a Cutthroat charging an acid blast; a Chirurgeon healing with Corrosive Tide; with and without KEE.

## Left to the builder

- Icons, chosen from existing acid assets such as Acid Splash and Acid Arrow.
- Code structure, as long as the template-copy machinery can be reused for Noxious and Temporal.
