using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// A unit's live Conduit state, always derived from its facts and current burn rather than stored, so
/// saves hold nothing extra. Max burn is a resource snapshot the game only refreshes on rest, so it is
/// already frozen through Ascendance, and Overburn's temporary Charisma never raises it.
/// </summary>
internal static class ConduitState
{
    private static BlueprintCharacterClass kineticist;

    /// <summary>The bloodline of the unit's chosen colour, or null if it isn't a Conduit.</summary>
    public static DiscoveredBloodline Bloodline(UnitEntityData unit)
    {
        if (unit == null)
        {
            return null;
        }
        foreach (var (colour, bloodline) in Colours())
        {
            if (unit.Descriptor.HasFact(colour))
            {
                return bloodline;
            }
        }
        return null;
    }

    private static List<(BlueprintFeature, DiscoveredBloodline)> colours;

    /// <summary>Colour features resolved once (rebuilt if discovery adds more after a first call).</summary>
    private static List<(BlueprintFeature, DiscoveredBloodline)> Colours()
    {
        if (colours == null || colours.Count != ConduitBloodlines.ByColourFeature.Count)
        {
            colours = ConduitBloodlines.ByColourFeature
                .Select(e => (BlueprintTool.TryGet<BlueprintFeature>(e.Key, out var f) ? f : null, e.Value))
                .Where(e => e.Item1 != null)
                .ToList();
        }
        return colours;
    }

    public static int KineticistLevel(UnitEntityData unit)
    {
        kineticist ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.KineticistClass);
        return unit.Descriptor.Progression.GetClassLevel(kineticist);
    }

    public static int Burn(UnitEntityData unit) => unit?.Get<UnitPartKineticist>()?.AcceptedBurn ?? 0;

    public static int MaxBurn(UnitEntityData unit) => unit?.Get<UnitPartKineticist>()?.MaxBurn ?? 0;

    /// <summary>Burn above maximum (Overburn); 0 when not over.</summary>
    public static int Over(UnitEntityData unit) => Math.Max(0, Burn(unit) - MaxBurn(unit));

    public static ConduitTier Tiers(UnitEntityData unit) =>
        Bloodline(unit) == null ? ConduitTier.None : ConduitMath.ActiveTiers(Burn(unit), MaxBurn(unit), KineticistLevel(unit));

    public static bool IsAscendant(UnitEntityData unit) => Tiers(unit).HasFlag(ConduitTier.Ascendance);

    // Draconic Release is once per round. Runtime only: a reload mid-round at worst allows one extra release.
    private static readonly HashSet<string> releasedThisRound = new();

    public static bool ReleasedThisRound(UnitEntityData unit) => unit != null && releasedThisRound.Contains(unit.UniqueId);

    public static void MarkReleased(UnitEntityData unit) => releasedThisRound.Add(unit.UniqueId);

    public static void ResetRound(UnitEntityData unit)
    {
        if (unit != null)
        {
            releasedThisRound.Remove(unit.UniqueId);
        }
    }
}
