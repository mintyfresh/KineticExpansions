using BlueprintCore.Actions.Builder;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities;
using BlueprintCore.Conditions.Builder;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Mechanics.Components;

namespace KineticExpansions.Chirurgeon;

/// <summary>GUIDs of one blast's healing form-infusion variants.</summary>
internal sealed record FormGuids(string Lifeline, string MendingWave, string LingeringMend, string PurgingFlow, string SecondBreath);

/// <summary>A blast that gets a Restorative (healing) counterpart, and the GUIDs of what we build for it.</summary>
internal sealed record HealingBlast(
    string Name,
    string BlastFeature,
    string BlastAbility,
    HealsWhom Heals,
    string BaseGuid,
    string AbilityGuid,
    FormGuids Forms,
    bool Temporal = false);

/// <summary>
/// Restorative Blast: each healing-element blast gets its own Restorative base ability, separate from the
/// damage blast, so metakinesis, burn modifiers and substances can target healing alone.
/// </summary>
internal static class HealingBlasts
{
    public static readonly IReadOnlyList<HealingBlast> BaseGame = new[]
    {
        new HealingBlast("Water", GameRefs.WaterBlastFeature, GameRefs.WaterBlastAbility, HealsWhom.Living, Guids.RestorativeWaterBase, Guids.RestorativeWaterAbility,
            new FormGuids(Guids.RestorativeWaterLifeline, Guids.RestorativeWaterMendingWave, Guids.RestorativeWaterLingeringMend, Guids.RestorativeWaterPurgingFlow, Guids.RestorativeWaterSecondBreath)),
        new HealingBlast("Cold", GameRefs.ColdBlastFeature, GameRefs.ColdBlastAbility, HealsWhom.Living, Guids.RestorativeColdBase, Guids.RestorativeColdAbility,
            new FormGuids(Guids.RestorativeColdLifeline, Guids.RestorativeColdMendingWave, Guids.RestorativeColdLingeringMend, Guids.RestorativeColdPurgingFlow, Guids.RestorativeColdSecondBreath)),
        new HealingBlast("Electric", GameRefs.ElectricBlastFeature, GameRefs.ElectricBlastAbility, HealsWhom.UndeadOrConstruct, Guids.RestorativeElectricBase, Guids.RestorativeElectricAbility,
            new FormGuids(Guids.RestorativeElectricLifeline, Guids.RestorativeElectricMendingWave, Guids.RestorativeElectricLingeringMend, Guids.RestorativeElectricPurgingFlow, Guids.RestorativeElectricSecondBreath)),
        new HealingBlast("Ice", GameRefs.IceBlastFeature, GameRefs.IceBlastAbility, HealsWhom.Living, Guids.RestorativeIceBase, Guids.RestorativeIceAbility,
            new FormGuids(Guids.RestorativeIceLifeline, Guids.RestorativeIceMendingWave, Guids.RestorativeIceLingeringMend, Guids.RestorativeIcePurgingFlow, Guids.RestorativeIceSecondBreath)),
        new HealingBlast("Blizzard", GameRefs.BlizzardBlastFeature, GameRefs.BlizzardBlastAbility, HealsWhom.Living, Guids.RestorativeBlizzardBase, Guids.RestorativeBlizzardAbility,
            new FormGuids(Guids.RestorativeBlizzardLifeline, Guids.RestorativeBlizzardMendingWave, Guids.RestorativeBlizzardLingeringMend, Guids.RestorativeBlizzardPurgingFlow, Guids.RestorativeBlizzardSecondBreath)),
        new HealingBlast("Steam", GameRefs.SteamBlastFeature, GameRefs.SteamBlastAbility, HealsWhom.Living, Guids.RestorativeSteamBase, Guids.RestorativeSteamAbility,
            new FormGuids(Guids.RestorativeSteamLifeline, Guids.RestorativeSteamMendingWave, Guids.RestorativeSteamLingeringMend, Guids.RestorativeSteamPurgingFlow, Guids.RestorativeSteamSecondBreath)),
        new HealingBlast("Mud", GameRefs.MudBlastFeature, GameRefs.MudBlastAbility, HealsWhom.Living, Guids.RestorativeMudBase, Guids.RestorativeMudAbility,
            new FormGuids(Guids.RestorativeMudLifeline, Guids.RestorativeMudMendingWave, Guids.RestorativeMudLingeringMend, Guids.RestorativeMudPurgingFlow, Guids.RestorativeMudSecondBreath)),
        new HealingBlast("ChargedWater", GameRefs.ChargedWaterBlastFeature, GameRefs.ChargedWaterBlastAbility, HealsWhom.Both, Guids.RestorativeChargedWaterBase, Guids.RestorativeChargedWaterAbility,
            new FormGuids(Guids.RestorativeChargedWaterLifeline, Guids.RestorativeChargedWaterMendingWave, Guids.RestorativeChargedWaterLingeringMend, Guids.RestorativeChargedWaterPurgingFlow, Guids.RestorativeChargedWaterSecondBreath)),
        new HealingBlast("Thunderstorm", GameRefs.ThunderstormBlastFeature, GameRefs.ThunderstormBlastAbility, HealsWhom.UndeadOrConstruct, Guids.RestorativeThunderstormBase, Guids.RestorativeThunderstormAbility,
            new FormGuids(Guids.RestorativeThunderstormLifeline, Guids.RestorativeThunderstormMendingWave, Guids.RestorativeThunderstormLingeringMend, Guids.RestorativeThunderstormPurgingFlow, Guids.RestorativeThunderstormSecondBreath)),
    };

    private static readonly List<string> bases = new();
    private static readonly List<string> abilities = new();

    /// <summary>Every Restorative base ability created so far.</summary>
    public static IReadOnlyList<string> AllRestorativeBases => bases;

    /// <summary>Every Restorative variant ability created so far (excludes bases).</summary>
    public static IReadOnlyList<string> AllRestorativeAbilities => abilities;

    public static void Configure()
    {
        var all = BaseGame.Concat(AcidHealing()).Concat(TimeHealing()).ToList();
        foreach (var blast in all)
        {
            Create(blast);
        }
        ConfigureFeature(all);
    }

    /// <summary>
    /// The acid composite with a healing partner: Corrosive Tide (acid + water) heals the living. Only when the
    /// acid element built it; acid itself is not a healing element.
    /// </summary>
    private static IEnumerable<HealingBlast> AcidHealing()
    {
        // Only once the element finished setting up: otherwise no character can have Corrosive Tide.
        if (Main.AcidReady && Acid.AcidBlasts.Built.TryGetValue(Acid.AcidBlastKey.CorrosiveTide, out var tide))
        {
            yield return new HealingBlast("CorrosiveTide", Guids.CorrosiveTideBlastFeature, tide.Plain.AssetGuid.ToString(), HealsWhom.Living,
                Guids.RestorativeCorrosiveTideBase, Guids.RestorativeCorrosiveTideAbility,
                new FormGuids(Guids.RestorativeCorrosiveTideLifeline, Guids.RestorativeCorrosiveTideMendingWave, Guids.RestorativeCorrosiveTideLingeringMend,
                    Guids.RestorativeCorrosiveTidePurgingFlow, Guids.RestorativeCorrosiveTideSecondBreath));
        }
    }

    /// <summary>
    /// Time is a healing element: Temporal Blast and its composites rewind harm, healing any creature type but
    /// never more than it lost recently. Only the blasts the Time element built, once it finished setting up.
    /// Entropic (KEE) is built in Time's late step and added in ChirurgeonKee.
    /// </summary>
    private static IEnumerable<HealingBlast> TimeHealing()
    {
        if (!Main.TimeReady)
        {
            yield break;
        }
        foreach (var (key, name, guids) in new[]
        {
            (Time.TimeBlastKey.Temporal, "Temporal", TimeGuids.Temporal),
            (Time.TimeBlastKey.Paradox, "Paradox", TimeGuids.Paradox),
            (Time.TimeBlastKey.Erosion, "Erosion", TimeGuids.Erosion),
            (Time.TimeBlastKey.Withering, "Withering", TimeGuids.Withering),
        })
        {
            if (Time.TimeBlasts.Built.TryGetValue(key, out var built))
            {
                yield return TimeHealingBlast(name, built, guids);
            }
        }
    }

    internal static HealingBlast TimeHealingBlast(string name, Blasts.BuiltBlast built, (string Base, string Ability, FormGuids Forms) guids) =>
        new(name, built.Feature.AssetGuid.ToString(), built.Plain.AssetGuid.ToString(), HealsWhom.Both,
            guids.Base, guids.Ability, guids.Forms, Temporal: true);

    /// <summary>The Restorative GUIDs of each Time blast.</summary>
    internal static class TimeGuids
    {
        public static readonly (string, string, FormGuids) Temporal = (Guids.RestorativeTemporalBase, Guids.RestorativeTemporalAbility,
            new FormGuids(Guids.RestorativeTemporalLifeline, Guids.RestorativeTemporalMendingWave, Guids.RestorativeTemporalLingeringMend, Guids.RestorativeTemporalPurgingFlow, Guids.RestorativeTemporalSecondBreath));
        public static readonly (string, string, FormGuids) Paradox = (Guids.RestorativeParadoxBase, Guids.RestorativeParadoxAbility,
            new FormGuids(Guids.RestorativeParadoxLifeline, Guids.RestorativeParadoxMendingWave, Guids.RestorativeParadoxLingeringMend, Guids.RestorativeParadoxPurgingFlow, Guids.RestorativeParadoxSecondBreath));
        public static readonly (string, string, FormGuids) Erosion = (Guids.RestorativeErosionBase, Guids.RestorativeErosionAbility,
            new FormGuids(Guids.RestorativeErosionLifeline, Guids.RestorativeErosionMendingWave, Guids.RestorativeErosionLingeringMend, Guids.RestorativeErosionPurgingFlow, Guids.RestorativeErosionSecondBreath));
        public static readonly (string, string, FormGuids) Withering = (Guids.RestorativeWitheringBase, Guids.RestorativeWitheringAbility,
            new FormGuids(Guids.RestorativeWitheringLifeline, Guids.RestorativeWitheringMendingWave, Guids.RestorativeWitheringLingeringMend, Guids.RestorativeWitheringPurgingFlow, Guids.RestorativeWitheringSecondBreath));
        public static readonly (string, string, FormGuids) Entropic = (Guids.RestorativeEntropicBase, Guids.RestorativeEntropicAbility,
            new FormGuids(Guids.RestorativeEntropicLifeline, Guids.RestorativeEntropicMendingWave, Guids.RestorativeEntropicLingeringMend, Guids.RestorativeEntropicPurgingFlow, Guids.RestorativeEntropicSecondBreath));
    }

    /// <summary>Source-blast values a Restorative variant copies.</summary>
    internal sealed record SourceBlast(BlueprintAbility Ability, int BlastBurnCost, int DiceMultiplier);

    internal static SourceBlast ReadSource(HealingBlast blast)
    {
        var ability = BlueprintTool.Get<BlueprintAbility>(blast.BlastAbility);
        int burn = ability.GetComponent<AbilityKineticist>()?.BlastBurnCost ?? 0;
        var dice = ability.GetComponents<ContextRankConfig>().FirstOrDefault(c => c.m_Type == AbilityRankType.DamageDice);
        int multiplier = dice != null && dice.m_Progression == ContextRankProgression.MultiplyByModifier ? dice.m_StepLevel : 1;
        return new SourceBlast(ability, burn, multiplier);
    }

    internal static void Create(HealingBlast blast)
    {
        var source = ReadSource(blast);
        string nameKey = $"Chirurgeon.Restorative.{blast.Name}.Name";
        string descriptionKey = $"Chirurgeon.Restorative.{blast.Name}.Description";

        AbilityConfigurator.New($"Restorative{blast.Name}BlastBase", blast.BaseGuid)
            .SetDisplayName(nameKey)
            .SetDescription(descriptionKey)
            .SetIcon(source.Ability.Icon)
            .SetType(source.Ability.Type)
            .SetRange(AbilityRange.Close)
            .SetCanTargetEnemies(false)
            .SetCanTargetFriends(true)
            .SetCanTargetSelf(true)
            .SetCanTargetPoint(false)
            .SetEffectOnAlly(AbilityEffectOnUnit.Helpful)
            .SetEffectOnEnemy(AbilityEffectOnUnit.None)
            .SetNotOffensive(true)
            .AddAbilityVariants(new()
            {
                blast.AbilityGuid,
                blast.Forms.Lifeline,
                blast.Forms.MendingWave,
                blast.Forms.LingeringMend,
                blast.Forms.PurgingFlow,
                blast.Forms.SecondBreath,
            })
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: 0, wildTalentBurnCost: 0)
            .Configure();
        bases.Add(blast.BaseGuid);

        CreateVariant(blast, source, blast.AbilityGuid, $"Restorative{blast.Name}BlastAbility", nameKey,
            descriptionKey, infusionBurn: 0, AbilityRange.Close,
            new RestorativeHeal { DiceMultiplier = source.DiceMultiplier, Temporal = blast.Temporal });
        HealingFormInfusions.CreateVariants(blast, source);
    }

    /// <summary>
    /// Builds one ally-only healing variant under a blast's Restorative base. Everything it does runs
    /// inside the RestorativeTarget check, so an ineligible target gets nothing at all.
    /// </summary>
    internal static void CreateVariant(
        HealingBlast blast, SourceBlast source, string guid, string name, string nameKey, string descriptionKey,
        int infusionBurn, AbilityRange range, RestorativeHeal heal,
        Action<ActionsBuilder> extraActions = null, Action<AbilityConfigurator> customize = null,
        bool targetDead = false)
    {
        var onEligible = ActionsBuilder.New();
        if (heal != null)
        {
            onEligible.Add(heal);
        }
        extraActions?.Invoke(onEligible);
        HealingSubstanceInfusions.AppendRestorationRiders(onEligible);
        var actions = ActionsBuilder.New().Conditional(
            ConditionsBuilder.New().Add(new RestorativeTarget { Mode = blast.Heals, TargetDead = targetDead }),
            ifTrue: onEligible);

        var configurator = AbilityConfigurator.New(name, guid)
            .SetDisplayName(nameKey)
            .SetDescription(descriptionKey)
            .SetIcon(source.Ability.Icon)
            .SetType(source.Ability.Type)
            .SetActionType(source.Ability.ActionType)
            .SetAnimation(source.Ability.Animation)
            .SetRange(range)
            .SetCanTargetEnemies(false)
            .SetCanTargetFriends(true)
            .SetCanTargetSelf(true)
            .SetCanTargetPoint(false)
            .SetEffectOnAlly(AbilityEffectOnUnit.Helpful)
            .SetEffectOnEnemy(AbilityEffectOnUnit.None)
            .SetNotOffensive(true)
            .SetSpellResistance(false)
            .SetParent(blast.BaseGuid)
            .AddAbilityKineticist(amount: 1, blastBurnCost: source.BlastBurnCost, infusionBurnCost: infusionBurn, wildTalentBurnCost: 0)
            .AddAbilityEffectRunAction(actions);
        customize?.Invoke(configurator);
        configurator.Configure();
        abilities.Add(guid);
    }

    /// <summary>
    /// Restorative Blast feature: grants each Restorative base once the character has the matching blast.
    /// ReapplyOnLevelUp re-evaluates on every level-up, so blasts gained later (expanded element,
    /// composites) get their Restorative counterpart on the same level-up.
    /// </summary>
    internal static void ConfigureFeature(IEnumerable<HealingBlast> blasts)
    {
        var feature = FeatureConfigurator.New("RestorativeBlastFeature", Guids.RestorativeBlastFeature)
            .SetDisplayName("Chirurgeon.RestorativeBlast.Name")
            .SetIcon(Icons.Of(Icons.KineticHealerFeature))
            .SetDescription("Chirurgeon.RestorativeBlast.Description")
            .SetIsClassFeature(true)
            .SetReapplyOnLevelUp(true);
        foreach (var blast in blasts)
        {
            feature.AddFeatureIfHasFact(checkedFact: blast.BlastFeature, feature: blast.BaseGuid);
        }
        feature.Configure();
    }
}
