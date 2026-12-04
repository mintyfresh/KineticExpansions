# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

A Unity Mod Manager (UMM) mod for Pathfinder: Wrath of the Righteous that adds three Kineticist archetypes: Kinetic Cutthroat, Kinetic Chirurgeon and Draconic Conduit. Each comes with its own infusions. `docs/Archetypes.md` is the source of truth for every feature, level, burn cost and rules clarification. Read the relevant section before you implement or change a feature. If code and spec disagree, ask before changing either one.

## Commands

- `mise run build` builds the mod in Release mode (`dotnet build KineticExpansions.slnx -c Release`).
- `mise run test` runs the xunit tests in `KineticExpansions.Tests` (net10.0). The mod itself needs game assemblies, so the test project doesn't reference it. Instead it compiles the mod's game-independent source files (`Guids.cs`, and pure math such as `Chirurgeon/RestorativeMath.cs`) through `<Compile Include ... Link>`. Keep such files free of game types. To run one test: `dotnet test KineticExpansions.Tests --filter "FullyQualifiedName~RestorativeMathTests"`.
- Publishing a GitHub release runs `.github/workflows/release.yml`. It builds the mod against stripped game assemblies from the private `mintyfresh/BuildWrathMod` repo, reached through the `WRATH_BUILD_DEPLOY_KEY` deploy-key secret, and attaches `KineticExpansions-<Version>.zip` to the release. The tag, with or without a leading `v`, must match `Version` in both `Info.json` and the `.csproj`. Running the workflow by hand produces the zip as an artifact instead. After a game patch, run `mise run update` in BuildWrathMod to re-strip the assemblies.
- `mise run deploy` builds the mod and copies it into `$WrathPath/Mods/KineticExpansions`. It fails if Unity Mod Manager isn't installed yet, because that is what creates the `Mods` folder. Pass a configuration to use a different one: `scripts/deploy.sh Debug`.

## Layout

- `KineticExpansions/Main.cs` is the UMM entry point (`Main.Load`). A Harmony postfix on `BlueprintsCache.Init` loads `LocalizedStrings.json` and then configures blueprints, so every archetype's `Configure()` call goes there.
- `KineticExpansions/Guids.cs` holds every blueprint GUID the mod creates (see the GUID rule below).
- `KineticExpansions/LocalizedStrings.json` holds the BlueprintCore localization pack, which feature names and descriptions reference by key.
- `KineticExpansions/ILRepack.targets` merges BlueprintCore into the mod DLL after every build, in both Debug and Release. Its target is deliberately not named `ILRepack`, because the package's own target with that name would override it. It merges from the unmerged assembly in `obj/`, so incremental builds don't merge twice.
- The project was adapted from Owlcat.Templates' `Wrath.BPCoreModTemplate`. `Assembly-CSharp` and the `Owlcat*` assemblies are referenced publicized, so private game members can be used directly. Game assemblies are compile-only and never copied to the output. `UnityModManager` comes from NuGet only to satisfy the compiler, because the game supplies UMM at runtime.

## Stack

- C# class library targeting **net472**, built with the `dotnet` SDK. Use the `Microsoft.NETFramework.ReferenceAssemblies` package so net472 builds on Linux.
- **BlueprintCore** (`WW-Blueprint-Core` 2.8.7 from NuGet), merged into the mod DLL with `ILRepack.Lib.MSBuild.Task`. Don't switch to `ILRepack.MSBuild.Task`, which BlueprintCore's setup guide and the template use: its bundled Mono.Cecil crashes under the .NET 10 MSBuild runtime on Linux. The setup guide assumes Windows and Visual Studio, so translate its `.csproj` steps instead of running its Windows prompts.
- Harmony (`0Harmony.dll`, shipped with the game) for runtime patches, for example Overburn's max-burn check.
- Must load cleanly alongside Kineticist Elements Expanded (KEE), DarkCodex and the Kinetic Duelist mod. KEE is an optional dependency, used for the Chirurgeon's wood and positive elements. Detect it at load time and skip those features when it is absent.

## Linux environment

The developer runs Linux Mint, and the game runs through Steam Proton. Every workflow must work without Windows or Visual Studio.

- **Tooling:** `mise.toml` pins the .NET SDK and `ilspycmd` and sets `WrathPath`. Run `mise install` once. After that, `dotnet` and `ilspycmd` are on PATH inside the repo; in a shell without mise activated, use `mise exec -- <cmd>`. Add new tools to `mise.toml` instead of installing them globally.
- **Game folder:** `~/.steam/steam/steamapps/common/Pathfinder Second Adventure` (folder name confirmed). mise exports it as `$WrathPath`. Paths are case-sensitive.
- **Game assemblies:** `$WrathPath/Wrath_Data/Managed` (`Assembly-CSharp.dll`, `0Harmony.dll`, and others).
- **Blueprints:** `$WrathPath/blueprints.zip` is the game's JSON dump of every blueprint (`.jbp` files grouped by path, for example `Classes/Kineticist/Archetypes/KineticSharpshooter/`). Read blueprints and GUIDs with `unzip -l` / `unzip -p` instead of BubblePrints, which needs Wine.
- **Decompiling:** `ilspycmd -l c "$WrathPath/Wrath_Data/Managed/Assembly-CSharp.dll" | grep <Name>` finds a type, and `ilspycmd -t <Full.Type.Name> "$WrathPath/Wrath_Data/Managed/Assembly-CSharp.dll"` decompiles it. For example, burn logic lives in `Kingmaker.UnitLogic.Class.Kineticist.UnitPartKineticist`.
- **Logs and UMM settings:** inside the Proton prefix, `~/.steam/steam/steamapps/compatdata/1184370/pfx/drive_c/users/steamuser/AppData/LocalLow/Owlcat Games/`.
- **Deploy:** `mise run deploy` (see Commands). It overwrites the mod's files instead of replacing the folder, so UMM's `Settings.xml` is kept.

## Implementation conventions

- **Copy the game's own patterns.** Kinetic Sharpshooter is the reference for most features. Charged Ammunition and Kinetic Quiver show blasts channelled through weapons, and its form infusions show infusion-list restrictions. The base Elemental Overflow buff is the reference for buffs that react to burn. The Kinetic Duelist mod's public source shows how it handles kinetic weapons. Inspect the original blueprint before choosing an approach.
- **GUIDs:** generate each GUID once and keep them all in one constants file. Never regenerate or reuse a GUID, because saves reference blueprints by GUID.
- **Archetypes:** build them with `ArchetypeConfigurator`, using remove/add feature entries per level. The spec's levels follow the tabletop progression, so read the base Kineticist progression blueprint for the real levels before wiring anything.
- **Infusions:** new infusions join the shared infusion selection, gated on the archetype. Incompatible base infusions get an archetype exclusion, added the same way Sharpshooter excludes them.
- **Reuse existing blueprints wherever the spec names one:** Kinetic Healer, the Restoration spells' effect actions, the draconic bloodline's wings buff, Overwhelming Soul's Mind Over Matter, and the alchemist spell list.
- **Safety invariants from the spec:** Ascendance damage must check every tick that the unit is in combat. Overburn stat changes are temporary modifiers, never ability damage, and Con and Wis can never drop below 1 from Overburn. Chirurgeon healing variants must never deal damage.

## Testing

There is no automated test harness. Level test characters in-game with Toybox, then check each feature's tooltip, burn cost and combat log output.
