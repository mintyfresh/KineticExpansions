using HarmonyLib;
using Kingmaker.UI.MVVM._PCView.ActionBar;
using UniRx;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Shows the Healing Buffer's remaining points beside the action bar's burn indicator. The game only
/// refreshes that label when burn changes, which misses casts paid entirely from the buffer and resting,
/// so the label is recomputed after the game's own update each frame and written only when it differs.
/// Characters without a Healing Buffer keep the game's text unchanged.
/// </summary>
[HarmonyPatch(typeof(KineticBurnPCView))]
internal static class HealingBufferUiPatch
{
    private static bool loggedFailure;

    [HarmonyPatch("BindViewImplementation"), HarmonyPostfix]
    internal static void BindViewImplementation_Postfix(KineticBurnPCView __instance)
    {
        var view = __instance;
        view.AddDisposable(Observable.EveryLateUpdate().Subscribe(_ => Refresh(view)));
    }

    private static void Refresh(KineticBurnPCView view)
    {
        try
        {
            var vm = view.ViewModel;
            var unit = vm?.m_SelectedUnit?.Value;
            if (unit == null || !vm.IsKinetic.Value)
            {
                return;
            }
            var resources = unit.Descriptor.Resources;
            int? buffer = resources.ContainsResource(HealingBuffer.Resource)
                ? resources.GetResourceAmount(HealingBuffer.Resource)
                : null;
            if (buffer == null)
            {
                return;
            }
            string text = BurnLabel.Format(vm.AcceptedBurn.Value, vm.MaxBurn.Value, buffer);
            if (view.m_Label.text != text)
            {
                view.m_Label.text = text;
            }
        }
        catch (Exception e)
        {
            // Runs every frame: report once instead of flooding the log.
            if (!loggedFailure)
            {
                loggedFailure = true;
                Main.Log.Error($"Healing Buffer display failed: {e}");
            }
        }
    }
}
