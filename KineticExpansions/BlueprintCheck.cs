using System.Reflection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;

namespace KineticExpansions;

/// <summary>
/// Startup self-check: logs every GUID in Guids or GameRefs that does not resolve to a blueprint, so a
/// typo or a missing Configure() call shows up in the UMM log instead of as a broken feature in game.
/// Runs after the late (other-mods) step, since much of the mod is only built then. GUIDs marked
/// [NeedsKee] are skipped when Kineticist Elements Expanded isn't installed.
/// </summary>
internal static class BlueprintCheck
{
    public static void Run()
    {
        int ok = 0, missing = 0, skipped = 0;
        bool kee = BlueprintTool.TryGet<SimpleBlueprint>(Chirurgeon.ChirurgeonKee.ElementalFocusWood, out _);
        foreach (var (owner, name, guid, needsKee) in Constants(typeof(Guids)).Concat(Constants(typeof(GameRefs))))
        {
            if (name.StartsWith("TypeId")) continue;
            if (needsKee && !kee)
            {
                skipped++;
                continue;
            }
            if (BlueprintTool.TryGet<SimpleBlueprint>(guid, out _))
            {
                ok++;
            }
            else
            {
                missing++;
                Main.Log.Error($"Blueprint check: {owner}.{name} ({guid}) does not resolve");
            }
        }
        Main.Log.Log($"Blueprint check: {ok} ok, {missing} missing" + (skipped > 0 ? $", {skipped} skipped (KEE not installed)" : ""));
    }

    /// <summary>The GUID of every named blueprint the mod creates.</summary>
    internal static IEnumerable<string> ModGuids() =>
        Constants(typeof(Guids)).Where(c => !c.Name.StartsWith("TypeId")).Select(c => c.Guid);

    private static IEnumerable<(string Owner, string Name, string Guid, bool NeedsKee)> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (type.Name, f.Name, (string)f.GetRawConstantValue(), f.IsDefined(typeof(NeedsKeeAttribute), false)));
}
