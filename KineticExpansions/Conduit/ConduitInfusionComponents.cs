using System.Runtime.CompilerServices;
using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.ActivatableAbilities.Restrictions;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.Utility;

namespace KineticExpansions.Conduit;

internal static class ConduitSpellSlots
{
    private static BlueprintSpellbook spellbook;

    /// <summary>The unit's Conduit spellbook, if it has one.</summary>
    public static Kingmaker.UnitLogic.Spellbook Of(Kingmaker.EntitySystem.Entities.UnitEntityData unit)
    {
        spellbook ??= BlueprintTool.Get<BlueprintSpellbook>(Guids.ConduitSpellbook);
        return unit?.Descriptor.GetSpellbook(spellbook);
    }
}

/// <summary>Sorcerous Surge toggle restriction: an unspent Conduit spell slot of the toggle's level.</summary>
[TypeId(Guids.TypeIdConduitSlotRestriction)]
public class ConduitSlotRestriction : ActivatableAbilityRestriction
{
    public int SlotLevel;

    public override bool IsAvailable() => (ConduitSpellSlots.Of(Owner)?.GetSpontaneousSlots(SlotLevel) ?? 0) > 0;
}

/// <summary>
/// Sorcerous Surge: spends one Conduit slot of the toggle's level per blast, then adds 1d6 bloodline
/// energy damage per slot level (1d8 that ignores energy resistance, not immunity, during Ascendance). The
/// slot is paid once per cast, however many targets the blast hits; with no slot left, nothing happens.
/// </summary>
[TypeId(Guids.TypeIdSorcerousSurgeAction)]
public class SorcerousSurgeAction : ContextAction
{
    public int SlotLevel;

    // Casts already paid for, keyed by the ability context; entries vanish with the context.
    private static readonly ConditionalWeakTable<object, object> paid = new();

    public override string GetCaption() => $"Sorcerous Surge ({SlotLevel})";

    public override void RunAction()
    {
        var caster = Context?.MaybeCaster;
        var target = Target?.Unit;
        var bloodline = ConduitState.Bloodline(caster);
        if (caster == null || target == null || bloodline == null)
        {
            return;
        }
        object cast = Context.SourceAbilityContext ?? (object)Context;
        if (!paid.TryGetValue(cast, out _))
        {
            var book = ConduitSpellSlots.Of(caster);
            if (book == null || book.GetSpontaneousSlots(SlotLevel) <= 0)
            {
                return;
            }
            book.m_SpontaneousSlots[SlotLevel]--;
            paid.Add(cast, null);
        }

        bool ascendant = ConduitState.IsAscendant(caster);
        var energy = (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), bloodline.Energy);
        var damage = new DamageTypeDescription { Type = DamageType.Energy, Energy = energy }
            .CreateDamage(new DiceFormula(SlotLevel, ascendant ? DiceType.D8 : DiceType.D6), 0);
        damage.IgnoreReduction = ascendant;
        Context.TriggerRule(new RuleDealDamage(caster, target, damage));
    }
}

/// <summary>Whether the caster is a Conduit in Ascendance (the infusions' upgraded effects).</summary>
[TypeId(Guids.TypeIdCasterAscendant)]
public class CasterAscendant : ContextCondition
{
    public override string GetConditionCaption() => "Caster is in Draconic Ascendance";

    public override bool CheckCondition() => ConduitState.IsAscendant(Context?.MaybeCaster);
}

/// <summary>
/// Wyrm's Mantle: the ally gains the caster's current Scales natural armor and resistance to the
/// bloodline energy (10, or 20 and fear immunity during Ascendance) for 1 round per kineticist level.
/// </summary>
[TypeId(Guids.TypeIdWyrmsMantleAction)]
public class WyrmsMantleAction : ContextAction
{
    internal const Kingmaker.UnitLogic.Abilities.AbilitySharedValue NaturalArmorValue = Kingmaker.UnitLogic.Abilities.AbilitySharedValue.StatBonus;

    public override string GetCaption() => "Wyrm's Mantle";

    public override void RunAction()
    {
        var caster = Context?.MaybeCaster;
        var target = Target?.Unit;
        var bloodline = ConduitState.Bloodline(caster);
        if (caster == null || target == null || bloodline == null)
        {
            return;
        }
        var tiers = ConduitState.Tiers(caster);
        bool ascendant = tiers.HasFlag(ConduitTier.Ascendance);
        string guid = ConduitInfusions.MantleBuff(bloodline.Energy, ascendant);
        if (!BlueprintTool.TryGet<BlueprintBuff>(guid, out var buff))
        {
            return;
        }
        Context[NaturalArmorValue] = tiers.HasFlag(ConduitTier.Scales) ? ConduitMath.ScalesNaturalArmor(ConduitState.Burn(caster)) : 0;
        int rounds = Math.Max(1, ConduitState.KineticistLevel(caster));
        target.Buffs.AddBuff(buff, Context, rounds.Rounds().Seconds);
    }
}
