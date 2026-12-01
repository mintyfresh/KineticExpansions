using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using BlueprintCore.Conditions.Builder;
using BlueprintCore.Conditions.Builder.ContextEx;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;

namespace KineticExpansions.Conduit;

/// <summary>
/// The draconic bloodline tiers. Scales and Wyrmfire depend only on the bloodline energy; Ascendance also
/// carries the colour's own wings, so it is built per bloodline. All are built after discovery.
/// </summary>
internal static class ConduitTiers
{
    private const string Shaken = "25ec6cb6ab1845c48a95f9c20b034220";

    public static string ScalesBuff(DiscoveredBloodline b) => ConduitMath.DerivedGuid("Conduit.Scales", b.Energy);
    public static string WyrmfireBuff(DiscoveredBloodline b) => ConduitMath.DerivedGuid("Conduit.Wyrmfire", b.Energy);
    public static string AscendanceBuff(DiscoveredBloodline b) => ConduitMath.DerivedGuid("Conduit.Ascendance", b.ProgressionGuid);

    /// <summary>Energy-independent pieces: Overburn and the frightful presence aura. Runs from Conduit.Configure.</summary>
    public static void ConfigureFrightfulPresence()
    {
        BuffConfigurator.New("ConduitOverburnBuff", Guids.ConduitOverburnBuff)
            .SetDisplayName("Conduit.Overburn.Name")
            .SetDescription("Conduit.Overburn.Description")
            .SetIcon(Icons.Of(Icons.BurnSource))
            .AddComponent(new OverburnStats())
            .Configure();

        BuffConfigurator.New("ConduitFrightfulPresenceCooldown", Guids.ConduitFrightfulPresenceCooldown)
            .SetDisplayName("Conduit.FrightfulPresence.Name")
            .SetDescription("Conduit.FrightfulPresenceCooldown.Description")
            .SetFlags(BlueprintBuff.Flags.HiddenInUi)
            .Configure();

        // As Form of the Dragon III's frightful presence: enemies entering or starting a round in the aura
        // save once; failure leaves them shaken, success makes them immune for a day.
        var onSave = ActionsBuilder.New().ConditionalSaved(
            succeed: ActionsBuilder.New().ApplyBuff(Guids.ConduitFrightfulPresenceCooldown, ContextDuration.Fixed(1, DurationRate.Days)),
            failed: ActionsBuilder.New().ApplyBuff(Shaken, ContextDuration.VariableDice(DiceType.D6, 5, rate: DurationRate.Rounds)));
        var affect = ActionsBuilder.New().Conditional(
            ConditionsBuilder.New()
                .IsEnemy()
                .HasBuff(Guids.ConduitFrightfulPresenceCooldown, negate: true)
                .HasBuff(Shaken, negate: true),
            ifTrue: ActionsBuilder.New().SavingThrow(SavingThrowType.Will, onResult: onSave));

        AbilityAreaEffectConfigurator.New("ConduitFrightfulPresenceArea", Guids.ConduitFrightfulPresenceArea)
            .SetShape(AreaEffectShape.Cylinder)
            .SetSize(30.Feet())
            .SetAffectEnemies(true)
            .SetAggroEnemies(false)
            .AddAbilityAreaEffectRunAction(unitEnter: affect, round: affect)
            .Configure();

        BuffConfigurator.New("ConduitFrightfulPresenceBuff", Guids.ConduitFrightfulPresenceBuff)
            .SetDisplayName("Conduit.FrightfulPresence.Name")
            .SetDescription("Conduit.FrightfulPresence.Description")
            .SetIcon(Icons.Of(Icons.FrightfulPresenceSource))
            .SetFlags(BlueprintBuff.Flags.HiddenInUi)
            .AddSpellDescriptorComponent(SpellDescriptor.Fear)
            .AddContextCalculateAbilityParamsBasedOnClass(
                characterClass: GameRefs.KineticistClass, statType: StatType.Charisma, useKineticistMainStat: true)
            .AddAreaEffect(Guids.ConduitFrightfulPresenceArea)
            .Configure();
    }

    /// <summary>Tier buffs for every discovered bloodline that pairs with an element. Runs after discovery.</summary>
    public static void ConfigureLate(IEnumerable<DiscoveredBloodline> bloodlines)
    {
        foreach (var energyGroup in bloodlines.GroupBy(b => b.Energy))
        {
            var sample = energyGroup.First();
            var energy = (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), sample.Energy);
            Scales(sample, energy);
            Wyrmfire(sample, energy);
        }
        foreach (var bloodline in bloodlines)
        {
            Ascendance(bloodline, (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), bloodline.Energy));
        }
    }

    private static void Scales(DiscoveredBloodline b, DamageEnergyType energy)
    {
        BuffConfigurator.New($"ConduitScales{b.Energy}", ScalesBuff(b))
            .SetDisplayName("Conduit.Scales.Name")
            .SetDescription("Conduit.Scales.Description")
            .SetIcon(Icons.Of(Icons.ScalesSource))
            .SetFlags(BlueprintBuff.Flags.StayOnDeath)
            .AddDamageResistanceEnergy(type: energy, value: ContextValues.Constant(10))
            .AddComponent(new BurnScaledStatBonus { Stat = StatType.AC, Descriptor = ModifierDescriptor.NaturalArmor, Divisor = 2 })
            .AddComponent(new BurnScaledStatBonus { Stat = StatType.SkillPersuasion, Multiplier = -1 })
            .Configure();
    }

    private static void Wyrmfire(DiscoveredBloodline b, DamageEnergyType energy)
    {
        BuffConfigurator.New($"ConduitWyrmfire{b.Energy}", WyrmfireBuff(b))
            .SetDisplayName("Conduit.Wyrmfire.Name")
            .SetDescription("Conduit.Wyrmfire.Description")
            .SetIcon(Icons.Of(Icons.WyrmfireSource))
            .SetFlags(BlueprintBuff.Flags.StayOnDeath)
            // The bloodline arcana's +1 damage per die, extended from spells to blasts.
            .AddComponent(new DraconicBloodlineArcana { SpellDescriptor = DescriptorOf(energy), SpellsOnly = false })
            .AddComponent(new BurnScaledStatBonus { Stat = StatType.SaveFortitude, Multiplier = -1 })
            .Configure();
    }

    private static void Ascendance(DiscoveredBloodline b, DamageEnergyType energy)
    {
        var blasts = DraconicCatalog.BlastBasesByEnergy.TryGetValue(b.Energy, out var list)
            ? list.Select(g => (Blueprint<BlueprintAbilityReference>)g).ToList()
            : new List<Blueprint<BlueprintAbilityReference>>();
        if (b.Breath != null)
        {
            blasts.Add(ConduitInfusions.BreathBurstBase(b)); // Breath Burst is this bloodline's energy blast too.
        }

        var onActivate = ActionsBuilder.New().ApplyBuffPermanentFixed(Guids.ConduitFrightfulPresenceBuff, asChild: true);
        if (b.WingsBuffGuid != null)
        {
            onActivate.ApplyBuffPermanentFixed(b.WingsBuffGuid, asChild: true);
        }

        var extraDamage = ActionsBuilder.New().DealDamage(
            DamageTypes.Energy(energy),
            ContextDice.Value(DiceType.D6, diceCount: ContextValues.Rank()));

        BuffConfigurator.New($"ConduitAscendance{b.Progression.name}", AscendanceBuff(b))
            .SetDisplayName("Conduit.Ascendance.Name")
            .SetDescription("Conduit.Ascendance.Description")
            .SetIcon(Icons.Of(Icons.AscendanceSource))
            .SetFlags(BlueprintBuff.Flags.StayOnDeath)
            .AddFactContextActions(activated: onActivate)
            .AddEnergyDamageImmunity(energyType: energy)
            .AddConditionImmunity(Kingmaker.UnitLogic.UnitCondition.Sleeping)
            .AddConditionImmunity(Kingmaker.UnitLogic.UnitCondition.Paralyzed)
            .AddConditionImmunity(Kingmaker.UnitLogic.UnitCondition.Frightened)
            .AddConditionImmunity(Kingmaker.UnitLogic.UnitCondition.Shaken)
            .AddBuffDescriptorImmunity(descriptor: SpellDescriptor.Sleep | SpellDescriptor.Paralysis | SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)
            .AddSpellImmunityToSpellDescriptor(descriptor: SpellDescriptor.Fear | SpellDescriptor.Sleep | SpellDescriptor.Paralysis)
            .AddContextRankConfig(ContextRankConfigs.ClassLevel(new[] { GameRefs.KineticistClass }).WithDivStepProgression(4))
            .AddKineticistInfusionDamageTrigger(actions: extraDamage, abilityList: blasts, checkSpellParent: true, triggerOnDirectDamage: true)
            .Configure();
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
