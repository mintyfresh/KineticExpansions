# WotR Kineticist Archetypes — Mod Spec

Dec 1, 2026 · @Minty · Updated Dec 1, 2026 to match what was built

## Overview

The mod adds three Kineticist archetypes to Pathfinder: Wrath of the Righteous, each with its own replacement infusions in the style of the Kinetic Sharpshooter DLC archetype.

| Archetype | Role | Status |
| --- | --- | --- |
| Kinetic Cutthroat | Light-weapon striker: blast-charged weapons, burn-scaled sneak attack, rogue talents | Built, not yet playtested |
| Kinetic Chirurgeon | Blasts that heal allies, with element restrictions | Built, not yet playtested |
| Draconic Conduit | Charisma-based draconic blaster; burn powers bloodline tiers, bloodline spells shed or spend it | Built, not yet playtested |

- **Platform:** Unity Mod Manager mod in C#, targeting the current WotR patch at build time.
- **Compatibility:** must load cleanly alongside Kineticist Elements Expanded (KEE), DarkCodex and the Kinetic Duelist mod.
- **Optional dependency:** KEE, for the healer's wood/positive elements, detected at load time and skipped when absent.
- **Mod content:** blasts, elements, infusions, feats and bloodlines added by other mods are discovered when the game loads, so each archetype works with them without a hand-written entry. Content that can't be handled is skipped and reported in the Unity Mod Manager log.

Each section below describes the archetype as built. Its "Changes from the original spec" list records every point where the build differs from the first version of this document, and why.

## Implementation notes

Build with WittleWolfie's BlueprintCore and copy patterns from the game's own Kinetic Sharpshooter blueprints wherever a feature resembles one.

- **Project:** net472, BlueprintCore from NuGet (`WW-Blueprint-Core` 2.8.7), merged into the mod DLL with `ILRepack.Lib.MSBuild.Task`. The `ILRepack.MSBuild.Task` package from BlueprintCore's setup guide crashes under the .NET 10 MSBuild runtime on Linux.
- **Reference sources:** Kinetic Sharpshooter (Charged Ammunition, Kinetic Quiver, its form infusions) for weapon-channelled blasts and infusion-list restrictions; base Elemental Overflow for burn-reactive buffs; the Kinetic Duelist mod's public source for kinetic-weapon handling.
- **Tooling:** the game's own blueprint dump (`blueprints.zip` in the game folder) to browse blueprints and GUIDs; `ilspycmd` on `Assembly-CSharp.dll` for component behaviour.
- **Archetypes:** `ArchetypeConfigurator` with remove/add feature entries per level, wired to the real WotR progression levels.
- **Infusion lists:** new infusions join the shared infusion selection, gated on the archetype. Incompatible base infusions get an archetype exclusion added the same way Sharpshooter excludes them.
- **GUIDs:** fixed blueprints have GUIDs generated once and kept in a single constants file. Blueprints made for discovered content (one per blast or bloodline) get GUIDs derived from the source blueprint's GUID, so they stay the same across loads. Never regenerate either kind, or saves break.
- **Load checks:** at startup the mod checks that every fixed GUID resolves and logs a count of the content each archetype discovered.
- **Testing:** pure rules arithmetic has unit tests (`mise run test`). Everything else: level test characters with Toybox and check each feature's tooltip, burn cost and combat log output.
- **Text:** every in-game name and description follows the base game's wording, formatting and glossary links.

### Linux development environment

The developer works on Linux Mint, and WotR runs there through Steam Proton. Every step works without Windows or Visual Studio.

- **Tooling:** `mise` pins the .NET SDK and `ilspycmd` and provides `build`, `test` and `deploy` tasks.
- **Build:** the `dotnet` SDK targeting net472, with the `Microsoft.NETFramework.ReferenceAssemblies` package so net472 builds on Linux.
- **Game path:** `WrathPath` is the Steam install folder, `~/.steam/steam/steamapps/common/Pathfinder Second Adventure` (folder name confirmed). Managed assemblies are in `Wrath_Data/Managed`. Paths are case-sensitive.
- **Decompiling:** `ilspycmd` (the ILSpy command-line .NET tool) decompiles game classes directly from the terminal.
- **Blueprints:** read from the game's `blueprints.zip` dump instead of BubblePrints, which needs Wine.
- **Logs and mod install:** the game's logs and Unity Mod Manager settings live inside the Proton prefix (`steamapps/compatdata/1184370/pfx/drive_c/users/steamuser/AppData/LocalLow/Owlcat Games/`). Install Unity Mod Manager into the game folder under Proton; `mise run deploy` then copies the build into the game's `Mods` directory, keeping Unity Mod Manager's settings file.

## Kinetic Cutthroat

The Cutthroat channels blasts through light weapons held in both hands: its blasts land through its sneak attacks. It trades Elemental Overflow, Gather Power, its 1st-level infusion and half its utility talents for burn-scaled sneak attack and rogue talents.

### Progression changes

| Level | Gains | Replaces |
| --- | --- | --- |
| 1 | Charged Steel | 1st-level infusion |
| 1 | Opportunist's Flow | Gather Power, and Supercharge at 11 |
| 1 | Precision Overflow | Elemental Overflow (every level, including its 3rd-level bonus) |
| 1 | Proficiency: dagger, kukri, short sword, starknife; Weapon Finesse as a bonus feat | Nothing (addition) |
| 1 | Precision Training (counts as sneak attack for prerequisites) | Nothing (addition) |
| 1 | Feint, as a bonus infusion | Nothing (addition) |
| 2, 6, 10, 14, 18 | Rogue talent (advanced talents from 10) | Utility wild talent at those levels |

### Charged Steel

One toggle per kinetic blast the Cutthroat knows, granted as the blast is learned. Only one can be active at a time.

- Qualifying weapons have the game's light-weapon property. Starknives count, since they are melee weapons in WotR. Natural weapons, unarmed strikes and kinetic blades never qualify, so a kinetic blade never adds its blast twice.
- A sneak attack with a qualifying weapon deals its sneak dice as the active blast's damage instead of precision damage. Hits without a sneak attack get nothing extra. With no toggle on, sneak attack is ordinary precision damage.
- Every sneak die converts, including extra dice from feats and other classes (dice added to the sneak attack stat, such as Accomplished Sneak Attacker or rogue levels, and separate sneak damage that features add). Converted dice are always d6.
- The converted dice are blast damage, not precision: critical hits don't multiply them and precision-only effects don't apply. They add no flat bonus (neither the blast's nor a per-die sneak bonus), and a composite blast doesn't double them. Damage type, riders (such as Temporal's Will save) and spell resistance follow the blast.
- Both hands: off-hand sneak attacks convert their full dice.
- One damage line, as with Kinetic Blade: on a charged sneak attack the weapon's own damage (dice, enchantments, bonuses) is dealt as part of the blast's damage, and the weapon hit shows no damage line of its own. Each part keeps its own rules: damage reduction and critical hits still apply to the weapon's part.
- Metakinesis applies to the converted dice: an active Empower or Maximize, or another mod's blast metamagic.
- Substance infusions apply to the first charged sneak attack of each attack action: once per full attack, single attack, charge or Cutthroat infusion.
- Burn: the blast's cost plus active metakinesis, after reductions such as composite specialization, paid once per round on the first charged sneak attack. Substance infusion burn is paid only with a cast that carries them. Simple blasts with nothing active cost 0. If the burn can't be paid, the sneak attack stays ordinary precision damage.
- Attacks of opportunity are never charged, except during Opportunist's Edge, and never carry substance infusions.
- A blast with no blade version (for example one added by another mod) gets no Charged Steel toggle.
- Turning a toggle on clears a kinetic blast from the auto-use slot. An auto-used blast replaces weapon attacks when you click an enemy, so Charged Steel would never get a hit.

### Precision Overflow

Sneak attack dice equal current burn, capped at what a rogue of the Cutthroat's kineticist level (not character level) would have.

```latex
\text{sneak dice} = \min\left(\text{burn},\ \left\lceil \tfrac{\text{kineticist level}}{2} \right\rceil\right)
```

- The cap limits only Precision Overflow's own dice. Sneak dice from feats and other classes add on top.

- Adds to the sneak attack stat through a buff that recalculates on every burn change, modelled on the base Elemental Overflow buff.
- Starts each day at 0 dice and builds through a fight. At 0 dice the Cutthroat makes no sneak attacks, so Opportunist's Flow can't trigger until it has accepted burn.

### Opportunist's Flow

Once per round, the first sneak attack hit counts as gathering power. Once that hit has resolved, the Cutthroat gains the game's own gathered power (rank I, rank II from level 11). It lowers the next burn cost it pays by 1 (by 2 from level 11), spent on blast burn, then infusion burn, then metakinesis burn, as Gather Power is. That includes a Feint or other infusion and a Charged Steel hit's composite, substance infusion or metakinesis burn. Gathered power lasts until the Cutthroat next accepts burn, which spends it, as with Gather Power. At full burn this is what lets the Cutthroat use a 1-burn infusion. The tension with Precision Overflow (cheaper burn means fewer dice) is intended, like Gather Power versus Elemental Overflow in the base class.

### Infusion list

- **Removed:** Kinetic Blade, Extended Range, Blade Whirlwind, and every infusion that requires Kinetic Blade or Extended Range. This is discovered at load, so it covers other mods' infusions too: in the base game Cloud, Deadly Earth, Eruption and Fragmentation; DarkCodex's Kinetic Whip and Blade Rush; KEE's Many Throw; and Whip Hurricane if a mod adds it.
- **Kept:** all substance infusions.
- **Added:** every added infusion needs a Charged Steel blast active and a qualifying weapon in the main hand. Its attacks are ordinary weapon attacks that Charged Steel charges.

| Infusion | Min level | Burn | Action | Effect |
| --- | --- | --- | --- | --- |
| Feint | 1 | 1 | Standard | Persuasion (bluff) check against the target's feint DC; on success the target is flat-footed against the charged attack that follows |
| Fan of Knives | 3 | 1 | Standard | One charged attack against each of the 3 nearest visible enemies within 30 ft |
| Shadowstep Strike | 5 | 2 | Standard | Teleport to an enemy within 30 ft and make one charged attack; the target is flat-footed against it |
| Opportunist's Edge | 7 | 1 | Swift | Attacks of opportunity are charged until the start of your next turn |
| Whirling Steel | 9 | 3 | Standard | One charged attack against every enemy within 10 ft |
| Death by a Thousand Cuts | 13 | 3 | Full round | Full attack; each hit on a creature after the first gives it a stacking −1 to attack and AC, max −5 |

Opportunist's Edge lasts until the start of your next turn so it covers enemy turns, where most attacks of opportunity happen. In real-time combat it lasts one round. It is meant to pair with teamwork feats such as Outflank and Paired Opportunists.

### Feat

| Feat | Prerequisite | Benefit |
| --- | --- | --- |
| Kinetic Misdirection | Feint (Cutthroat infusion) | Bonus equal to current burn on all Persuasion checks; current burn + 2 with 10 or more ranks in Persuasion |

- A general feat, so it's taken at character feat levels. The bonus is untyped, follows burn as it changes, and covers feinting, which is a Persuasion (bluff) check.

### Rules clarifications

- Precision Overflow stacks with sneak attack from other classes and feats.
- Precision Training lets the Cutthroat qualify for every feat, rogue or slayer talent and mythic option that requires the sneak attack feature, including other mods' options. Prerequisites that ask for a number of sneak attack dice count the Cutthroat's kineticist level as its dice, since its real dice can be 0 at level-up.
- Only Cutthroat levels count as rogue levels. Kineticist level counts as rogue level for rogue talent prerequisites, scaling and DCs, added to any real rogue levels. A kineticist of another archetype, including a rogue/kineticist multiclass, gets no such bonus.
- The Death by a Thousand Cuts penalty lasts until the end of your next turn after your latest hit on that creature. Each new hit refreshes it.
- Fan of Knives uses the wielded weapon's stats for each attack and never consumes or unequips it. WotR has no thrown daggers, so the attacks are made at range with the weapon in hand. Enemies out of line of sight or invisible are not picked.
- Feint's flat-footed effect is removed after its attack. An ally's feint on the same target is left in place.

### Changes from the original spec

- **Weapon Finesse** added at 1st level as a bonus feat, the same way rogues get it.
- **Supercharge** is removed at 11 along with Gather Power, as Kinetic Sharpshooter does. Elemental Overflow's 3rd-level bonus is removed too, since Precision Overflow replaces Elemental Overflow at every level.
- **Charged Steel converts sneak attack dice** instead of adding the blast to every light-weapon hit (play-test feedback, 2026-12-01: the old version was overpowered and its fantasy vague). The off hand no longer halves the blast; converted dice aren't precision and aren't multiplied by crits. Design: `docs/superpowers/specs/2026-12-01-cutthroat-sneak-charged-steel-design.md`.
- **Opportunist's Flow** grants the game's gathered power after the hit that earns it, instead of a custom discount on the next infusion's burn. It also lowers blast, substance and metakinesis burn, including Charged Steel's, and the hit that earns it doesn't spend it (play-test feedback, 2026-12-02).
- **Feint** is granted at 1st level as a bonus infusion, so the Cutthroat has a burn source from 1st level. Its sneak dice come only from burn; without Feint, nothing gave burn before the 3rd-level infusion (play-test feedback, 2026-12-02).
- **Precision Overflow** gives 1 sneak die per burn, capped at rogue dice for kineticist level (was 1.5 per burn, capped at kineticist level), as part of the same rework.
- **Charged Steel burn** includes active metakinesis and, once per attack action, substance infusions, priced through the game's burn rules. The original spec only named composite burn. Composite burn is paid once per round, not per hit.
- **Attacks of opportunity** are not charged by Charged Steel; only Opportunist's Edge charges them. This keeps Opportunist's Edge worth taking.
- **Opportunist's Edge** is a swift action.
- **Fan of Knives** works with any Charged Steel weapon, not only daggers, and only targets visible enemies in line of sight.
- **Shadowstep Strike** teleports to a target within about 30 ft instead of moving up to the character's speed. It reuses the movement from the game's Blade from the Shadows.
- **Whirling Steel** reaches every enemy within 10 ft rather than only adjacent ones, using the game's area targeting.
- **Infusion removals** are worked out from prerequisites at load instead of from a fixed list. Kinetic Whip, Blade Rush and Whip Hurricane are not base-game infusions; they are removed when a mod adds them.
- **Sneak-attack prerequisites** accept Precision Training through a permanent flag feature, as the spec suggested. Rogue-level scaling is applied only to Cutthroats.

## Kinetic Chirurgeon

The Chirurgeon turns its blasts into ally healing. It gives up metakinesis on damage blasts and part of its 1st-level kit in return. The name comes from the tabletop archetype, which is not in WotR; the design here is new.

### Elements

Only healing-element blasts get a Restorative version. A composite blast counts if either of its blasts is a healing element.

| Element | Restorative blasts | Heals | Availability |
| --- | --- | --- | --- |
| Water | Water, Cold, Ice, Blizzard, Steam, Mud | Living creatures | Base game |
| Air (electric blast) | Electric, Thunderstorm | Undead and constructs only (Galvanic) | Base game |
| Water and air | Charged Water | Living creatures, undead and constructs | Base game |
| Wood / positive | Wood, Positive, Verdant, Autumn, Spring, Summer, Winter | Living creatures | Only when KEE is installed |
| Time | Temporal, Paradox, Erosion, Withering, Entropic | Any creature, never more than it lost recently (below) | Base mod; Entropic only when KEE is installed |

- The first element must be one of these. An air Chirurgeon must take electric blast first; plain air blast needs electric blast already. Expanded Element is unrestricted.
- **Time rewinds harm:** a Temporal Restorative heals at most the HP the target lost since the start of the Chirurgeon's previous turn (in real time, since the start of the previous round; never more than three rounds back). Any healing, from any source, spends that record, newest losses first, so it never reaches older damage. Empower and Maximize apply before the cap; Mending Wave caps each ally separately; Lingering Mend spends its whole capped amount when cast; Bolstering uses the capped amount. Full rules: `docs/Blasts.md`, "Temporal healing".
- Fire, earth, plain air and composites with no healing element (for example Plasma, Magma, Sandstorm) get no Restorative version.
- A Lich-path Chirurgeon takes water first and air at 7 to heal both living and undead allies.
- Restorative blasts only heal. They never damage anything and have no effect on a creature they can't heal, so a Lich player character is never hurt by water or wood healing.

### Progression changes

| Level | Gains | Replaces |
| --- | --- | --- |
| 1 | Restorative Blast | 1st-level infusion |
| 1 | Kinetic Healer (bonus utility talent, existing blueprint) | Nothing (addition) |
| 5, 9, 13 | Metahealing: Empower, Maximize, Quicken | Metakinesis at the same levels |
| 6 | Healing Buffer | Wild talent at 6 |
| 19 | Metahealing Master | Metakinetic Master |

Elemental Overflow, composite blasts and the other utility talents are unchanged.

- **Restorative Blast:** every healing-element blast you know gains an ally-only Restorative version. It heals 1d6 per die of the blast's damage, with no Con bonus and no +1 per die for physical blasts. It costs the same burn as the blast, so composite blasts heal at their normal burn.
- **Metahealing:** Empower (1 burn), Maximize (2 burn) and Quicken (3 burn) apply only to Restorative blasts; damage blasts get no metakinesis.
- **Metahealing Master:** choose one type of metahealing; its burn cost drops by 1 (minimum 0).
- **Healing Buffer:** a pool of 2 burn at 6th level, 4 at 11th and 6 at 16th, refilled by rest. It pays burn automatically, before normal burn, but only for Restorative blasts and their infusions. Its remaining points are shown beside the burn counter.

### Infusion list

Healing form and substance infusions apply only to Restorative blasts. Normal infusions remain available for offence.

| Infusion | Type | Min level | Burn | Effect |
| --- | --- | --- | --- | --- |
| Lifeline | Form | 1 | 1 | Restorative blast at 120 ft range |
| Mending Wave | Form | 5 | 2 | Heals every ally within 20 ft of the target point for half dice |
| Lingering Mend | Form | 7 | 1 | Half the healing now, the rest as fast healing over 3 rounds |
| Purging Flow | Form | 9 | 2 | Heals and removes one of sickened, nauseated, fatigued or staggered (the first one present, in that order) |
| Second Breath | Form | 13 | 4 | Can only target an ally dead for no more than 1 round; revives it as Breath of Life |
| Bolstering | Substance | 1 | 1 | Temporary HP equal to half the amount healed, for 1 minute |
| Warding | Substance | 1 | 1 | +2 on all saves for 1 round per 4 kineticist levels (minimum 1 round) |
| Restorative | Substance | 3 | 1 / 2 / 4 | Lesser Restoration (Lv 3), Restoration (Lv 9), Greater Restoration (Lv 15, single target only) |

Restorative is a single infusion whose tiers appear as separate options as they unlock. It reuses the effect actions of the base Lesser Restoration, Restoration and Greater Restoration blueprints so its rules match the spells exactly. Its Greater Restoration tier cannot combine with Mending Wave.

### Changes from the original spec

- **Healing Buffer** replaces the 6th-level wild talent, because WotR has no Internal Buffer. Its size is set to 2 / 4 / 6 burn at 6 / 11 / 16 instead of "twice Internal Buffer".
- **Only healing-element blasts** get a Restorative version (the original spec said every blast). Composites qualify through either of their blasts, and Charged Water heals both living and undead.
- **Air Chirurgeons** must take electric blast before plain air blast.
- **Metahealer** is named Metahealing in game text, matching the base game's metakinesis wording.
- **Metakinetic Master** at 19 is replaced by Metahealing Master, because the base feature would make damage metakinesis cheaper.
- **Warding's** save bonus stacks with other bonuses.
- **Healing Buffer** shows its remaining points beside the burn counter, since the game has no display for it.
- **Time is a healing element** (an amendment from `docs/Blasts.md`), whose Restorative blasts rewind recent harm on any creature type.

## Draconic Conduit

The Conduit is a Charisma-based variant of Overwhelming Soul with full burn capacity. Burn raises draconic bloodline tiers that empower it at the cost of its saves, and a small bloodline spellbook either sheds that burn or turns it into damage.

### Bloodline and elements

Draconic bloodline only. The dragon colour must breathe the same energy as the first element's energy blast. Pairings are discovered at load: an element's energy comes from the energy blasts it grants at 1st level, and a dragon's energy comes from its bloodline. An element with no matching colour can't be the Conduit's first element. With base content this gives:

| First element | Energy | Colours | Breath shape |
| --- | --- | --- | --- |
| Fire | Fire | Red, gold | Cone |
| Fire | Fire | Brass | Line |
| Air | Electricity | Blue, bronze | Line |
| Water | Cold | White, silver | Cone |
| Acid | Acid | Black, copper | Line |
| Acid | Acid | Green | Cone |

- Earth and aether can't be the first element. Neither can KEE's wood and void, which have no matching dragon.
- Acid comes from the Acid element ([Blasts.md](Blasts.md)), which pairs with black, green and copper dragons.
- The bloodline energy type applies to resistances, Wyrmfire, spells and infusions below. "Bloodline-energy blasts" means every kineticist blast that deals that energy, including composites; for fire that includes Blue Flame, Magma, Steam and Plasma.

### Progression changes

| Level | Gains | Replaces |
| --- | --- | --- |
| 1 | Mind Over Matter (clone of Overwhelming Soul's) | Constitution as key ability |
| 1 | Draconic Burn | Burn's HP cost |
| 1 | Draconic Bloodline (colour choice) | Nothing (addition) |
| 1 / 7 / 13 | Bloodline tiers: Scales / Wyrmfire / Ascendance | Nothing (addition) |
| 4 | Spellcasting and Draconic Release | Utility wild talents at 4, 8, 12 and 16 |

Elemental Overflow is kept, since it also scales with burn.

- **Mind Over Matter:** Charisma replaces Constitution for blast damage, DCs, durations, concentration and all other Constitution-based kineticist effects. Entangling Infusion's secondary DC stays Constitution-based, as in the base game.
- **Draconic Burn:** maximum burn is 3 + Cha modifier, and the Conduit accepts burn as a normal kineticist does, within the usual per-round limit. Burn deals no nonlethal damage. Instead, each point of burn gives −1 on Will saves.

### Bloodline tiers

A tier is active while burn is at or above its threshold (rounded up) and the character has reached its unlock level. Its benefit and cost both end as soon as burn drops below the threshold. Tiers are also rechecked on level-up. Each active tier also gives Conduit spells +1 caster level and +1 DC.

| Tier | Unlock level | Burn threshold | Benefit | Cost |
| --- | --- | --- | --- | --- |
| Scales | 1 | ⅓ of max | +⌊burn ÷ 2⌋ natural armor; resistance 10 to bloodline energy | −(burn) Persuasion |
| Wyrmfire | 7 | ⅔ of max | +1 damage per die on bloodline-energy blasts and spells | −(burn) Fortitude |
| Ascendance | 13 | Max | Wings; frightful presence aura; immunity to bloodline energy, sleep, paralysis and fear; blasts deal +1d6 bloodline-energy damage per 4 kineticist levels; Overburn; spells a further +2 caster level | Each turn start in combat, 1d6 bloodline-energy damage per 4 kineticist levels, ignoring the character's own resistance and immunity, plus 1d6 per point of burn above maximum |

- Ascendance damage checks that the unit is in combat every tick and never fires outside combat, so a character can never die in camp or dialogue.
- Wings reuse the draconic sorcerer bloodline's wings buff.
- **Frightful presence:** enemies within 30 ft make a Will save (DC 10 + ½ kineticist level + Cha modifier) or are shaken for 5d6 rounds. A creature that saves is immune to it for 24 hours.

* **Overburn:** during Ascendance, and only in combat, the Conduit can accept burn above its maximum (for example 12/10), still within the per-round limit. Each point above maximum gives +1 Cha and −1 Con (−1 Wis instead if the character is undead, meaning it has negative energy affinity) and adds 1d6 to every Ascendance damage tick.
  - Max burn can't be raised by Overburn's Cha bonus: the bonus is a temporary modifier, and max burn is only recalculated on rest.
  - The Cha, Con and Wis changes are temporary bonuses and penalties, not ability damage. They follow burn as it changes, and Con and Wis can never go below 1 from Overburn.
  - The Overburn effect lasts until combat ends. Burn above maximum is then removed, and its stat changes end with it.
  - Draconic Release sheds over-max burn first.
* Design intent: Ascendance must be clearly stronger than sitting one point below maximum burn, so players choose to enter it and then Release out when the damage becomes too much.

### Spellcasting

- Spontaneous, Charisma-based, spell levels 1 to 4 on the paladin slot table, starting at kineticist level 4. Caster level is kineticist level − 3.
- Spells known: the draconic bloodline spell for each level (Mage Armor, Resist Energy, Dispel Magic and Fear), plus one pick per spell level from the game's alchemist spell list (levels 1 to 4), reused directly.
- **Draconic Release:** a free toggle. While it is on, the first Conduit spell cast each round sheds burn equal to the spell's level, over-max burn first. This is the only in-combat way to reduce burn, and shedding burn can drop active tiers. The once-per-round limit survives saving and loading.

### Infusion list

All base kineticist infusions stay available. These are added, and each one improves during Ascendance.

| Infusion | Type | Min level | Burn | Effect | During Ascendance |
| --- | --- | --- | --- | --- | --- |
| Sorcerous Surge | Substance | 3 | 0 | One option per slot level (1st to 4th). Spend a Conduit spell slot of that level: +1d6 bloodline-energy damage per slot level | Dice become d8 and ignore energy resistance (not immunity) |
| Breath Burst | Form | 5 | 2 | Bloodline-energy blasts only. Cone colours: 20 ft burst up to 60 ft away. Line colours: 120 ft line. Reflex half | Area grows by 50% and affects only enemies, as Selective |
| Frightful Blast | Substance | 5 | 1 | Will save or shaken for 1d4 rounds | Frightened for 1d4 rounds on a failed save; shaken for 1 round on a successful one |
| Wyrm's Mantle | Form | 9 | 2 | No damage; an ally gains your current Scales natural armor and resistance 10 to your energy for 1 round per kineticist level | Resistance 20 and immunity to fear |

### Open questions

- Prune the alchemist list after playtesting if any spell is a poor fit for a Charisma caster.
- Draconic Release sheds the full spell level for now; playtest, and drop to half the spell level (rounded up) if burn recovery is too strong.

### Changes from the original spec

- **Pairings are discovered** from elements and bloodlines instead of a fixed table, so other mods' elements and dragon bloodlines pair automatically. The base-game result matches the original table.
- **Burn per round:** the normal kineticist per-round limit applies, including to Overburn. "Accepted freely" meant only that the Conduit can accept burn, unlike Overwhelming Soul.
- **3rd-level bloodline spell** is Dispel Magic: WotR's draconic bloodline has no Fly.
- **Max burn** isn't frozen when Ascendance begins. Overburn's Cha bonus is a temporary modifier that max burn ignores, which has the same effect.
- **Overburn** only works in combat, and its effect lasts until combat ends rather than for a fixed duration.
- **Draconic Release** is a toggle, so the player chooses when spells shed burn.
- **Sorcerous Surge** is four options, one per spell slot level.
- **Breath Burst** only works with bloodline-energy blasts.
- **Tiers** are rechecked on level-up, not only when burn changes, so reaching 7th or 13th at high burn turns the new tier on at once.
