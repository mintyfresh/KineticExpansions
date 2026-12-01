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

    /// <summary>
    /// Within one blast choice (for example water or cold blast), the options that deal none of the paired
    /// energies, each mapped to the options that do. A Conduit may take a restricted option only once it has
    /// one of those, so its first blast is always the energy blast its dragon matches. If no option deals a
    /// paired energy, nothing is restricted.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> RestrictedOptions(
        IReadOnlyDictionary<string, IReadOnlyCollection<string>> optionEnergies,
        IReadOnlyCollection<string> pairedEnergies)
    {
        bool Paired(IReadOnlyCollection<string> energies) =>
            energies.Any(e => pairedEnergies.Any(p => string.Equals(e, p, StringComparison.OrdinalIgnoreCase)));

        var paired = optionEnergies.Where(o => Paired(o.Value)).Select(o => o.Key).ToList();
        var result = new Dictionary<string, IReadOnlyList<string>>();
        if (paired.Count == 0)
        {
            return result;
        }
        foreach (var option in optionEnergies.Where(o => !Paired(o.Value)))
        {
            result[option.Key] = paired;
        }
        return result;
    }

    /// <summary>Elements that pair with at least one bloodline; only these may be a Conduit's first element.</summary>
    public static IReadOnlyCollection<string> AllowedElements(IReadOnlyDictionary<string, IReadOnlyList<string>> pairings) =>
        pairings.Values.SelectMany(e => e).Distinct().ToList();
}
