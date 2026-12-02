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
    /// <summary>Game-time ticks of the end of the unit's last turn (or the last round boundary); 0 before the first.</summary>
    [JsonProperty] public long Since;
    [JsonProperty] public bool HasPosition;
    [JsonProperty] public float X;
    [JsonProperty] public float Y;
    [JsonProperty] public float Z;
    [JsonProperty] public string Area;
}

/// <summary>
/// On the Rewind talent: marks the end of its owner's last turn, and where it stood then. The HP lost since comes
/// from the shared recent-harm log (RecentHarm). Turn-based: marked at the end of each of its turns. Real time:
/// at each round tick, the round boundary.
/// </summary>
[TypeId(Guids.TypeIdRewindRecord)]
public class RewindRecord : UnitFactComponentDelegate<RewindRecordData>, ITurnBasedUnitTurnEndedHandler, ITickEachRound
{
    public void HandleUnitTurnEnded(UnitEntityData unit)
    {
        if (unit == Owner)
        {
            Reset();
        }
    }

    public void OnNewRound()
    {
        // Real time, or a creature outside the turn-based fight (it gets real-time ticks but never a turn):
        // the round boundary is its turn end.
        if (!TurnBased.Controllers.CombatController.IsInTurnBasedCombat() || !Owner.IsInCombat)
        {
            Reset();
        }
    }

    private void Reset()
    {
        Data.Since = RecentHarm.Now;
        var position = Owner.Position;
        (Data.X, Data.Y, Data.Z, Data.HasPosition) = (position.x, position.y, position.z, true);
        Data.Area = CurrentArea();
    }

    private static string CurrentArea() => Kingmaker.Game.Instance.CurrentlyLoadedArea?.AssetGuid.ToString();

    /// <summary>
    /// Rewind's use: heal the HP lost since the mark (never more than missing; the heal spends it from the shared
    /// log), and with Spatial Rewind go back. Before the first mark (a save from before this log), the last two rounds.
    /// </summary>
    internal void Use(Kingmaker.UnitLogic.Mechanics.MechanicsContext context, bool spatial)
    {
        long since = Data.Since > 0 ? Data.Since : RecentHarm.Now - HarmLogMath.RealTimeWindowTicks;
        int heal = RecentHarm.Rewindable(Owner, since);
        if (heal > 0)
        {
            context.TriggerRule(new RuleHealDamage(Owner, Owner, DiceFormula.Zero, heal));
        }
        // A position recorded in another area (before a load or transition) is meaningless here.
        if (spatial && Data.HasPosition && Data.Area == CurrentArea())
        {
            // The nearest walkable point, moved off any creature standing there (as Dimension Door does), then
            // the game's own teleport (no attacks of opportunity).
            var points = new[] { Kingmaker.View.ObstacleAnalyzer.GetNearestNode(new Vector3(Data.X, Data.Y, Data.Z)).position };
            Kingmaker.View.FreePlaceSelector.RelaxPoints(points, new[] { Owner.View != null ? Owner.View.Corpulence : Owner.Corpulence }, 1);
            Owner.Translocate(points[0], null);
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
