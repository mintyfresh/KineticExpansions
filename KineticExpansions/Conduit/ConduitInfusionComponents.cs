using System.Runtime.CompilerServices;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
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
/// Sorcerous Surge, on the toggle's buff: when one of the listed blasts deals damage, spends one Conduit slot
/// of the toggle's level for that cast, then adds 1d6 bloodline energy damage per slot level to each target
/// it hits (1d8 that ignores energy resistance, not immunity, during Ascendance). It watches the blast's own
/// damage rule, so the slot is paid once per cast however many targets are hit; with no slot left, nothing
/// is added. Its own damage runs under the buff's context, which has no source ability, so it can't retrigger.
/// </summary>
[TypeId(Guids.TypeIdSorcerousSurgeAction)]
public class SorcerousSurgeTrigger : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleDealDamage>
{
    public int SlotLevel;
    public BlueprintAbilityReference[] m_Blasts = Array.Empty<BlueprintAbilityReference>();

    // Per cast (ability context): the targets already surged. Entries vanish with the context.
    private static readonly ConditionalWeakTable<object, HashSet<UnitEntityData>> surged = new();

    public void OnEventAboutToTrigger(RuleDealDamage evt)
    {
    }

    public void OnEventDidTrigger(RuleDealDamage evt)
    {
        var cast = evt.Reason?.Context?.SourceAbilityContext;
        var target = evt.Target;
        var bloodline = ConduitState.Bloodline(Owner);
        if (cast == null || target == null || bloodline == null || !IsListedBlast(cast.AbilityBlueprint))
        {
            return;
        }
        if (!surged.TryGetValue(cast, out var targets))
        {
            var book = ConduitSpellSlots.Of(Owner);
            if (book == null || book.GetSpontaneousSlots(SlotLevel) <= 0)
            {
                return;
            }
            book.m_SpontaneousSlots[SlotLevel]--;
            targets = new HashSet<UnitEntityData>();
            surged.Add(cast, targets);
        }
        if (!targets.Add(target))
        {
            return;
        }

        bool ascendant = ConduitState.IsAscendant(Owner);
        var energy = (DamageEnergyType)Enum.Parse(typeof(DamageEnergyType), bloodline.Energy);
        var damage = new DamageTypeDescription { Type = DamageType.Energy, Energy = energy }
            .CreateDamage(new DiceFormula(SlotLevel, ascendant ? DiceType.D8 : DiceType.D6), 0);
        damage.IgnoreReduction = ascendant;
        Context.TriggerRule(new RuleDealDamage(Owner, target, damage));
    }

    private bool IsListedBlast(BlueprintAbility ability) =>
        ability != null && m_Blasts.Any(b => b.Is(ability) || (ability.Parent != null && b.Is(ability.Parent)));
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
