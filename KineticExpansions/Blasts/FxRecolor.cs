using BlueprintCore.Utils;
using BlueprintCore.Utils.Assets;
using Kingmaker.Blueprints;
using Kingmaker.ResourceLinks;
using UnityEngine;

namespace KineticExpansions.Blasts;

/// <summary>
/// Recoloured copies of the game's visual effects. <see cref="Tinted"/> hands out an asset id for a hue-shifted
/// copy of a prefab, registered with BlueprintCore's dynamic prefab links: the game loads it through its
/// normal bundle path (preloads included), and the copy is made and tinted the first time it loads. If the
/// tint fails, the copy keeps the source's colours.
/// </summary>
internal static class FxRecolor
{
    private static readonly HashSet<string> Registered = new();
    private static GameObject holder;

    /// <summary>An asset id for a copy of <paramref name="sourceAssetId"/> with every colour moved to <paramref name="hue"/> (0 to 1).</summary>
    public static string Tinted(string sourceAssetId, float hue)
    {
        string id = DerivedGuids.Of("Fx.Tint", $"{sourceAssetId}:{hue:0.###}");
        if (Registered.Add(id))
        {
            AssetTool.RegisterDynamicPrefabLink(id, sourceAssetId, copy => Prepare(copy, hue, sourceAssetId));
        }
        return id;
    }

    /// <summary>A copy of a projectile blueprint, under <paramref name="newGuid"/>, whose view and cast effect are tinted copies.</summary>
    public static BlueprintProjectile TintedProjectile(string sourceProjectile, string newGuid, float hue)
    {
        var source = BlueprintTool.Get<BlueprintProjectile>(sourceProjectile);
        var copy = BlueprintCopier.Copy(source, $"{source.name}_Tinted", newGuid);
        copy.View = new ProjectileLink { AssetId = Tinted(source.View.AssetId, hue) };
        copy.CastFx = TintedLink(source.CastFx, hue);
        // Hit, miss and the splash left on the ground: the copy gets its own settings, so the source's are untouched.
        if (source.ProjectileHit is { } hit)
        {
            copy.ProjectileHit = new Kingmaker.Visual.HitSystem.ProjectileHitSettings
            {
                FollowTarget = hit.FollowTarget,
                HitFx = TintedLink(hit.HitFx, hue),
                HitSnapFx = TintedLink(hit.HitSnapFx, hue),
                MissFx = TintedLink(hit.MissFx, hue),
                MissDecalFx = TintedLink(hit.MissDecalFx, hue),
            };
        }
        BlueprintCopier.Finish(copy);
        return copy;
    }

    /// <summary>A link to a tinted copy of the linked effect, or the link unchanged when it names none.</summary>
    private static PrefabLink TintedLink(PrefabLink link, float hue) =>
        string.IsNullOrEmpty(link?.AssetId) ? link : new PrefabLink { AssetId = Tinted(link.AssetId, hue) };

    /// <summary>
    /// Keeps the copy out of the scene (under an inactive holder, so instances of it still spawn active) and
    /// tints it.
    /// </summary>
    private static void Prepare(GameObject copy, float hue, string source)
    {
        if (holder == null)
        {
            holder = new GameObject("KineticExpansions.FxRecolor");
            holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(holder);
        }
        copy.transform.SetParent(holder.transform, false);
        try
        {
            Tint(copy, hue);
        }
        catch (Exception e)
        {
            Main.Log.Warning($"FxRecolor: {source} keeps its own colours: {e.Message}");
        }
    }

    private static readonly string[] ColorProperties = { "_Color", "_TintColor", "_MainColor", "_BaseColor", "_EmissionColor", "_RimColor", "_ColorAlpha" };

    private static void Tint(GameObject root, float hue)
    {
        foreach (var particles in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            main.startColor = Shift(main.startColor, hue);
            var overLifetime = particles.colorOverLifetime;
            if (overLifetime.enabled)
            {
                overLifetime.color = Shift(overLifetime.color, hue);
            }
        }
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.materials;
            foreach (var material in materials.Where(m => m != null))
            {
                foreach (var property in ColorProperties.Where(material.HasProperty))
                {
                    material.SetColor(property, Shift(material.GetColor(property), hue));
                }
            }
            renderer.materials = materials;
            if (renderer is LineRenderer line)
            {
                line.colorGradient = Shift(line.colorGradient, hue);
            }
            else if (renderer is TrailRenderer trail)
            {
                trail.colorGradient = Shift(trail.colorGradient, hue);
            }
        }
        foreach (var light in root.GetComponentsInChildren<Light>(true))
        {
            light.color = Shift(light.color, hue);
        }
    }

    /// <summary>The colour with its hue replaced, keeping saturation, brightness and alpha.</summary>
    public static Color Shift(Color color, float hue)
    {
        Color.RGBToHSV(color, out _, out float saturation, out float value);
        var shifted = Color.HSVToRGB(hue, saturation, value, hdr: true);
        shifted.a = color.a;
        return shifted;
    }

    private static Gradient Shift(Gradient gradient, float hue)
    {
        if (gradient == null)
        {
            return null;
        }
        return new Gradient
        {
            mode = gradient.mode,
            alphaKeys = gradient.alphaKeys,
            colorKeys = gradient.colorKeys.Select(k => new GradientColorKey(Shift(k.color, hue), k.time)).ToArray(),
        };
    }

    private static ParticleSystem.MinMaxGradient Shift(ParticleSystem.MinMaxGradient gradient, float hue) =>
        gradient.mode switch
        {
            ParticleSystemGradientMode.Color => new ParticleSystem.MinMaxGradient(Shift(gradient.color, hue)),
            ParticleSystemGradientMode.TwoColors => new ParticleSystem.MinMaxGradient(Shift(gradient.colorMin, hue), Shift(gradient.colorMax, hue)),
            ParticleSystemGradientMode.Gradient => new ParticleSystem.MinMaxGradient(Shift(gradient.gradient, hue)),
            ParticleSystemGradientMode.TwoGradients => new ParticleSystem.MinMaxGradient(Shift(gradient.gradientMin, hue), Shift(gradient.gradientMax, hue)),
            ParticleSystemGradientMode.RandomColor => new ParticleSystem.MinMaxGradient(Shift(gradient.gradient, hue)) { mode = ParticleSystemGradientMode.RandomColor },
            _ => gradient,
        };
}
