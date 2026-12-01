using HarmonyLib;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Lets the Healing Buffer pay burn for Restorative abilities. AbilityKineticist only knows Kinetic
/// Sharpshooter's quiver as an alternative burn source, so cost display and spending are patched here.
/// Every other ability goes through the game's code untouched.
/// </summary>
[HarmonyPatch(typeof(AbilityKineticist))]
internal static class HealingBufferPatch
{
    [HarmonyPatch(nameof(AbilityKineticist.CalculateCost)), HarmonyPostfix]
    internal static void CalculateCost_Postfix(AbilityData ability, ref int __result)
    {
        if (__result <= 0 || !HealingBuffer.IsRestorative(ability.Blueprint.AssetGuid))
        {
            return;
        }
        int pool = ability.Caster.Resources.GetResourceAmount(HealingBuffer.Resource);
        __result = RestorativeMath.SplitBurn(__result, pool).fromBurn;
    }

    /// <summary>Mirrors AbilityKineticist.Spend, taking burn from the pool first.</summary>
    [HarmonyPatch(nameof(AbilityKineticist.Spend)), HarmonyPrefix]
    internal static bool Spend_Prefix(AbilityKineticist __instance, AbilityData ability)
    {
        if (!HealingBuffer.IsRestorative(ability.Blueprint.AssetGuid))
        {
            return true;
        }
        var caster = ability.Caster.Get<UnitPartKineticist>();
        if (!caster)
        {
            return true;
        }

        int total = __instance.CalculateBurnCost(ability).Total;
        int pool = ability.Caster.Resources.GetResourceAmount(HealingBuffer.Resource);
        var (fromPool, fromBurn) = RestorativeMath.SplitBurn(total, pool);
        if (fromPool > 0)
        {
            ability.Caster.Resources.Spend(HealingBuffer.Resource, fromPool);
        }
        int accepted = caster.AcceptBurn(fromBurn, ability);
        EventBus.RaiseEvent(caster.Owner.Unit, (IKineticistAcceptBurnHandler h) =>
            h.HandleKineticistAcceptBurn(caster, accepted, ability));
        return false;
    }
}
