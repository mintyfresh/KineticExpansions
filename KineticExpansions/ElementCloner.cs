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
            element.name = null;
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
}
