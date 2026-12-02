using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.Enums;
using Kingmaker.EntitySystem.Entities;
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
using Newtonsoft.Json;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Charged Steel, on a blast's toggle buff: a sneak attack with a qualifying light weapon (either hand) deals
/// its sneak dice as the active blast's damage instead of precision damage. When the game adds the sneak dice
/// to a hit (RulePrepareDamage), they're removed from the weapon damage and the blast's charged-damage copy is
/// cast with that many d6. As Kinetic Blade does, the hit then shows as one damage line: the weapon's own damage
/// pieces move into the blast's damage, and the emptied weapon damage is kept out of the combat log. Every
/// sneak chunk counts, so extra dice from feats, other classes and features that
/// add their own sneak damage are converted too. Only the first charged sneak attack of each attack action
/// is cast as converted from the blast, which is what lets substance infusion effects fire; metakinesis
/// matches through the copy's parent, so it applies to every cast. Attacks of opportunity are charged only
/// during Opportunist's Edge and never carry substance infusions. Burn (blast, metakinesis, and substance
/// infusions when used) is paid once per round; if it can't be paid, the sneak dice stay precision damage.
/// </summary>
[TypeId(Guids.TypeIdChargedSteelStrike)]
public class ChargedSteelStrike
    : UnitBuffComponentDelegate<ChargedSteelStrike.ActionData>, IInitiatorRulebookHandler<RuleAttackWithWeapon>,
        IInitiatorRulebookHandler<RulePrepareDamage>
{
    /// <summary>
    /// Per unit: the current attack action (an infusion's ability context, or the first weapon attack of a
    /// sequence) and whether its substance infusions were already used. Not saved: an action never spans a save.
    /// </summary>
    public class ActionData
    {
        [JsonIgnore]
        public object CurrentAction;

        [JsonIgnore]
        public bool SubstanceUsed;

        /// <summary>The weapon's damage pieces waiting to join the blast's damage on this target.</summary>
        [JsonIgnore]
        public UnitEntityData PendingTarget;

        [JsonIgnore]
        public List<BaseDamage> PendingDamage;
    }

    public BlueprintAbilityReference m_Blast;
    public BlueprintAbilityReference m_Damage;

    private static BlueprintBuff paidBuff;
    private static BlueprintBuff edgeBuff;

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
        if (key != null && key != Data.CurrentAction)
        {
            Data.CurrentAction = key;
            Data.SubstanceUsed = false;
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
        // Fake rules are the game's damage predictions and must not spend burn, cast or move damage.
        if (evt.ParentRule.IsFake)
        {
            return;
        }
        // The blast's own damage: the weapon's damage pieces join it, so the hit is one damage line. It never
        // converts again: items such as the Necklace of Double Crosses add sneak damage to anything tagged with the
        // weapon, and converting that would cast the blast again, endlessly.
        if (evt.ParentRule.SourceAbility != null)
        {
            if (evt.ParentRule.SourceAbility == m_Damage.Get() && Data.PendingDamage != null && evt.Target == Data.PendingTarget)
            {
                // The combat log names each piece by its source, and names the first piece of weapon-tagged
                // damage after the weapon: the blast's dice are sourced to the blast, and the weapon's pieces go
                // first, so each part of the line names where it came from.
                var blastFact = Owner.Descriptor.GetFact(m_Blast.Get());
                var chunks = evt.ParentRule.m_DamageBundle.m_Chunks;
                foreach (var piece in chunks.Where(c => c.SourceFact == null))
                {
                    piece.SourceFact = blastFact;
                }
                chunks.InsertRange(0, Data.PendingDamage);
                Data.PendingDamage = null;
                Data.PendingTarget = null;
            }
            return;
        }
        // Only the weapon attack's own damage: its reason is the attack, and it comes from no ability. (The blast's
        // damage copies the attack roll's reason, so the reason alone doesn't tell them apart.)
        var attack = evt.ParentRule.Reason?.Rule as RuleAttackWithWeapon;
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

        bool substance = CutthroatMath.UseSubstance(attack.IsAttackOfOpportunity, Data.SubstanceUsed);
        var data = new AbilityData(m_Damage.Get(), Owner.Descriptor) { ConvertedFrom = substance ? blast.Data : null };

        // Priced through the game's burn pipeline (blast burn, metakinesis, substance infusions, reductions); a
        // cast without substance infusions doesn't pay for them. A round pays for its priciest cast once: the paid
        // buff's rank holds what this round has paid. Gathered power (Opportunist's Flow) lowers what is owed.
        var burn = AbilityKineticist.CalculateAbilityBurnCost(data);
        var b = burn ?? default;
        paidBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.ChargedSteelPaidBuff);
        var paid = Owner.Buffs.GetBuff(paidBuff);
        var (owed, cost) = CutthroatMath.ChargeDue(
            b.BlastBase + b.BlastIncrease - b.BlastDecrease,
            b.InfusionBase + b.InfusionIncrease - b.InfusionDecrease,
            b.MetakinesisBase + b.MetakinesisIncrease - b.MetakinesisDecrease,
            substance, b.GatherPower, paid?.Rank ?? 0);
        if (cost > 0 && !CutthroatMath.CanCharge(cost, kineticist.LeftBurnThisRound))
        {
            Skip(attack, $"burn {cost} can't be paid ({kineticist.LeftBurnThisRound} left this round)");
            return;
        }

        // Every sneak chunk: the main one (all sneak attack stat dice, from any source) and any separate ones.
        int dice = bundle.Where(d => d.Sneak).Sum(d => d.Dice.ModifiedValue.Rolls);
        // Staged before the cast: the blast's damage may be prepared inside it.
        Data.PendingTarget = evt.Target;
        Data.PendingDamage = bundle.Where(d => !d.Sneak).ToList();
        var rule = new RuleCastSpell(data, evt.Target);
        rule.Context[AbilityRankType.DamageDice] = dice;
        var cast = Rulebook.Trigger(rule);
        if (!cast.Success || cast.Result == null)
        {
            // Nothing was cast, so the hit stays an ordinary weapon hit with precision sneak dice and no burn.
            Data.PendingDamage = null;
            Data.PendingTarget = null;
            Skip(attack, "the blast couldn't be cast on the target");
            return;
        }
        cast.Result.Context.AttackRoll = attack.AttackRoll;
        // The weapon damage is calculated after this rule returns, so emptying it now still takes effect: the
        // sneak dice became the blast's dice and the rest moved into the blast's damage. The empty weapon damage
        // is kept out of the combat log.
        bundle.Remove(_ => true);
        evt.ParentRule.DisableBattleLogSelf = true;
        if (owed > 0)
        {
            // Accepted even when gathered power brought it to 0: accepting burn is what spends gathered power,
            // as it is for any kineticist ability. The round counts as paid for the full price.
            int accepted = kineticist.AcceptBurn(cost, data);
            EventBus.RaiseEvent(Owner, (IKineticistAcceptBurnHandler h) => h.HandleKineticistAcceptBurn(kineticist, accepted, data));
            if (paid == null)
            {
                paid = Owner.Buffs.AddBuff(paidBuff, Context, 1.Rounds().Seconds);
                paid?.SetRank(owed);
            }
            else
            {
                paid.SetRank(paid.Rank + owed);
            }
        }
        if (substance)
        {
            Data.SubstanceUsed = true;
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
