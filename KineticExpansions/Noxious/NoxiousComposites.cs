using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Enums.Damage;
using KineticExpansions.Acid;
using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>Noxious's composites: Miasma (Noxious + air) and Venom (Noxious + acid).</summary>
internal static class NoxiousComposites
{
    private const string AirBlastProgression = "6f1d86ae43adf1049834457ce5264003";

    public static void Configure()
    {
        // Miasma: Sandstorm's shape, all piercing, poison spreading to nearby enemies; Sandstorm's look tinted.
        FxRecolor.TintedProjectile("b9e055b9f33aafe49807c44855c4f349", Guids.MiasmaProjectile, NoxiousVisuals.Hue); // Kinetic_Sandstorm00_Projectile
        FxRecolor.TintedProjectile("6210012cfb1a268418bf7023abbe2e88", Guids.MiasmaLineProjectile, NoxiousVisuals.Hue); // Kinetic_SandstormLine00_Projectile
        NoxiousVisuals.Projectiles["b9e055b9f33aafe49807c44855c4f349"] = Guids.MiasmaProjectile;
        NoxiousVisuals.Projectiles["6210012cfb1a268418bf7023abbe2e88"] = Guids.MiasmaLineProjectile;
        foreach (var fx in new[] { "459bdba9c7c81db4f89106cd1bc10525", "f8c7b8647aa8d04419cf3b3c44579bc2", "06674da815b825445b2c12ca4e9b1522" }) // Cloud, Wall, blade
        {
            NoxiousVisuals.TintInPlace(fx);
        }
        NoxiousBlasts.Build(NoxiousBlastKey.Miasma, () => new BlastSpec(
            Key: "Miasma",
            TemplateBase: "b93e1f0540a4fa3478a6b47ae3816f32", // SandstormBlastBase
            TemplateFeature: "af70dce0745f91f4b8aa99a98620e45b", // SandstormBlastFeature
            BaseGuid: Guids.MiasmaBlastBase,
            FeatureGuid: Guids.MiasmaBlastFeature,
            BladeFeatureGuid: Guids.MiasmaKineticBladeFeature,
            Infusions: NoxiousInfusionTable.For(NoxiousBlastKey.Miasma),
            Damage: DamageRewrite.PhysicalForm(PhysicalDamageForm.Piercing),
            Descriptor: default,
            Projectiles: NoxiousVisuals.Projectiles,
            Assets: NoxiousVisuals.Assets,
            IconSource: NoxiousBlasts.PoisonSpell) { Rider = NoxiousPoison.MiasmaRider },
            (Guids.NoxiousBlastProgression, AirBlastProgression));

        // Venom: an acid composite, built only when the acid element loaded.
        if (!Main.AcidReady)
        {
            Main.Log.Log("Noxious: no Venom Blast, the acid element didn't load");
            return;
        }
        var venom = NoxiousBlasts.Build(NoxiousBlastKey.Venom, () => new BlastSpec(
            Key: "Venom",
            TemplateBase: "d29186edb20be6449b23660b39435398", // BlueFlameBlastBase
            TemplateFeature: "89dfce413170db049b0386fff333e9e1", // BlueFlameBlastFeature
            BaseGuid: Guids.VenomBlastBase,
            FeatureGuid: Guids.VenomBlastFeature,
            BladeFeatureGuid: Guids.VenomKineticBladeFeature,
            Infusions: NoxiousInfusionTable.For(NoxiousBlastKey.Venom),
            Damage: DamageRewrite.SplitPhysical(DamageEnergyType.Fire, DamageEnergyType.Acid, PhysicalDamageForm.Piercing),
            // Acid, never Poison: poison immunity would then block the blast's damage too.
            Descriptor: SpellDescriptor.Acid,
            Projectiles: AcidVisuals.Projectiles,
            Assets: AcidVisuals.Assets,
            IconSource: NoxiousBlasts.PoisonSpell) { Rider = NoxiousPoison.VenomRider },
            (Guids.NoxiousBlastProgression, Guids.AcidBlastProgression));
        AcidComposites.DropPureFlame(venom);
    }
}
