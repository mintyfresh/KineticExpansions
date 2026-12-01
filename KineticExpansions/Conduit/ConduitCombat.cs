using Kingmaker.EntitySystem.Entities;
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
        int over = ConduitState.Over(unit);
        if (over > 0)
        {
            unit.Get<UnitPartKineticist>()?.HealBurn(over);
        }
    }
}
