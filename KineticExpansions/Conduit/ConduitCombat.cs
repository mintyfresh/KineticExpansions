using BlueprintCore.Utils;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// Leaving combat sheds burn above maximum, which ends Overburn's stat changes with it. Subscribed once for
/// the whole session. (Ascendance's per-round damage is AscendanceTick.)
/// </summary>
internal sealed class ConduitCombat : IUnitCombatHandler
{
    public void HandleUnitJoinCombat(UnitEntityData unit)
    {
    }

    public void HandleUnitLeaveCombat(UnitEntityData unit)
    {
        if (unit == null)
        {
            return;
        }
        int over = ConduitState.Over(unit);
        if (over > 0)
        {
            unit.Get<UnitPartKineticist>()?.HealBurn(over);
        }
        // Overburn is a combat-only state: its buff has no duration and always ends here, even if the burn
        // change above didn't remove it.
        overburn ??= BlueprintTool.Get<BlueprintBuff>(Guids.ConduitOverburnBuff);
        unit.Buffs.RemoveFact(overburn);
    }

    private static BlueprintBuff overburn;
}
