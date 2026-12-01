using System.Reflection;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Mechanics.Components;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// After every mod has loaded: lets the Cutthroat qualify for sneak-attack feats and talents, and makes its
/// kineticist level count as rogue level when rogue talents scale.
/// </summary>
internal static class CutthroatRogueCompat
{
    // Selections whose entries may require sneak attack: rogue and slayer talents, feats, mythic options.
    private static readonly string[] Roots =
    {
        GameRefs.RogueTalentSelection,
        "14d9089df87a43b696fa9451ca2f0a12", // ExtraRogueTalentSelection
        "04430ad24988baa4daa0bcd4f1c7d118", // SlayerTalentSelection2
        "43d1b15873e926848be2abf0ea3ad9a8", // SlayerTalentSelection6
        "913b9cf25c9536949b43a2651b7ffb66", // SlayerTalentSelection10
        "247a4068296e8be42890143f451b4b45", // BasicFeatSelection
        "41c8486641f7d6d4283ca9dae4147a9f", // FighterFeatSelection
        "c5158a6622d0b694a99efb1d0025d2c1", // CombatTrick
        "9ee0f6745f555484299b0a1563b99d81", // MythicFeatSelection
        "ba0e5a900b775be4a99702f1ed08914d", // MythicAbilitySelection
    };

    public static void Configure()
    {
        int rewritten = RewriteSneakAttackPrerequisites();
        var (rankConfigs, calculators) = ScaleRogueTalents();
        Main.Log.Log($"Kinetic Cutthroat: {rewritten} sneak attack prerequisites accept the Cutthroat, " +
            $"{rankConfigs} rogue-level rank configs and {calculators} DC calculators count kineticist level");
    }

    /// <summary>"Has the Sneak Attack feature" becomes "Sneak Attack or the Cutthroat flag", keeping its group.</summary>
    private static int RewriteSneakAttackPrerequisites()
    {
        int count = 0;
        var features = new HashSet<BlueprintFeature>();
        foreach (var root in Roots)
        {
            if (BlueprintTool.TryGet<BlueprintFeatureSelection>(root, out var selection))
            {
                CollectSelectionEntries(selection, features);
            }
        }
        foreach (var feature in features)
        {
            var matches = feature.GetComponents<PrerequisiteFeature>()
                .Where(p => p.m_Feature?.deserializedGuid.ToString() == GameRefs.SneakAttack)
                .ToList();
            if (matches.Count == 0)
            {
                continue;
            }
            var configurator = FeatureConfigurator.For(feature)
                .RemoveComponents(c => matches.Contains(c as PrerequisiteFeature));
            foreach (var original in matches)
            {
                configurator.AddPrerequisiteFeaturesFromList(
                    new() { GameRefs.SneakAttack, Guids.CutthroatSneakFlag }, amount: 1,
                    group: original.Group, checkInProgression: original.CheckInProgression, hideInUI: original.HideInUI);
                count++;
            }
            configurator.Configure();
        }
        return count;
    }

    private static void CollectSelectionEntries(BlueprintFeatureSelection selection, HashSet<BlueprintFeature> into)
    {
        foreach (var entry in selection.AllFeatures.Where(f => f != null))
        {
            if (into.Add(entry) && entry is BlueprintFeatureSelection nested)
            {
                CollectSelectionEntries(nested, into);
            }
        }
    }

    /// <summary>
    /// Rogue talents that scale with rogue level: rank configs counting Rogue are recorded for CutthroatRankPatch,
    /// which adds kineticist levels for Cutthroats only, and Rogue-based DC calculators are replaced.
    /// </summary>
    private static (int rankConfigs, int calculators) ScaleRogueTalents()
    {
        var talents = new HashSet<BlueprintFeature>();
        CollectSelectionEntries(BlueprintTool.Get<BlueprintFeatureSelection>(GameRefs.RogueTalentSelection), talents);
        var facts = new HashSet<BlueprintScriptableObject>();
        foreach (var talent in talents)
        {
            Reach(talent, facts, depth: 0);
        }

        int rankConfigs = 0, calculators = 0;
        foreach (var fact in facts)
        {
            // Recorded for CutthroatRankPatch, which adds kineticist levels for Cutthroats only. Configs that
            // exclude classes, already count Kineticist, or are limited to rogue archetypes are left alone.
            foreach (var config in fact.GetComponents<ContextRankConfig>())
            {
                if (CutthroatRankPatch.CountsClassLevels(config.m_BaseValueType)
                    && !config.m_ExceptClasses
                    && (config.m_AdditionalArchetypes == null || config.m_AdditionalArchetypes.Length == 0)
                    && config.m_Class != null
                    && config.m_Class.Any(c => c?.deserializedGuid.ToString() == GameRefs.RogueClass)
                    && !config.m_Class.Any(c => c?.deserializedGuid.ToString() == GameRefs.KineticistClass))
                {
                    CutthroatRankPatch.Add(config);
                    rankConfigs++;
                }
            }
            // On an ability, the game's AbilityData.CalculateParams special-cases this exact calculator type;
            // replacing it there would change the DC for every caster, rogues included. Buffs are safe.
            if (fact is Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)
            {
                continue;
            }
            var components = fact.ComponentsArray;
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is ContextCalculateAbilityParamsBasedOnClass calc
                    && calc.m_CharacterClass?.deserializedGuid.ToString() == GameRefs.RogueClass)
                {
                    var replacement = RogueOrCutthroatParams.From(calc);
                    replacement.name = calc.name;
                    replacement.OwnerBlueprint = calc.OwnerBlueprint;
                    components[i] = replacement;
                    calculators++;
                }
            }
        }
        return (rankConfigs, calculators);
    }

    /// <summary>
    /// The unit facts a talent can put into play: its granted facts and the buffs and abilities its abilities
    /// apply, found through blueprint references in components and action lists. Prerequisites are skipped
    /// so the walk stays inside the talent rather than wandering the feat tree.
    /// </summary>
    private static void Reach(BlueprintScriptableObject blueprint, HashSet<BlueprintScriptableObject> seen, int depth)
    {
        if (blueprint == null || depth > 5 || !seen.Add(blueprint))
        {
            return;
        }
        foreach (var component in blueprint.ComponentsArray.Where(c => c != null && c is not Prerequisite))
        {
            foreach (var referenced in References(component))
            {
                if (referenced is BlueprintUnitFact)
                {
                    Reach(referenced, seen, depth + 1);
                }
            }
        }
        if (blueprint is Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility activatable)
        {
            Reach(activatable.Buff, seen, depth + 1);
        }
    }

    private static IEnumerable<BlueprintScriptableObject> References(object element, int depth = 0)
    {
        if (element == null || depth > 6)
        {
            yield break;
        }
        foreach (var field in element.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            object value = field.GetValue(element);
            switch (value)
            {
                case BlueprintReferenceBase reference:
                    if (reference.GetBlueprint() is BlueprintScriptableObject target)
                    {
                        yield return target;
                    }
                    break;
                case BlueprintReferenceBase[] references:
                    foreach (var r in references)
                    {
                        if (r?.GetBlueprint() is BlueprintScriptableObject t)
                        {
                            yield return t;
                        }
                    }
                    break;
                case ActionList list when list.Actions != null:
                    foreach (var action in list.Actions)
                    {
                        foreach (var nested in References(action, depth + 1))
                        {
                            yield return nested;
                        }
                    }
                    break;
                case GameAction action:
                    foreach (var nested in References(action, depth + 1))
                    {
                        yield return nested;
                    }
                    break;
            }
        }
    }
}
