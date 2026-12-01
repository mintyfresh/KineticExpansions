using BlueprintCore.Blueprints.Configurators.UnitLogic.ActivatableAbilities;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Commands.Base;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Metahealer: the base metakinesis toggles, cloned with their metamagic and burn limited to Restorative
/// abilities. Settings mirror MetakinesisEmpower/Maximized/Quicken and their Cheaper versions.
/// </summary>
internal static class Metahealer
{
    internal sealed record Kind(
        string Key, Metamagic Metamagic, int Burn,
        string Feature, string Ability, string Buff, string CheaperAbility, string CheaperBuff, string Master,
        int Level, string ReplacedFeature, string Icon);

    public static readonly Kind Empower = new("Empower", Metamagic.Empower, 1,
        Guids.MetahealerEmpowerFeature, Guids.MetahealerEmpowerAbility, Guids.MetahealerEmpowerBuff,
        Guids.MetahealerEmpowerCheaperAbility, Guids.MetahealerEmpowerCheaperBuff, Guids.MetahealerMasterEmpower,
        5, GameRefs.MetakinesisEmpowerFeature, Icons.MetakinesisEmpowerAbility);

    public static readonly Kind Maximize = new("Maximize", Metamagic.Maximize, 2,
        Guids.MetahealerMaximizeFeature, Guids.MetahealerMaximizeAbility, Guids.MetahealerMaximizeBuff,
        Guids.MetahealerMaximizeCheaperAbility, Guids.MetahealerMaximizeCheaperBuff, Guids.MetahealerMasterMaximize,
        9, GameRefs.MetakinesisMaximizedFeature, Icons.MetakinesisMaximizedAbility);

    public static readonly Kind Quicken = new("Quicken", Metamagic.Quicken, 3,
        Guids.MetahealerQuickenFeature, Guids.MetahealerQuickenAbility, Guids.MetahealerQuickenBuff,
        Guids.MetahealerQuickenCheaperAbility, Guids.MetahealerQuickenCheaperBuff, Guids.MetahealerMasterQuicken,
        13, GameRefs.MetakinesisQuickenFeature, Icons.MetakinesisQuickenAbility);

    public static readonly Kind[] All = { Empower, Maximize, Quicken };

    private const string Description = "Chirurgeon.Metahealer.Description";

    /// <summary>Runs after every Restorative ability exists.</summary>
    public static void Configure()
    {
        foreach (var kind in All)
        {
            string name = $"Chirurgeon.Metahealer.{kind.Key}.Name";
            Toggle(kind, $"Metahealer{kind.Key}", kind.Ability, kind.Buff, kind.Burn, name);
            Toggle(kind, $"Metahealer{kind.Key}Cheaper", kind.CheaperAbility, kind.CheaperBuff, kind.Burn - 1, name);

            FeatureConfigurator.New($"Metahealer{kind.Key}Feature", kind.Feature)
                .SetDisplayName(name)
                .SetIcon(Icons.Of(kind.Icon))
                .SetDescription(Description)
                .SetIsClassFeature(true)
                .SetHideInCharacterSheetAndLevelUp(true)
                .AddFacts(new() { kind.Ability })
                .Configure();

            FeatureConfigurator.New($"MetahealerMaster{kind.Key}", kind.Master)
                .SetDisplayName(name)
                .SetIcon(Icons.Of(kind.Icon))
                .SetDescription("Chirurgeon.MetahealerMaster.Description")
                .SetIsClassFeature(true)
                .AddFacts(new() { kind.CheaperAbility })
                .AddRemoveFeatureOnApply(kind.Feature)
                .Configure();
        }

        FeatureSelectionConfigurator.New("MetahealerMasterSelection", Guids.MetahealerMasterSelection)
            .SetDisplayName("Chirurgeon.MetahealerMaster.Name")
            .SetIcon(Icons.Of(Icons.MetakinesisEmpowerAbility))
            .SetDescription("Chirurgeon.MetahealerMaster.Description")
            .SetIsClassFeature(true)
            .SetHideInCharacterSheetAndLevelUp(true)
            .AddToAllFeatures(All.Select(k => (Blueprint<BlueprintFeatureReference>)k.Master).ToArray())
            .Configure();
    }

    private static void Toggle(Kind kind, string name, string abilityGuid, string buffGuid, int burn, string nameKey)
    {
        var bases = HealingBlasts.AllRestorativeBases.Select(g => (Blueprint<BlueprintAbilityReference>)g).ToList();
        var restorative = HealingBlasts.AllRestorativeBases.Concat(HealingBlasts.AllRestorativeAbilities)
            .Select(g => (Blueprint<BlueprintAbilityReference>)g).ToList();

        BuffConfigurator.New($"{name}Buff", buffGuid)
            .SetDisplayName(nameKey)
            .SetIcon(Icons.Of(kind.Icon))
            .SetDescription(Description)
            .SetFlags(BlueprintBuff.Flags.HiddenInUi, BlueprintBuff.Flags.StayOnDeath)
            .SetStacking(StackingType.Replace)
            .AddKineticistBurnModifier(appliableTo: bases, burnType: KineticistBurnType.Metakinesis, value: burn)
            .AddAutoMetamagic(restorative, allowedAbilities: AutoMetamagic.AllowedType.KineticistBlast, metamagic: kind.Metamagic)
            .Configure();

        ActivatableAbilityConfigurator.New($"{name}Ability", abilityGuid)
            .SetDisplayName(nameKey)
            .SetIcon(Icons.Of(kind.Icon))
            .SetDescription(Description)
            .SetBuff(buffGuid)
            .SetIsOnByDefault(false)
            .SetDeactivateImmediately(true)
            .SetActivationType(AbilityActivationType.Immediately)
            .SetActivateWithUnitCommand(UnitCommand.CommandType.Free)
            .Configure();
    }
}
