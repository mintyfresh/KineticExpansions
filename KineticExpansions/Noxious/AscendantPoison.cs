using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Utils;
using HarmonyLib;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>
/// Ascendant Element (Poison). The game's Ascendant Element marks the chosen energy's damage so resistance and
/// immunity ignore it; poison isn't damage but a buff and spell descriptor, blocked by two immunity checks
/// (spell descriptor immunity and buff descriptor immunity). Both are patched so a poison effect from a holder
/// of this option isn't blocked, the same idea applied where poison immunity acts. Only the Poison part is
/// freed: an effect that also shares another descriptor with the immunity (disease, say) is still blocked.
/// </summary>
internal static class AscendantPoison
{
    private const string AscendantElementAcid = "d808baf783a063e4d84a1aaadbdd1cb7";
    private const string AscendantElementSelection = "535d4e5d8a5664f4797560c280941782";

    private static BlueprintFeature feature;

    public static void Configure()
    {
        var copy = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(AscendantElementAcid), "AscendantElementPoison",
            Guids.AscendantElementPoison, c => c is not Kingmaker.Designers.Mechanics.Facts.AscendantElement);
        copy.m_DisplayName = LocalizationTool.GetString("AscendantPoison.Name");
        copy.m_Description = LocalizationTool.GetString("AscendantPoison.Description");
        copy.m_Icon = Icons.Of(NoxiousBlasts.PoisonSpell);
        BlueprintCopier.Finish(copy);
        FeatureSelectionConfigurator.For(AscendantElementSelection).AddToAllFeatures(Guids.AscendantElementPoison).Configure();
        feature = copy;
    }

    /// <summary>True when the only descriptor the effect shares with the immunity is Poison and its source has the option.</summary>
    internal static bool Bypasses(SpellDescriptor immunity, SpellDescriptor effect, UnitEntityData caster)
    {
        if ((immunity & effect) != SpellDescriptor.Poison || caster == null)
        {
            return false;
        }
        // Null until Configure finished: if Noxious failed to load, the patches leave every immunity as is.
        return feature != null && caster.Descriptor.Progression.Features.HasFact(feature);
    }

    [HarmonyPatch(typeof(UnitPartSpellResistance), nameof(UnitPartSpellResistance.CanApply),
        typeof(UnitPartSpellResistance.SpellImmunity), typeof(AbilityData), typeof(UnitEntityData), typeof(SpellDescriptor?), typeof(BlueprintAbility))]
    internal static class SpellImmunityPatch
    {
        [HarmonyPostfix]
        private static void Postfix(UnitPartSpellResistance __instance, UnitPartSpellResistance.SpellImmunity immunity, AbilityData abilityData, UnitEntityData caster,
            SpellDescriptor? contextDescriptors, BlueprintAbility directBlueprint, ref bool __result)
        {
            if (!__result || immunity.Type != SpellImmunityType.SpellDescriptor)
            {
                return;
            }
            var effect = contextDescriptors ?? (directBlueprint ?? abilityData?.Blueprint)?.SpellDescriptor ?? SpellDescriptor.None;
            // As the game does, immunities the target currently has switched off don't count.
            if (Bypasses(immunity.SpellDescriptor & ~__instance.IgnoreSpellDescriptorImmunities, effect, caster))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(BuffDescriptorImmunity), nameof(BuffDescriptorImmunity.IsImmune))]
    internal static class BuffImmunityPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BuffDescriptorImmunity __instance, MechanicsContext context, ref bool __result)
        {
            if (__result && context != null && Bypasses(__instance.Descriptor, context.SpellDescriptor, context.MaybeCaster))
            {
                __result = false;
            }
        }
    }
}
