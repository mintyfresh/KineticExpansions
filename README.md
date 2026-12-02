# Kinetic Expansions

A Unity Mod Manager mod for Pathfinder: Wrath of the Righteous that adds three Kineticist archetypes, each with its own infusions, new Acid and Time elements, and a new earth blast, Noxious.

Everything is complete but has not been playtested yet.

## Archetypes

### Kinetic Cutthroat

A light-weapon striker that channels its blasts through blades held in both hands.

- **Charged Steel:** sneak attacks with light weapons deal their sneak dice as the active blast's damage, with its damage type and riders, instead of precision damage. Every sneak die converts, in either hand, including dice from feats and other classes.
- **Precision Overflow:** sneak attack dice equal your current burn, up to what a rogue of your kineticist level would have.
- **Opportunist's Flow:** your first sneak attack each round gathers power, lowering the next burn you pay.
- **Rogue talents** in place of half the utility wild talents. Cutthroats qualify for feats, talents and mythic options that require sneak attack.
- **Weapons:** proficiency with daggers, kukris, short swords and starknives, plus Weapon Finesse.
- **Infusions:** Feint (a bonus infusion at 1st level), Fan of Knives, Shadowstep Strike, Opportunist's Edge, Whirling Steel and Death by a Thousand Cuts. Kinetic Blade, Extended Range and the infusions built on them aren't available.
- **Kinetic Misdirection:** a feat that adds your current burn to Persuasion checks, including feints (burn + 2 with 10 ranks in Persuasion).

### Kinetic Chirurgeon

A healer whose water, cold, electric and time blasts gain ally-only restorative versions.

- **Restorative Blast:** water and cold heal the living. Electric heals undead and constructs, so a Lich party can be healed too. Time heals anyone, but only rewinds harm: never more than the target lost since the start of your previous turn, and no damage that other healing has already restored.
- **Metahealing:** empower, maximize and quicken restorative blasts, in place of metakinesis.
- **Healing Buffer:** a pool of burn that pays only for healing, shown beside the burn counter.
- **Infusions:** Lifeline, Mending Wave, Lingering Mend, Purging Flow, Second Breath, Bolstering, Warding and Restorative.
- With Kineticist Elements Expanded installed, wood and positive blasts heal as well.

### Draconic Conduit

A Charisma-based blaster with draconic blood that awakens as it accepts burn.

- **Draconic bloodline:** choose a dragon that breathes the same energy as your first element.
- **Bloodline tiers:** Scales, Wyrmfire and Ascendance switch on as burn rises, each with a benefit and a cost.
- **Ascendance:** at maximum burn you grow wings, radiate frightful presence and can push burn past your maximum, but your blood burns you each turn.
- **Spellcasting:** a small Charisma-based spellbook of draconic bloodline spells and alchemist picks. Draconic Release sheds burn as you cast.
- **Infusions:** Sorcerous Surge, Breath Burst, Frightful Blast and Wyrm's Mantle.

Fire, air, water and acid can be the first element.

## Elements

### Acid

A new element for any kineticist, chosen like the base game's elements: as a first element, at 7th and 15th level, or by a Kinetic Knight.

- **Acid Blast:** a simple energy blast that deals acid damage.
- **Composite blasts:** Caustic (acid twice) strips the target's energy resistances after it hits. Sludge (with earth) entangles, Corrosive Tide (with water) pushes, plus Searing Acid (with fire) and Acid Storm (with air). With Kineticist Elements Expanded installed, Decay (with void) and Rot (with wood).
- **Caustic Hide:** acid resistance that grows with the burn you invest, and acid damage to anyone who hits you in melee.
- **Infusions:** Corroding stacks an AC penalty on the target; Acid Pool leaves a pool that burns creatures standing in it. Acid blasts also work with the base game's infusions, metakinesis and Kinetic Blade.
- **Bonus feat:** Kineticist Bonus Feat — Acid offers Improved and Greater Dirty Trick, Improved and Greater Sunder, and Toughness.
- **Archetypes:** a Draconic Conduit can pair acid with black, green and copper dragons. A Kinetic Cutthroat can charge its blades with acid, and a Kinetic Chirurgeon gains restorative versions of Corrosive Tide and Rot.

### Noxious

Earth's second simple blast. An earth kineticist chooses Earth Blast or Noxious when taking earth, and can take the other by choosing earth again at 7th or 15th level.

- **Noxious Blast:** piercing damage on the energy blasts' scale, with a poison: a Fortitude save or 1 Constitution damage a round for 3 rounds. A save ends it, and another hit resets it instead of stacking.
- **Composite blasts:** Miasma (with air) poisons the target and every enemy next to it. Venom (with acid) is an energy blast whose poison is harder to resist.
- **Infusions:** the base game's infusions that any blast can use, plus Deadly Earth, which leaves a patch of poisoned ground.
- **Ascendant Element (Poison):** a new mythic option that lets your poison get past immunity to poison.

### Time

A new element whose kineticists, chronokineticists, bend the flow of time. Chosen like the base game's elements: as a first element, at 7th and 15th level, or by a Kinetic Knight.

- **Temporal Blast:** untyped damage that ignores resistance and damage reduction but adds no Constitution modifier, and can slow the target.
- **Composite blasts:** Paradox (time twice) staggers. Erosion (with earth) ignores damage reduction, and Withering (with fire) fatigues. With Kineticist Elements Expanded installed, Entropic (with void) ignores energy resistance.
- **Temporal Blur:** attacks against you can miss, more often as you invest burn.
- **Utility talents:** Foresight (bonus on initiative and AC against attacks of opportunity), Accelerate (haste yourself), Rewind (regain the hit points you lost since your last turn) and Spatial Rewind (Rewind also returns you to where you stood).
- **Bonus feat:** Kineticist Bonus Feat — Time offers Dodge, Mobility, Combat Reflexes, Lightning Reflexes and Improved Initiative.
- **Archetypes:** a Kinetic Cutthroat can charge its blades with time. A Kinetic Chirurgeon can take time as a healing element (see above). Time deals no energy damage, so it pairs with no dragon for a Draconic Conduit.

## Requirements

- Pathfinder: Wrath of the Righteous
- [Unity Mod Manager](https://www.nexusmods.com/site/mods/21)
- Optional: Kineticist Elements Expanded, for the Chirurgeon's wood and positive healing and acid's void and wood composites

## Compatibility

Works alongside Kineticist Elements Expanded, DarkCodex and Kinetic Duelist. Blasts, elements, feats and dragon bloodlines from other mods are picked up automatically where an archetype uses them.

## Installation

There is no packaged release yet; build the mod from source. The build uses [mise](https://mise.jdx.dev) and a bash shell, and expects the game's Linux Steam install (run through Proton). Set `WrathPath` in `mise.toml` if your game is installed elsewhere.

```sh
mise install       # one-time toolchain setup
mise run build     # build the mod
mise run test      # run the unit tests
mise run deploy    # build and copy into the game's Mods folder
```

`deploy` needs Unity Mod Manager installed in the game first.

The full design, including every level, burn cost and rules clarification, is in [docs/Archetypes.md](docs/Archetypes.md) and [docs/Blasts.md](docs/Blasts.md).
