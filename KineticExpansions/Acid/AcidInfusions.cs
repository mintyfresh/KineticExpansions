using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using KineticExpansions.Blasts;
using KineticExpansions.Cutthroat;

namespace KineticExpansions.Acid;

/// <summary>
/// Acid's own infusions. Corroding is a copy of Entangling Infusion (same activatable substance shape), and
/// Acid Pool adds a lingering-area variant to every acid blast, built like Deadly Earth. Both are in the
/// infusion catalog, so registering each acid blast fills their blast lists.
/// </summary>
internal static class AcidInfusions
{
    private const string EntanglingFeature = "607539d018d03454aaac0a2c1522f7ac";
    private const string EntanglingAbility = "091b297f43ac5be43af31979c00ade57";
    private const string EntanglingBuff = "738120aad01eedb4f891eca5b784646a";
    private const string DeadlyEarthAbility = "e29cf5372f89c40489227edc9ffc52be";
    private const string DeadlyEarthArea = "4b19dd893a4b80a49905903bcd56b9e2";
    private const string DeadlyEarthInfusion = "061f5d7e659432b478668b70f6d4caae";
    private const string EarthBlastBase = "e53f34fb268a7964caf1566afb82dadd";
    private const string AcidPitFx = "d47c78bf00c9f2048bd4b8880c105b40";
    private const string AcidPitIcon = "1407fb5054d087d47a4c40134c809f12";
    private const string CorrosiveTouchIcon = "1a40fc88aeac9da4aa2fbdbb88335f5d";

    /// <summary>Registers Acid Pool's per-blast variant. Runs before any acid blast is built.</summary>
    public static void RegisterVariants() => BlastCloner.ExtraVariants.Add(PoolVariant);

    /// <summary>The infusion features and Corroding's buffs. Runs after Acid Blast is built.</summary>
    public static void Configure()
    {
        ConfigureCorroding();
        FeatureConfigurator.New("AcidPoolInfusion", Guids.AcidPoolFeature)
            .SetDisplayName("AcidPool.Name")
            .SetDescription("AcidPool.Description")
            .SetIcon(Icons.Of(AcidPitIcon))
            .SetGroups(FeatureGroup.KineticBlastInfusion)
            .SetIsClassFeature(true)
            .AddPrerequisiteClassLevel(GameRefs.KineticistClass, 8)
            .AddPrerequisiteFeaturesFromList(new() { Guids.AcidBlastFeature }, amount: 1)
            .Configure();
        FeatureSelectionConfigurator.For(GameRefs.InfusionSelection)
            .AddToAllFeatures(Guids.CorrodingFeature, Guids.AcidPoolFeature)
            .Configure();
    }

    private static void ConfigureCorroding()
    {
        BuffConfigurator.New("AcidCorrodingPenalty", Guids.CorrodingPenaltyBuff)
            .SetDisplayName("Corroding.Name")
            .SetDescription("Corroding.Penalty.Description")
            .SetIcon(Icons.Of(CorrosiveTouchIcon))
            .SetStacking(StackingType.Rank)
            .SetRanks(3)
            .AddStatBonus(stat: StatType.AC, value: AcidMath.CorrodingPenalty(1), descriptor: ModifierDescriptor.UntypedStackable)
            .Configure();

        var map = new Dictionary<string, string>
        {
            [EntanglingFeature] = Guids.CorrodingFeature,
            [EntanglingAbility] = Guids.CorrodingAbility,
            [EntanglingBuff] = Guids.CorrodingBuff,
        };
        var feature = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintFeature>(EntanglingFeature), "CorrodingInfusionFeature", Guids.CorrodingFeature);
        var ability = BlueprintCopier.Copy(BlueprintTool.Get<Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility>(EntanglingAbility), "CorrodingInfusionAbility", Guids.CorrodingAbility);
        var buff = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintBuff>(EntanglingBuff), "CorrodingInfusionBuff", Guids.CorrodingBuff);
        foreach (var copy in new BlueprintScriptableObject[] { feature, ability, buff })
        {
            BlueprintCopier.Repoint(copy, map, new Dictionary<string, string>());
        }

        // Starts with Acid Blast only; registering each acid blast appends the rest.
        feature.GetComponent<PrerequisiteFeaturesFromList>().m_Features = new[] { BlueprintTool.GetRef<BlueprintFeatureReference>(Guids.AcidBlastFeature) };
        feature.GetComponent<PrerequisiteClassLevel>().Level = 6;

        var trigger = buff.GetComponent<AddKineticistInfusionDamageTrigger>();
        trigger.m_AbilityList = new BlueprintAbilityReference[0];
        trigger.Actions = ActionsBuilder.New()
            .SavingThrow(SavingThrowType.Fortitude, onResult: ActionsBuilder.New().ConditionalSaved(failed: ActionsBuilder.New()
                .ApplyBuff(Guids.CorrodingPenaltyBuff, ContextDuration.Variable(ContextValues.Rank(AbilityRankType.SpeedBonus)))
                .Add(new RefreshBuffEndTime
                {
                    m_Buff = BlueprintTool.GetRef<BlueprintBuffReference>(Guids.CorrodingPenaltyBuff),
                    Rounds = ContextValues.Rank(AbilityRankType.SpeedBonus),
                })))
            .Build();
        buff.GetComponent<AddKineticistBurnModifier>().m_AppliableTo = new BlueprintAbilityReference[0];
        buff.SetComponents(buff.ComponentsArray
            .Append(ContextRankConfigs.ClassLevel(new[] { GameRefs.KineticistClass }, type: AbilityRankType.SpeedBonus))
            .ToArray());

        foreach (var fact in new Kingmaker.Blueprints.Facts.BlueprintUnitFact[] { feature, ability, buff })
        {
            fact.m_DisplayName = LocalizationTool.GetString("Corroding.Name");
            fact.m_Description = LocalizationTool.GetString("Corroding.Description");
            fact.m_Icon = Icons.Of(CorrosiveTouchIcon);
        }
        foreach (var copy in new BlueprintScriptableObject[] { feature, ability, buff })
        {
            BlueprintCopier.Finish(copy);
        }
    }

    /// <summary>
    /// The Acid Pool variant of one blast: a 10-foot area that deals half the blast's dice as acid to each
    /// creature inside at the start of its turn, for 1 round per 3 kineticist levels (minimum 1).
    /// </summary>
    private static BlueprintAbility PoolVariant(BlastSpec spec, BlueprintAbility @base, BlueprintAbility plain)
    {
        // Only blasts whose infusion table includes Acid Pool (acid blasts), not every blast the cloner builds.
        if (!spec.Infusions.Contains(InfusionKey.AcidPool))
        {
            return null;
        }
        var area = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintAbilityAreaEffect>(DeadlyEarthArea), $"{spec.Key}_AcidPoolArea",
            DerivedGuids.Of("Acid.PoolArea", spec.Key),
            // Deadly Earth's area also makes difficult terrain (AbilityAreaEffectBuff); an acid pool doesn't.
            c => c is not ContextRankConfig && c is not ContextCalculateSharedValue && c is not AbilityAreaEffectRunAction && c is not AbilityAreaEffectBuff);
        area.Size = 10.Feet();
        area.Fx = new PrefabLink { AssetId = AcidPitFx };
        var ranks = plain.GetComponents<ContextRankConfig>().Select(r => ElementCloner.Clone(r)).ToList();
        foreach (var dice in ranks.Where(r => r.m_Type == AbilityRankType.DamageDice))
        {
            // Half the blast's dice: the same rule the Cutthroat's off-hand Charged Steel uses.
            var (progression, step) = CutthroatMath.OffHandRankStep(dice.m_Progression == ContextRankProgression.MultiplyByModifier, dice.m_StepLevel);
            dice.m_Progression = progression switch
            {
                OffHandProgression.Div2 => ContextRankProgression.Div2,
                OffHandProgression.AsIs => ContextRankProgression.AsIs,
                _ => ContextRankProgression.MultiplyByModifier,
            };
            dice.m_StepLevel = step;
        }
        var damage = DamageOf(plain).Select(d => (Kingmaker.ElementsSystem.GameAction)DamageRewrite.WithEnergy(d, DamageEnergyType.Acid)).ToArray();
        area.SetComponents(area.ComponentsArray
            .Concat(ranks)
            .Concat(plain.GetComponents<ContextCalculateSharedValue>().Select(s => ElementCloner.Clone(s)))
            .Append(new AbilityAreaEffectRunAction
            {
                UnitEnter = new Kingmaker.ElementsSystem.ActionList(),
                UnitExit = new Kingmaker.ElementsSystem.ActionList(),
                UnitMove = new Kingmaker.ElementsSystem.ActionList(),
                Round = new Kingmaker.ElementsSystem.ActionList { Actions = damage },
            })
            .ToArray());
        // A pool replaces only the caster's previous pool, not their Deadly Earth.
        BlueprintCopier.Repoint(area, new Dictionary<string, string> { [DeadlyEarthInfusion] = Guids.AcidPoolFeature }, new Dictionary<string, string>());
        BlueprintCopier.Finish(area);

        var ability = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintAbility>(DeadlyEarthAbility), $"{spec.Key}_AcidPool",
            DerivedGuids.Of("Acid.Pool", spec.Key), c => c is not ContextRankConfig);
        BlueprintCopier.Repoint(ability, new Dictionary<string, string>
        {
            [DeadlyEarthArea] = area.AssetGuid.ToString(),
            [DeadlyEarthInfusion] = Guids.AcidPoolFeature,
            [EarthBlastBase] = @base.AssetGuid.ToString(),
        }, AcidVisuals.Assets);
        ability.m_Parent = @base.ToReference<BlueprintAbilityReference>();
        var kineticist = ability.GetComponent<AbilityKineticist>();
        var plainKineticist = plain.GetComponent<AbilityKineticist>();
        kineticist.InfusionBurnCost = 2;
        kineticist.BlastBurnCost = plainKineticist?.BlastBurnCost ?? 0;
        // Half the blast's dice, as the pool deals.
        kineticist.CachedDamageInfo = (plainKineticist?.CachedDamageInfo ?? new()).Select(info => { info.Half = true; return info; }).ToList();
        if (ability.GetComponent<AbilityAoERadius>() is { } radius)
        {
            radius.m_Radius = 10.Feet();
        }
        ability.SetComponents(ability.ComponentsArray
            .Append(ContextRankConfigs.ClassLevel(new[] { GameRefs.KineticistClass }, min: 1).WithDivStepProgression(3))
            .Append(new Kingmaker.Blueprints.Classes.Spells.SpellDescriptorComponent { Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Acid })
            .ToArray());
        ability.m_DisplayName = LocalizationTool.GetString("AcidPool.Name");
        ability.m_Description = LocalizationTool.GetString("AcidPool.Description");
        ability.m_Icon = Icons.Of(AcidPitIcon);
        BlueprintCopier.Finish(ability);
        return ability;
    }

    /// <summary>The plain blast's damage actions (the first hit, not Kinetic Ricochet's bounce).</summary>
    private static IEnumerable<ContextActionDealDamage> DamageOf(BlueprintAbility plain)
    {
        var actions = plain.GetComponent<AbilityEffectRunAction>()?.Actions?.Actions ?? new Kingmaker.ElementsSystem.GameAction[0];
        if (actions.FirstOrDefault() is Kingmaker.Designers.EventConditionActionSystem.Actions.Conditional layered)
        {
            actions = layered.IfTrue.Actions;
        }
        return actions.OfType<ContextActionDealDamage>();
    }
}

/// <summary>Sets a buff on the target to end this many rounds from now (re-applying a Rank buff keeps its first end time).</summary>
[TypeId(Guids.TypeIdRefreshBuffEndTime)]
public class RefreshBuffEndTime : ContextAction
{
    public BlueprintBuffReference m_Buff;
    public ContextValue Rounds;

    public override string GetCaption() => "Refresh buff end time";

    public override void RunAction()
    {
        var buff = Target?.Unit?.Buffs.GetBuff(m_Buff?.Get());
        buff?.SetEndTime(Game.Instance.TimeController.GameTime + Rounds.Calculate(Context).Rounds().Seconds);
    }
}
