using System.Runtime.CompilerServices;
using BlueprintCore.Actions.Builder;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>
/// Noxious's poison, shared by Noxious, Miasma and Venom: a copy of the Poison spell's buff (the game's own
/// poison mechanics and Poison descriptor) dealing 1 Con damage a round for 3 rounds, ended by one save.
/// </summary>
internal static class NoxiousPoison
{
    private const string PoisonSpellBuff = "ba1ae42c58e228c4da28328ea6b4ae34";

    public static void Configure()
    {
        var buff = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintBuff>(PoisonSpellBuff), "NoxiousPoisonBuff", Guids.NoxiousPoisonBuff);
        var poison = buff.GetComponent<BuffPoisonStatDamage>();
        poison.Stat = StatType.Constitution;
        poison.Value = new DiceFormula(0, DiceType.Zero);
        poison.Bonus = NoxiousMath.ConPerRound;
        poison.Ticks = NoxiousMath.PoisonRounds;
        poison.SuccesfullSaves = 1;
        poison.SaveType = SavingThrowType.Fortitude;
        buff.m_DisplayName = LocalizationTool.GetString("Noxious.Poison.Name");
        buff.m_Description = LocalizationTool.GetString("Noxious.Poison.Description");
        BlueprintCopier.Finish(buff);
    }

    /// <summary>Noxious's rider: the target saves or is poisoned.</summary>
    public static ActionList Rider() => ActionsBuilder.New().Add(new ApplyNoxiousPoison()).Build();

    /// <summary>Venom's rider: the save against this hit's poison takes −2.</summary>
    public static ActionList VenomRider() => ActionsBuilder.New().Add(new ApplyNoxiousPoison { SavePenalty = NoxiousMath.VenomSavePenalty }).Build();

    /// <summary>Miasma's rider: the target and every enemy within 5 feet of it, each saving once per blast.</summary>
    public static ActionList MiasmaRider() => ActionsBuilder.New().Add(new ApplyNoxiousPoison { Spread = true }).Build();
}

/// <summary>
/// Applies Noxious's poison: a Fortitude save (with an optional penalty); on a failure the target is poisoned,
/// or its poison is reset to its full duration if it already has it, never stacking a second one. The buff is
/// applied through the game's normal path, so poison immunity (and Ascendant Element (Poison)) decide.
/// </summary>
[TypeId(Guids.TypeIdApplyNoxiousPoison)]
public class ApplyNoxiousPoison : ContextAction
{
    public int SavePenalty;
    public bool Spread;

    private static BlueprintBuff buff;

    // Creatures that already saved against a given blast (keyed by the cast's context), so a Miasma blast
    // spread through an area form gives each creature one save.
    private static readonly ConditionalWeakTable<MechanicsContext, HashSet<UnitEntityData>> savedAgainst = new();

    public override string GetCaption() => "Apply Noxious poison";

    public override void RunAction()
    {
        var target = Target?.Unit;
        var caster = Context?.MaybeCaster;
        if (target == null || caster == null)
        {
            return;
        }
        if (!Spread)
        {
            // Noxious and Venom: every hit poisons (a lingering Deadly Earth or Wall keeps poisoning).
            Poison(target);
            return;
        }

        // Miasma: enemies only, the hit creature included (its Cloud, Wall and burst also reach allies), and
        // each creature saves at most once per blast.
        var saved = savedAgainst.GetOrCreateValue(Context.SourceAbilityContext ?? Context);
        if (target.IsEnemy(caster) && saved.Add(target))
        {
            Poison(target);
        }
        foreach (var unit in Kingmaker.Designers.GameHelper.GetTargetsAround(target.Position, 5.Feet()))
        {
            if (unit != target && NoxiousMath.MiasmaTargets(unit.IsEnemy(caster), EdgeDistanceFeet(target, unit), saved.Contains(unit)))
            {
                saved.Add(unit);
                Poison(unit);
            }
        }
    }

    /// <summary>Distance between the two creatures' edges, in feet, as the game measures reach.</summary>
    private static float EdgeDistanceFeet(UnitEntityData a, UnitEntityData b) =>
        Math.Max(0f, a.DistanceTo(b) - a.Corpulence - b.Corpulence) / Feet.FeetToMetersRatio;

    private void Poison(UnitEntityData target)
    {
        if (target.Descriptor.State.IsDead)
        {
            return;
        }
        buff ??= BlueprintTool.Get<BlueprintBuff>(Guids.NoxiousPoisonBuff);
        // The save's reason is the poison's own context (tagged Poison), so bonuses against poison apply.
        // A −2 penalty on the save is a +2 to its DC.
        var poisonContext = Context.CloneFor(buff, target.Descriptor);
        // An immune creature makes no save, as against a poison spell: ask the game first whether the poison
        // could land (the buff and spell descriptor immunity checks, with Ascendant Element (Poison) applied).
        var canApply = Rulebook.Trigger(new RuleCanApplyBuff(target, buff, poisonContext, duration: null));
        if (!canApply.CanApply || canApply.Immunity
            || (target.Get<Kingmaker.UnitLogic.Parts.UnitPartSpellResistance>()?.IsImmune(poisonContext, spellDescriptorOnly: true) ?? false))
        {
            return;
        }
        var save =Context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Fortitude, Context.Params.DC - SavePenalty) { Reason = poisonContext });
        if (save.IsPassed)
        {
            return;
        }
        var existing = target.Buffs.GetBuff(buff);
        if (existing != null)
        {
            existing.CallComponents<BuffPoisonStatDamage>(c =>
            {
                c.Data.TicksPassed = NoxiousMath.PoisonRounds - NoxiousMath.RoundsAfterHit(NoxiousMath.PoisonRounds - c.Data.TicksPassed);
                c.Data.SavesSucceeded = 0;
            });
            return;
        }
        target.Buffs.AddBuff(buff, Context, duration: null);
    }
}
