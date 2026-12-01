using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Second Breath targeting: only a companion who died within the last round. The game's
/// AbilityTargetBreathOfLife also accepts living and undead targets, which would let Second Breath spend
/// its burn on a target it then does nothing to.
/// </summary>
[AllowedOn(typeof(Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility))]
[TypeId(Guids.TypeIdRecentlyDeadAllyTarget)]
public class RecentlyDeadAllyTarget : BlueprintComponent, IAbilityTargetRestriction, ICanTargetDeadUnits
{
    private const string RecentlyDeadBuff = "38bb8a5d773243843bbaaa2c340cc19c";
    private static BlueprintBuff recentlyDead;

    public bool IsTargetRestrictionPassed(UnitEntityData caster, TargetWrapper target)
    {
        var unit = target?.Unit;
        if (unit == null)
        {
            return false;
        }
        recentlyDead ??= BlueprintTool.Get<BlueprintBuff>(RecentlyDeadBuff);
        var state = unit.Descriptor.State;
        return unit.IsInCompanionRoster()
            && state.IsDead
            && unit.Descriptor.HasFact(recentlyDead)
            && !state.HasCondition(UnitCondition.Petrified);
    }

    public string GetAbilityTargetRestrictionUIText(UnitEntityData caster, TargetWrapper target) =>
        BlueprintRoot.Instance.LocalizedTexts.Reasons.TargetBreathOfLife;
}
