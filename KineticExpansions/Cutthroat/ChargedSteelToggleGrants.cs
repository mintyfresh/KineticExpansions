using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// On the Charged Steel feature: grants each blast's toggle while the Cutthroat knows that blast. The game's
/// AddFeatureIfHasFact only checks when the feature is added and on later level-ups, so a blast picked in the
/// same level-up as Charged Steel (every 1st-level Cutthroat) got no toggle until 2nd level. This checks
/// whenever the unit gains or loses a fact, and on load, which also repairs characters made before the fix.
/// </summary>
[TypeId(Guids.TypeIdChargedSteelToggleGrants)]
public class ChargedSteelToggleGrants : UnitFactComponentDelegate, IUnitGainFactHandler, IUnitLostFactHandler
{
    [Serializable]
    public class Grant
    {
        public BlueprintUnitFactReference m_Blast;
        public BlueprintUnitFactReference m_Toggle;
    }

    public Grant[] m_Grants = Array.Empty<Grant>();

    public override void OnActivate() => Sync();

    public override void OnApplyPostLoadFixes()
    {
        if (Fact.IsActive)
        {
            Sync();
        }
    }

    public override void OnDeactivate()
    {
        foreach (var grant in m_Grants)
        {
            RemoveToggle(grant);
        }
    }

    public void HandleUnitGainFact(EntityFact fact) => Sync();

    public void HandleUnitLostFact(EntityFact fact) => Sync();

    private void Sync()
    {
        foreach (var grant in m_Grants)
        {
            var blast = grant.m_Blast?.Get();
            var toggle = grant.m_Toggle?.Get();
            if (blast == null || toggle == null)
            {
                continue;
            }
            bool knows = Owner.Descriptor.HasFact(blast);
            bool has = Owner.Descriptor.HasFact(toggle);
            if (knows && !has)
            {
                Owner.Descriptor.AddFact(toggle);
            }
            else if (!knows && has)
            {
                RemoveToggle(grant);
            }
        }
    }

    private void RemoveToggle(Grant grant)
    {
        var toggle = grant.m_Toggle?.Get();
        if (toggle != null && Owner.Descriptor.GetFact(toggle) is { } fact)
        {
            Owner.Descriptor.RemoveFact(fact);
        }
    }
}
