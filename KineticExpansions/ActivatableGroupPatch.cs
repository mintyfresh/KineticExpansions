using HarmonyLib;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Parts;

namespace KineticExpansions;

/// <summary>
/// Lets activatable abilities use group values the game's enum does not define (such as the
/// Chirurgeon's healing-substance group). The game stores group size increases in an array sized to the
/// enum, so an undefined group would index past its end. Such groups get the default size of 1 and
/// cannot be enlarged; groups the game defines are untouched.
/// </summary>
[HarmonyPatch(typeof(UnitPartActivatableAbility))]
internal static class ActivatableGroupPatch
{
    private static bool OutOfRange(UnitPartActivatableAbility part, ActivatableAbilityGroup group) =>
        (int)group < 0 || (int)group >= part.m_GroupsSizeIncreases.Length;

    [HarmonyPatch(nameof(UnitPartActivatableAbility.GetGroupSize)), HarmonyPrefix]
    internal static bool GetGroupSize_Prefix(UnitPartActivatableAbility __instance, ActivatableAbilityGroup group, ref int __result)
    {
        if (!OutOfRange(__instance, group))
        {
            return true;
        }
        __result = 1;
        return false;
    }

    [HarmonyPatch(nameof(UnitPartActivatableAbility.IncreaseGroupSize)), HarmonyPrefix]
    internal static bool IncreaseGroupSize_Prefix(UnitPartActivatableAbility __instance, ActivatableAbilityGroup group) =>
        !OutOfRange(__instance, group);

    [HarmonyPatch(nameof(UnitPartActivatableAbility.DecreaseGroupSize)), HarmonyPrefix]
    internal static bool DecreaseGroupSize_Prefix(UnitPartActivatableAbility __instance, ActivatableAbilityGroup group) =>
        !OutOfRange(__instance, group);
}
