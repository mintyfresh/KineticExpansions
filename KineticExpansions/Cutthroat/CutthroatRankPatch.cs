using BlueprintCore.Utils;
using HarmonyLib;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Rogue talents that scale with rogue level count a Kinetic Cutthroat's kineticist levels as rogue levels.
/// Only the rank configs recorded at load (rogue-talent configs counting Rogue) are touched, and only for a
/// unit with the Cutthroat flag, so other kineticists, including rogue/kineticist multiclasses, are unaffected.
/// </summary>
[HarmonyPatch(typeof(ContextRankConfig), nameof(ContextRankConfig.GetBaseValue))]
internal static class CutthroatRankPatch
{
    private static readonly HashSet<ContextRankConfig> Scaled = new();

    private static BlueprintCharacterClass rogue;
    private static BlueprintCharacterClass kineticist;
    private static BlueprintFeature flag;

    /// <summary>The base value types that count class levels from the config's class list.</summary>
    internal static bool CountsClassLevels(ContextRankBaseValueType type) => type
        is ContextRankBaseValueType.ClassLevel
        or ContextRankBaseValueType.SummClassLevelWithArchetype
        or ContextRankBaseValueType.OwnerSummClassLevelWithArchetype
        or ContextRankBaseValueType.MaxClassLevelWithArchetype;

    internal static void Add(ContextRankConfig config) => Scaled.Add(config);

    [HarmonyPostfix]
    internal static void Postfix(ContextRankConfig __instance, MechanicsContext context, ref int __result)
    {
        if (Scaled.Count == 0 || !Scaled.Contains(__instance))
        {
            return;
        }
        var type = __instance.m_BaseValueType;
        UnitEntityData unit = type == ContextRankBaseValueType.OwnerSummClassLevelWithArchetype
            ? context.MaybeOwner
            : context.MaybeCaster;
        if (unit == null)
        {
            return;
        }
        flag ??= BlueprintTool.Get<BlueprintFeature>(Guids.CutthroatSneakFlag);
        var progression = unit.Descriptor.Progression;
        if (!progression.Features.HasFact(flag))
        {
            return;
        }
        rogue ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.RogueClass);
        kineticist ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.KineticistClass);
        __result = CutthroatMath.RogueRankForCutthroat(__result, progression.GetClassLevel(rogue),
            progression.GetClassLevel(kineticist), type == ContextRankBaseValueType.MaxClassLevelWithArchetype);
    }
}
