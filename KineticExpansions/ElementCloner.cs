using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.ElementsSystem;

namespace KineticExpansions;

/// <summary>
/// Deep copies of blueprint components and their action and condition trees, so a copied component can be
/// changed without touching the original blueprint's (game elements belong to the blueprint holding them).
/// Blueprint references and plain data are shared; elements, action lists and condition checkers are copied.
/// </summary>
internal static class ElementCloner
{
    private static readonly MethodInfo memberwiseClone =
        typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

    public static T Clone<T>(T source) where T : class
    {
        if (source == null)
        {
            return null;
        }
        var copy = (T)memberwiseClone.Invoke(source, null);
        if (copy is BlueprintComponent component)
        {
            component.name = null;
        }
        if (copy is Element element)
        {
            // A fresh name in the game's own form ("$Type$guid", as Element.CreateInstance makes): error reports
            // read it through Element.AssetGuidShort, which throws on null. The owner is set by Adopt.
            element.name = "$" + element.GetType().Name + "$" + Guid.NewGuid();
            element.Owner = null;
        }
        // Every field, base classes' private ones included: a field only reachable through a base class would
        // otherwise stay shared with the original.
        for (var type = copy.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (field.IsInitOnly || field.IsLiteral)
                {
                    continue;
                }
                var value = field.GetValue(copy);
                var cloned = CloneValue(value);
                if (!ReferenceEquals(cloned, value))
                {
                    field.SetValue(copy, cloned);
                }
            }
        }
        return copy;
    }

    /// <summary>
    /// A copy of a field value when it holds actions or conditions (an element, action list, condition checker,
    /// or an array or list of them), so the copy never shares them with the original; anything else as is.
    /// </summary>
    public static object CloneValue(object value)
    {
        switch (value)
        {
            case ActionList list:
                return new ActionList { Actions = list.Actions?.Select(Clone).ToArray() };
            case ConditionsChecker checker:
                return new ConditionsChecker { Operation = checker.Operation, Conditions = checker.Conditions?.Select(Clone).ToArray() };
            case Element element:
                return Clone(element);
            case Array array when HoldsElements(array.GetType().GetElementType()):
                var arrayCopy = (Array)array.Clone();
                for (int i = 0; i < arrayCopy.Length; i++)
                {
                    arrayCopy.SetValue(CloneValue(arrayCopy.GetValue(i)), i);
                }
                return arrayCopy;
            case System.Collections.IList list when list.GetType().IsGenericType && HoldsElements(list.GetType().GetGenericArguments()[0]):
                var listCopy = (System.Collections.IList)Activator.CreateInstance(list.GetType());
                foreach (var item in list)
                {
                    listCopy.Add(CloneValue(item));
                }
                return listCopy;
            default:
                return value;
        }
    }

    private static bool HoldsElements(Type type) =>
        typeof(Element).IsAssignableFrom(type) || type == typeof(ActionList) || type == typeof(ConditionsChecker);

    /// <summary>
    /// True if the element can be changed on behalf of <paramref name="blueprint"/>: it belongs to no blueprint
    /// yet (a fresh copy) or already to this one. An element owned by another blueprint is that blueprint's.
    /// </summary>
    public static bool IsOwnedBy(Element element, SimpleBlueprint blueprint) =>
        element.Owner == null || element.Owner == blueprint;

    /// <summary>
    /// Points every action and condition in the blueprint's components at it as their owner, so the game's
    /// error reports name this blueprint rather than the one a clone was copied from. Call after Configure.
    /// </summary>
    public static void Adopt(BlueprintScriptableObject blueprint)
    {
        foreach (var component in blueprint.ComponentsArray.Where(c => c != null))
        {
            AdoptFields(component, blueprint, depth: 0);
        }
    }

    private static void AdoptFields(object holder, BlueprintScriptableObject owner, int depth)
    {
        if (depth > 16)
        {
            return;
        }
        for (var type = holder.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                AdoptValue(field.GetValue(holder), owner, depth);
            }
        }
    }

    private static void AdoptValue(object value, BlueprintScriptableObject owner, int depth)
    {
        switch (value)
        {
            case ActionList list when list.Actions != null:
                foreach (var action in list.Actions.Where(a => a != null))
                {
                    AdoptElement(action, owner, depth);
                }
                break;
            case ConditionsChecker checker when checker.Conditions != null:
                foreach (var condition in checker.Conditions.Where(c => c != null))
                {
                    AdoptElement(condition, owner, depth);
                }
                break;
            case Element nested:
                AdoptElement(nested, owner, depth);
                break;
            case System.Collections.IEnumerable items when value is Array || value is System.Collections.IList:
                if (value.GetType().IsArray ? HoldsElements(value.GetType().GetElementType())
                    : value.GetType().IsGenericType && HoldsElements(value.GetType().GetGenericArguments()[0]))
                {
                    foreach (var item in items)
                    {
                        AdoptValue(item, owner, depth);
                    }
                }
                break;
        }
    }

    private static void AdoptElement(Element element, BlueprintScriptableObject owner, int depth)
    {
        // Another blueprint's element is never taken over: it is still shared with that blueprint.
        if (!IsOwnedBy(element, owner))
        {
            Main.Log.Warning($"ElementCloner: {owner.name} reaches {element.GetType().Name} owned by {element.Owner.name}; left alone");
            return;
        }
        element.Owner = owner;
        AdoptFields(element, owner, depth + 1);
    }
}
