# Temporal healing for the Kinetic Chirurgeon — design

Date: 2026-12-02. Builds on `docs/Archetypes.md` (Kinetic Chirurgeon) and the planned amendment in `docs/Blasts.md` ("Kinetic Chirurgeon: Temporal is a healing element"). The Time element is built (`docs/superpowers/specs/2026-12-01-time-element-design.md`).

## Intent

Time becomes a healing element for the Kinetic Chirurgeon. Its Restorative blasts don't heal in the usual sense: they rewind recent harm. That lets them heal any creature type (living, undead, construct), balanced by a cap: never more than the target lost recently.

## Goals

- Time can be a Chirurgeon's first element.
- Temporal Blast and every Time composite (Paradox, Erosion, Withering, and Entropic when KEE is installed) get a Restorative version, with all five healing forms, like every other healing blast.
- A Temporal heal restores at most the HP the target lost since the start of the Chirurgeon's previous turn, and spends that record.
- One shared record of recent HP loss per creature, used by both Temporal healing and the Rewind talent, so the same lost HP can never be restored twice.

## Non-goals

- The other planned amendment ("a target saves against a given blast rider at most once per round from the same source") is a separate project.
- No change to the other elements' Restorative blasts, except where noted under Bolstering (it doesn't change).
- No new infusions or talents.

## Anti-goals

- A Temporal heal must never deal damage, to anyone (archetype safety invariant).
- The record must not grow without bound: no central table of every creature ever hurt, no entries older than the window that needs them.
- Temporal healing must not reach back into old damage, through a second heal, an outside heal, or the Rewind talent.

## Decisions (the user's)

- **The cap spends the record (option A).** An ally who lost 20 this round and has 30 more missing from earlier: a Temporal heal of 15 leaves 5 rewindable; a second heal restores at most 5.
- **One shared damage log (option 1)**, kept on each creature (not a central table), pruned to about two rounds, saved with the game. The Rewind talent moves onto it.
- The rest of the behaviour below was proposed and accepted as a whole ("sure").

## Approaches considered

1. **Shared damage log on every creature (chosen).** A game-wide listener records each HP loss on every creature in a small per-creature record. Covers summons, pets and allies who join mid-fight, and lets Rewind share it.
2. **Hidden effect on each ally.** Like Rewind's record today. Less machinery, but misses creatures without the effect, and records stay separate, so Rewind and Temporal healing could restore the same HP twice.
3. **No tracking, cap on missing HP only.** Simplest, but drops the "rewind recent harm" idea.

## Behaviour

### Element and blasts

- Time's focus is no longer blocked for Chirurgeons (`ChirurgeonElements` currently blocks Acid and Time). Acid stays blocked. The air rule is unchanged: plain air blast needs electric blast first.
- Restorative versions: Temporal, Paradox, Erosion, Withering; Entropic when KEE built it. Each only when that blast was built (`TimeBlasts.Built`) and the Time element finished configuring (`Main.TimeReady`), as acid's Corrosive Tide does. A composite qualifies because Time is a healing element (Erosion's earth half doesn't matter).
- Entropic is built in Time's late step, so its Restorative version is added in a late step after it, the way `ChirurgeonKee` adds KEE and Rot healing. `Main` already runs Time's late step before the Chirurgeon's.
- Names follow the existing pattern: "Restorative Temporal Blast", "Restorative Paradox Blast", and so on. Descriptions say the blast rewinds harm and state the cap, in base-game style (memory: match base-game text style).
- Targets: allies (including self), any creature type: `HealsWhom.Both`, which already means living, undead and construct. Dead targets only with Second Breath, as for every element.
- Dice, burn, icon, action type: as every Restorative blast (copied from the source blast).

### The cap

- **Rewindable harm** for a target = the HP it lost since the start of the casting Chirurgeon's previous turn.
  - Turn-based: from the moment the Chirurgeon's previous turn started. During the Chirurgeon's own turn that is the whole last round plus this turn so far.
  - Real time, or a Chirurgeon outside the turn-based fight: since the start of the previous round (the round boundary before last).
  - **The window never reaches past the kept history** (about two rounds). When the Chirurgeon has no previous turn start (its first turn of a fight, a fight that switched to turn-based, joining combat partway) or its previous turn start is older than the kept history (its turns were skipped while dead, unconscious or paralysed), the window is the whole kept history. So a first heal of a fight still rewinds the opening round's damage. *My call.*
- **A Temporal heal** restores min(rolled amount after Empower/Maximize, rewindable harm, missing HP).
- **Any healing spends the record**, from any source (spells, potions, fast healing, regeneration, other Chirurgeons, Temporal heals themselves), most recent loss first. This is the one change to existing behaviour: the Rewind talent's record currently ignores outside healing.
- **What spends it:** heal rules (`RuleHealDamage`). HP restored any other way (revival, resting, anything that lowers the damage counter directly) isn't hooked; instead, whenever the record is read it is clamped to the target's missing HP, so it can never exceed what there is to heal. *My call: simpler than hooking each restoration path, and out of combat the record expires within two rounds anyway.*
- **Only real HP counts:** temporary HP lost and ability damage don't add to the record (as Rewind today). HP loss nested inside another damage rule is counted once (as Rewind today, `DamageFrame`).

### With the Chirurgeon's other features

| Feature | With Time |
| --- | --- |
| Empower, Maximize | Apply to the roll; then the cap |
| Mending Wave | Each ally capped by its own record |
| Lingering Mend | The cap applies to the total at cast, and the whole capped total is spent from the record at cast. That total is split into now and fast healing as usual; the later fast-healing ticks don't spend the record again (they were paid for at cast). Otherwise a second Temporal heal could rewind the part still owed, and the ticks would then heal old damage. *Builder's call (from the anti-goal): a marker on the ticks' heal, or a custom fast-healing component* |
| Bolstering | Temporary HP is half of what was actually healed (after the cap); with Lingering Mend, half the capped total. The other elements keep using the rolled amount, as today |
| Warding, Purging Flow, Restorative infusion | Unchanged: they apply whether or not any HP was healed |
| Second Breath | Unchanged: Breath of Life revival, uncapped |
| Healing Buffer, Metahealing Master | Unchanged |

### Rewind talent (Time utility talent)

- Keeps its own window: HP lost since the end of its owner's last turn (turn-based), or since the last round boundary (real time, or outside the turn-based fight), as today.
- Reads that amount from the shared log instead of its own counter. Its heal is ordinary healing, so it spends the record.
- Spatial Rewind is unchanged (position stays on the Rewind talent's own record).
- Rewind's player-facing text doesn't change meaning, except that other healing in the window now reduces what Rewind restores. Update its description only if it currently promises otherwise.

## Constraints

- Follow the codebase's existing patterns: `HealingBlast` records and `HealingBlasts.Create` for Restorative versions; `RestorativeHeal` for the roll; `RestorativeTarget` for eligibility; GUIDs in `Guids.cs`, generated once; text in `LocalizedStrings.json`.
- Keep the log's arithmetic (adding a loss, spending a heal newest-first, summing since a point in time, pruning) in a game-independent file linked into the test project, as `TimeMath` is, and unit-test it.
- The record lives on the creature (for example a unit part), is created on first loss, pruned on every write and read, and removed when empty. Units that unload take it with them.
- Saved with the game; entries need an ordering that works in turn-based mode, where game time may not advance as in real time (a game-time stamp if it does, otherwise a counter).
- The listener is one object subscribed once at load, like `ConduitCombat`.
- Must load cleanly with and without KEE; a Time blast that failed to build simply has no Restorative version.

## Left to the builder

- How the window's starting point is stored: per Chirurgeon, the stamps of its last two turn starts (turn-based: `ITurnBasedModeHandler.HandleTurnStarted`) or round boundaries (real time).
- The exact mechanism for the cap inside `RestorativeHeal` (a flag or a subclass), as long as the other elements' behaviour is unchanged.
- How much history to keep: enough for the longest window (the Chirurgeon's previous turn start can be nearly two rounds back).

## Docs to update when built

- `docs/Archetypes.md`: Chirurgeon element table gains Time (Temporal and its composites; heals any creature type, capped by recent harm), plus the cap rules.
- `docs/Blasts.md`: the Temporal-healing and Time-first-element amendments move from planned to built, and the two open questions there (name, air rule) are answered: "Restorative Temporal Blast", air rule unchanged.
- README: the Chirurgeon section and Time's "Archetypes" line.
