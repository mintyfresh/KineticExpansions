# Noxious Blast and Poison: Design

Dec 1, 2026 · project 2 of 4 from `docs/Blasts.md`

## Intent

Give Earth a second simple blast, Noxious, that trades raw damage for a poison rider, with two composites (Miasma, Venom), and add a Poison option to Ascendant Element so poison can get past the poison immunity most WotR enemies have. `docs/Blasts.md` ("Earth: Noxious Blast and poison") is the source of truth for the rules; this document records the decisions made on top of it and how it will be built. It reuses the machinery the Acid element built (`docs/superpowers/specs/2026-12-01-acid-element-design.md`).

## Goals

- Earth's blast becomes a choice: Earth Blast or Noxious, at Elemental Focus (primary and Kinetic Knight) and at Expanded Element 7 and 15, as water offers Water or Cold.
- Noxious Blast, integrated everywhere Acid Blast is (infusions, metakinesis, Kinetic Blade, Gather Power), with its poison rider.
- Miasma Blast (Noxious + Air Blast) and Venom Blast (Noxious + Acid Blast).
- Ascendant Element (Poison): poison effects the character creates ignore immunity to poison.
- The archetypes pick these up through the same paths acid uses.

## Non-goals

- Temporal, and the remaining archetype amendments (Rewind, once-per-round rider saves): projects 3 and 4.
- New infusions, defenses or utility talents for Noxious.
- Changing existing earth composites: Metal, Magma, Mud, Sandstorm and Sludge still require Earth Blast.

## Anti-goals

- A pre-built or NPC earth kineticist losing Earth Blast because of the new choice.
- An already-levelled character's earth blast changing.
- The Poison option affecting any other Ascendant Element choice, or letting other sources' poison through.
- Poison getting through immunity to ability damage (undead, constructs): only poison immunity is bypassed.

## Decisions

### Made with the user

- **Earth becomes a choice** (approach A): an earth blast selection, copied from water's (`WaterBlastSelection`, choosing Water or Cold), offers Earth Blast or Noxious. It replaces Earth Blast in the level-1 entries of `ElementalFocusEarth` and `KineticKnightElementalFocusEarth`, and in the level-7 and level-15 entries of `SecondaryElementEarth` and `ThirdElementEarth`.
- **Pre-built and NPC earth kineticists:** at load, every unit blueprint whose level-up picks choose an earth focus gets "Earth Blast" added as its pick for the new selection. The load log lists each unit fixed, and separately any earth kineticist it could not fix, so a miss is visible.
- **Expanded Element (earth)** offers the same choice, so a Noxious-first kineticist can add Earth Blast at 7 or 15. Metal is granted only to a character with Earth Blast.
- **The poison (one shared effect, decided with the user):** Fortitude negates (standard kineticist DC). On a failure the target is poisoned: 1 Con damage per round for 3 rounds; one successful save ends it. Noxious, Miasma and Venom all apply this same poison, so a hit from any of them refreshes it (back to 3 rounds) and it never stacks: a target never takes more than 1 Con a round from it. It uses the game's own poison buff mechanics (`BuffPoisonStatDamage`) with the Poison descriptor, so Neutralize Poison and poison resistance work against it. The game's own poison stacking (half duration added, +2 DC) is not used; refreshing is handled by the mod.
- **Against immune targets** (demons, undead, constructs) Noxious's piercing damage still lands; only the rider fails.
- **Miasma** applies the poison to the target and to every enemy within 5 feet of it, each saving separately. Allies are never poisoned. One Miasma blast gives each creature at most one save against its poison, even when an area form hits several creatures next to each other (my call: until project 4's once-per-round rule, area forms would otherwise force repeated saves).
- **Venom** applies the shared poison with a −2 penalty on the save against being poisoned by that hit only; the per-round saves afterwards are normal.
- **Ascendant Element (Poison)** (approach A): a new option in the base `AscendantElementSelection`. The game's poison immunity is two components carrying the Poison descriptor (`SpellImmunityToSpellDescriptor` and `BuffDescriptorImmunity`, as on `ImmunityToPoison`). Both are patched so that a poison effect whose source has this option is not blocked. Immunity to ability damage (`AddImmunityToAbilityScoreDamage`) is untouched, so undead and constructs still take no Con damage.

### Approaches considered

- **Earth choice, B (not chosen):** leave pre-built units alone and add a Harmony patch so any unresolved earth choice auto-picks Earth Blast. Covers other mods' NPCs, but hooks the game's level-up code for every class.
- **Ascendant poison, B (not chosen):** have an Ascendant character apply a copy of the poison without the Poison descriptor. Needs no patch, but covers only this mod's poisons (the spec asks for any poison the character creates) and breaks Neutralize Poison against it.

## How it is built

### Noxious Blast

- Simple physical blast: piercing against normal AC, at the simple *energy* blast scale (dice plus half Con, no +1 per die).
- Template: Earth Blast (physical, normal AC), with the damage scaling changed to the energy formula and the damage type changed to piercing. Infusions (decided with the user): the forms any element can use (Extended Range, Spindle, Wall, Kinetic Blade, Exploding Arrows; no Torrent, as Earth Blast has none) plus Deadly Earth, read as a patch of poisoned ground whose damage carries the poison. Earth's other own infusions (Fragmentation, Bowling, Entangling, Pushing) are not offered.
- Rider on every hit (including Kinetic Blade and Charged Steel hits, as acid's riders): the poison above.

### Composites

| Blasts | Name | Type | Damage | Rider | Template |
| --- | --- | --- | --- | --- | --- |
| Noxious + Air Blast | Miasma Blast | Physical | Piercing | Poison on the target and every enemy within 5 ft | Sandstorm (earth + air) |
| Noxious + Acid Blast | Venom Blast | Energy (decided with the user) | ½ acid, ½ piercing | Poison, save at −2 | Blue Flame, its fire damage split into an acid half and a piercing half |

- Granted through the game's composite buff, as acid's are: Miasma needs Noxious and Air Blast; Venom needs Noxious and Acid Blast (only when the acid element loaded).
- **Venom is an energy composite** (decided with the user): it targets touch AC with energy composite damage, like Blue Flame and Searing Acid, although one half is piercing. As an acid blast it gets acid's shared infusion set, including Corroding and Acid Pool.
- **Miasma and Venom keep no earth-only infusions** from their templates (my call): they contain Noxious, not Earth Blast, so a Noxious-only kineticist would be offered infusions it can't qualify for. Miasma (Sandstorm template) keeps Cloud and Cyclone from its air side.
- Both cost the standard composite burn.

### Integration

The Noxious blast, its composites, and its foci entries reuse `BlastCloner`, `BlastIntegration.Register`, `FxRecolor` and the infusion catalog unchanged. Noxious's visuals are a green-yellow tint of earth's.

### GUIDs

Fixed GUIDs in `Guids.cs` for the named blueprints (earth blast selection, Noxious feature, progression, base, blade feature, the composites, the poison buff, Ascendant Element (Poison)); derived GUIDs for per-infusion copies, as acid.

## Testing

- **Unit tests** for the pure rules: the poison's damage per round, duration and save-ends rule (as a small state model), Venom's save penalty, and Miasma's target filter (enemies only, within 5 ft).
- **Load log:** earth blast selection installed in each earth focus; pre-built units fixed and any not fixed; Noxious blasts built; Ascendant (Poison) registered.
- **In game:** a new earth kineticist chooses Earth Blast or Noxious; an existing earth save keeps Earth Blast; a pre-built earth companion has Earth Blast; Noxious poisons a living enemy and not a demon until Ascendant (Poison) is taken; undead still take no Con damage; Miasma never poisons allies.

## Left to the builder

- Which units count as pre-built earth kineticists (search unit blueprints' level-up picks and feature lists for the earth foci).
- Noxious's exact infusion set within the rule above, and its icons and tint hue.
- Where the immunity patch hooks, within the two components named above.
