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
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using KineticExpansions.Blasts;

namespace KineticExpansions.Time;

/// <summary>
/// Time's utility talents (Foresight, Accelerate, Rewind, Spatial Rewind), its bonus-feat talent, and the
/// focus entries (Skilled Kineticist, Gather Power, Elemental Engine).
/// </summary>
internal static class TimeTalents
{
    private const string HasteBuff = "03464790f40c3c24aa684b57155f3280";
    private const string WildTalentSelection = "5c883ae0cd6d7d5448b7a420f51f8459";
    private const string ExtraWildTalentSelection = "0f73730cf1b44ee882671e55d5f6e471";
    private const string ForesightIcon = "797f25d709f559546b29e7bcb181cc74"; // Improved Initiative

    public static void Configure()
    {
        Foresight();
        Accelerate();
        Rewind();
        BonusFeats();
        FocusEntries();
        var talents = new[] { Guids.Foresight, Guids.Accelerate, Guids.Rewind, Guids.SpatialRewind,
            Guids.TimeBonusFeat, Guids.TimeBonusFeat2 }
            .Select(g => (Blueprint<BlueprintFeatureReference>)g).ToArray();
        Time.MakeSelectable.Add(() =>
        {
            FeatureSelectionConfigurator.For(WildTalentSelection).AddToAllFeatures(talents).Configure();
            FeatureSelectionConfigurator.For(ExtraWildTalentSelection).AddToAllFeatures(talents).Configure();
        });
    }

    /// <summary>A Time wild talent: needs Temporal Blast (or another talent) and a kineticist level, taken once.</summary>
    private static FeatureConfigurator Talent(string name, string guid, string key, string iconSource, int level, string requires)
    {
        var talent = FeatureConfigurator.New(name, guid)
            .SetDisplayName($"{key}.Name")
            .SetDescription($"{key}.Description")
            .SetIcon(Icons.Of(iconSource))
            .SetGroups(FeatureGroup.KineticWildTalent)
            .SetIsClassFeature(true)
            .AddPrerequisiteFeature(requires)
            .AddPrerequisiteNoFeature(guid);
        return level > 0 ? talent.AddPrerequisiteClassLevel(GameRefs.KineticistClass, level) : talent;
    }

    private static void Foresight() =>
        Talent("TimeForesight", Guids.Foresight, "Foresight", ForesightIcon, 0, Guids.TemporalBlastFeature)
            .AddStatBonus(stat: StatType.Initiative, value: TimeMath.ForesightBonus, descriptor: ModifierDescriptor.Insight)
            .AddComponent(new Kingmaker.Designers.Mechanics.Facts.ACBonusAgainstAttackOfOpportunity { Bonus = TimeMath.ForesightBonus })
            .Configure();

    private static void Accelerate()
    {
        AbilityConfigurator.New("TimeAccelerateAbility", Guids.AccelerateAbility)
            .SetDisplayName("Accelerate.Name")
            .SetDescription("Accelerate.Description")
            .SetIcon(Icons.Of(TimeBlasts.TimeIcon))
            .SetType(AbilityType.SpellLike)
            .SetRange(AbilityRange.Personal)
            .SetActionType(UnitCommand.CommandType.Standard)
            .SetCanTargetSelf(true)
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: 0, wildTalentBurnCost: 1)
            .AddContextRankConfig(ContextRankConfigs.ClassLevel(new[] { GameRefs.KineticistClass }))
            .AddAbilityEffectRunAction(ActionsBuilder.New().ApplyBuff(HasteBuff, ContextDuration.Variable(ContextValues.Rank())))
            .Configure();
        Talent("TimeAccelerate", Guids.Accelerate, "Accelerate", TimeBlasts.TimeIcon, 6, Guids.TemporalBlastFeature)
            .AddFacts(new() { Guids.AccelerateAbility })
            .Configure();
    }

    private static void Rewind()
    {
        BuffConfigurator.New("TimeRewindCooldown", Guids.RewindCooldownBuff)
            .SetFlags(BlueprintBuff.Flags.HiddenInUi)
            .Configure();
        AbilityConfigurator.New("TimeRewindAbility", Guids.RewindAbility)
            .SetDisplayName("Rewind.Name")
            .SetDescription("Rewind.Description")
            .SetIcon(Icons.Of(TimeBlasts.TimeIcon))
            .SetType(AbilityType.SpellLike)
            .SetRange(AbilityRange.Personal)
            .SetActionType(UnitCommand.CommandType.Swift)
            .SetCanTargetSelf(true)
            .AddAbilityKineticist(amount: 1, blastBurnCost: 0, infusionBurnCost: 0, wildTalentBurnCost: 2)
            // Once per round.
            .AddAbilityCasterHasNoFacts(new() { Guids.RewindCooldownBuff })
            .AddAbilityEffectRunAction(ActionsBuilder.New()
                .Add(new RewindAction())
                .ApplyBuff(Guids.RewindCooldownBuff, ContextDuration.Fixed(1), toCaster: true))
            .Configure();
        Talent("TimeRewind", Guids.Rewind, "Rewind", TimeBlasts.TimeIcon, 8, Guids.TemporalBlastFeature)
            .AddFacts(new() { Guids.RewindAbility })
            .AddComponent(new RewindRecord())
            .Configure();
        Talent("TimeSpatialRewind", Guids.SpatialRewind, "SpatialRewind", TimeBlasts.TimeIcon, 10, Guids.Rewind)
            .Configure();
    }

    private const string Dodge = "97e216dbb46ae3c4faef90cf6bbe6fd5";
    private const string Mobility = "2a6091b97ad940943b46262600eaeaeb";
    private const string CombatReflexes = "0f8939ae6f220984e8fb568abbdfba95";
    private const string LightningReflexes = "15e7da6645a7f3d41bdad7c8c4b9de1e";
    private const string ImprovedInitiative = "797f25d709f559546b29e7bcb181cc74";

    /// <summary>
    /// Kineticist Bonus Feat — Time. Its only upgrade chain is Dodge → Mobility, so it is fire's first and
    /// third selections (without and with fire's first feat), split on Dodge: without it, Dodge is offered;
    /// with it, Mobility. Both offer Combat Reflexes, Lightning Reflexes and Improved Initiative. Fire's second
    /// chain (Dazzling Display → Dreadful Carnage) has no counterpart, so its prerequisites are dropped.
    /// </summary>
    private static void BonusFeats()
    {
        var map = FireToTime();
        map["175d1577bb6c9a04baf88eec99c66334"] = Dodge; // Iron Will
        map["3ea2215150a1c8a4a9bfed9d9023903e"] = Mobility; // Improved Iron Will
        const string DazzlingDisplay = "bcbd674ec70ff6f4894bb5f07b6f4095";
        foreach (var (fire, time, chainFeat) in new[]
        {
            ("4d14baf0ee4da2a4cb05fb4312921ee4", Guids.TimeBonusFeat, Dodge),
            ("cd107bf355f84b64f9f472ca288c208b", Guids.TimeBonusFeat2, Mobility),
        })
        {
            var source = BlueprintTool.Get<BlueprintFeatureSelection>(fire);
            var copy = BlueprintCopier.Copy(source, source.name.Replace("Fire", "Time"), time,
                c => !(c is Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature f && f.m_Feature?.deserializedGuid.ToString() == DazzlingDisplay)
                    && !(c is Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoFeature n && n.m_Feature?.deserializedGuid.ToString() == DazzlingDisplay));
            BlueprintCopier.Repoint(copy, map, new Dictionary<string, string>());
            var feats = new[] { chainFeat, CombatReflexes, LightningReflexes, ImprovedInitiative }
                .Select(g => BlueprintTool.GetRef<BlueprintFeatureReference>(g)).ToArray();
            copy.m_AllFeatures = feats;
            copy.m_Features = feats;
            Time.SetText(copy, "Time.BonusFeat.Name", "Time.BonusFeat.Description");
            BlueprintCopier.Finish(copy);
        }
    }

    private static Dictionary<string, string> FireToTime() => new()
    {
        ["3d8d3d6678b901444a07984294a1bc24"] = Guids.TimeFocus, // ElementalFocusFire
        ["caa7edca64af1914d9e14785beb6a143"] = Guids.TimeSecondaryElement,
        ["56e2fc3abed8f2247a621ac37e75f303"] = Guids.TimeThirdElement,
        ["d4a2a75d01d1e77489ff692636a538bf"] = Guids.TimeKnightFocus,
    };

    /// <summary>
    /// Skilled Kineticist (a Time buff on Knowledge (Arcana)), Gather Power (tinted copies of air's visuals) and
    /// Elemental Engine (fire's effects), registered from fire's focus entries as acid's are.
    /// </summary>
    private static void FocusEntries()
    {
        var skilled = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintBuff>("50d6b5b795c1e59418d3ad720a0e4004"), "SkilledKineticistTimeBuff", Guids.TimeSkilledBuff);
        foreach (var bonus in skilled.GetComponents<AddContextStatBonus>())
        {
            bonus.Stat = StatType.SkillKnowledgeArcana;
        }
        BlueprintCopier.Finish(skilled);

        foreach (var (air, time) in new[] { ("633f147eb1567274e9ed4d4150d79d78", Guids.TimeGatherPowerBuff), ("0ddc64a1dc3bbf84c8d6aa33cf2b8607", Guids.TimeGatherPowerBuffEmpowered) })
        {
            var source = BlueprintTool.Get<BlueprintBuff>(air);
            var copy = BlueprintCopier.Copy(source, source.name.Replace("Air", "Time"), time);
            if (!string.IsNullOrEmpty(source.FxOnStart?.AssetId))
            {
                copy.FxOnStart = new PrefabLink { AssetId = FxRecolor.Tinted(source.FxOnStart.AssetId, TimeVisuals.Hue) };
            }
            BlueprintCopier.Finish(copy);
        }

        var map = FireToTime();
        map["984a3194cb267d04da689cb16f952d53"] = Guids.TimeSkilledBuff; // SkilledKineticistFireBuff
        map["3bcf793f91cbd104280efe590d6e4d0c"] = Guids.TimeGatherPowerBuff; // fire gather power
        map["63b8e8e8a453d874aa379428a089fc1f"] = Guids.TimeGatherPowerBuffEmpowered;
        BlastIntegration.RegisterFocus(map,
            "e6b8b31e1f8c524458dc62e8a763cfb1", "3a2bfdc8bf74c5c4aafb97591f6e4282", "82eb0c274eddd8849bb89a8e6dbc65f8", // Gather Power I-III
            "56b70109d78b0444cb3ad04be3b1ee9e", // Skilled Kineticist
            "fd30841e0ede46769708367be0c01a49", "0e245032368c4cb9bc1a3251c669acf8"); // Elemental Engine 7, 13
    }
}
