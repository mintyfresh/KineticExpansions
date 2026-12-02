using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Heals the blast's dice only (d6 per kinetic blast die, times the composite multiplier), with no
/// Constitution bonus and no +1 per die. The dice are rolled here rather than inside RuleHealDamage so
/// Lingering Mend and the substance riders can work from the rolled amount; Empower and Maximize are
/// applied here for the same reason.
/// </summary>
[TypeId(Guids.TypeIdRestorativeHeal)]
public class RestorativeHeal : ContextAction
{
    public int DiceMultiplier = 1;
    public bool Half;
    public bool Lingering;

    /// <summary>Time: heals at most the HP the target lost since the start of the caster's previous turn, and spends it.</summary>
    public bool Temporal;

    private const int LingeringRounds = 3;
    private const int BolsteringRounds = 10;

    /// <summary>Shared-value slots that pass amounts into the buffs this action applies.</summary>
    internal const AbilitySharedValue LingeringSharedValue = AbilitySharedValue.Heal;
    internal const AbilitySharedValue TempHpSharedValue = AbilitySharedValue.StatBonus;

    private static BlueprintFeature kineticBlastFeature;
    private static BlueprintCharacterClass kineticistClass;
    private static BlueprintBuff lingeringMendBuff;
    private static BlueprintBuff temporalLingeringMendBuff;
    private static BlueprintBuff bolsteringToggle;
    private static BlueprintBuff bolsteringTempHp;
    private static BlueprintBuff wardingToggle;
    private static BlueprintBuff wardingEffect;

    public override string GetCaption() => $"Restorative heal (x{DiceMultiplier}{(Half ? ", half" : "")}{(Lingering ? ", lingering" : "")}{(Temporal ? ", temporal" : "")})";

    public override void RunAction()
    {
        var caster = Context?.MaybeCaster;
        var target = Target?.Unit;
        if (caster == null || target == null)
        {
            return;
        }

        kineticBlastFeature ??= BlueprintTool.Get<BlueprintFeature>(GameRefs.KineticBlastFeature);
        int rank = caster.Descriptor.Progression.Features.GetRank(kineticBlastFeature);
        int dice = RestorativeMath.HealDice(rank, DiceMultiplier, Half);
        if (dice <= 0)
        {
            return;
        }

        int rolled = RulebookEvent.Dice.D(new DiceFormula(dice, DiceType.D6));
        int total = RestorativeMath.MetamagicHeal(
            rolled, dice, Context.HasMetamagic(Metamagic.Empower), Context.HasMetamagic(Metamagic.Maximize));
        if (Temporal)
        {
            // Rewinds harm: never more than the target lost since the start of the caster's previous turn. The heal
            // rule spends what it restores from the target's record (RecentHarmListener). The riders below use this
            // capped amount, so Bolstering gives nothing when there was nothing to rewind.
            total = RestorativeMath.TemporalHeal(total, Time.RecentHarm.Rewindable(target, Time.RecentHarm.ChirurgeonWindowStart(caster)));
        }

        if (Lingering)
        {
            var (now, perRound) = RestorativeMath.LingeringSplit(total);
            Heal(caster, target, now);
            if (perRound > 0)
            {
                if (Temporal)
                {
                    // The fast healing still owed is paid for now, so a second Temporal heal can't rewind it again;
                    // its ticks don't spend the record (TemporalLingeringMendBuff).
                    Time.RecentHarm.Spend(target, perRound * LingeringRounds);
                }
                ApplyLingering(target, perRound);
            }
        }
        else
        {
            Heal(caster, target, total);
        }
        ApplySubstanceRiders(caster, target, total);
    }

    /// <summary>Bolstering and Warding, when the caster has their toggles on. Uses the rolled amount.</summary>
    private void ApplySubstanceRiders(UnitEntityData caster, UnitEntityData target, int rolled)
    {
        bolsteringToggle ??= BlueprintTool.Get<BlueprintBuff>(Guids.BolsteringBuff);
        wardingToggle ??= BlueprintTool.Get<BlueprintBuff>(Guids.WardingBuff);

        if (caster.Descriptor.HasFact(bolsteringToggle) && rolled / 2 > 0)
        {
            bolsteringTempHp ??= BlueprintTool.Get<BlueprintBuff>(Guids.BolsteringTempHpBuff);
            AddBuffWithValue(target, bolsteringTempHp, BolsteringRounds, TempHpSharedValue, rolled / 2);
        }
        if (caster.Descriptor.HasFact(wardingToggle))
        {
            wardingEffect ??= BlueprintTool.Get<BlueprintBuff>(Guids.WardingEffectBuff);
            kineticistClass ??= BlueprintTool.Get<BlueprintCharacterClass>(GameRefs.KineticistClass);
            int level = caster.Descriptor.Progression.GetClassLevel(kineticistClass);
            target.Buffs.AddBuff(wardingEffect, Context, RestorativeMath.WardingRounds(level).Rounds().Seconds);
        }
    }

    /// <summary>
    /// A buff's context copies its parent's shared values when created, and components such as temporary
    /// hit points read them on activation, so the value is set on this context before the buff is added.
    /// </summary>
    private void AddBuffWithValue(UnitEntityData target, BlueprintBuff buff, int rounds, AbilitySharedValue slot, int value)
    {
        Context[slot] = value;
        target.Buffs.AddBuff(buff, Context, rounds.Rounds().Seconds);
    }

    private void Heal(UnitEntityData caster, UnitEntityData target, int amount)
    {
        if (amount <= 0)
        {
            return;
        }
        var rule = new RuleHealDamage(caster, target, amount);
        rule.SourceFact = ContextDataHelper.GetFact();
        Context.TriggerRule(rule);
    }

    /// <summary>
    /// Fast healing for the rest of a Lingering Mend. The buff has no ContextCalculateSharedValue, so
    /// context recalculation never overwrites the stored amount.
    /// </summary>
    private void ApplyLingering(UnitEntityData target, int perRound)
    {
        lingeringMendBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.LingeringMendBuff);
        temporalLingeringMendBuff ??= BlueprintTool.Get<BlueprintBuff>(Guids.TemporalLingeringMendBuff);
        AddBuffWithValue(target, Temporal ? temporalLingeringMendBuff : lingeringMendBuff, LingeringRounds, LingeringSharedValue, perRound);
    }
}
