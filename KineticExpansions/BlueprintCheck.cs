using System.Reflection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;

namespace KineticExpansions;

/// <summary>
/// Startup self-check: logs every GUID in Guids or GameRefs that does not resolve to a blueprint, so a
/// typo or a missing Configure() call shows up in the UMM log instead of as a broken feature in game.
/// </summary>
internal static class BlueprintCheck
{
    public static void Run()
    {
        int ok = 0, missing = 0;
        foreach (var (owner, name, guid) in Constants(typeof(Guids)).Concat(Constants(typeof(GameRefs))))
        {
            if (name.StartsWith("TypeId")) continue;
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
        Main.Log.Log($"Blueprint check: {ok} ok, {missing} missing");
    }

    private static IEnumerable<(string Owner, string Name, string Guid)> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (type.Name, f.Name, (string)f.GetRawConstantValue()));
}
