# WotR Kineticist Archetypes — Mod Spec

Dec 1, 2026 · @Minty

## Overview

The mod adds three Kineticist archetypes to Pathfinder: Wrath of the Righteous, each with its own replacement infusions in the style of the Kinetic Sharpshooter DLC archetype.

| Archetype | Role | Spec status |
| --- | --- | --- |
| Kinetic Cutthroat | Light-weapon striker: blast-charged weapons, burn-scaled sneak attack, rogue talents | Locked |
| Kinetic Chirurgeon | Blasts that heal allies, with element restrictions | Locked |
| Draconic Conduit | Charisma-based draconic blaster; burn powers bloodline tiers, bloodline spells shed or spend it | Locked |

- **Platform:** Unity Mod Manager mod in C#, targeting the current WotR patch at build time.
- **Compatibility:** must load cleanly alongside Kineticist Elements Expanded (KEE), DarkCodex and the Kinetic Duelist mod.
- **Optional dependency:** KEE, for the healer's wood/positive elements, detected at load time and skipped when absent.

## Implementation notes

Build with WittleWolfie's BlueprintCore and copy patterns from the game's own Kinetic Sharpshooter blueprints wherever a feature resembles one.

- **Project:** net472, BlueprintCore from NuGet (`WW-Blueprint-Core`, latest 2.8.x), merged into the mod DLL with ILRepack as its setup guide describes.
- **Reference sources:** Kinetic Sharpshooter (Charged Ammunition, Kinetic Quiver, its form infusions) for weapon-channelled blasts and infusion-list restrictions; base Elemental Overflow for burn-reactive buffs; the Kinetic Duelist mod's public source for kinetic-weapon handling.
- **Tooling:** BubblePrints to browse blueprints and GUIDs; ILSpy on `Assembly-CSharp.dll` for component behaviour.
- **Archetypes:** `ArchetypeConfigurator` with remove/add feature entries per level. Read the base Kineticist progression blueprint for the real levels before wiring; levels in this spec assume the tabletop progression.
- **Infusion lists:** new infusions join the shared infusion selection, gated on the archetype. Incompatible base infusions get an archetype exclusion added the same way Sharpshooter excludes them; inspect how it does this before choosing an approach.
- **GUIDs:** generate once and keep in a single constants file; never regenerate, or saves break.
- **Testing:** level test characters with Toybox and check each feature's tooltip, burn cost and combat log output.

### Linux development environment

The developer works on Linux Mint, and WotR runs there through Steam Proton. Every step must work without Windows or Visual Studio.

- **Build:** the `dotnet` SDK targeting net472, with the `Microsoft.NETFramework.ReferenceAssemblies` package so net472 builds on Linux. BlueprintCore's setup guide assumes Visual Studio and Windows paths; translate its `.csproj` steps rather than running its Windows prompts.
- **Game path:** set `WrathPath` to the Steam install folder (for example `~/.steam/steam/steamapps/common/Pathfinder Second Adventure`; confirm the folder name). Managed assemblies are in `Wrath_Data/Managed`. Paths are case-sensitive.
- **Decompiling:** use `ilspycmd` (the ILSpy command-line .NET tool) so Claude Code can decompile game classes directly from the terminal.
- **Blueprints:** BubblePrints is a Windows app and needs Wine; prefer reading blueprints from a dump or through the decompiled code where possible.
- **Logs and mod install:** the game's logs and Unity Mod Manager settings live inside the Proton prefix (`steamapps/compatdata/1184370/pfx/drive_c/users/steamuser/AppData/LocalLow/Owlcat Games/`). Install Unity Mod Manager into the game folder under Proton, then deploy builds by copying the mod folder into the game's `Mods` directory with a script.

## Kinetic Cutthroat

The Cutthroat channels blasts through light weapons held in both hands. It trades Elemental Overflow, Gather Power, its 1st-level infusion and half its utility talents for burn-scaled sneak attack and rogue talents.

### Progression changes

| Level | Gains | Replaces |
| --- | --- | --- |
| 1 | Charged Steel | 1st-level infusion |
| 1 | Opportunist's Flow | Gather Power |
| 1 | Precision Overflow | Elemental Overflow (every level) |
| 1 | Proficiency: dagger, kukri, short sword, starknife | Nothing (addition) |
| 2, 6, 10, 14, 18 | Rogue talent (advanced talents from 10) | Utility wild talent at those levels |

### Charged Steel

A toggle, active while wielding weapons with the game's light-weapon property.

- Each hit with a qualifying weapon adds the selected kinetic blast's damage on top of weapon damage.
- Main hand: full blast dice and normal blast bonuses. Off hand: half blast dice, rounded down.
- Sneak attack applies normally to both hands.
- Simple blasts cost 0 burn; composite blasts cost their normal burn. Mirror Charged Ammunition's blast selection and burn charging.
- Substance infusions apply on hit. Damage type and spell resistance follow the blast.

### Precision Overflow

Sneak attack dice scale with current burn, capped at kineticist level (not character level).

```latex
\text{sneak dice} = \min\left(\left\lfloor 1.5 \times \text{burn} \right\rfloor,\ \text{kineticist level}\right)
```

- Adds to the sneak attack stat through a buff that recalculates on every burn change, modelled on the base Elemental Overflow buff.
- Starts each day at 0 dice and builds through a fight.

### Opportunist's Flow

Once per round, the first sneak attack hit counts as gathering power: the next infusion's burn cost drops by 1 (by 2 from level 11). The tension with Precision Overflow (cheaper burn means fewer dice) is intended, like Gather Power versus Elemental Overflow in the base class.

### Infusion list

- **Removed:** Kinetic Blade, Kinetic Whip, Blade Rush, Blade Whirlwind, Whip Hurricane, Extended Range and every infusion that requires it.
- **Kept:** all substance infusions.
- **Added:**

| Infusion | Min level | Burn | Effect |
| --- | --- | --- | --- |
| Feint | 1 | 1 | Free feint against the target, then a charged attack |
| Fan of Knives | 3 | 1 | Throw a charged dagger at up to 3 targets within 30 ft, one attack each |
| Shadowstep Strike | 5 | 2 | Move up to speed and make one charged attack; target is flat-footed against it |
| Opportunist's Edge | 7 | 1 | Attacks of opportunity carry the blast until the start of your next turn |
| Whirling Steel | 9 | 3 | One charged attack against every adjacent enemy |
| Death by a Thousand Cuts | 13 | 3 | Full attack; each hit after the first gives the target a stacking −1 to attack and AC, max −5 |

Opportunist's Edge must last until the start of your next turn so it covers enemy turns, where most attacks of opportunity happen. It is meant to pair with teamwork feats such as Outflank and Paired Opportunists.

### Rules clarifications

- Precision Overflow stacks with sneak attack from other classes.
- The Cutthroat qualifies for every feat and mythic option that requires sneak attack. Because its dice can be 0 out of combat (at level-up), grant a permanent flag feature that satisfies sneak-attack prerequisites instead of relying on the stat value.
- Kineticist level counts as rogue level for rogue talent prerequisites and scaling.
- The Death by a Thousand Cuts penalty lasts until the end of your next turn.
- Fan of Knives uses the wielded dagger's stats for each throw and never consumes or unequips it.

## Kinetic Chirurgeon

The Chirurgeon turns its blasts into ally healing. It gives up metakinesis on damage blasts and part of its 1st-level kit in return. The name comes from the tabletop archetype, which is not in WotR; the design here is new.

### Elements

| Element | Healing variant heals | Availability |
| --- | --- | --- |
| Water | Living creatures | Base game |
| Wood / positive | Living creatures | Only when KEE is installed |
| Air (electric blast) | Undead and constructs only (Galvanic) | Base game |

- The first element must be one of these. Expanded Element is unrestricted.
- A Lich-path Chirurgeon takes water first and air at 7 to heal both living and undead allies.
- Healing variants only heal. They never damage anything, and water or wood healing does nothing to undead, so a Lich player character is never hurt by them.

### Progression changes

| Level | Gains | Replaces |
| --- | --- | --- |
| 1 | Restorative Blast | 1st-level infusion |
| 1 | Kinetic Healer (bonus utility talent, existing blueprint) | Nothing (addition) |
| 5, 9, 13 | Metahealer: Empower, Maximize, Quicken | Metakinesis at the same levels |
| 6 | Healing Buffer | Internal Buffer |

Elemental Overflow, composite blasts and utility talents are unchanged.

- **Restorative Blast:** every blast you know gains an ally-targeted healing variant. It heals the blast's dice only, with no Con bonus and no +1 per die for physical blasts. Composite blasts heal too, at their normal burn.
- **Metahealer:** Empower, Maximize and Quicken apply only to healing variants; damage blasts get no metakinesis.
- **Healing Buffer:** twice the size of Internal Buffer, usable only to pay burn for healing variants and healing infusions.

### Infusion list

Healing form and substance infusions apply only to healing variants. Normal infusions remain available for offence.

| Infusion | Type | Min level | Burn | Effect |
| --- | --- | --- | --- | --- |
| Lifeline | Form | 1 | 1 | Healing variant at 120 ft range |
| Mending Wave | Form | 5 | 2 | Heals every ally in a 20 ft radius for half dice |
| Lingering Mend | Form | 7 | 1 | Half the healing now, the rest as fast healing over 3 rounds |
| Purging Flow | Form | 9 | 2 | Heals and removes one of sickened, nauseated, fatigued or staggered |
| Second Breath | Form | 13 | 4 | Revives an ally dead for no more than 1 round, as Breath of Life |
| Bolstering | Substance | 1 | 1 | Temporary HP equal to half the amount healed |
| Warding | Substance | 1 | 1 | +2 to saves for 1 round per 4 kineticist levels |
| Restorative | Substance | 3 | 1 / 2 / 4 | Lesser Restoration (Lv 3), Restoration (Lv 9), Greater Restoration (Lv 15, single target only) |

Restorative reuses the effect actions of the base Lesser Restoration, Restoration and Greater Restoration blueprints so its rules match the spells exactly. Its Greater Restoration tier cannot combine with Mending Wave.

## Draconic Conduit

The Conduit is a Charisma-based variant of Overwhelming Soul with full burn capacity. Burn raises draconic bloodline tiers that empower it at the cost of its saves, and a small bloodline spellbook either sheds that burn or turns it into damage.

### Bloodline and elements

Draconic bloodline only. The dragon colour must match the energy type of the first element's energy blast:

| First element | Energy | Colours | Breath shape |
| --- | --- | --- | --- |
| Fire | Fire | Red, gold | Cone |
| Fire | Fire | Brass | Line |
| Air | Electricity | Blue, bronze | Line |
| Water | Cold | White, silver | Cone |

Earth and aether cannot be the first element. The bloodline energy type applies to resistances, Wyrmfire, spells and infusions below.

### Progression changes

| Level | Gains | Replaces |
| --- | --- | --- |
| 1 | Mind Over Matter (clone of Overwhelming Soul's) | Constitution as key ability |
| 1 | Draconic Burn | Burn's HP cost |
| 1 / 7 / 13 | Bloodline tiers: Scales / Wyrmfire / Ascendance | Nothing (addition) |
| 4 | Spellcasting and Draconic Release | Utility wild talents at 4, 8, 12 and 16 |

Elemental Overflow is kept, since it also scales with burn.

- **Mind Over Matter:** Charisma replaces Constitution for blast damage, DCs, durations, concentration and all other Constitution-based kineticist effects.
- **Draconic Burn:** maximum burn is 3 + Cha modifier, and burn can be accepted freely. Burn does not apply its normal HP penalty; check how base Burn implements it and suppress that part only. Instead, each point of burn gives −1 on Will saves.

### Bloodline tiers

A tier is active while burn is at or above its threshold (rounded up) and the character has reached its unlock level. Its benefit and cost both end as soon as burn drops below the threshold. Each active tier also gives Conduit spells +1 caster level and +1 DC.

| Tier | Unlock level | Burn threshold | Benefit | Cost |
| --- | --- | --- | --- | --- |
| Scales | 1 | ⅓ of max | +⌊burn ÷ 2⌋ natural armor; resistance 10 to bloodline energy | −(burn) Persuasion |
| Wyrmfire | 7 | ⅔ of max | +1 damage per die on bloodline-energy blasts and spells | −(burn) Fortitude |
| Ascendance | 13 | Max | Wings; frightful presence aura; immunity to bloodline energy, sleep, paralysis and fear; blasts deal +1d6 bloodline-energy damage per 4 kineticist levels; Overburn; spells a further +2 caster level | Each turn start in combat, 1d6 bloodline-energy damage per 4 kineticist levels, ignoring the character's own resistance and immunity, plus 1d6 per point of burn above maximum |

- Ascendance damage must check that the unit is in combat every tick and never fire outside combat, so a character can never die in camp or dialogue.
- Reuse the draconic sorcerer bloodline's wings buff and a standard frightful presence aura (Will save or shaken, DC 10 + ½ kineticist level + Cha modifier).

* **Overburn:** during Ascendance the Conduit can accept burn above its maximum (for example 12/10). Each point above maximum gives +1 Cha and −1 Con (−1 Wis instead if the character is undead) and adds 1d6 to every Ascendance damage tick.
  - Max burn is frozen when Ascendance begins and calculated without Overburn's Cha bonus, so the bonus cannot raise the ceiling.
  - The Cha, Con and Wis changes are temporary penalties and bonuses, not ability damage. They end when burn drops, and Con and Wis can never go below 1 from Overburn.
  - Burn above maximum clears automatically when combat ends, and its stat changes end with it.
  - Draconic Release sheds over-max burn first.
  - Implementation: a Harmony patch skips the max-burn check while the Ascendance buff is active. Confirm the exact methods in ILSpy, and check that the burn UI and every feature that reads burn handle values above maximum.
* Design intent: Ascendance must be clearly stronger than sitting one point below maximum burn, so players choose to enter it and then Release out when the damage becomes too much.

### Spellcasting

- Spontaneous, Charisma-based, spell levels 1 to 4 on the paladin slot table, starting at kineticist level 4.
- Spells known: the draconic bloodline spell for each level, expected to be Mage Armor, Resist Energy, Fly and Fear (verify against the bloodline blueprints), plus one pick per spell level from the game's alchemist spell list (levels 1 to 4), reused directly as the starting list.
- **Draconic Release:** once per round, when casting a Conduit spell, the character may shed burn equal to the spell's level. This is the only in-combat way to reduce burn, and shedding burn can drop active tiers.

### Infusion list

All base kineticist infusions stay available. These are added, and each one improves during Ascendance.

| Infusion | Type | Min level | Burn | Effect | During Ascendance |
| --- | --- | --- | --- | --- | --- |
| Sorcerous Surge | Substance | 3 | 0 | Spend a Conduit spell slot: +1d6 bloodline-energy damage per slot level | Dice become d8 and ignore energy resistance (not immunity) |
| Breath Burst | Form | 5 | 2 | Cone colours: 20 ft burst up to 60 ft away. Line colours: 120 ft line. Reflex half | Area grows by 50% and automatically excludes allies, as Selective |
| Frightful Blast | Substance | 5 | 1 | Will save or shaken for 1d4 rounds | Frightened for 1d4 rounds on a failed save; shaken for 1 round on a successful one |
| Wyrm's Mantle | Form | 9 | 2 | No damage; an ally gains your current Scales natural armor and resistance 10 to your energy for 1 round per level | Resistance 20 and immunity to fear |

### Open questions

- Prune the alchemist list after playtesting if any spell is a poor fit for a Charisma caster.
- Draconic Release sheds the full spell level for now; playtest, and drop to half the spell level (rounded up) if burn recovery is too strong.
