using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Enums.Damage;
using KineticExpansions.Blasts;

namespace KineticExpansions.Acid;

/// <summary>The acid blasts built so far, by key. A blast that failed to build is absent.</summary>
internal static class AcidBlasts
{
    public static readonly Dictionary<AcidBlastKey, BuiltBlast> Built = new();

    private const string AcidSplashIcon = "0c852a2405dd9f14a8bbcfaf245ff823";

    /// <summary>Builds one blast and records it; a failure is logged and skips only this blast.</summary>
    public static BuiltBlast Build(AcidBlastKey key, Func<BlastSpec> spec)
    {
        try
        {
            var built = BlastCloner.Build(spec());
            Built[key] = built;
            return built;
        }
        catch (Exception e)
        {
            Main.Log.Error($"Acid: no {key}: {e}");
            return null;
        }
    }

    /// <summary>Acid Blast: a simple energy blast, built from Fire Blast.</summary>
    public static BlastSpec AcidBlast() => new(
        Key: "Acid",
        TemplateBase: "83d5873f306ac954cad95b6aeeeb2d8c", // FireBlastBase
        TemplateFeature: "cbc88c4c166a0ce4a95375a0a721bd01", // FireBlastFeature
        BaseGuid: Guids.AcidBlastBase,
        FeatureGuid: Guids.AcidBlastFeature,
        BladeFeatureGuid: Guids.AcidKineticBladeFeature,
        Infusions: AcidInfusionTable.For(AcidBlastKey.Acid),
        Damage: DamageRewrite.Energy(DamageEnergyType.Fire, DamageEnergyType.Acid),
        Descriptor: SpellDescriptor.Acid,
        Projectiles: AcidVisuals.Projectiles,
        Assets: AcidVisuals.Assets,
        IconSource: AcidSplashIcon);
}
