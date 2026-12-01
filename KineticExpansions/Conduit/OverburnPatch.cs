using HarmonyLib;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// Overburn: while Ascendance is active, a Conduit may accept burn beyond its maximum. The game caps burn
/// at max in two places, the LeftBurn limit and AcceptBurn's clamp; both are lifted only for an ascendant
/// Conduit. The per-round burn limit still applies.
/// </summary>
[HarmonyPatch(typeof(UnitPartKineticist))]
internal static class OverburnPatch
{
    /// <summary>Burn an ascendant Conduit may still accept: effectively unlimited, so only the per-round cap binds.</summary>
    private const int Unlimited = 1000;

    [HarmonyPatch(nameof(UnitPartKineticist.LeftBurn), MethodType.Getter), HarmonyPostfix]
    internal static void LeftBurn_Postfix(UnitPartKineticist __instance, ref int __result)
    {
        if (ConduitState.IsAscendant(__instance.Owner.Unit))
        {
            __result = Unlimited;
        }
    }

    /// <summary>Mirrors AcceptBurn without the clamp to MaxBurn, for an ascendant Conduit only.</summary>
    [HarmonyPatch(nameof(UnitPartKineticist.AcceptBurn)), HarmonyPrefix]
    internal static bool AcceptBurn_Prefix(UnitPartKineticist __instance, ref int burn, AbilityData ability, ref int __result)
    {
        var unit = __instance.Owner.Unit;
        if (!ConduitState.IsAscendant(unit))
        {
            return true;
        }

        burn = Math.Max(0, Math.Min(burn, __instance.LeftBurnThisRound));
        int prev = __instance.AcceptedBurn;
        __instance.m_BurnHolderCache.CurrentBurn = prev + burn;
        if (unit.IsInCombat)
        {
            __instance.AcceptedBurnThisRound += burn;
        }
        var settings = __instance.m_Settings;
        __instance.Owner.Buffs.GetBuff(settings.GatherPowerBuff1)?.RemoveAfterDelay();
        __instance.Owner.Buffs.GetBuff(settings.GatherPowerBuff2)?.RemoveAfterDelay();
        __instance.Owner.Buffs.GetBuff(settings.GatherPowerBuff3)?.RemoveAfterDelay();
        __instance.GatherPowerRank = 0;

        if (prev != __instance.AcceptedBurn)
        {
            var kineticist = __instance;
            EventBus.RaiseEvent(unit, (IKineticistBurnValueHandler h) => h.HandleKineticistBurnValueChanged(kineticist, prev, ability));
            EventBus.RaiseEvent((IKineticistGlobalHandler h) => h.HandleKineticistBurnValueChanged(kineticist, prev, ability));
        }
        __result = burn;
        return false;
    }
}
