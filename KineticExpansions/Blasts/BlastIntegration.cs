using System.Reflection;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Mechanics.Components;
using KineticExpansions.Acid;

namespace KineticExpansions.Blasts;

/// <summary>
/// Adds a built blast to every base-game list that names blasts, and an element's focus to the lists that name
/// foci. Lists are only appended to, and an entry already present is never added twice.
/// </summary>
internal static class BlastIntegration
{
    private static readonly string[] BurnFeatures =
    {
        "57e3577a0eb53294e9d7cc649d5239a3", // BurnFeature
        "a3051f965d971ed44b9c6c63bf240b79", // OverwhelmingSoulBurnFeature
        "2fa48527ba627254ba9bf4556330a4d4", // PsychokineticistBurnFeature
        "42c5a9a8661db2f47aedf87fb8b27aaf", // DarkElementalistBurnFeature
    };

    private static readonly string[] MetakinesisBuffs =
    {
        "f5f3aa17dd579ff49879923fb7bc2adb", "f8d0f7099e73c95499830ec0a93e2eeb", // Empower, cheaper
        "870d7e67e97a68f439155bdf465ea191", "b8f43f0040155c74abd1bc794dbec320", // Maximize, cheaper
        "f690edc756b748e43bba232e0eabd004", "c4b74e4448b81d04f9df89ed14c38a95", // Quicken, cheaper
    };

    private const string BladeWhirlwindAbility = "80f10dc9181a0f64f97a9f7ac9f47d65";
    private const string ClusterArrowsBuff = "132f24437854435eb903f11d47062b1a";
    private const string ChainArrowsBuff = "f583e43e4c904c1e854c479a280ab657";
    private const string ArmorPiercingBuff = "a4018afcb4a84c0aad23f16448cdbbe1";
    private const string ChannelersRodBuff = "a0b5d937784a6a74b8496d269cbc0332";

    private static int entries;

    /// <summary>Appends the blast to every list it belongs in, following its infusion table.</summary>
    public static void Register(BuiltBlast blast)
    {
        int before = entries;
        var baseGuid = blast.Base.AssetGuid.ToString();
        foreach (var feature in BurnFeatures)
        {
            Append(Get(feature).GetComponent<AddKineticistPart>(), "m_Blasts", baseGuid);
        }
        foreach (var buff in MetakinesisBuffs)
        {
            var bp = Get(buff);
            var blastAndBlade = new[] { baseGuid, blast.BladeBurnAbility.AssetGuid.ToString() };
            Append(bp.GetComponent<AddKineticistBurnModifier>(), "m_AppliableTo", blastAndBlade);
            Append(bp.GetComponent<AutoMetamagic>(), nameof(AutoMetamagic.Abilities), blastAndBlade);
        }

        // Kinetic Blade: taking the infusion after the blast grants the blast's blade.
        var bladeInfusion = Get(GameRefs.KineticBladeInfusion);
        if (!bladeInfusion.GetComponents<AddFeatureIfHasFact>().Any(c => c.m_CheckedFact?.deserializedGuid == blast.Base.AssetGuid))
        {
            bladeInfusion.SetComponents(bladeInfusion.ComponentsArray.Append(new AddFeatureIfHasFact
            {
                m_CheckedFact = blast.Base.ToReference<BlueprintUnitFactReference>(),
                m_Feature = blast.BladeFeature.ToReference<BlueprintUnitFactReference>(),
            }).ToArray());
            bladeInfusion.OnEnable();
            entries++;
        }
        Append(Get(BladeWhirlwindAbility).GetComponent<AbilityCasterHasFacts>(), "m_Facts", blast.BladeBuff.AssetGuid.ToString());

        Append(Get(ClusterArrowsBuff).GetComponent<AddKineticistInfusionDamageTrigger>(), "m_AbilityList", baseGuid);
        foreach (var buff in new[] { ClusterArrowsBuff, ChainArrowsBuff, ArmorPiercingBuff })
        {
            Append(Get(buff).GetComponent<AddKineticistBurnModifier>(), "m_AppliableTo", baseGuid);
        }
        Append(Get(ChannelersRodBuff).GetComponent<MetamagicRodMechanics>(), "m_AbilitiesWhiteList", baseGuid);

        foreach (var key in blast.Spec.Infusions)
        {
            if (InfusionCatalog.Substances.TryGetValue(key, out var substance))
            {
                var buff = Get(substance.Buff);
                Append(buff.GetComponent<AddKineticistInfusionDamageTrigger>(), "m_AbilityList", baseGuid);
                Append(buff.GetComponent<AddKineticistBurnModifier>(), "m_AppliableTo", baseGuid);
                AppendPrerequisite(substance.Feature, blast.Feature.AssetGuid.ToString());
            }
            else if (InfusionCatalog.FormFeatures.Values.Contains(key))
            {
                AppendPrerequisite(InfusionCatalog.FormFeature(key), blast.Feature.AssetGuid.ToString());
            }
        }

        // Grappling lists the area-making variants themselves.
        var areaVariants = new[] { InfusionKey.Wall, InfusionKey.DeadlyEarth, InfusionKey.Cloud }
            .Where(blast.Variants.ContainsKey).Select(k => blast.Variants[k].AssetGuid.ToString()).ToArray();
        var grappling = Get(InfusionCatalog.GrapplingBuff);
        Append(grappling.GetComponent<AddKineticistInfusionDamageTrigger>(), "m_AbilityList", areaVariants);
        Append(grappling.GetComponent<AddKineticistBurnModifier>(), "m_AppliableTo", areaVariants);

        Main.Log.Log($"Blasts: {blast.Spec.Key} added to {entries - before} list entries");
    }

    /// <summary>
    /// The new element's focus joins the blueprints that key off a focus: Gather Power's visuals, Skilled
    /// Kineticist and Elemental Engine. Each copies the template element's entries, repointed through
    /// <paramref name="map"/> (template focus → new focus, and any per-element effect to use instead).
    /// </summary>
    public static void RegisterFocus(IReadOnlyDictionary<string, string> map, params string[] blueprints)
    {
        foreach (var guid in blueprints)
        {
            var bp = Get(guid);
            var added = new List<BlueprintComponent>();
            foreach (var component in bp.ComponentsArray.Where(c => c != null))
            {
                if (component is AddFeatureIfHasFact add && map.ContainsKey(add.m_CheckedFact?.deserializedGuid.ToString() ?? ""))
                {
                    var copy = ElementCloner.Clone(add);
                    BlueprintCopier.RepointCopy(copy, map);
                    added.Add(copy);
                }
                else if (component is AddFactContextActions actions)
                {
                    foreach (var list in new[] { actions.Activated, actions.Deactivated, actions.NewRound }.Where(l => l?.Actions != null))
                    {
                        var copies = list.Actions.OfType<Conditional>().Where(c => Mentions(c.ConditionsChecker, map)).Select(c =>
                        {
                            var copy = ElementCloner.Clone(c);
                            BlueprintCopier.RepointCopy(copy, map);
                            return (GameAction)copy;
                        }).ToList();
                        list.Actions = list.Actions.Concat(copies).ToArray();
                        entries += copies.Count;
                    }
                }
            }
            if (added.Count > 0)
            {
                bp.SetComponents(bp.ComponentsArray.Concat(added).ToArray());
                entries += added.Count;
            }
            bp.OnEnable();
            ElementCloner.Adopt(bp);
        }
    }

    private static bool Mentions(ConditionsChecker checker, IReadOnlyDictionary<string, string> map) =>
        checker?.Conditions?.Any(c => c is Kingmaker.UnitLogic.Mechanics.Conditions.ContextConditionHasFact has
            && map.ContainsKey(has.m_Fact?.deserializedGuid.ToString() ?? "")) == true;

    /// <summary>Appends the blast feature to an infusion feature's existing prerequisite list of blast features.</summary>
    private static void AppendPrerequisite(string infusionFeature, string blastFeature)
    {
        // Only a list of blast features is extended; infusions open to every blast have none, and other lists
        // (archetype or infusion requirements) are left alone.
        var blastList = Get(infusionFeature).GetComponents<PrerequisiteFeaturesFromList>().FirstOrDefault(l =>
            l.m_Features.Any(f => f?.Get() is { } feature && feature.Groups.Contains(Kingmaker.Blueprints.Classes.FeatureGroup.KineticBlast)));
        if (blastList != null)
        {
            Append(blastList, "m_Features", blastFeature);
        }
    }

    private static BlueprintScriptableObject Get(string guid) => BlueprintTool.Get<BlueprintScriptableObject>(guid);

    /// <summary>Appends references to a reference array or list field, skipping any already present.</summary>
    private static void Append(object component, string fieldName, params string[] guids)
    {
        if (component == null || guids.Length == 0)
        {
            return;
        }
        var field = component.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new MissingFieldException(component.GetType().Name, fieldName);
        var value = field.GetValue(component);
        var elementType = field.FieldType.IsArray ? field.FieldType.GetElementType() : field.FieldType.GetGenericArguments()[0];
        var existing = ((System.Collections.IEnumerable)value ?? new object[0]).Cast<BlueprintReferenceBase>().ToList();
        var toAdd = guids.Where(g => existing.All(r => r?.deserializedGuid.ToString() != g))
            .Select(g => BlueprintCopier.Reference(elementType, g)).ToList();
        if (toAdd.Count == 0)
        {
            return;
        }
        if (field.FieldType.IsArray)
        {
            var array = Array.CreateInstance(elementType, existing.Count + toAdd.Count);
            existing.Concat(toAdd).Select((r, i) => (r, i)).ToList().ForEach(x => array.SetValue(x.r, x.i));
            field.SetValue(component, array);
        }
        else
        {
            if (value == null)
            {
                value = Activator.CreateInstance(field.FieldType);
                field.SetValue(component, value);
            }
            var list = (System.Collections.IList)value;
            toAdd.ForEach(r => list.Add(r));
        }
        entries += toAdd.Count;
    }
}
