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
        // Session-wide rules that react to combat events for every unit.
        Kingmaker.PubSubSystem.EventBus.Subscribe(new Conduit.ConduitCombat());
        // Every creature's recent harm, for Temporal healing and the Rewind talent.
        Kingmaker.PubSubSystem.EventBus.Subscribe(new Time.RecentHarmListener());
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
            }
            catch (Exception e)
            {
                Log.Error($"Failed to load localization: {e}");
            }
            Log.Log("Configuring blueprints.");
            // Acid first: the archetypes discover blasts and elements, so acid must already be in place.
            AcidReady = Run("Acid element", Acid.Acid.Configure);
            NoxiousReady = Run("Noxious blast", Noxious.Noxious.Configure);
            TimeReady = Run("Time element", Time.Time.Configure);
            ChirurgeonReady = Run("Kinetic Chirurgeon", Chirurgeon.Chirurgeon.Configure);
            ConduitReady = Run("Draconic Conduit", Conduit.Conduit.Configure);
            CutthroatReady = Run("Kinetic Cutthroat", Cutthroat.Cutthroat.Configure);
        }
    }

    // Each archetype's late step only runs if its early step succeeded, so a failure never leaves a late
    // step working on half-built blueprints.
    internal static bool AcidReady;
    internal static bool NoxiousReady;
    internal static bool TimeReady;
    internal static bool ChirurgeonReady;
    internal static bool ConduitReady;
    internal static bool CutthroatReady;

    internal static bool Run(string what, Action configure)
    {
        try
        {
            configure();
            return true;
        }
        catch (Exception e)
        {
            Log.Error($"Failed to configure {what}: {e}");
            return false;
        }
    }

    /// <summary>
    /// Steps that depend on other mods' content. Kineticist Elements Expanded and similar mods build their
    /// blueprints in this same postfix, so ours runs last.
    /// </summary>
    [HarmonyPatch(typeof(StartGameLoader))]
    internal static class StartGameLoader_Patch
    {
        private static bool Initialized;

        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("KineticistElementsExpanded")]
        [HarmonyPatch(nameof(StartGameLoader.LoadAllJson)), HarmonyPostfix]
        internal static void LoadAllJson_Postfix()
        {
            if (Initialized)
            {
                return;
            }
            Initialized = true;

            if (AcidReady)
            {
                Run("Acid element mod integrations", Acid.Acid.ConfigureLate);
            }
            if (TimeReady)
            {
                Run("Time element mod integrations", Time.Time.ConfigureLate);
            }
            if (ChirurgeonReady)
            {
                Run("Kinetic Chirurgeon mod integrations", Chirurgeon.ChirurgeonKee.Configure);
            }
            if (ConduitReady)
            {
                Run("Draconic Conduit discovery", Conduit.Conduit.ConfigureLate);
            }
            if (CutthroatReady)
            {
                Run("Kinetic Cutthroat discovery", Cutthroat.Cutthroat.ConfigureLate);
            }
            // After every step, including the late ones, so each feature built so far is linked.
            Run("Prerequisite links", PrerequisiteLinks.Run);
            BlueprintCheck.Run();
        }
    }
}
