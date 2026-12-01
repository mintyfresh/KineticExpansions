using System.Reflection;
using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.Configurators.UnitLogic.ActivatableAbilities;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Conditions.Builder;
using BlueprintCore.Conditions.Builder.ContextEx;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;

namespace KineticExpansions.Conduit;

/// <summary>
/// The Conduit's four infusions. Built after discovery: their blast lists, energies and breath shapes come
/// from discovered content.
/// </summary>
internal static class ConduitInfusions
{
    private const string Shaken = "25ec6cb6ab1845c48a95f9c20b034220";
    private const string Frightened = "f08a7239aa961f34c8301518e71d4cdf";
    private const string KineticistMainStatProperty = "f897845bbbc008d4f9c1c4a03e22357a";

    /// <summary>Sorcerous Surge toggles are exclusive with each other, separate from the game's substance group.</summary>
    private const ActivatableAbilityGroup SurgeGroup = (ActivatableAbilityGroup)0x4B44;

    private static readonly string[] SurgeAbilities =
        { Guids.SorcerousSurgeAbility1, Guids.SorcerousSurgeAbility2, Guids.SorcerousSurgeAbility3, Guids.SorcerousSurgeAbility4 };
    private static readonly string[] SurgeBuffs =
        { Guids.SorcerousSurgeBuff1, Guids.SorcerousSurgeBuff2, Guids.SorcerousSurgeBuff3, Guids.SorcerousSurgeBuff4 };

    public static string MantleBuff(string energy, bool ascendant) =>
        ConduitMath.DerivedGuid(ascendant ? "Conduit.MantleAscendant" : "Conduit.Mantle", energy);

    public static string BreathBurstBase(DiscoveredBloodline b) => ConduitMath.DerivedGuid("Conduit.BreathBurst", b.ProgressionGuid);
    private static string BreathBurstNormal(DiscoveredBloodline b) => ConduitMath.DerivedGuid("Conduit.BreathBurst.Normal", b.ProgressionGuid);
    private static string BreathBurstAscendant(DiscoveredBloodline b) => ConduitMath.DerivedGuid("Conduit.BreathBurst.Ascendant", b.ProgressionGuid);

    public static void ConfigureLate(IReadOnlyCollection<DiscoveredBloodline> bloodlines)
    {
        foreach (var bloodline in bloodlines.Where(b => b.Breath != null))
        {
            BreathBurst(bloodline);
        }

        // Every kineticist blast, plus Breath Burst: the substance infusions add bloodline energy to any blast.
        var allBlasts = BlueprintTool.Get<BlueprintFeature>(ConduitBurn.BurnFeature).GetComponent<AddKineticistPart>()
            .Blasts.Where(b => b != null).Select(b => b.AssetGuid.ToString())
            .Concat(bloodlines.Where(b => b.Breath != null).Select(BreathBurstBase))
            .Select(g => (Blueprint<BlueprintAbilityReference>)g)
            .ToList();

        SorcerousSurge(allBlasts);
        FrightfulBlast(allBlasts);
        foreach (var energy in bloodlines.Select(b => b.Energy).Distinct())
        {
            MantleBuffs(energy);
        }
        WyrmsMantle();
        BreathBurstFeature(bloodlines);

        FeatureSelectionConfigurator.For(GameRefs.InfusionSelection)
            .AddToAllFeatures(Guids.SorcerousSurgeFeature, Guids.BreathBurstFeature, Guids.FrightfulBlastFeature, Guids.WyrmsMantleFeature)
            .Configure();
    }

    private static FeatureConfigurator Infusion(string name, string guid, string key, int level, string icon) =>
        FeatureConfigurator.New(name, guid)
            .SetDisplayName($"Conduit.{key}.Name")
            .SetDescription($"Conduit.{key}.Description")
            .SetIcon(Icons.Of(icon))
            .SetGroups(FeatureGroup.KineticBlastInfusion)
            .SetIsClassFeature(true)
            .AddPrerequisiteClassLevel(GameRefs.KineticistClass, level)
            .AddPrerequisiteArchetypeLevel(Guids.ConduitArchetype, GameRefs.KineticistClass, level: level);

    private static void SorcerousSurge(List<Blueprint<BlueprintAbilityReference>> blasts)
    {
        for (int level = 1; level <= 4; level++)
        {
            BuffConfigurator.New($"SorcerousSurgeBuff{level}", SurgeBuffs[level - 1])
                .SetDisplayName($"Conduit.SorcerousSurge{level}.Name")
                .SetDescription("Conduit.SorcerousSurge.Description")
                .SetIcon(Icons.Of(Icons.SorcerousSurgeSource))
                .SetFlags(BlueprintBuff.Flags.HiddenInUi)
                .AddKineticistInfusionDamageTrigger(
                    actions: ActionsBuilder.New().Add(new SorcerousSurgeAction { SlotLevel = level }),
                    abilityList: blasts, checkSpellParent: true)
                .Configure();

            ActivatableAbilityConfigurator.New($"SorcerousSurgeAbility{level}", SurgeAbilities[level - 1])
                .SetDisplayName($"Conduit.SorcerousSurge{level}.Name")
                .SetDescription("Conduit.SorcerousSurge.Description")
                .SetIcon(Icons.Of(Icons.SorcerousSurgeSource))
                .SetBuff(SurgeBuffs[level - 1])
                .SetGroup(SurgeGroup)
                .SetWeightInGroup(1)
                .SetIsOnByDefault(false)
                .SetDeactivateImmediately(true)
                .SetActivationType(AbilityActivationType.WithUnitCommand)
                .SetActivateWithUnitCommand(UnitCommand.CommandType.Free)
                .AddComponent(new ConduitSlotRestriction { SlotLevel = level })
                .Configure();
        }

        Infusion("SorcerousSurgeFeature", Guids.SorcerousSurgeFeature, "SorcerousSurge", 3, Icons.SorcerousSurgeSource)
            .AddFacts(SurgeAbilities.Select(g => (Blueprint<BlueprintUnitFactReference>)g).ToList())
            .Configure();
    }

    private static void FrightfulBlast(List<Blueprint<BlueprintAbilityReference>> blasts)
    {
        var onSave = ActionsBuilder.New().ConditionalSaved(
            succeed: ActionsBuilder.New().Conditional(
                ConditionsBuilder.New().Add(new CasterAscendant()),
                ifTrue: ActionsBuilder.New().ApplyBuff(Shaken, ContextDuration.Fixed(1))),
            failed: ActionsBuilder.New().Conditional(
                ConditionsBuilder.New().Add(new CasterAscendant()),
                ifTrue: ActionsBuilder.New().ApplyBuff(Frightened, ContextDuration.VariableDice(DiceType.D4, 1)),
                ifFalse: ActionsBuilder.New().ApplyBuff(Shaken, ContextDuration.VariableDice(DiceType.D4, 1))));

        BuffConfigurator.New("FrightfulBlastBuff", Guids.FrightfulBlastBuff)
            .SetDisplayName("Conduit.FrightfulBlast.Name")
            .SetDescription("Conduit.FrightfulBlast.Description")
            .SetIcon(Icons.Of(Icons.FrightfulPresenceSource))
            .SetFlags(BlueprintBuff.Flags.HiddenInUi)
            .AddKineticistBurnModifier(appliableTo: blasts, burnType: KineticistBurnType.Infusion, value: 1)
            .AddKineticistInfusionDamageTrigger(
                actions: ActionsBuilder.New().SavingThrow(SavingThrowType.Will, onResult: onSave),
                abilityList: blasts, checkSpellParent: true)
            .AddContextCalculateAbilityParamsBasedOnClass(
                characterClass: GameRefs.KineticistClass, statType: StatType.Charisma, useKineticistMainStat: true)
            .Configure();

        ActivatableAbilityConfigurator.New("FrightfulBlastAbility", Guids.FrightfulBlastAbility)
            .SetDisplayName("Conduit.FrightfulBlast.Name")
            .SetDescription("Conduit.FrightfulBlast.Description")
            .SetIcon(Icons.Of(Icons.FrightfulPresenceSource))
            .SetBuff(Guids.FrightfulBlastBuff)
            .SetGroup(ActivatableAbilityGroup.SubstanceInfusion)
            .SetWeightInGroup(1)
            .SetIsOnByDefault(false)
            .SetDeactivateImmediately(true)
            .SetActivationType(AbilityActivationType.WithUnitCommand)
            .SetActivateWithUnitCommand(UnitCommand.CommandType.Free)
            .Configure();

        Infusion("FrightfulBlastFeature", Guids.FrightfulBlastFeature, "FrightfulBlast", 5, Icons.FrightfulPresenceSource)
            .AddFacts(new() { Guids.FrightfulBlastAbility })
            .Configure();
    }

    private static void MantleBuffs(string energyName)
    {
        var energy = (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), energyName);
        foreach (bool ascendant in new[] { false, true })
        {
            var buff = BuffConfigurator.New($"WyrmsMantle{(ascendant ? "Ascendant" : "")}{energyName}", MantleBuff(energyName, ascendant))
                .SetDisplayName("Conduit.WyrmsMantle.Name")
                .SetDescription("Conduit.WyrmsMantleBuff.Description")
                .SetIcon(Icons.Of(Icons.WyrmsMantleSource))
                .AddContextStatBonus(StatType.AC, ContextValues.Shared(WyrmsMantleAction.NaturalArmorValue), ModifierDescriptor.NaturalArmor)
                .AddDamageResistanceEnergy(type: energy, value: ContextValues.Constant(ascendant ? 20 : 10));
            if (ascendant)
            {
                buff.AddBuffDescriptorImmunity(descriptor: SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)
                    .AddSpellImmunityToSpellDescriptor(descriptor: SpellDescriptor.Fear);
            }
            buff.Configure();
        }
    }

    private static void WyrmsMantle()
    {
        AbilityConfigurator.New("WyrmsMantleAbility", Guids.WyrmsMantleAbility)
            .SetDisplayName("Conduit.WyrmsMantle.Name")
            .SetDescription("Conduit.WyrmsMantle.Description")
            .SetIcon(Icons.Of(Icons.WyrmsMantleSource))
            .SetType(AbilityType.Special)
            .SetRange(AbilityRange.Close)
            .SetCanTargetEnemies(false)
            .SetCanTargetFriends(true)
            .SetCanTargetSelf(false)
            .SetEffectOnAlly(AbilityEffectOnUnit.Helpful)
            .SetNotOffensive(true)
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: 2, wildTalentBurnCost: 0)
            .AddAbilityEffectRunAction(ActionsBuilder.New().Add(new WyrmsMantleAction()))
            .Configure();

        Infusion("WyrmsMantleFeature", Guids.WyrmsMantleFeature, "WyrmsMantle", 9, Icons.WyrmsMantleSource)
            .AddFacts(new() { Guids.WyrmsMantleAbility })
            .Configure();
    }

    /// <summary>
    /// Breath Burst, per bloodline: the Conduit's energy blast released in its dragon's breath shape. Damage
    /// follows the energy blast (1d6 per kinetic blast die plus half the main-stat bonus) in the bloodline
    /// energy, Reflex half. During Ascendance its area grows by half and it only affects enemies.
    /// </summary>
    private static void BreathBurst(DiscoveredBloodline b)
    {
        AbilityConfigurator.New($"BreathBurst{b.Progression.name}", BreathBurstBase(b))
            .SetDisplayName("Conduit.BreathBurst.Name")
            .SetDescription("Conduit.BreathBurst.Description")
            .SetIcon(b.Breath.Icon)
            .SetType(AbilityType.Special)
            .SetRange(b.IsCone ? AbilityRange.Custom : AbilityRange.Close)
            .SetCustomRange(60.Feet())
            .SetCanTargetPoint(true)
            .SetCanTargetEnemies(true)
            .AddAbilityVariants(new() { BreathBurstNormal(b), BreathBurstAscendant(b) })
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: 0, wildTalentBurnCost: 0)
            .Configure();

        BreathBurstVariant(b, BreathBurstNormal(b), ascendant: false);
        BreathBurstVariant(b, BreathBurstAscendant(b), ascendant: true);
    }

    private static void BreathBurstVariant(DiscoveredBloodline b, string guid, bool ascendant)
    {
        var energy = (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), b.Energy);
        var damage = ActionsBuilder.New().DealDamage(
            DamageTypes.Energy(energy),
            ContextDice.Value(DiceType.D6, diceCount: ContextValues.Rank(AbilityRankType.DamageDice), bonus: ContextValues.Rank(AbilityRankType.DamageBonus)),
            halfIfSaved: true);
        var actions = ascendant
            ? ActionsBuilder.New().Conditional(ConditionsBuilder.New().IsEnemy(), ifTrue: damage)
            : damage;
        string ascendanceBuff = ConduitTiers.AscendanceBuff(b);

        var ability = AbilityConfigurator.New($"BreathBurst{(ascendant ? "Ascendant" : "")}{b.Progression.name}", guid)
            .SetDisplayName(ascendant ? "Conduit.BreathBurstAscendant.Name" : "Conduit.BreathBurst.Name")
            .SetDescription("Conduit.BreathBurst.Description")
            .SetIcon(b.Breath.Icon)
            .SetType(AbilityType.Special)
            .SetActionType(UnitCommand.CommandType.Standard)
            .SetParent(BreathBurstBase(b))
            .SetCanTargetPoint(true)
            .SetCanTargetEnemies(true)
            .SetCanTargetFriends(true)
            .SetSpellResistance(false)
            .AddSpellDescriptorComponent(DescriptorOf(energy))
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: 2, wildTalentBurnCost: 0)
            .AddContextRankConfig(ContextRankConfigs.FeatureRank(GameRefs.KineticBlastFeature, type: AbilityRankType.DamageDice))
            .AddContextRankConfig(ContextRankConfigs.CustomProperty(KineticistMainStatProperty, type: AbilityRankType.DamageBonus).WithDiv2Progression())
            .AddContextCalculateAbilityParamsBasedOnClass(
                characterClass: GameRefs.KineticistClass, statType: StatType.Charisma, useKineticistMainStat: true)
            .AddAbilityEffectRunAction(actions, savingThrowType: SavingThrowType.Reflex);

        if (ascendant)
        {
            ability.AddAbilityCasterHasFacts(new() { ascendanceBuff });
        }
        else
        {
            ability.AddAbilityCasterHasNoFacts(new() { ascendanceBuff });
        }

        float scale = ascendant ? 1.5f : 1f;
        if (b.IsCone)
        {
            ability.SetRange(AbilityRange.Custom)
                .SetCustomRange(60.Feet())
                .AddAbilityTargetsAround(radius: (20 * scale).Feet(), targetType: Kingmaker.UnitLogic.Abilities.Components.TargetType.Any);
        }
        else
        {
            // Line colours reuse their breath weapon's projectile, lengthened to 120 feet (180 in Ascendance).
            var source = b.Breath.GetComponent<AbilityDeliverProjectile>();
            var line = (AbilityDeliverProjectile)typeof(object)
                .GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(source, null);
            line.name = null;
            line.m_Length = (120 * scale).Feet();
            ability.SetRange(AbilityRange.Custom).SetCustomRange((120 * scale).Feet()).AddComponent(line);
        }
        ability.Configure();
    }

    private static void BreathBurstFeature(IReadOnlyCollection<DiscoveredBloodline> bloodlines)
    {
        var feature = Infusion("BreathBurstFeature", Guids.BreathBurstFeature, "BreathBurst", 5, Icons.BreathBurstSource);
        foreach (var entry in ConduitBloodlines.ByColourFeature.Where(e => e.Value.Breath != null))
        {
            feature.AddFeatureIfHasFact(checkedFact: entry.Key, feature: BreathBurstBase(entry.Value));
        }
        feature.Configure();
    }

    private static SpellDescriptor DescriptorOf(DamageEnergyType energy) => energy switch
    {
        DamageEnergyType.Fire => SpellDescriptor.Fire,
        DamageEnergyType.Cold => SpellDescriptor.Cold,
        DamageEnergyType.Electricity => SpellDescriptor.Electricity,
        DamageEnergyType.Acid => SpellDescriptor.Acid,
        _ => SpellDescriptor.None,
    };
}
