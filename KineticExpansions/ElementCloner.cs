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
        foreach (var field in copy.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            object value = field.GetValue(copy);
            switch (value)
            {
                case ActionList list:
                    field.SetValue(copy, new ActionList { Actions = list.Actions?.Select(Clone).ToArray() });
                    break;
                case ConditionsChecker checker:
                    field.SetValue(copy, new ConditionsChecker
                    {
                        Operation = checker.Operation,
                        Conditions = checker.Conditions?.Select(Clone).ToArray(),
                    });
                    break;
                case Element nested:
                    field.SetValue(copy, Clone(nested));
                    break;
            }
        }
        return copy;
    }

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
        foreach (var field in holder.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            switch (field.GetValue(holder))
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
            }
        }
    }

    private static void AdoptElement(Element element, BlueprintScriptableObject owner, int depth)
    {
        element.Owner = owner;
        AdoptFields(element, owner, depth + 1);
    }
}
