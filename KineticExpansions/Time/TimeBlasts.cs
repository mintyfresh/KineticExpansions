using BlueprintCore.Utils.Types;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using KineticExpansions.Acid;
using KineticExpansions.Blasts;

namespace KineticExpansions.Time;

/// <summary>The Time blasts built so far, by key. A blast that failed to build is absent.</summary>
internal static class TimeBlasts
{
    public static readonly Dictionary<TimeBlastKey, BuiltBlast> Built = new();

    /// <summary>The Time icon source (the Haste spell).</summary>
    public const string TimeIcon = "486eaff58293f6441a5c2759c4872f98";

    /// <summary>Builds, wires and registers one blast in its own error catcher, as acid's and Noxious's.</summary>
    public static BuiltBlast Build(TimeBlastKey key, Func<BlastSpec> spec, params (string A, string B)[] grantedBy)
    {
        try
        {
            var built = BlastCloner.Build(spec());
            foreach (var (a, b) in grantedBy)
            {
                AcidComposites.AddCompositeConditional(built.Feature.AssetGuid.ToString(), a, b);
            }
            BlastIntegration.Register(built);
            Built[key] = built;
            return built;
        }
        catch (Exception e)
        {
            Main.Log.Error($"Time: no {key}: {e}");
            return null;
        }
    }

    /// <summary>Temporal Blast: Fire Blast's shape, untyped (direct) damage, dice only, Will or slowed.</summary>
    public static BlastSpec TemporalBlast() => new(
        Key: "Temporal",
        TemplateBase: "83d5873f306ac954cad95b6aeeeb2d8c", // FireBlastBase
        TemplateFeature: "cbc88c4c166a0ce4a95375a0a721bd01", // FireBlastFeature
        BaseGuid: Guids.TemporalBlastBase,
        FeatureGuid: Guids.TemporalBlastFeature,
        BladeFeatureGuid: Guids.TemporalKineticBladeFeature,
        Infusions: TimeInfusionTable.For(TimeBlastKey.Temporal),
        Damage: EnergyToDirect(DamageEnergyType.Fire),
        Descriptor: default,
        Projectiles: TimeVisuals.Projectiles,
        Assets: TimeVisuals.Assets,
        IconSource: TimeIcon) { Rider = TimeRiders.Slow };

    /// <summary>Energy <paramref name="from"/> becomes untyped (direct) damage with no bonus: dice only.</summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> EnergyToDirect(DamageEnergyType from) =>
        action => new[] { IsEnergy(action, from) ? Direct(action) : action };

    /// <summary>Energy <paramref name="from"/> splits into an energy half (keeping its bonus) and a direct half (dice only).</summary>
    public static Func<ContextActionDealDamage, IEnumerable<ContextActionDealDamage>> SplitDirect(DamageEnergyType from, DamageEnergyType energy) =>
        action => IsEnergy(action, from)
            ? (action.Half ? new[] { DamageRewrite.WithEnergy(action, energy) } : new[] { Halved(DamageRewrite.WithEnergy(action, energy)), Halved(Direct(action)) })
            : new[] { action };

    private static bool IsEnergy(ContextActionDealDamage action, DamageEnergyType energy) =>
        action.DamageType?.Type == DamageType.Energy && action.DamageType.Energy == energy;

    /// <summary>A copy of the action dealing direct (untyped) damage on its dice alone. The original is never changed.</summary>
    public static ContextActionDealDamage Direct(ContextActionDealDamage action)
    {
        var copy = ElementCloner.Clone(action);
        copy.DamageType = new DamageTypeDescription { Type = DamageType.Direct, Common = action.DamageType.Common };
        copy.Value = new ContextDiceValue
        {
            DiceType = action.Value.DiceType,
            DiceCountValue = action.Value.DiceCountValue,
            BonusValue = ContextValues.Constant(0),
        };
        return copy;
    }

    private static ContextActionDealDamage Halved(ContextActionDealDamage action)
    {
        action.Half = true;
        return action;
    }
}
