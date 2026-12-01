using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.Configurators.UnitLogic.ActivatableAbilities;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Conditions.Builder;
using BlueprintCore.Conditions.Builder.ContextEx;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Commands.Base;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// The Chirurgeon's healing substance infusions. Each is a toggle whose buff raises the burn of
/// Restorative abilities only; the heal itself checks for the toggle and applies the rider.
/// </summary>
internal static class HealingSubstanceInfusions
{
    internal sealed record SubstanceInfusion(string Key, string InfusionGuid, string AbilityGuid, string BuffGuid, int MinLevel, int Burn, string Icon);

    public static readonly SubstanceInfusion Bolstering = new("Bolstering", Guids.BolsteringInfusion, Guids.BolsteringAbility, Guids.BolsteringBuff, 1, 1, Icons.FalseLifeBuff);
    public static readonly SubstanceInfusion Warding = new("Warding", Guids.WardingInfusion, Guids.WardingAbility, Guids.WardingBuff, 1, 1, Icons.ResistanceBuff);
    public static readonly SubstanceInfusion RestorativeLesser = new("RestorativeLesser", Guids.RestorativeLesserInfusion, Guids.RestorativeLesserAbility, Guids.RestorativeLesserBuff, 3, 1, Icons.RestorationLesser);
    public static readonly SubstanceInfusion Restorative = new("Restorative", Guids.RestorativeInfusion, Guids.RestorativeAbility, Guids.RestorativeBuff, 9, 2, Icons.Restoration);
    public static readonly SubstanceInfusion RestorativeGreater = new("RestorativeGreater", Guids.RestorativeGreaterInfusion, Guids.RestorativeGreaterAbility, Guids.RestorativeGreaterBuff, 15, 4, Icons.RestorationGreater);

    private static readonly SubstanceInfusion[] All = { Bolstering, Warding, RestorativeLesser, Restorative, RestorativeGreater };

    /// <summary>Infusions picked from the infusion selection.</summary>
    private static readonly SubstanceInfusion[] Selectable = { Bolstering, Warding, RestorativeLesser };

    /// <summary>
    /// The spec's Restorative is one infusion whose tier grows with level: picking it grants the lesser
    /// toggle, and these hidden features add the higher tiers' toggles at their levels.
    /// </summary>
    private static readonly SubstanceInfusion[] RestorativeTiers = { Restorative, RestorativeGreater };

    /// <summary>
    /// Healing substances share their own activatable group, separate from the game's SubstanceInfusion
    /// group: one healing substance and one damage substance can be active together, but only one of each.
    /// The game has no spare enum member, so this is an unused value far above the defined ones;
    /// ActivatableGroupPatch keeps the game's group-size array from being indexed with it.
    /// </summary>
    internal const ActivatableAbilityGroup HealingSubstanceGroup = (ActivatableAbilityGroup)0x4B43;

    private const string RestorationLesserSpell = "e84fc922ccf952943b5240293669b171";
    private const string RestorationSpell = "f2115ac1148256b4ba20788f7e966830";
    private const string RestorationGreaterSpell = "fafd77c6bfa85c04ba31fdc1c962c914";

    /// <summary>Toggles, their buffs and the infusion features. Runs after every Restorative base exists.</summary>
    public static void Configure()
    {
        var appliableTo = HealingBlasts.AllRestorativeBases.Select(g => (Blueprint<BlueprintAbilityReference>)g).ToList();
        foreach (var infusion in All)
        {
            BuffConfigurator.New($"{infusion.Key}InfusionBuff", infusion.BuffGuid)
                .SetDisplayName($"Chirurgeon.{infusion.Key}.Name")
                .SetIcon(Icons.Of(infusion.Icon))
                .SetDescription($"Chirurgeon.{infusion.Key}.Description")
                .SetFlags(Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff.Flags.HiddenInUi)
                .AddKineticistBurnModifier(appliableTo: appliableTo, burnType: KineticistBurnType.Infusion, value: infusion.Burn)
                .Configure();

            ActivatableAbilityConfigurator.New($"{infusion.Key}InfusionAbility", infusion.AbilityGuid)
                .SetDisplayName($"Chirurgeon.{infusion.Key}.Name")
                .SetIcon(Icons.Of(infusion.Icon))
                .SetDescription($"Chirurgeon.{infusion.Key}.Description")
                .SetBuff(infusion.BuffGuid)
                .SetGroup(HealingSubstanceGroup)
                .SetWeightInGroup(1)
                .SetIsOnByDefault(false)
                .SetDeactivateImmediately(true)
                .SetActivationType(AbilityActivationType.WithUnitCommand)
                .SetActivateWithUnitCommand(UnitCommand.CommandType.Free)
                .Configure();

        }

        foreach (var infusion in Selectable)
        {
            // The Restorative pick is named and described as the whole infusion, not its lesser tier.
            string textKey = infusion == RestorativeLesser ? "RestorativeSubstance" : infusion.Key;
            var feature = FeatureConfigurator.New($"{infusion.Key}Infusion", infusion.InfusionGuid)
                .SetDisplayName($"Chirurgeon.{textKey}.Name")
                .SetIcon(Icons.Of(infusion.Icon))
                .SetDescription($"Chirurgeon.{textKey}.Description")
                .SetGroups(FeatureGroup.KineticBlastInfusion)
                .SetIsClassFeature(true)
                .AddPrerequisiteClassLevel(GameRefs.KineticistClass, infusion.MinLevel)
                .AddPrerequisiteArchetypeLevel(Guids.ChirurgeonArchetype, GameRefs.KineticistClass, level: infusion.MinLevel)
                .AddFacts(new() { infusion.AbilityGuid });
            if (infusion == RestorativeLesser)
            {
                foreach (var tier in RestorativeTiers)
                {
                    feature.AddFeatureOnClassLevel(clazz: GameRefs.KineticistClass, level: tier.MinLevel, feature: tier.InfusionGuid);
                }
            }
            feature.Configure();
        }

        foreach (var tier in RestorativeTiers)
        {
            FeatureConfigurator.New($"{tier.Key}Infusion", tier.InfusionGuid)
                .SetDisplayName($"Chirurgeon.{tier.Key}.Name")
                .SetIcon(Icons.Of(tier.Icon))
                .SetDescription($"Chirurgeon.{tier.Key}.Description")
                .SetIsClassFeature(true)
                .SetHideInUI(true)
                .AddFacts(new() { tier.AbilityGuid })
                .Configure();
        }

        FeatureSelectionConfigurator.For(GameRefs.InfusionSelection)
            .AddToAllFeatures(Selectable.Select(i => (Blueprint<BlueprintFeatureReference>)i.InfusionGuid).ToArray())
            .Configure();
    }

    /// <summary>Effect buffs applied by RestorativeHeal. Order-independent.</summary>
    public static void ConfigureEffectBuffs()
    {
        BuffConfigurator.New("WardingInfusionEffectBuff", Guids.WardingEffectBuff)
            .SetDisplayName("Chirurgeon.Warding.Name")
            .SetDescription("Chirurgeon.WardingEffect.Description")
            .SetIcon(Icons.Of(Icons.ResistanceBuff))
            .AddBuffAllSavesBonus(descriptor: ModifierDescriptor.UntypedStackable, value: 2)
            .Configure();

        BuffConfigurator.New("BolsteringInfusionTempHpBuff", Guids.BolsteringTempHpBuff)
            .SetDisplayName("Chirurgeon.Bolstering.Name")
            .SetDescription("Chirurgeon.BolsteringEffect.Description")
            .SetIcon(Icons.Of(Icons.FalseLifeBuff))
            .AddTemporaryHitPointsFromAbilityValue(
                value: ContextValues.Shared(RestorativeHeal.TempHpSharedValue), removeWhenHitPointsEnd: true)
            .Configure();
    }

    /// <summary>
    /// Restoration riders, added inside every Restorative variant's eligible-target branch. They cast the
    /// game's own restoration spells, as Kinetic Healer does for Restoration, so the effects match exactly.
    /// </summary>
    public static void AppendRestorationRiders(ActionsBuilder onEligible)
    {
        (string buff, string spell)[] tiers =
        {
            (Guids.RestorativeLesserBuff, RestorationLesserSpell),
            (Guids.RestorativeBuff, RestorationSpell),
            (Guids.RestorativeGreaterBuff, RestorationGreaterSpell),
        };
        foreach (var (buff, spell) in tiers)
        {
            onEligible.Conditional(
                ConditionsBuilder.New().CasterHasFact(buff),
                ifTrue: ActionsBuilder.New().CastSpell(spell));
        }
    }
}
