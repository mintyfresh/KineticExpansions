using System.Reflection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.ElementsSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.Utility;

namespace KineticExpansions.Blasts;

/// <summary>
/// Copies a game blueprint of any type under a new GUID, and repoints the references inside a copy. Used to
/// build a new element's blasts from a base-game element's blueprints.
/// </summary>
internal static class BlueprintCopier
{
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Every copy made so far, for passes over the mod's own blueprints.</summary>
    public static readonly List<BlueprintScriptableObject> Created = new();

    /// <summary>
    /// A new blueprint with the source's data and deep-copied components (each kept by <paramref name="keep"/>).
    /// Runtime caches are not copied, so the copy computes its own. Call <see cref="Finish"/> once it is edited.
    /// </summary>
    public static T Copy<T>(T source, string name, string guid, Func<BlueprintComponent, bool> keep = null)
        where T : BlueprintScriptableObject
    {
        var assetGuid = BlueprintGuid.Parse(guid);
        if (ResourcesLibrary.TryGetBlueprint(assetGuid) is { } existing)
        {
            throw new InvalidOperationException($"{name}: GUID {guid} already used by {existing.name}");
        }
        var copy = (T)Activator.CreateInstance(source.GetType());
        for (var type = source.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(Instance | BindingFlags.DeclaredOnly))
            {
                if (!IsCopied(field))
                {
                    continue;
                }
                // Actions and conditions held by the blueprint itself (not only by its components) are copied.
                var value = ElementCloner.CloneValue(field.GetValue(source));
                if (field.Name == "IsPrerequisiteFor")
                {
                    // What the source is a prerequisite for (fire's talents, say) isn't true of the copy.
                    // PrerequisiteLinks fills in the copy's own.
                    value = Activator.CreateInstance(field.FieldType);
                }
                else if (value is System.Collections.IList list && !field.FieldType.IsArray)
                {
                    // A list is never shared with the source, so changing the copy's can't change the game's.
                    var own = (System.Collections.IList)Activator.CreateInstance(field.FieldType);
                    foreach (var item in list)
                    {
                        own.Add(item);
                    }
                    value = own;
                }
                field.SetValue(copy, value);
            }
        }
        copy.name = name;
        copy.AssetGuid = assetGuid;
        copy.SetComponents(source.ComponentsArray
            .Where(c => c != null && (keep == null || keep(c)))
            .Select(c => ElementCloner.Clone(c))
            .ToArray());
        ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(assetGuid, copy);
        Created.Add(copy);
        return copy;
    }

    /// <summary>Points the copy's components at it and its actions and conditions at it as their owner.</summary>
    public static void Finish(BlueprintScriptableObject copy)
    {
        copy.OnEnable();
        ElementCloner.Adopt(copy);
    }

    private static bool IsCopied(FieldInfo field) =>
        !field.IsNotSerialized
        && field.Name is not ("name" or "AssetGuid" or "Components" or "m_AllElements")
        && !field.Name.StartsWith("m_Cached", StringComparison.Ordinal)
        && !field.Name.EndsWith("Cache", StringComparison.Ordinal)
        && !(field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(Cacheable<>));

    /// <summary>
    /// Replaces every blueprint reference to a key of <paramref name="blueprints"/>, and every resource link to a
    /// key of <paramref name="assets"/>, in the blueprint's own fields, its components and their actions and
    /// conditions. Only objects the copy owns are changed: replaced references and links are new objects, so
    /// data still shared with the source is never touched.
    /// </summary>
    public static void Repoint(BlueprintScriptableObject copy, IReadOnlyDictionary<string, string> blueprints,
        IReadOnlyDictionary<string, string> assets)
    {
        RepointFields(copy, blueprints, assets, 0, copy);
        foreach (var component in copy.ComponentsArray.Where(c => c != null))
        {
            RepointFields(component, blueprints, assets, 0, copy);
        }
    }

    /// <summary>
    /// As <see cref="Repoint"/>, for a single component or action the caller has already copied (for example
    /// with <see cref="ElementCloner.Clone{T}"/>).
    /// </summary>
    public static void RepointCopy(object copy, IReadOnlyDictionary<string, string> blueprints) =>
        RepointFields(copy, blueprints, new Dictionary<string, string>(), 0, null);

    private static void RepointFields(object owner, IReadOnlyDictionary<string, string> blueprints,
        IReadOnlyDictionary<string, string> assets, int depth, SimpleBlueprint blueprint)
    {
        if (depth > 24)
        {
            return;
        }
        for (var type = owner.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(Instance | BindingFlags.DeclaredOnly))
            {
                if (field.IsInitOnly || field.IsLiteral)
                {
                    continue;
                }
                var value = field.GetValue(owner);
                var replaced = Replace(value, blueprints, assets, depth, blueprint);
                if (!ReferenceEquals(replaced, value))
                {
                    field.SetValue(owner, replaced);
                }
            }
        }
    }

    /// <summary>The value with its references replaced: a new object when anything changed, else the same one.</summary>
    private static object Replace(object value, IReadOnlyDictionary<string, string> blueprints,
        IReadOnlyDictionary<string, string> assets, int depth, SimpleBlueprint blueprint)
    {
        switch (value)
        {
            case BlueprintReferenceBase reference:
                return blueprints.TryGetValue(reference.deserializedGuid.ToString(), out var guid)
                    ? Reference(reference.GetType(), guid)
                    : value;
            case WeakResourceLink link when link.AssetId != null && assets.TryGetValue(link.AssetId, out var asset):
                var newLink = (WeakResourceLink)Activator.CreateInstance(link.GetType());
                newLink.AssetId = asset;
                return newLink;
            case Array array when !array.GetType().GetElementType().IsPrimitive:
                Array copy = null;
                for (int i = 0; i < array.Length; i++)
                {
                    var item = array.GetValue(i);
                    var replaced = Replace(item, blueprints, assets, depth, blueprint);
                    if (!ReferenceEquals(replaced, item))
                    {
                        copy ??= (Array)array.Clone();
                        copy.SetValue(replaced, i);
                    }
                }
                return copy ?? array;
            // Actions and conditions are changed in place, but only ones this copy owns (fresh clones, or
            // already adopted by it): an element owned by another blueprint is still shared with it.
            case Element element:
                if (ElementCloner.IsOwnedBy(element, blueprint))
                {
                    RepointFields(element, blueprints, assets, depth + 1, blueprint);
                }
                return value;
            case ActionList or ConditionsChecker:
                RepointFields(value, blueprints, assets, depth + 1, blueprint);
                return value;
            default:
                return value;
        }
    }

    /// <summary>A new reference of the given reference type to the blueprint with this GUID.</summary>
    public static BlueprintReferenceBase Reference(Type referenceType, string guid)
    {
        var reference = (BlueprintReferenceBase)Activator.CreateInstance(referenceType);
        reference.deserializedGuid = BlueprintGuid.Parse(guid);
        return reference;
    }
}
