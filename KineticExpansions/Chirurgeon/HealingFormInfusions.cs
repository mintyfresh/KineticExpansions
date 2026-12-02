using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Conditions.Builder;
using BlueprintCore.Conditions.Builder.ContextEx;
using BlueprintCore.Actions.Builder;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// The Chirurgeon's healing form infusions. Each is a feature in the shared infusion selection, gated on
/// the archetype, and a variant under every Restorative base that shows once the feature is known.
/// </summary>
internal static class HealingFormInfusions
{
    internal sealed record FormInfusion(string Key, string FeatureGuid, int MinLevel, int Burn, string Icon);

    public static readonly FormInfusion Lifeline = new("Lifeline", Guids.LifelineInfusion, 1, 1, Icons.ExtendedRangeInfusion);
    public static readonly FormInfusion MendingWave = new("MendingWave", Guids.MendingWaveInfusion, 5, 2, Icons.CureLightWoundsMass);
    public static readonly FormInfusion LingeringMend = new("LingeringMend", Guids.LingeringMendInfusion, 7, 1, Icons.FastHealing1);
    public static readonly FormInfusion PurgingFlow = new("PurgingFlow", Guids.PurgingFlowInfusion, 9, 2, Icons.RemoveSickness);
    public static readonly FormInfusion SecondBreath = new("SecondBreath", Guids.SecondBreathInfusion, 13, 4, Icons.BreathOfLifeTouch);

    private static readonly FormInfusion[] All = { Lifeline, MendingWave, LingeringMend, PurgingFlow, SecondBreath };


    /// <summary>Infusion features and shared blueprints. Runs before any Restorative blast is built.</summary>
    public static void ConfigureFeatures()
    {
        foreach (var infusion in All)
        {
            FeatureConfigurator.New($"{infusion.Key}Infusion", infusion.FeatureGuid)
                .SetDisplayName($"Chirurgeon.{infusion.Key}.Name")
                .SetDescription($"Chirurgeon.{infusion.Key}.Description")
                .SetIcon(Icons.Of(infusion.Icon))
                .SetGroups(FeatureGroup.KineticBlastInfusion)
                .SetIsClassFeature(true)
                .AddPrerequisiteClassLevel(GameRefs.KineticistClass, infusion.MinLevel)
                .AddPrerequisiteArchetypeLevel(Guids.ChirurgeonArchetype, GameRefs.KineticistClass, level: infusion.MinLevel)
                .Configure();
        }
        FeatureSelectionConfigurator.For(GameRefs.InfusionSelection)
            .AddToAllFeatures(All.Select(i => (Blueprint<BlueprintFeatureReference>)i.FeatureGuid).ToArray())
            .Configure();

        BuffConfigurator.New("LingeringMendBuff", Guids.LingeringMendBuff)
            .SetDisplayName("Chirurgeon.LingeringMend.Name")
            .SetDescription("Chirurgeon.LingeringMendBuff.Description")
            .SetIcon(Icons.Of(Icons.FastHealing1))
            // Stack: recasting on the same target must not discard the fast healing still owed.
            .SetStacking(Kingmaker.UnitLogic.Buffs.Blueprints.StackingType.Stack)
            .AddEffectFastHealing(heal: 0, bonus: ContextValues.Shared(RestorativeHeal.LingeringSharedValue))
            .Configure();

        // Temporal Lingering Mend: the same fast healing, but its ticks don't spend the target's recent harm,
        // because the whole capped amount was spent when it was cast.
        var temporal = BuffConfigurator.New("TemporalLingeringMendBuff", Guids.TemporalLingeringMendBuff)
            .SetDisplayName("Chirurgeon.LingeringMend.Name")
            .SetDescription("Chirurgeon.LingeringMendBuff.Description")
            .SetIcon(Icons.Of(Icons.FastHealing1))
            .SetStacking(Kingmaker.UnitLogic.Buffs.Blueprints.StackingType.Stack)
            .AddEffectFastHealing(heal: 0, bonus: ContextValues.Shared(RestorativeHeal.LingeringSharedValue))
            .Configure();
        Time.RecentHarm.NonSpendingHealSources.Add(temporal);
    }

    /// <summary>Builds the five form variants under one blast's Restorative base.</summary>
    public static void CreateVariants(HealingBlast blast, HealingBlasts.SourceBlast source)
    {
        // A fresh action per variant: game elements belong to the blueprint that holds them.
        RestorativeHeal Heal() => new() { DiceMultiplier = source.DiceMultiplier, Temporal = blast.Temporal };

        Variant(blast, source, Lifeline, blast.Forms.Lifeline, AbilityRange.Custom, Heal(),
            customize: c => c.SetCustomRange(120.Feet()));

        Variant(blast, source, MendingWave, blast.Forms.MendingWave, AbilityRange.Close,
            new RestorativeHeal { DiceMultiplier = source.DiceMultiplier, Half = true, Temporal = blast.Temporal },
            customize: c => c
                .SetCanTargetPoint(true)
                .AddAbilityCasterHasNoFacts(new() { Guids.RestorativeGreaterBuff })
                .AddAbilityTargetsAround(radius: 20.Feet(), targetType: TargetType.Ally));

        Variant(blast, source, LingeringMend, blast.Forms.LingeringMend, AbilityRange.Close,
            new RestorativeHeal { DiceMultiplier = source.DiceMultiplier, Lingering = true, Temporal = blast.Temporal });

        Variant(blast, source, PurgingFlow, blast.Forms.PurgingFlow, AbilityRange.Close, Heal(),
            extraActions: RemoveFirstCondition);

        // Second Breath: the spell's resurrection only. Breath of Life's damage branch for undead is
        // deliberately not copied, so a healing variant can never hurt anyone.
        Variant(blast, source, SecondBreath, blast.Forms.SecondBreath, AbilityRange.Close, heal: null,
            extraActions: a => a.Add(new ContextActionBreathOfLife
            {
                Value = new ContextDiceValue
                {
                    DiceType = DiceType.D8,
                    DiceCountValue = ContextValues.Constant(5),
                    BonusValue = ContextValues.Rank(),
                },
            }),
            customize: c => c
                .AddContextRankConfig(ContextRankConfigs.ClassLevel(new[] { GameRefs.KineticistClass }, max: 25))
                .AddComponent(new RecentlyDeadAllyTarget()),
            targetDead: true);
    }

    private static void Variant(
        HealingBlast blast, HealingBlasts.SourceBlast source, FormInfusion infusion, string guid, AbilityRange range,
        RestorativeHeal heal, Action<ActionsBuilder> extraActions = null,
        Action<BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities.AbilityConfigurator> customize = null,
        bool targetDead = false)
    {
        HealingBlasts.CreateVariant(blast, source, guid, $"Restorative{blast.Name}{infusion.Key}",
            $"Chirurgeon.{infusion.Key}.Name", $"Chirurgeon.{infusion.Key}.Description", infusion.Burn, range, heal,
            extraActions,
            c =>
            {
                // As in the base game, a form variant shows its infusion's icon, not the blast's.
                c.SetIcon(Icons.Of(infusion.Icon));
                c.AddAbilityShowIfCasterHasFact(unitFact: infusion.FeatureGuid);
                customize?.Invoke(c);
            },
            targetDead);
    }

    /// <summary>Purging Flow: removes the first of sickened, nauseated, fatigued, staggered that is present.</summary>
    private static void RemoveFirstCondition(ActionsBuilder actions)
    {
        SpellDescriptor[] order = { SpellDescriptor.Sickened, SpellDescriptor.Nauseated, SpellDescriptor.Fatigue, SpellDescriptor.Staggered };
        ActionsBuilder chain = null;
        for (int i = order.Length - 1; i >= 0; i--)
        {
            chain = ActionsBuilder.New().Conditional(
                ConditionsBuilder.New().HasBuffWithDescriptor(spellDescriptor: order[i]),
                ifTrue: ActionsBuilder.New().RemoveBuffsByDescriptor(order[i]),
                ifFalse: chain);
        }
        actions.AddAll(chain.Build());
    }
}
