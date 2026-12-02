using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using KineticExpansions.Acid;

namespace KineticExpansions.Blasts;

/// <summary>
/// How to build one new blast from a base-game template blast. Text keys are LocalizedStrings.json keys:
/// <c>{Key}.Name</c> and <c>{Key}.Description</c> for the blast, <c>{Key}.Blade.Name</c> for its kinetic blade.
/// </summary>
internal sealed record BlastSpec(
    string Key,
    string TemplateBase,
    string TemplateFeature,
    string BaseGuid,
    string FeatureGuid,
    string BladeFeatureGuid,
    ISet<InfusionKey> Infusions,
    Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> Damage,
    SpellDescriptor Descriptor,
    IReadOnlyDictionary<string, string> Projectiles,
    IReadOnlyDictionary<string, string> Assets,
    string IconSource)
{
    /// <summary>Extra actions run on the target after a hit's damage (riders), on every variant that deals damage.</summary>
    public Func<ActionList> Rider { get; init; }

    /// <summary>Runs on every copied ability and area after its damage is rewritten (for example to change its damage scale).</summary>
    public Action<BlueprintScriptableObject> AfterCopy { get; init; }

    public string NameKey => $"{Key}.Name";
    public string DescriptionKey => $"{Key}.Description";
    public string BladeNameKey => $"{Key}.Blade.Name";
}

/// <summary>Everything built for one blast.</summary>
internal sealed record BuiltBlast(
    BlastSpec Spec,
    BlueprintFeature Feature,
    BlueprintAbility Base,
    BlueprintAbility Plain,
    BlueprintAbility BladeDamage,
    BlueprintBuff BladeBuff,
    BlueprintActivatableAbility BladeToggle,
    BlueprintAbility BladeBurnAbility,
    BlueprintFeature BladeFeature,
    IReadOnlyDictionary<InfusionKey, BlueprintAbility> Variants,
    IReadOnlyList<BlueprintScriptableObject> Areas);

/// <summary>Damage rewrites for <see cref="BlastSpec.Damage"/>: each takes one template damage action.</summary>
internal static class DamageRewrite
{
    /// <summary>Energy <paramref name="from"/> becomes energy <paramref name="to"/>; anything else is unchanged.</summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> Energy(DamageEnergyType from, DamageEnergyType to) =>
        action => new[] { IsEnergy(action, from) ? WithEnergy(action, to) : action };

    /// <summary>
    /// Whole energy <paramref name="from"/> damage splits into two halves, <paramref name="first"/> and
    /// <paramref name="second"/>: an energy composite with two energy types, built from a whole-damage template
    /// such as Blue Flame.
    /// </summary>
    // A template action already halved (Kinetic Ricochet's bounce, Exploding Arrows' splash) stays one action, on
    // the first damage type, as the base game's Magma keeps only its fire half there: two halved actions would add
    // back up to full damage.
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> Split(DamageEnergyType from, DamageEnergyType first, DamageEnergyType second) =>
        action => IsEnergy(action, from)
            ? (action.Half ? new[] { WithEnergy(action, first) } : new[] { Halved(WithEnergy(action, first)), Halved(WithEnergy(action, second)) })
            : new[] { action };

    /// <summary>
    /// Whole energy <paramref name="from"/> damage splits into an energy half (<paramref name="energy"/>) and a
    /// physical half (<paramref name="form"/>), on the same dice and bonus: an energy composite with a physical
    /// half, such as Venom (acid and piercing).
    /// </summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> SplitPhysical(DamageEnergyType from, DamageEnergyType energy, Kingmaker.Enums.Damage.PhysicalDamageForm form) =>
        action => IsEnergy(action, from)
            ? (action.Half ? new[] { WithEnergy(action, energy) } : new[] { Halved(WithEnergy(action, energy)), Halved(WithPhysical(action, form)) })
            : new[] { action };

    /// <summary>A copy of the action dealing physical damage of this form. The original is never changed.</summary>
    public static ContextActionDealDamage WithPhysical(ContextActionDealDamage action, Kingmaker.Enums.Damage.PhysicalDamageForm form)
    {
        var copy = ElementCloner.Clone(action);
        copy.DamageType = new DamageTypeDescription
        {
            Type = DamageType.Physical,
            Common = action.DamageType.Common,
            Physical = new DamageTypeDescription.PhysicalData { Form = form },
        };
        return copy;
    }

    /// <summary>Every physical action becomes this form (for example piercing only); energy actions are unchanged.</summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> PhysicalForm(Kingmaker.Enums.Damage.PhysicalDamageForm form) =>
        action => new[] { action.DamageType?.Type == DamageType.Physical ? WithPhysical(action, form) : action };

    /// <summary>Applies two rewrites in turn.</summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> Then(
        this Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> first,
        Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> second) =>
        action => first(action).SelectMany(second);

    /// <summary>Physical damage becomes energy <paramref name="to"/> (for example a negative-energy half).</summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> PhysicalToEnergy(DamageEnergyType to) =>
        action => new[] { action.DamageType?.Type == DamageType.Physical ? WithEnergy(action, to) : action };

    private static bool IsEnergy(ContextActionDealDamage action, DamageEnergyType energy) =>
        action.DamageType?.Type == DamageType.Energy && action.DamageType.Energy == energy;

    /// <summary>A copy of the action dealing energy damage of this type. The original is never changed.</summary>
    public static ContextActionDealDamage WithEnergy(ContextActionDealDamage action, DamageEnergyType energy)
    {
        var copy = ElementCloner.Clone(action);
        copy.DamageType = new DamageTypeDescription
        {
            Type = DamageType.Energy,
            Energy = energy,
            Common = action.DamageType.Common,
            Physical = action.DamageType.Physical,
        };
        return copy;
    }

    private static ContextActionDealDamage Halved(ContextActionDealDamage action)
    {
        action.Half = true;
        return action;
    }
}
