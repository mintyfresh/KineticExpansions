using BlueprintCore.Utils;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>
/// Gather Power's visual for an acid kineticist: copies of water's gather-power buffs whose effect is tinted
/// acid green. If a tinted copy can't be made at load, the effect falls back to water's own.
/// </summary>
internal static class AcidGatherPowerFx
{
    public const string WaterBuff = "8a59a1b6f3db18e4d831623718706a03";
    public const string WaterBuffEmpowered = "68c1e339205d6c14e902aeb4c7ee2d2c";

    /// <summary>Creates the acid buffs. Returns false (leaving acid on water's buffs) if they couldn't be made.</summary>
    public static bool Configure()
    {
        try
        {
            Copy(WaterBuff, "AcidGatherPowerBuff", Guids.AcidGatherPowerBuff);
            Copy(WaterBuffEmpowered, "AcidGatherPowerBuffEmpowered", Guids.AcidGatherPowerBuffEmpowered);
            return true;
        }
        catch (Exception e)
        {
            Main.Log.Warning($"Acid: gather power uses water's visual: {e.Message}");
            return false;
        }
    }

    private static void Copy(string source, string name, string guid)
    {
        var water = BlueprintTool.Get<BlueprintBuff>(source);
        var copy = BlueprintCopier.Copy(water, name, guid);
        if (!string.IsNullOrEmpty(water.FxOnStart?.AssetId))
        {
            copy.FxOnStart = new PrefabLink { AssetId = FxRecolor.Tinted(water.FxOnStart.AssetId, AcidVisuals.Green, water.FxOnStart.AssetId) };
        }
        BlueprintCopier.Finish(copy);
    }
}
