using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Controllers.Units;
using Newtonsoft.Json;
using UnityEngine;

namespace KineticExpansions.Time;

/// <summary>What Rewind remembers since the end of the unit's last turn (saved with the game).</summary>
public class RewindRecordData
{
    [JsonProperty] public int Recorded;
    [JsonProperty] public bool HasPosition;
    [JsonProperty] public float X;
    [JsonProperty] public float Y;
    [JsonProperty] public float Z;
    [JsonIgnore] public int DamageBefore;
}

/// <summary>
/// On the Rewind talent: counts the HP its owner loses (temporary HP excluded) since the end of its last
/// turn, and where it stood then. Turn-based: reset at the end of each of its turns. Real time: at each round
/// tick, the round boundary.
/// </summary>
[TypeId(Guids.TypeIdRewindRecord)]
public class RewindRecord : UnitFactComponentDelegate<RewindRecordData>, ITargetRulebookHandler<RuleDealDamage>,
    ITurnBasedUnitTurnEndedHandler, ITickEachRound
{
    public void OnEventAboutToTrigger(RuleDealDamage evt) => Data.DamageBefore = Owner.Damage;

    public void OnEventDidTrigger(RuleDealDamage evt) =>
        Data.Recorded = TimeMath.AfterDamage(Data.Recorded, Owner.Damage - Data.DamageBefore);

    public void HandleUnitTurnEnded(UnitEntityData unit)
    {
        if (unit == Owner)
        {
            Reset();
        }
    }

    public void OnNewRound()
    {
        if (!TurnBased.Controllers.CombatController.IsInTurnBasedCombat())
        {
            Reset();
        }
    }

    private void Reset()
    {
        Data.Recorded = TimeMath.AfterTurnEnd;
        var position = Owner.Position;
        (Data.X, Data.Y, Data.Z, Data.HasPosition) = (position.x, position.y, position.z, true);
    }

    /// <summary>Rewind's use: heal what was recorded (never more than missing), clear it, and with Spatial Rewind go back.</summary>
    internal void Use(Kingmaker.UnitLogic.Mechanics.MechanicsContext context, bool spatial)
    {
        int heal = TimeMath.Heal(Data.Recorded, Owner.Damage);
        if (heal > 0)
        {
            context.TriggerRule(new RuleHealDamage(Owner, Owner, DiceFormula.Zero, heal));
        }
        Data.Recorded = TimeMath.AfterUse;
        if (spatial && Data.HasPosition)
        {
            // The game's own teleport (no attacks of opportunity), onto the nearest walkable point.
            var target = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(new Vector3(Data.X, Data.Y, Data.Z)).position;
            Owner.Translocate(target, null);
        }
    }
}

/// <summary>Rewind's effect: runs the caster's Rewind record (and Spatial Rewind's move if the caster has it).</summary>
[TypeId(Guids.TypeIdRewindAction)]
public class RewindAction : ContextAction
{
    private static BlueprintFeature rewind;
    private static BlueprintFeature spatial;

    public override string GetCaption() => "Rewind";

    public override void RunAction()
    {
        var caster = Context?.MaybeCaster;
        if (caster == null)
        {
            return;
        }
        rewind ??= BlueprintTool.Get<BlueprintFeature>(Guids.Rewind);
        spatial ??= BlueprintTool.Get<BlueprintFeature>(Guids.SpatialRewind);
        bool hasSpatial = caster.Descriptor.Progression.Features.HasFact(spatial);
        caster.Descriptor.Progression.Features.GetFact(rewind)?.CallComponents<RewindRecord>(r => r.Use(Context, hasSpatial));
    }
}
