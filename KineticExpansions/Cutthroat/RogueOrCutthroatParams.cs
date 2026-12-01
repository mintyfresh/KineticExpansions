using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Replaces a rogue talent's ContextCalculateAbilityParamsBasedOnClass(Rogue): the same calculation, but for a
/// Kinetic Cutthroat the kineticist level counts as rogue level (added to any rogue levels it has).
/// </summary>
[TypeId(Guids.TypeIdRogueOrCutthroatParams)]
public class RogueOrCutthroatParams : ContextAbilityParamsCalculator
{
    public StatType StatType = StatType.Charisma;
    public bool UseKineticistMainStat;

    private static BlueprintCharacterClass rogue;
    private static BlueprintCharacterClass kineticist;
    private static BlueprintFeature flag;

    internal static RogueOrCutthroatParams From(ContextCalculateAbilityParamsBasedOnClass original) =>
        new() { StatType = original.StatType, UseKineticistMainStat = original.UseKineticistMainStat };

    public override AbilityParams Calculate(MechanicsContext context)
    {
        var caster = context.MaybeCaster;
        if (caster == null)
        {
            return context.Params;
        }
        rogue ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.RogueClass);
        kineticist ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.KineticistClass);
        flag ??= BlueprintTool.Get<BlueprintFeature>(Guids.CutthroatSneakFlag);

        var progression = caster.Descriptor.Progression;
        int level = progression.GetClassLevel(rogue) + (progression.Features.HasFact(flag) ? progression.GetClassLevel(kineticist) : 0);
        var ability = context.SourceAbilityContext?.Ability;
        var rule = ability != null
            ? new RuleCalculateAbilityParams(caster, ability)
            : new RuleCalculateAbilityParams(caster, context.AssociatedBlueprint, null);
        rule.ReplaceStat = UseKineticistMainStat
            ? caster.Get<Kingmaker.UnitLogic.Class.Kineticist.UnitPartKineticist>()?.MainStatType ?? StatType
            : StatType;
        rule.ReplaceCasterLevel = level;
        rule.ReplaceSpellLevel = level / 2;
        return context.TriggerRule(rule).Result;
    }
}
