using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.Kineticist;
using Newtonsoft.Json;

namespace KineticExpansions.Cutthroat;

/// <summary>Precision Overflow and Opportunist's Flow, which replace Elemental Overflow and Gather Power.</summary>
internal static class CutthroatOverflow
{
    public static void Configure()
    {
        FeatureConfigurator.New("PrecisionOverflowFeature", Guids.PrecisionOverflowFeature)
            .SetDisplayName("Cutthroat.PrecisionOverflow.Name")
            .SetDescription("Cutthroat.PrecisionOverflow.Description")
            .SetIcon(Icons.Of(Icons.PrecisionOverflowSource))
            .SetIsClassFeature(true)
            .AddComponent(new PrecisionOverflowBonus())
            .Configure();

        BuffConfigurator.New("OpportunistsFlowBuff", Guids.OpportunistsFlowBuff)
            .SetDisplayName("Cutthroat.OpportunistsFlow.Name")
            .SetDescription("Cutthroat.OpportunistsFlowBuff.Description")
            .SetIcon(Icons.Of(Icons.OpportunistsFlowSource))
            .AddComponent(new OpportunistsFlowDiscount())
            .Configure();

        FeatureConfigurator.New("OpportunistsFlowFeature", Guids.OpportunistsFlowFeature)
            .SetDisplayName("Cutthroat.OpportunistsFlow.Name")
            .SetDescription("Cutthroat.OpportunistsFlow.Description")
            .SetIcon(Icons.Of(Icons.OpportunistsFlowSource))
            .SetIsClassFeature(true)
            .AddComponent(new OpportunistsFlowTrigger())
            .Configure();
    }

    private static BlueprintCharacterClass kineticist;

    internal static int KineticistLevel(Kingmaker.EntitySystem.Entities.UnitEntityData unit)
    {
        kineticist ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.KineticistClass);
        return unit.Descriptor.Progression.GetClassLevel(kineticist);
    }
}

/// <summary>
/// Precision Overflow: sneak attack dice equal to 1.5 x current burn (rounded down), capped at kineticist
/// level. Re-applied whenever burn changes or the Cutthroat gains a level, so it is 0 after rest.
/// </summary>
[TypeId(Guids.TypeIdPrecisionOverflowBonus)]
public class PrecisionOverflowBonus : UnitFactComponentDelegate, IKineticistBurnValueHandler, IOwnerGainLevelHandler
{
    public override void OnTurnOn() => Apply();

    public override void OnTurnOff() => Owner.Stats.GetStat(StatType.SneakAttack)?.RemoveModifiersFrom(Runtime);

    public void HandleKineticistBurnValueChanged(UnitPartKineticist kineticist, int prevBurnValue, AbilityData ability) => Reapply();

    public void HandleUnitGainLevel() => Reapply();

    private void Reapply()
    {
        Owner.Stats.GetStat(StatType.SneakAttack)?.RemoveModifiersFrom(Runtime);
        Apply();
    }

    private void Apply()
    {
        int burn = Owner.Get<UnitPartKineticist>()?.AcceptedBurn ?? 0;
        int dice = CutthroatMath.PrecisionDice(burn, CutthroatOverflow.KineticistLevel(Owner));
        if (dice > 0)
        {
            Owner.Stats.GetStat(StatType.SneakAttack)?.AddModifier(dice, Runtime, ModifierDescriptor.UntypedStackable);
        }
    }
}

/// <summary>
/// Opportunist's Flow: the first sneak attack hit each round counts as gathering power, making the next
/// infusion cheaper. The once-per-round flag is saved with the game and cleared each round.
/// </summary>
[TypeId(Guids.TypeIdOpportunistsFlowTrigger)]
public class OpportunistsFlowTrigger
    : UnitFactComponentDelegate<OpportunistsFlowTrigger.ComponentData>, IInitiatorRulebookHandler<RuleAttackRoll>, ITickEachRound
{
    public class ComponentData
    {
        [JsonProperty]
        public bool UsedThisRound;
    }

    private static BlueprintBuff flowBuff;

    public void OnNewRound() => Data.UsedThisRound = false;

    public void OnEventAboutToTrigger(RuleAttackRoll evt)
    {
    }

    public void OnEventDidTrigger(RuleAttackRoll evt)
    {
        if (!evt.IsSneakAttack || Data.UsedThisRound)
        {
            return;
        }
        flowBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.OpportunistsFlowBuff);
        Owner.Buffs.AddBuff(flowBuff, Context, null);
        Data.UsedThisRound = true;
    }
}

/// <summary>
/// The gathered power: lowers the infusion part of the next kineticist ability's burn by 1 (2 from 11th
/// level), and is used up only by an ability that actually had infusion burn to discount.
/// </summary>
[TypeId(Guids.TypeIdOpportunistsFlowDiscount)]
public class OpportunistsFlowDiscount
    : UnitBuffComponentDelegate, IKineticistCalculateAbilityCostHandler, IKineticistAcceptBurnHandler
{
    public void HandleKineticistCalculateAbilityCost(UnitDescriptor caster, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility abilityBlueprint, ref KineticistAbilityBurnCost cost)
    {
        if (caster == Owner.Descriptor)
        {
            cost.Decrease(CutthroatMath.FlowDiscount(CutthroatOverflow.KineticistLevel(Owner)), KineticistBurnType.Infusion);
        }
    }

    public void HandleKineticistAcceptBurn(UnitPartKineticist kineticist, int burn, AbilityData ability)
    {
        var cost = AbilityKineticist.CalculateAbilityBurnCost(ability);
        if (cost.HasValue && cost.Value.InfusionBase + cost.Value.InfusionIncrease > 0)
        {
            (Fact as Buff)?.Remove();
        }
    }
}
