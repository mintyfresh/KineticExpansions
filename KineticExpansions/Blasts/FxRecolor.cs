using System.Reflection;
using BlueprintCore.Utils;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.ResourceLinks;
using Kingmaker.View;
using UnityEngine;

namespace KineticExpansions.Blasts;

/// <summary>
/// Recoloured copies of the game's visual effects. <see cref="Tinted"/> hands out an asset id for a hue-shifted
/// copy of a prefab; the copy is made the first time the game loads that id (through the resource loader patch
/// below), so it doesn't matter when asset bundles become available. If a copy can't be made, the id loads the
/// fallback asset instead, so the game never shows a missing effect.
/// </summary>
internal static class FxRecolor
{
    private sealed record Recipe(string Source, float Hue, string Fallback);

    private static readonly Dictionary<string, Recipe> Recipes = new();
    private static GameObject holder;

    /// <summary>An asset id for a copy of <paramref name="sourceAssetId"/> with every colour moved to <paramref name="hue"/> (0 to 1).</summary>
    public static string Tinted(string sourceAssetId, float hue, string fallbackAssetId)
    {
        string id = DerivedGuids.Of("Fx.Tint", $"{sourceAssetId}:{hue:0.###}");
        Recipes[id] = new Recipe(sourceAssetId, hue, fallbackAssetId ?? sourceAssetId);
        return id;
    }

    /// <summary>
    /// A copy of a projectile blueprint, under <paramref name="newGuid"/>, whose view and hit effects are tinted
    /// copies. Falls back per effect to <paramref name="fallbackProjectile"/>'s view if a copy fails.
    /// </summary>
    public static BlueprintProjectile TintedProjectile(string sourceProjectile, string newGuid, float hue, string fallbackProjectile)
    {
        var source = BlueprintTool.Get<BlueprintProjectile>(sourceProjectile);
        var fallback = BlueprintTool.Get<BlueprintProjectile>(fallbackProjectile);
        var copy = BlueprintCopier.Copy(source, $"{source.name}_Tinted", newGuid);
        copy.View = new ProjectileLink { AssetId = Tinted(source.View?.AssetId, hue, fallback.View?.AssetId) };
        if (!string.IsNullOrEmpty(source.CastFx?.AssetId))
        {
            copy.CastFx = new PrefabLink { AssetId = Tinted(source.CastFx.AssetId, hue, null) };
        }
        BlueprintCopier.Finish(copy);
        return copy;
    }

    [HarmonyPatch]
    internal static class LoadResourcePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var load = AccessTools.Method(typeof(ResourcesLibrary), nameof(ResourcesLibrary.LoadResource));
            yield return load.MakeGenericMethod(typeof(GameObject));
            yield return load.MakeGenericMethod(typeof(ProjectileView));
        }

        /// <summary>Loads a tinted copy in place of the game's loader for the ids <see cref="Tinted"/> handed out.</summary>
        [HarmonyPrefix]
        private static bool Prefix(string assetId, ResourcesLibrary.LoadedResource loaded, MethodBase __originalMethod)
        {
            if (assetId == null || !Recipes.TryGetValue(assetId, out var recipe))
            {
                return true;
            }
            var type = __originalMethod.GetGenericArguments()[0];
            loaded.AssetId = assetId;
            loaded.HandleCounter++;
            try
            {
                var source = Load(__originalMethod, recipe.Source);
                var gameObject = (source as Component)?.gameObject ?? source as GameObject;
                if (gameObject == null)
                {
                    throw new InvalidOperationException($"source {recipe.Source} didn't load");
                }
                var copy = Copy(gameObject, recipe.Hue);
                loaded.Resource = type == typeof(GameObject) ? copy : copy.GetComponent(type);
            }
            catch (Exception e)
            {
                Main.Log.Warning($"FxRecolor: using {recipe.Fallback} for {assetId}: {e.Message}");
                loaded.Resource = Load(__originalMethod, recipe.Fallback);
            }
            return false;
        }

        private static UnityEngine.Object Load(MethodBase loader, string assetId)
        {
            var result = new ResourcesLibrary.LoadedResource();
            loader.Invoke(null, new object[] { assetId, result });
            return result.Resource;
        }
    }

    /// <summary>
    /// A copy of the prefab kept under an inactive holder, so it stays out of the scene but instantiates active.
    /// </summary>
    private static GameObject Copy(GameObject source, float hue)
    {
        if (holder == null)
        {
            holder = new GameObject("KineticExpansions.FxRecolor");
            holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(holder);
        }
        var copy = UnityEngine.Object.Instantiate(source, holder.transform);
        copy.name = source.name + "_Tinted";
        Tint(copy, hue);
        return copy;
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
