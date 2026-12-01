using System.Reflection;
using BlueprintCore.Utils;
using HarmonyLib;
using Kingmaker.Blueprints.JsonSystem;
using UnityModManagerNet;

namespace KineticExpansions;

public static class Main
{
    internal static Harmony HarmonyInstance;
    internal static UnityModManager.ModEntry ModEntry;
    internal static UnityModManager.ModEntry.ModLogger Log;

    public static bool Load(UnityModManager.ModEntry modEntry)
    {
        ModEntry = modEntry;
        Log = modEntry.Logger;
        HarmonyInstance = new Harmony(modEntry.Info.Id);
        try
        {
            HarmonyInstance.PatchAll(Assembly.GetExecutingAssembly());
        }
        catch
        {
            HarmonyInstance.UnpatchAll(HarmonyInstance.Id);
            throw;
        }
        return true;
    }

    [HarmonyPatch(typeof(BlueprintsCache))]
    internal static class BlueprintsCache_Patch
    {
        private static bool Initialized;

        [HarmonyPriority(Priority.First)]
        [HarmonyPatch(nameof(BlueprintsCache.Init)), HarmonyPostfix]
        internal static void Init_Postfix()
        {
            if (Initialized)
            {
                return;
            }
            Initialized = true;

            try
            {
                LocalizationTool.LoadLocalizationPacks(Path.Combine(ModEntry.Path, "LocalizedStrings.json"));
                Log.Log("Configuring blueprints.");
                Chirurgeon.Chirurgeon.Configure();
                BlueprintCheck.Run();
            }
            catch (Exception e)
            {
                Log.Error($"Failed to configure blueprints: {e}");
            }
        }
    }

    /// <summary>
    /// Integration with mods that build their blueprints after BlueprintsCache.Init. Kineticist Elements
    /// Expanded creates its elements in this same postfix, so ours must run after it.
    /// </summary>
    [HarmonyPatch(typeof(StartGameLoader))]
    internal static class StartGameLoader_Patch
    {
        private static bool Initialized;

        [HarmonyAfter("KineticistElementsExpanded")]
        [HarmonyPatch(nameof(StartGameLoader.LoadAllJson)), HarmonyPostfix]
        internal static void LoadAllJson_Postfix()
        {
            if (Initialized)
            {
                return;
            }
            Initialized = true;

            try
            {
                Chirurgeon.ChirurgeonKee.Configure();
            }
            catch (Exception e)
            {
                Log.Error($"Failed to configure mod integrations: {e}");
            }
        }
    }
}
