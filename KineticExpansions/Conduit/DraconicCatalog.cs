using System.Reflection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;

namespace KineticExpansions.Conduit;

/// <summary>A draconic bloodline found at load time, with what the Conduit needs from it.</summary>
internal sealed record DiscoveredBloodline(string ProgressionGuid, string Energy, bool IsCone, string WingsBuffGuid, BlueprintProgression Progression, BlueprintAbility Breath);

/// <summary>
/// Discovers, from loaded blueprints, which energies each first element's blasts deal, which draconic
/// bloodlines exist, and which kineticist blasts deal each energy. Runs after other mods have added their
/// content, so their elements and bloodlines are supported without code changes.
/// </summary>
internal static class DraconicCatalog
{
    private const string ElementalFocusSelection = "1f3a15a3ae8a5524ab8b97f469bf4e3d";
    private const string SorcererBloodlineSelection = "24bef8d1bee12274686f6da6ccbc8914";
    private const string BurnFeature = "57e3577a0eb53294e9d7cc649d5239a3";

    public static IReadOnlyList<DiscoveredBloodline> Bloodlines { get; private set; } = Array.Empty<DiscoveredBloodline>();
    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> ElementEnergies { get; private set; } = new Dictionary<string, IReadOnlyCollection<string>>();
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> BlastBasesByEnergy { get; private set; } = new Dictionary<string, IReadOnlyList<string>>();

    public static void Discover()
    {
        ElementEnergies = DiscoverElements();
        Bloodlines = DiscoverBloodlines();
        BlastBasesByEnergy = DiscoverBlasts();
        int pairings = DraconicPairing.Compute(ElementEnergies, Bloodlines.ToDictionary(b => b.ProgressionGuid, b => b.Energy)).Count;
        Main.Log.Log($"Conduit discovery: {ElementEnergies.Count} elements, {Bloodlines.Count} bloodlines, {pairings} pairings");
        foreach (var element in ElementEnergies)
        {
            var focus = BlueprintTool.Get<BlueprintFeature>(element.Key);
            Main.Log.Log($"  element {focus?.name}: {string.Join(", ", element.Value)}");
        }
        foreach (var bloodline in Bloodlines)
        {
            Main.Log.Log($"  bloodline {bloodline.Progression.name}: {bloodline.Energy}, {(bloodline.IsCone ? "cone" : "line")}, wings {bloodline.WingsBuffGuid ?? "none"}");
        }
    }

    /// <summary>The blast choices a first-element focus offers at 1st level (for example water or cold blast).</summary>
    public static IEnumerable<BlueprintFeatureSelection> FirstLevelSelections(string focusGuid)
    {
        var focus = BlueprintTool.Get<BlueprintProgression>(focusGuid);
        return focus.LevelEntries.Where(e => e.Level == 1).SelectMany(e => e.Features).OfType<BlueprintFeatureSelection>();
    }

    /// <summary>Energies dealt by the kineticist blasts a feature grants.</summary>
    public static IReadOnlyCollection<string> EnergiesGrantedBy(BlueprintScriptableObject feature) =>
        Abilities(feature, new HashSet<BlueprintScriptableObject>()).SelectMany(EnergiesDealt).Distinct().ToList();

    /// <summary>First-element focus GUID → energies its level-1 energy blasts deal.</summary>
    private static Dictionary<string, IReadOnlyCollection<string>> DiscoverElements()
    {
        var result = new Dictionary<string, IReadOnlyCollection<string>>();
        var selection = BlueprintTool.Get<BlueprintFeatureSelection>(ElementalFocusSelection);
        foreach (var focus in selection.AllFeatures.OfType<BlueprintProgression>())
        {
            var energies = new HashSet<string>();
            var visited = new HashSet<BlueprintScriptableObject>();
            foreach (var entry in focus.LevelEntries.Where(e => e.Level == 1))
            {
                foreach (var feature in entry.Features)
                {
                    foreach (var ability in Abilities(feature, visited))
                    {
                        energies.UnionWith(EnergiesDealt(ability));
                    }
                }
            }
            result[focus.AssetGuid.ToString()] = energies;
        }
        return result;
    }

    private static List<DiscoveredBloodline> DiscoverBloodlines()
    {
        var result = new List<DiscoveredBloodline>();
        var selection = BlueprintTool.Get<BlueprintFeatureSelection>(SorcererBloodlineSelection);
        foreach (var progression in selection.AllFeatures.OfType<BlueprintProgression>())
        {
            var facts = Facts(progression, new HashSet<BlueprintScriptableObject>()).ToList();
            var arcana = facts.Select(f => f.GetComponent<DraconicBloodlineArcana>()).FirstOrDefault(a => a != null);
            if (arcana == null)
            {
                continue;
            }
            string energy = EnergyOf(arcana.SpellDescriptor.Value);
            if (energy == null)
            {
                Main.Log.Log($"Conduit discovery: skipping {progression.name}, unknown arcana energy {arcana.SpellDescriptor.Value}");
                continue;
            }
            var abilities = facts.OfType<BlueprintAbility>().ToList();
            var breath = abilities.FirstOrDefault(a => a.name.Contains("Breath")) ?? abilities.FirstOrDefault(a => a.GetComponent<AbilityDeliverProjectile>() != null);
            bool isCone = breath?.GetComponent<AbilityDeliverProjectile>()?.Type != AbilityProjectileType.Line;
            var wings = facts.OfType<BlueprintActivatableAbility>().FirstOrDefault(a => a.Group == ActivatableAbilityGroup.Wings);
            result.Add(new DiscoveredBloodline(progression.AssetGuid.ToString(), energy, isCone, wings?.Buff?.AssetGuid.ToString(), progression, breath));
        }
        return result;
    }

    /// <summary>Energy → kineticist blast bases (from the burn feature's blast list) whose variants deal it.</summary>
    private static Dictionary<string, IReadOnlyList<string>> DiscoverBlasts()
    {
        var byEnergy = new Dictionary<string, List<string>>();
        var part = BlueprintTool.Get<BlueprintFeature>(BurnFeature).GetComponent<AddKineticistPart>();
        foreach (var blastBase in part.Blasts.Where(b => b != null))
        {
            var energies = new HashSet<string>();
            var variants = blastBase.GetComponent<AbilityVariants>()?.Variants ?? Enumerable.Empty<BlueprintAbility>();
            foreach (var variant in variants.Prepend(blastBase).Where(v => v != null))
            {
                energies.UnionWith(EnergiesDealt(variant));
            }
            foreach (var energy in energies)
            {
                if (!byEnergy.TryGetValue(energy, out var list))
                {
                    byEnergy[energy] = list = new List<string>();
                }
                list.Add(blastBase.AssetGuid.ToString());
            }
        }
        return byEnergy.ToDictionary(e => e.Key, e => (IReadOnlyList<string>)e.Value);
    }

    private static string EnergyOf(SpellDescriptor descriptor)
    {
        if (descriptor.HasFlag(SpellDescriptor.Fire)) return nameof(DamageEnergyType.Fire);
        if (descriptor.HasFlag(SpellDescriptor.Cold)) return nameof(DamageEnergyType.Cold);
        if (descriptor.HasFlag(SpellDescriptor.Electricity)) return nameof(DamageEnergyType.Electricity);
        if (descriptor.HasFlag(SpellDescriptor.Acid)) return nameof(DamageEnergyType.Acid);
        return null;
    }

    /// <summary>Every unit fact reachable from a feature: progressions, selections and AddFacts, recursively.</summary>
    private static IEnumerable<BlueprintUnitFact> Facts(BlueprintScriptableObject root, HashSet<BlueprintScriptableObject> visited)
    {
        if (root == null || !visited.Add(root))
        {
            yield break;
        }
        if (root is BlueprintUnitFact fact)
        {
            yield return fact;
        }
        IEnumerable<BlueprintScriptableObject> children = Enumerable.Empty<BlueprintScriptableObject>();
        if (root is BlueprintProgression progression)
        {
            children = children.Concat(progression.LevelEntries.SelectMany(e => e.Features));
        }
        if (root is BlueprintFeatureSelection selection)
        {
            children = children.Concat(selection.AllFeatures);
        }
        children = children.Concat(root.GetComponents<AddFacts>().SelectMany(a => a.Facts));
        children = children.Concat(root.GetComponents<AddFeatureIfHasFact>().Select(a => (BlueprintScriptableObject)a.Feature));
        children = children.Concat(root.GetComponents<AbilityVariants>().SelectMany(a => a.Variants));
        foreach (var child in children)
        {
            foreach (var found in Facts(child, visited))
            {
                yield return found;
            }
        }
    }

    private static IEnumerable<BlueprintAbility> Abilities(BlueprintScriptableObject root, HashSet<BlueprintScriptableObject> visited) =>
        Facts(root, visited).OfType<BlueprintAbility>().Where(a => a.GetComponent<AbilityKineticist>() != null);

    /// <summary>Energy types of every energy-damage action in an ability's effects.</summary>
    internal static IEnumerable<string> EnergiesDealt(BlueprintAbility ability)
    {
        var run = ability.GetComponent<AbilityEffectRunAction>();
        return run == null
            ? Enumerable.Empty<string>()
            : DamageActions(run.Actions).Where(d => d.DamageType.Type == DamageType.Energy).Select(d => d.DamageType.Energy.ToString()).Distinct();
    }

    /// <summary>All damage actions in an action list, through nested lists (conditionals, saves) at any depth.</summary>
    internal static IEnumerable<ContextActionDealDamage> DamageActions(ActionList list)
    {
        if (list?.Actions == null)
        {
            yield break;
        }
        foreach (var action in list.Actions.Where(a => a != null))
        {
            if (action is ContextActionDealDamage damage)
            {
                yield return damage;
            }
            foreach (var field in action.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (field.FieldType == typeof(ActionList))
                {
                    foreach (var nested in DamageActions((ActionList)field.GetValue(action)))
                    {
                        yield return nested;
                    }
                }
            }
        }
    }
}
