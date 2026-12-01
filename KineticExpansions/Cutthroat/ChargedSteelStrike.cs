using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.Utility;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Charged Steel, on a blast's toggle buff: when the Cutthroat hits with a qualifying light weapon, the
/// blast's charged-damage copy is cast on the target, as Kinetic Blade does for its blade. The copy is
/// converted from the Cutthroat's own blast, so damage type, spell resistance and substance infusions follow
/// the blast; the weapon's own damage and sneak attack come from the weapon attack itself. The off hand uses
/// a half-dice copy. Attacks of opportunity are charged only during Opportunist's Edge. A composite blast's
/// burn is paid once per round; if it can't be paid, the hit simply isn't charged.
/// </summary>
[TypeId(Guids.TypeIdChargedSteelStrike)]
public class ChargedSteelStrike : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleAttackWithWeapon>
{
    public BlueprintAbilityReference m_Blast;
    public BlueprintAbilityReference m_MainHandDamage;
    public BlueprintAbilityReference m_OffHandDamage;
    public int BlastBurnCost;

    private static BlueprintBuff paidBuff;
    private static BlueprintBuff edgeBuff;

    public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
    {
    }

    public void OnEventDidTrigger(RuleAttackWithWeapon evt)
    {
        var weapon = evt.Weapon;
        if (evt.AttackRoll == null || !evt.AttackRoll.IsHit || weapon == null || !ChargedSteel.Qualifies(weapon))
        {
            return;
        }
        edgeBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.OpportunistsEdgeBuff);
        if (evt.IsAttackOfOpportunity && !Owner.Buffs.HasFact(edgeBuff))
        {
            return;
        }
        var kineticist = Owner.Get<UnitPartKineticist>();
        var blast = Owner.Descriptor.GetFact(m_Blast.Get()) as Ability;
        if (kineticist == null || blast == null)
        {
            return;
        }

        paidBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.ChargedSteelPaidBuff);
        int cost = CutthroatMath.ChargeCost(BlastBurnCost, Owner.Buffs.HasFact(paidBuff));
        if (cost > 0)
        {
            if (!CutthroatMath.CanCharge(cost, kineticist.LeftBurnThisRound))
            {
                return;
            }
            kineticist.AcceptBurn(cost, blast.Data);
            Owner.Buffs.AddBuff(paidBuff, Context, 1.Rounds().Seconds);
        }

        bool offHand = weapon == Owner.Body.SecondaryHand.MaybeWeapon;
        var damage = (offHand ? m_OffHandDamage : m_MainHandDamage).Get();
        var data = new AbilityData(damage, Owner.Descriptor) { ConvertedFrom = blast.Data };
        var cast = Rulebook.Trigger(new RuleCastSpell(data, evt.Target));
        if (cast.Result != null)
        {
            cast.Result.Context.AttackRoll = evt.AttackRoll;
        }
    }
}

/// <summary>The Cutthroat's infusions need a weapon Charged Steel can charge in the primary hand.</summary>
[TypeId(Guids.TypeIdQualifyingWeaponRestriction)]
public class QualifyingWeaponRestriction : BlueprintComponent, IAbilityRestriction
{
    public bool IsAbilityRestrictionPassed(AbilityData ability)
    {
        var weapon = ability.Caster.Body.PrimaryHand.MaybeWeapon;
        return weapon != null && ChargedSteel.Qualifies(weapon);
    }

    public string GetAbilityRestrictionUIText() => LocalizedTexts.Instance.Reasons.SpecificWeaponRequired;
}
