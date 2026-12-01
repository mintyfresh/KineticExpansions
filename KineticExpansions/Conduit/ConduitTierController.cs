using BlueprintCore.Utils;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Conduit;

/// <summary>
/// Keeps the Conduit's tier buffs in step with burn: each tier's buff is present exactly while that tier
/// is active, so a tier's benefits and costs start and end together. Recomputed on every burn change and
/// whenever the fact activates, loads or its owner gains a level (save load, level-up, respec).
/// </summary>
[TypeId(Guids.TypeIdConduitTierController)]
public class ConduitTierController : UnitFactComponentDelegate, IKineticistBurnValueHandler, IOwnerGainLevelHandler
{
    public override void OnActivate() => Recompute();

    public override void OnPostLoad() => Recompute();

    public override void OnDeactivate() => SetTiers(ConduitTier.None);

    public void HandleKineticistBurnValueChanged(UnitPartKineticist kineticist, int prevBurnValue, AbilityData ability) => Recompute();

    // Reaching 7th or 13th level unlocks a tier at the burn the Conduit already has.
    public void HandleUnitGainLevel() => Recompute();

    private void Recompute() => SetTiers(ConduitState.Tiers(Owner));

    private void SetTiers(ConduitTier tiers)
    {
        var bloodline = ConduitState.Bloodline(Owner);
        if (bloodline == null)
        {
            return;
        }
        Set(ConduitTiers.ScalesBuff(bloodline), tiers.HasFlag(ConduitTier.Scales));
        Set(ConduitTiers.WyrmfireBuff(bloodline), tiers.HasFlag(ConduitTier.Wyrmfire));
        Set(ConduitTiers.AscendanceBuff(bloodline), tiers.HasFlag(ConduitTier.Ascendance));
        // Overburn lasts as long as burn is over max; its buff has a duration so the game counts its
        // Charisma as temporary (refreshed on every burn change while over).
        Set(Guids.ConduitOverburnBuff, tiers != ConduitTier.None && ConduitState.Over(Owner) > 0, OverburnDuration);
    }

    private static readonly TimeSpan OverburnDuration = TimeSpan.FromHours(1);

    private void Set(string buffGuid, bool active, TimeSpan? duration = null)
    {
        if (!BlueprintTool.TryGet<BlueprintBuff>(buffGuid, out var buff))
        {
            return;
        }
        bool has = Owner.Buffs.HasFact(buff);
        if (active && !has)
        {
            Owner.Buffs.AddBuff(buff, Context, duration);
        }
        else if (!active && has)
        {
            Owner.Buffs.RemoveFact(buff);
        }
    }
}
