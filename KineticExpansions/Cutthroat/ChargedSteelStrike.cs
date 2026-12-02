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
using Kingmaker.RuleSystem.Rules.Damage;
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
/// Charged Steel, on a blast's toggle buff: a sneak attack with a qualifying light weapon (either hand) deals
/// its sneak dice as the active blast's damage instead of precision damage. When the game adds the sneak dice
/// to a hit (RulePrepareDamage), they're removed from the weapon damage and the blast's charged-damage copy is
/// cast with that many d6. Every sneak chunk counts, so extra dice from feats, other classes and features that
/// add their own sneak damage are converted too. Only the first charged sneak attack of each attack action
/// is cast as converted from the blast, which is what lets substance infusion effects fire; metakinesis
/// matches through the copy's parent, so it applies to every cast. Attacks of opportunity are charged only
/// during Opportunist's Edge and never carry substance infusions. Burn (blast, metakinesis, and substance
/// infusions when used) is paid once per round; if it can't be paid, the sneak dice stay precision damage.
/// </summary>
[TypeId(Guids.TypeIdChargedSteelStrike)]
public class ChargedSteelStrike
    : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleAttackWithWeapon>, IInitiatorRulebookHandler<RulePrepareDamage>
{
    public BlueprintAbilityReference m_Blast;
    public BlueprintAbilityReference m_Damage;

    private static BlueprintBuff paidBuff;
    private static BlueprintBuff edgeBuff;

    // The current attack action (an infusion's ability context, or the first weapon attack of a sequence)
    // and whether its substance infusions were already used. Transient: an action never spans a save.
    private object currentAction;
    private bool substanceUsed;

    /// <summary>
    /// Switching Charged Steel on clears a kinetic blast from the auto-use slot. While a blast is auto-used,
    /// clicking an enemy casts the blast instead of attacking with the weapon, so Charged Steel never gets a hit.
    /// </summary>
    public override void OnActivate()
    {
        var autoUse = Owner.Brain.AutoUseAbility?.Blueprint;
        if (autoUse != null && IsKineticBlast(autoUse))
        {
            Owner.Brain.AutoUseAbility = null;
            Main.Log.Log($"Charged Steel: cleared {autoUse.name} from {Owner.CharacterName}'s auto-use slot");
        }
    }

    private static bool IsKineticBlast(BlueprintAbility ability) =>
        ability.GetComponent<AbilityKineticist>() != null
        || (ability.Parent != null && ability.Parent.GetComponent<AbilityKineticist>() != null)
        || (ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityVariants>()?.Variants
            .Any(v => v != null && v.GetComponent<AbilityKineticist>() != null) ?? false);

    /// <summary>Starts a new attack action: each infusion cast, or the first attack of a weapon attack sequence.</summary>
    public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
    {
        object key = evt.Reason?.Context as AbilityExecutionContext;
        if (key == null && evt.IsFirstAttack)
        {
            key = evt;
        }
        if (key != null && key != currentAction)
        {
            currentAction = key;
            substanceUsed = false;
        }
    }

    public void OnEventDidTrigger(RuleAttackWithWeapon evt)
    {
    }

    public void OnEventAboutToTrigger(RulePrepareDamage evt)
    {
    }

    public void OnEventDidTrigger(RulePrepareDamage evt)
    {
        var attack = evt.ParentRule.AttackRoll?.RuleAttackWithWeapon ?? evt.ParentRule.Reason?.Rule as RuleAttackWithWeapon;
        var bundle = evt.ParentRule.m_DamageBundle;
        if (attack == null || bundle == null || !bundle.Any(d => d.Sneak))
        {
            return;
        }
        var weapon = attack.Weapon;
        if (weapon == null || !ChargedSteel.Qualifies(weapon))
        {
            Skip(attack, "not a light weapon");
            return;
        }
        edgeBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.OpportunistsEdgeBuff);
        if (attack.IsAttackOfOpportunity && !Owner.Buffs.HasFact(edgeBuff))
        {
            Skip(attack, "attack of opportunity without Opportunist's Edge");
            return;
        }
        var kineticist = Owner.Get<UnitPartKineticist>();
        var blast = Owner.Descriptor.GetFact(m_Blast.Get()) as Ability;
        if (kineticist == null || blast == null)
        {
            Skip(attack, kineticist == null ? "no kineticist part" : $"blast {m_Blast.Get()?.name} not known");
            return;
        }

        bool substance = CutthroatMath.UseSubstance(attack.IsAttackOfOpportunity, substanceUsed);
        var data = new AbilityData(m_Damage.Get(), Owner.Descriptor) { ConvertedFrom = substance ? blast.Data : null };

        // Priced through the game's burn pipeline (blast burn, metakinesis, substance infusions, reductions);
        // a cast without substance infusions doesn't pay for them. Paid once per round.
        var burn = AbilityKineticist.CalculateAbilityBurnCost(data);
        int total = burn?.Total ?? 0;
        if (!substance && burn.HasValue)
        {
            var b = burn.Value;
            total = CutthroatMath.PlainCost(total, Math.Max(0, b.InfusionBase + b.InfusionIncrease - b.InfusionDecrease));
        }
        paidBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.ChargedSteelPaidBuff);
        int cost = CutthroatMath.ChargeCost(total, Owner.Buffs.HasFact(paidBuff));
        if (cost > 0)
        {
            if (!CutthroatMath.CanCharge(cost, kineticist.LeftBurnThisRound))
            {
                Skip(attack, $"burn {cost} can't be paid ({kineticist.LeftBurnThisRound} left this round)");
                return;
            }
            int accepted = kineticist.AcceptBurn(cost, data);
            EventBus.RaiseEvent(Owner, (IKineticistAcceptBurnHandler h) => h.HandleKineticistAcceptBurn(kineticist, accepted, data));
            Owner.Buffs.AddBuff(paidBuff, Context, 1.Rounds().Seconds);
        }

        // Every sneak chunk: the main one (all sneak attack stat dice, from any source) and any separate ones.
        int dice = bundle.Where(d => d.Sneak).Sum(d => d.Dice.ModifiedValue.Rolls);
        bundle.Remove(d => d.Sneak);

        var rule = new RuleCastSpell(data, evt.Target);
        rule.Context[AbilityRankType.DamageDice] = dice;
        var cast = Rulebook.Trigger(rule);
        if (cast.Result != null)
        {
            cast.Result.Context.AttackRoll = attack.AttackRoll;
        }
        if (substance)
        {
            substanceUsed = true;
        }
        Main.Log.Log($"Charged Steel: {Owner.CharacterName} charged {dice}d6 sneak on {evt.Target.CharacterName} with " +
            $"{weapon.Blueprint.name} (substance {(substance ? "yes" : "no")}, burn {cost}, cast {(cast.Success ? "succeeded" : "failed")})");
    }

    /// <summary>Logs why a qualifying sneak attack wasn't charged, for play-test diagnosis.</summary>
    private void Skip(RuleAttackWithWeapon attack, string reason) =>
        Main.Log.Log($"Charged Steel: {Owner.CharacterName}'s {attack.Weapon?.Blueprint.name} sneak attack on {attack.Target.CharacterName} not charged: {reason}");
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
