using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// The Cutthroat's six infusions. Each is a weapon technique: its attacks are ordinary weapon attacks that
/// Charged Steel charges, so each needs a qualifying weapon and an active Charged Steel blast.
/// </summary>
internal static class CutthroatInfusions
{
    private const string FeintAbility = "1bb6f0b196aa457ba80bdb312dc64952";
    private const string FeintBuffEnemyAC = "4cf41187a0764c51b86ce1f28df7de97";
    private const string FeintPropertyBAB = "e7b2296d485e4c25b4c745d5a7fe42cb";
    private const string BladeFromShadowsAbility = "6f0e5b1ae2b54453b02471698c57d88d";

    private sealed record Infusion(string Key, string Feature, string Ability, int Level, int Burn, string Icon);

    private static readonly Infusion Feint = new("Feint", Guids.CutthroatFeintInfusion, Guids.CutthroatFeintAbility, 1, 1, FeintAbility);
    private static readonly Infusion FanOfKnives = new("FanOfKnives", Guids.CutthroatFanOfKnivesInfusion, Guids.CutthroatFanOfKnivesAbility, 3, 1, Icons.FanOfKnivesSource);
    private static readonly Infusion Shadowstep = new("ShadowstepStrike", Guids.CutthroatShadowstepStrikeInfusion, Guids.CutthroatShadowstepStrikeAbility, 5, 2, BladeFromShadowsAbility);
    private static readonly Infusion Edge = new("OpportunistsEdge", Guids.CutthroatOpportunistsEdgeInfusion, Guids.CutthroatOpportunistsEdgeAbility, 7, 1, Icons.OpportunistsEdgeSource);
    private static readonly Infusion Whirling = new("WhirlingSteel", Guids.CutthroatWhirlingSteelInfusion, Guids.CutthroatWhirlingSteelAbility, 9, 3, Icons.WhirlingSteelSource);
    private static readonly Infusion ThousandCuts = new("ThousandCuts", Guids.CutthroatThousandCutsInfusion, Guids.CutthroatThousandCutsAbility, 13, 3, Icons.ThousandCutsSource);

    private static readonly Infusion[] All = { Feint, FanOfKnives, Shadowstep, Edge, Whirling, ThousandCuts };

    /// <summary>Fixed blueprints. Runs from Cutthroat.Configure.</summary>
    public static void Configure()
    {
        FeintAttack();
        FanOfKnivesAbility();
        ShadowstepStrike();
        OpportunistsEdge();
        WhirlingSteel();
        DeathByAThousandCuts();

        foreach (var infusion in All)
        {
            var feature = FeatureConfigurator.New($"Cutthroat{infusion.Key}Infusion", infusion.Feature)
                .SetDisplayName($"Cutthroat.{infusion.Key}.Name")
                .SetDescription($"Cutthroat.{infusion.Key}.Description")
                .SetIcon(Icons.Of(infusion.Icon))
                .SetGroups(FeatureGroup.KineticBlastInfusion)
                .SetIsClassFeature(true)
                .AddPrerequisiteClassLevel(GameRefs.KineticistClass, infusion.Level)
                .AddPrerequisiteArchetypeLevel(Guids.CutthroatArchetype, GameRefs.KineticistClass, level: infusion.Level)
                .AddFacts(new() { infusion.Ability });
            if (infusion == Edge)
            {
                feature.AddComponent(new OpportunistsEdgeExpiry());
            }
            feature.Configure();
        }

        FeatureSelectionConfigurator.For(GameRefs.InfusionSelection)
            .AddToAllFeatures(All.Select(i => (Blueprint<BlueprintFeatureReference>)i.Feature).ToArray())
            .Configure();
    }

    /// <summary>Once the Charged Steel toggles exist: each infusion needs one of them active.</summary>
    public static void ConfigureLate()
    {
        var toggles = ChargedSteel.ToggleBuffs.Select(b => (Blueprint<BlueprintUnitFactReference>)b).ToList();
        foreach (var infusion in All)
        {
            AbilityConfigurator.For(infusion.Ability)
                .AddAbilityCasterHasFacts(toggles, needsAll: false)
                .Configure();
        }
    }

    private static AbilityConfigurator Ability(Infusion infusion, AbilityRange range, UnitCommand.CommandType action) =>
        AbilityConfigurator.New($"Cutthroat{infusion.Key}Ability", infusion.Ability)
            .SetDisplayName($"Cutthroat.{infusion.Key}.Name")
            .SetDescription($"Cutthroat.{infusion.Key}.Description")
            .SetIcon(Icons.Of(infusion.Icon))
            .SetType(AbilityType.Special)
            .SetRange(range)
            .SetActionType(action)
            // A weapon flourish, as the game's combat maneuvers (Dirty Trick) play, not the default cast motion.
            .SetAnimation(Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Special)
            .OnConfigure(bp => bp.AnimationStyle = Kingmaker.View.Animation.CastAnimationStyle.CastActionSpecialAttack)
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: infusion.Burn, wildTalentBurnCost: 0)
            .AddComponent(new QualifyingWeaponRestriction());

    /// <summary>
    /// Feint: a free feint (the game's feint check: Bluff against the target's feint DC); on success the target
    /// is flat-footed against the attack that follows, as the Feint feat makes it. The flat-footed buff is
    /// removed after the attack.
    /// </summary>
    private static void FeintAttack()
    {
        // The game's feint check: Bluff (shown as Persuasion) against the target's feint DC. Built here rather
        // than copied from FeintAbility, whose checks are nested in a chain of feat conditionals.
        var ourCheck = new ContextActionSkillCheck
        {
            Stat = StatType.CheckBluff,
            UseCustomDC = true,
            CustomDC = new Kingmaker.UnitLogic.Mechanics.ContextValue
            {
                ValueType = Kingmaker.UnitLogic.Mechanics.ContextValueType.TargetCustomProperty,
                m_CustomProperty = BlueprintTool.GetRef<BlueprintUnitPropertyReference>(FeintPropertyBAB),
            },
            Success = ActionsBuilder.New().ApplyBuff(FeintBuffEnemyAC, ContextDuration.Fixed(1)).Build(),
            Failure = ActionsBuilder.New().Build(),
        };

        Ability(Feint, AbilityRange.Weapon, UnitCommand.CommandType.Standard)
            .SetCanTargetEnemies(true)
            .SetCanTargetFriends(false)
            .SetCanTargetSelf(false)
            .AddAbilityEffectRunAction(ActionsBuilder.New()
                .Add(ourCheck)
                .MeleeAttack()
                // Only the Cutthroat's own: an ally's Ranged Feint applies the same buff to the target.
                .RemoveBuff(FeintBuffEnemyAC, onlyFromCaster: true))
            .Configure();
    }

    private static void FanOfKnivesAbility()
    {
        Ability(FanOfKnives, AbilityRange.Personal, UnitCommand.CommandType.Standard)
            .SetCanTargetSelf(true)
            .AddAbilityEffectRunAction(ActionsBuilder.New().Add(new FanOfKnivesAttack()))
            .Configure();
    }

    private const string BladeFromShadowsSneakBuff = "6b54158fe24d4e97924863ab6d2f9a6b";

    // Parts of Blade from the Shadows that are pure mechanics; its Dark Lurker restrictions, initiative
    // buffs and Dimension Door are left out.
    private static readonly Type[] ShadowstepParts =
    {
        typeof(AbilityCustomTeleportation),
        typeof(Kingmaker.UnitLogic.Abilities.Components.TargetCheckers.AbilityTargetRangeRestriction),
        typeof(Kingmaker.UnitLogic.Abilities.Components.CasterCheckers.AbilityCasterMainWeaponIsMelee),
        typeof(AbilityExecuteActionOnCast),
    };

    /// <summary>
    /// Shadowstep Strike: moves as the game's Blade from the Shadows does (teleporting to the target), then
    /// makes one attack against which the target is flat-footed, using that ability's one-attack sneak buff.
    /// </summary>
    private static void ShadowstepStrike()
    {
        var source = BlueprintTool.Get<BlueprintAbility>(BladeFromShadowsAbility);
        var ability = Ability(Shadowstep, source.Range, UnitCommand.CommandType.Standard)
            .SetCustomRange(source.CustomRange)
            .SetCanTargetEnemies(true)
            .SetCanTargetFriends(false)
            .SetCanTargetSelf(false);
        foreach (var component in source.ComponentsArray.Where(c => c != null && ShadowstepParts.Contains(c.GetType())))
        {
            ability.AddComponent(ElementCloner.Clone(component));
        }

        var onArrival = source.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AdditionalAbilityEffectRunActionOnClickedTarget>();
        var ours = ElementCloner.Clone(onArrival);
        ours.Action = ActionsBuilder.New()
            .ApplyBuff(BladeFromShadowsSneakBuff, ContextDuration.Fixed(1), toCaster: true)
            .MeleeAttack()
            .Build();
        ability.AddComponent(ours);
        ElementCloner.Adopt(ability.Configure());
    }

    private static void OpportunistsEdge()
    {
        Ability(Edge, AbilityRange.Personal, UnitCommand.CommandType.Swift)
            .SetCanTargetSelf(true)
            .AddAbilityEffectRunAction(ActionsBuilder.New().ApplyBuff(Guids.OpportunistsEdgeBuff, ContextDuration.Fixed(1)))
            .Configure();
    }

    private static void WhirlingSteel()
    {
        Ability(Whirling, AbilityRange.Personal, UnitCommand.CommandType.Standard)
            .SetCanTargetSelf(true)
            .AddAbilityTargetsAround(radius: 10.Feet(), targetType: TargetType.Enemy)
            .AddAbilityEffectRunAction(ActionsBuilder.New().MeleeAttack())
            .Configure();
    }

    private static void DeathByAThousandCuts()
    {
        BuffConfigurator.New("CutthroatThousandCutsPenalty", Guids.ThousandCutsPenaltyBuff)
            .SetDisplayName("Cutthroat.ThousandCuts.Name")
            .SetDescription("Cutthroat.ThousandCutsPenalty.Description")
            .SetIcon(Icons.Of(Icons.ThousandCutsSource))
            .SetStacking(StackingType.Rank)
            .SetRanks(5)
            .AddStatBonus(stat: StatType.AC, value: -1, descriptor: ModifierDescriptor.UntypedStackable)
            .AddStatBonus(stat: StatType.AdditionalAttackBonus, value: -1, descriptor: ModifierDescriptor.UntypedStackable)
            .Configure();

        BuffConfigurator.New("CutthroatThousandCutsBuff", Guids.ThousandCutsBuff)
            .SetFlags(BlueprintBuff.Flags.HiddenInUi)
            .AddComponent(new ThousandCutsTrigger())
            .Configure();

        Ability(ThousandCuts, AbilityRange.Weapon, UnitCommand.CommandType.Standard)
            .SetIsFullRoundAction(true)
            .SetCanTargetEnemies(true)
            .SetCanTargetFriends(false)
            .SetCanTargetSelf(false)
            .AddAbilityEffectRunAction(ActionsBuilder.New()
                .ApplyBuff(Guids.ThousandCutsBuff, ContextDuration.Fixed(1), toCaster: true)
                .MeleeAttack(fullAttack: true)
                .RemoveBuff(Guids.ThousandCutsBuff, toCaster: true))
            .Configure();
    }
}
