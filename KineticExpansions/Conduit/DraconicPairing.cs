using System;
using System.Collections.Generic;
using System.Linq;

namespace KineticExpansions.Conduit;

/// <summary>
/// Which dragon colours a Conduit may pair with which first elements: a colour's energy must be one of the
/// energies the element's energy blasts deal. Works on plain ids so it is testable and mod-agnostic.
/// </summary>
internal static class DraconicPairing
{
    /// <summary>Bloodline id → element ids it pairs with. Bloodlines with no matching element are left out.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Compute(
        IReadOnlyDictionary<string, IReadOnlyCollection<string>> elementEnergies,
        IReadOnlyDictionary<string, string> bloodlineEnergy)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var bloodline in bloodlineEnergy)
        {
            var elements = elementEnergies
                .Where(e => e.Value.Any(energy => string.Equals(energy, bloodline.Value, StringComparison.OrdinalIgnoreCase)))
                .Select(e => e.Key)
                .ToList();
            if (elements.Count > 0)
            {
                result[bloodline.Key] = elements;
            }
        }
        return result;
    }

    /// <summary>Elements that pair with at least one bloodline; only these may be a Conduit's first element.</summary>
    public static IReadOnlyCollection<string> AllowedElements(IReadOnlyDictionary<string, IReadOnlyList<string>> pairings) =>
        pairings.Values.SelectMany(e => e).Distinct().ToList();
}
