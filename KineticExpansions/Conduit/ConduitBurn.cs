using System.Reflection;
using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// Mind Over Matter and Draconic Burn. Built like the game's Psychokineticist burn feature: a burn
/// feature whose kineticist part uses Charisma, whose maximum is 3 + Charisma modifier, and whose burn
/// applies a Will penalty instead of the base burn's nonlethal HP cost.
/// </summary>
internal static class ConduitBurn
{
    internal const string BurnFeature = "57e3577a0eb53294e9d7cc649d5239a3";
    private const string BurnPerRoundResource = "90eec36e1bca15a4dafc7b17916debf4";
    private const string BurnNumberProperty = "02c5943c77717974cb7fa1b7c0dc51f8";

    public static void Configure()
    {
        AbilityResourceConfigurator.New("ConduitMaxBurnResource", Guids.ConduitMaxBurnResource)
            .SetMaxAmount(ResourceAmountBuilder.New(3).IncreaseByStat(StatType.Charisma))
            .Configure();

        BuffConfigurator.New("ConduitBurnBuff", Guids.ConduitBurnBuff)
            .SetDisplayName("Conduit.DraconicBurn.Name")
            .SetDescription("Conduit.DraconicBurn.Description")
            .SetFlags(BlueprintBuff.Flags.HiddenInUi, BlueprintBuff.Flags.StayOnDeath, BlueprintBuff.Flags.RemoveOnRest)
            .SetStacking(StackingType.Replace)
            .AddContextRankConfig(ContextRankConfigs.CustomProperty(BurnNumberProperty))
            .AddContextStatBonus(StatType.SaveWill, ContextValues.Rank(), ModifierDescriptor.UntypedStackable, multiplier: -1)
            .Configure();

        FeatureConfigurator.New("ConduitBurnFeature", Guids.ConduitBurnFeature)
            .SetDisplayName("Conduit.DraconicBurn.Name")
            .SetDescription("Conduit.DraconicBurn.Description")
            .SetIcon(Icons.Of(Icons.BurnSource))
            .SetIsClassFeature(true)
            .AddAbilityResources(resource: Guids.ConduitMaxBurnResource, amount: 0, restoreAmount: false)
            .AddComponent(KineticistPart())
            .AddAbilityResources(resource: BurnPerRoundResource, amount: 0, restoreAmount: false, restoreOnLevelUp: true)
            .AddKineticistBurnValueChangedTrigger(ActionsBuilder.New().ApplyBuffPermanentFixed(Guids.ConduitBurnBuff, asChild: true))
            .AddComponent(new ConduitTierController())
            .AddComponent(new ConduitSpellBonus())
            .AddComponent(new AscendanceTick())
            .Configure();

        FeatureConfigurator.New("ConduitMindOverMatter", Guids.ConduitMindOverMatter)
            .SetDisplayName("Conduit.MindOverMatter.Name")
            .SetDescription("Conduit.MindOverMatter.Description")
            .SetIcon(Icons.Of(Icons.MindOverMatterSource))
            .SetIsClassFeature(true)
            .Configure();
    }

    /// <summary>
    /// A copy of the base burn feature's kineticist part, so the Conduit gets every blast and gather-power
    /// link the game (or another mod) put there, with Charisma as main stat and the Conduit's max burn.
    /// </summary>
    private static AddKineticistPart KineticistPart()
    {
        var source = BlueprintTool.Get<BlueprintFeature>(BurnFeature).GetComponent<AddKineticistPart>();
        var copy = (AddKineticistPart)typeof(object)
            .GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(source, null);
        copy.name = null;
        copy.MainStat = StatType.Charisma;
        copy.m_MaxBurn = BlueprintTool.GetRef<BlueprintAbilityResourceReference>(Guids.ConduitMaxBurnResource);
        Part = copy;
        return copy;
    }

    /// <summary>The Conduit's kineticist settings; a unit whose kineticist part uses them is a Conduit.</summary>
    internal static AddKineticistPart Part { get; private set; }

    /// <summary>
    /// Re-copies the base blast list once every mod has added its blasts (KEE adds them after
    /// BlueprintsCache.Init), so features that check the kineticist's blast list, such as Elemental
    /// Overflow, also cover modded blasts.
    /// </summary>
    public static void ConfigureLate()
    {
        var source = BlueprintTool.Get<BlueprintFeature>(BurnFeature).GetComponent<AddKineticistPart>();
        if (Part != null)
        {
            Part.m_Blasts = source.m_Blasts.ToArray();
        }
    }
}
