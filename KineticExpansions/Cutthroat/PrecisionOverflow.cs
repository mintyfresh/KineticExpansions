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

        // Retired: Opportunist's Flow now grants the game's own gathered power. Kept, hidden and inert, because
        // saves may still hold it.
        BuffConfigurator.New("OpportunistsFlowBuff", Guids.OpportunistsFlowBuff)
            .SetFlags(Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff.Flags.HiddenInUi)
            .Configure();

        FeatureConfigurator.New("OpportunistsFlowFeature", Guids.OpportunistsFlowFeature)
            .SetDisplayName("Cutthroat.OpportunistsFlow.Name")
            .SetDescription("Cutthroat.OpportunistsFlow.Description")
            .SetIcon(Icons.Of(Icons.OpportunistsFlowSource))
            .SetIsClassFeature(true)
            .AddComponent(new OpportunistsFlowTrigger())
            .AddComponent(new OpportunistsFlowGatheredPower())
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
/// Opportunist's Flow: the first sneak attack hit each round counts as gathering power. Once the hit has
/// resolved (so the hit that earned it doesn't spend it), the Cutthroat gains the game's own gathered power:
/// rank I, or rank II from 11th level. The game shows it, gives it its elemental glow, and clears it whenever
/// burn is accepted. The once-per-round flag is saved with the game and cleared each round.
/// </summary>
[TypeId(Guids.TypeIdOpportunistsFlowTrigger)]
public class OpportunistsFlowTrigger
    : UnitFactComponentDelegate<OpportunistsFlowTrigger.ComponentData>, IInitiatorRulebookHandler<RuleAttackWithWeapon>, ITickEachRound
{
    public class ComponentData
    {
        [JsonProperty]
        public bool UsedThisRound;
    }

    public void OnNewRound() => Data.UsedThisRound = false;

    public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
    {
    }

    public void OnEventDidTrigger(RuleAttackWithWeapon evt)
    {
        var roll = evt.AttackRoll;
        if (roll == null || !roll.IsHit || !roll.IsSneakAttack || Data.UsedThisRound)
        {
            return;
        }
        bool improved = CutthroatMath.FlowDiscount(CutthroatOverflow.KineticistLevel(Owner)) > 1;
        var gathered = BlueprintTool.Get<BlueprintBuff>(improved ? GameRefs.GatherPowerBuffII : GameRefs.GatherPowerBuffI);
        Owner.Buffs.AddBuff(gathered, Context, null);
        Data.UsedThisRound = true;
    }
}

/// <summary>
/// What the gathered power is worth to a Cutthroat. The game only applies gathered power for characters with the
/// Gather Power ability, which the Cutthroat gives up, so this feeds the same gather-power pool into its
/// kineticist burn costs while it holds gathered power: 1, or 2 from 11th level. The game spends the pool on
/// blast, then infusion, then metakinesis burn, as it does for Gather Power.
/// </summary>
[TypeId(Guids.TypeIdOpportunistsFlowGatheredPower)]
public class OpportunistsFlowGatheredPower : UnitFactComponentDelegate, IKineticistCalculateAbilityCostHandler
{
    public void HandleKineticistCalculateAbilityCost(UnitDescriptor caster, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility abilityBlueprint, ref KineticistAbilityBurnCost cost)
    {
        if (caster == Owner.Descriptor && Owner.Get<UnitPartKineticist>()?.GatherPowerRank > 0)
        {
            cost.IncreaseGatherPower(CutthroatMath.FlowDiscount(CutthroatOverflow.KineticistLevel(Owner)));
        }
    }
}
