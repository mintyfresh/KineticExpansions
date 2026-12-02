using BlueprintCore.Utils.Types;
using Kingmaker.Blueprints;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using KineticExpansions.Acid;
using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>The Noxious blasts built so far, by key. A blast that failed to build is absent.</summary>
internal static class NoxiousBlasts
{
    public static readonly Dictionary<NoxiousBlastKey, BuiltBlast> Built = new();

    private const string NoxiousIcon = "c8c9eba399152cf4f8aefed810f779e7"; // the Poison spell's icon
    public const string PoisonSpell = "d797007a142a6c0409a74b064065a15e";

    /// <summary>
    /// Builds one blast, adds it to the game's lists and grants it to a kineticist with both of a pair's
    /// facts (composites), all in one error catcher: a failure skips only this blast.
    /// </summary>
    public static BuiltBlast Build(NoxiousBlastKey key, Func<BlastSpec> spec, params (string A, string B)[] grantedBy)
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
            Main.Log.Error($"Noxious: no {key}: {e}");
            return null;
        }
    }

    /// <summary>
    /// Noxious Blast: built from Earth Blast, but piercing only and on the simple energy damage scale (dice plus
    /// half Con, no +1 per die), with the poison rider.
    /// </summary>
    public static BlastSpec NoxiousBlast() => new(
        Key: "Noxious",
        TemplateBase: "e53f34fb268a7964caf1566afb82dadd", // EarthBlastBase
        TemplateFeature: "7f5f82c1108b961459c9884a0fa0f5c4", // EarthBlastFeature
        BaseGuid: Guids.NoxiousBlastBase,
        FeatureGuid: Guids.NoxiousBlastFeature,
        BladeFeatureGuid: Guids.NoxiousKineticBladeFeature,
        Infusions: NoxiousInfusionTable.For(NoxiousBlastKey.Noxious),
        Damage: PiercingAtEnergyScale,
        // No Poison descriptor on the blast: poison immunity would then block its damage, not just the rider.
        Descriptor: default,
        Projectiles: NoxiousVisuals.Projectiles,
        Assets: NoxiousVisuals.Assets,
        IconSource: PoisonSpell)
    {
        Rider = NoxiousPoison.Rider,
        AfterCopy = HalveConBonus,
    };

    /// <summary>Earth's physical damage becomes piercing only, its bonus the energy blasts' (half Con) rank.</summary>
    private static IEnumerable<ContextActionDealDamage> PiercingAtEnergyScale(ContextActionDealDamage action)
    {
        if (action.DamageType?.Type != DamageType.Physical)
        {
            return new[] { action };
        }
        var copy = ElementCloner.Clone(action);
        copy.DamageType = DamageTypes.Physical(form: PhysicalDamageForm.Piercing);
        copy.Value = new ContextDiceValue
        {
            DiceType = action.Value.DiceType,
            DiceCountValue = action.Value.DiceCountValue,
            BonusValue = EnergyBonus(action.Value.BonusValue),
        };
        return new[] { copy };
    }

    // Kinetic Sharpshooter's Exploding Arrows takes its bonus from a property rather than a rank: the physical
    // blasts' (Con, +1 per die) and the energy blasts' (half Con).
    private const string ExplodingArrowsPhysicalBonus = "7ccb3098ddff4d7096cbe4c6bfd1fddc";
    private const string ExplodingArrowsEnergyBonus = "ccca4a8e5d014a7a90e344c2c15b4595";

    /// <summary>The energy blasts' damage bonus in place of a physical blast's.</summary>
    private static ContextValue EnergyBonus(ContextValue physical) =>
        physical?.m_CustomProperty?.deserializedGuid.ToString() == ExplodingArrowsPhysicalBonus
            ? new ContextValue
            {
                ValueType = physical.ValueType,
                m_CustomProperty = BlueprintCore.Utils.BlueprintTool.GetRef<BlueprintUnitPropertyReference>(ExplodingArrowsEnergyBonus),
            }
            : ContextValues.Rank(Kingmaker.Enums.AbilityRankType.DamageBonus);

    /// <summary>The damage bonus rank (Con) is halved, as on energy blasts.</summary>
    private static void HalveConBonus(BlueprintScriptableObject blueprint)
    {
        foreach (var rank in blueprint.GetComponents<ContextRankConfig>().Where(r => r.m_Type == Kingmaker.Enums.AbilityRankType.DamageBonus))
        {
            rank.m_Progression = ContextRankProgression.Div2;
        }
    }
}
