using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using HarmonyLib;
using Kingmaker.Blueprints.Classes;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;

namespace KineticExpansions.Acid;

/// <summary>
/// Dissolution, Caustic Blast's rider: after a hit's damage, the target's resistance to every energy type
/// drops by 5 (10 from kineticist level 15) until the end of the caster's next turn. It never lowers a
/// resistance below 0 and never touches immunity; a second hit refreshes it rather than stacking.
/// </summary>
internal static class Dissolution
{
    private static BlueprintBuff buff;
    private static BlueprintCharacterClass kineticist;

    public static void Configure()
    {
        BuffConfigurator.New("AcidDissolutionBuff", Guids.DissolutionBuff)
            .SetDisplayName("Dissolution.Name")
            .SetDescription("Dissolution.Description")
            .SetIcon(Icons.Of("0c852a2405dd9f14a8bbcfaf245ff823"))
            .SetStacking(Kingmaker.UnitLogic.Buffs.Blueprints.StackingType.Replace)
            .Configure();
    }

    /// <summary>The rider run after Caustic Blast's damage: until the end of the caster's next turn.</summary>
    public static ActionList Rider() =>
        ActionsBuilder.New().ApplyBuff(Guids.DissolutionBuff, ContextDuration.Fixed(2)).Build();

    /// <summary>Lowers every energy resistance of a creature under Dissolution.</summary>
    [HarmonyPatch(typeof(AddDamageResistanceEnergy), nameof(AddDamageResistanceEnergy.CalculateValue))]
    internal static class ResistancePatch
    {
        [HarmonyPostfix]
        private static void Postfix(AddDamageResistanceBase.ComponentRuntime runtime, ref int __result)
        {
            if (__result <= 0 || runtime?.Owner == null)
            {
                return;
            }
            buff ??= BlueprintTool.Get<BlueprintBuff>(Guids.DissolutionBuff);
            var active = runtime.Owner.Buffs.GetBuff(buff);
            if (active == null)
            {
                return;
            }
            kineticist ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.KineticistClass);
            int level = active.Context?.MaybeCaster?.Descriptor.Progression.GetClassLevel(kineticist) ?? 0;
            __result = AcidMath.Dissolve(__result, AcidMath.DissolutionAmount(level));
        }
    }
}
