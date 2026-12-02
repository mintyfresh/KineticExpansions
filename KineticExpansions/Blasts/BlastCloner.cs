using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using KineticExpansions.Acid;

namespace KineticExpansions.Blasts;

/// <summary>
/// Builds a new blast by copying a base-game template blast blueprint by blueprint: its base ability and the
/// variants its infusion table allows, the areas those variants spawn, its kinetic blade and its blast feature.
/// Every copy is repointed at the other copies, and its damage, descriptor, visuals and text are rewritten.
/// </summary>
internal static class BlastCloner
{
    /// <summary>
    /// Extra variants added to every blast built after registration (for example an element's own form
    /// infusion). Each gets the new base and its plain variant and returns the variant to add, or null.
    /// </summary>
    public static readonly List<Func<BlastSpec, BlueprintAbility, BlueprintAbility, BlueprintAbility>> ExtraVariants = new();

    internal const string KineticBladeHideFeature = "4d39ccef7b5b2e9458e8599eae3c3be0";

    public static BuiltBlast Build(BlastSpec spec)
    {
        var templateBase = BlueprintTool.Get<BlueprintAbility>(spec.TemplateBase);
        var templateFeature = BlueprintTool.Get<BlueprintFeature>(spec.TemplateFeature);

        // Which template variants to keep: the plain blast, the blade damage, and each infusion in the table.
        var kept = new List<(BlueprintAbility Variant, InfusionKey? Infusion)>();
        BlueprintAbility templatePlain = null, templateBladeDamage = null;
        foreach (var variant in templateBase.GetComponent<AbilityVariants>().Variants.Where(v => v != null))
        {
            if (variant.GetComponent<AbilityDeliveredByWeapon>() != null)
            {
                templateBladeDamage = variant;
                kept.Add((variant, null));
                continue;
            }
            var shownWith = variant.GetComponent<AbilityShowIfCasterHasFact>()?.m_UnitFact?.deserializedGuid.ToString();
            if (shownWith == null || shownWith == KineticBladeHideFeature)
            {
                templatePlain ??= variant;
                kept.Add((variant, null));
            }
            else if (InfusionCatalog.FormFeatures.TryGetValue(shownWith, out var key) && spec.Infusions.Contains(key))
            {
                kept.Add((variant, key));
            }
        }
        if (templatePlain == null || templateBladeDamage == null)
        {
            throw new InvalidOperationException($"{spec.Key}: template {templateBase.name} has no plain or blade variant");
        }

        // The template's kinetic blade: KineticBladeInfusion grants each blast's blade feature.
        var bladeFeature = BlueprintTool.Get<BlueprintFeature>(GameRefs.KineticBladeInfusion)
            .GetComponents<AddFeatureIfHasFact>()
            .First(c => c.m_CheckedFact?.deserializedGuid == templateBase.AssetGuid).m_Feature.Get() as BlueprintFeature;
        var bladeFacts = bladeFeature.GetComponents<AddFeatureIfHasFact>().Select(c => c.m_Feature.Get()).ToList();
        var toggle = bladeFacts.OfType<BlueprintActivatableAbility>().First();
        var burnAbility = bladeFacts.OfType<BlueprintAbility>().First();
        var bladeBuff = toggle.m_Buff.Get();
        var weapon = bladeBuff.GetComponent<AddKineticistBlade>().m_Blade.Get();
        var enchantments = weapon.m_Enchantments.Select(e => e.Get()).Where(e => e != null).ToList();

        var areas = kept.SelectMany(k => AreasOf(k.Variant)).Distinct().ToList();

        // Template GUID -> new GUID, for every blueprint copied, plus the spec's projectile replacements.
        var map = new Dictionary<string, string>(spec.Projectiles.ToDictionary(e => e.Key, e => e.Value))
        {
            [templateBase.AssetGuid.ToString()] = spec.BaseGuid,
            [templateFeature.AssetGuid.ToString()] = spec.FeatureGuid,
            [bladeFeature.AssetGuid.ToString()] = spec.BladeFeatureGuid,
        };
        string Derived(string prefix, SimpleBlueprint source) =>
            map[source.AssetGuid.ToString()] = DerivedGuids.Of(prefix, $"{spec.Key}:{source.AssetGuid}");
        foreach (var (variant, _) in kept)
        {
            Derived("Acid.Variant", variant);
        }
        foreach (var area in areas)
        {
            Derived("Acid.Area", area);
        }
        foreach (SimpleBlueprint piece in new SimpleBlueprint[] { toggle, burnAbility, bladeBuff, weapon }.Concat(enchantments))
        {
            Derived("Acid.Blade", piece);
        }
        string New(SimpleBlueprint source) => map[source.AssetGuid.ToString()];
        string Name(SimpleBlueprint source) => $"{spec.Key}_{source.name}";

        // Copy everything first, so references between copies can be repointed.
        var baseCopy = BlueprintCopier.Copy(templateBase, $"{spec.Key}Base", spec.BaseGuid, c => c is not AbilityVariants);
        var variantCopies = kept.Select(k => (Copy: BlueprintCopier.Copy(k.Variant, Name(k.Variant), New(k.Variant)), k.Infusion, Source: k.Variant)).ToList();
        var areaCopies = areas.Select(a => BlueprintCopier.Copy(a, Name(a), New(a))).ToList();
        var toggleCopy = BlueprintCopier.Copy(toggle, Name(toggle), New(toggle));
        var burnCopy = BlueprintCopier.Copy(burnAbility, Name(burnAbility), New(burnAbility));
        var buffCopy = BlueprintCopier.Copy(bladeBuff, Name(bladeBuff), New(bladeBuff));
        var weaponCopy = BlueprintCopier.Copy(weapon, Name(weapon), New(weapon));
        var enchantmentCopies = enchantments.Select(e => BlueprintCopier.Copy(e, Name(e), New(e))).ToList();
        var bladeFeatureCopy = BlueprintCopier.Copy(bladeFeature, Name(bladeFeature), spec.BladeFeatureGuid);
        var featureCopy = BlueprintCopier.Copy(templateFeature, $"{spec.Key}Feature", spec.FeatureGuid);

        var all = new List<BlueprintScriptableObject> { baseCopy, toggleCopy, burnCopy, buffCopy, weaponCopy, bladeFeatureCopy, featureCopy };
        all.AddRange(variantCopies.Select(v => v.Copy));
        all.AddRange(areaCopies);
        all.AddRange(enchantmentCopies);
        foreach (var copy in all)
        {
            BlueprintCopier.Repoint(copy, map, spec.Assets);
        }

        var baseRef = baseCopy.ToReference<BlueprintAbilityReference>();
        var variantRefs = new List<BlueprintAbilityReference>();
        foreach (var (copy, _, source) in variantCopies)
        {
            // Set explicitly: some base-game variants point at the wrong parent.
            copy.m_Parent = baseRef;
            RewriteAbility(copy, spec, rider: true);
            spec.AfterCopy?.Invoke(copy);
            variantRefs.Add(copy.ToReference<BlueprintAbilityReference>());
        }
        foreach (var area in areaCopies)
        {
            RewriteActions(area, spec, rider: true);
            spec.AfterCopy?.Invoke(area);
        }
        RewriteAbility(burnCopy, spec, rider: false);
        spec.AfterCopy?.Invoke(burnCopy);
        var plainCopy = variantCopies.First(v => v.Source == templatePlain).Copy;
        foreach (var extra in ExtraVariants)
        {
            if (extra(spec, baseCopy, plainCopy) is { } variant)
            {
                variantRefs.Add(variant.ToReference<BlueprintAbilityReference>());
            }
        }
        baseCopy.SetComponents(baseCopy.ComponentsArray.Append(new AbilityVariants { m_Variants = variantRefs.ToArray() }).ToArray());
        SetDescriptor(baseCopy, spec.Descriptor);

        // Text and icons for the blast's own pieces; infusion variants keep the infusion's shared text.
        var icon = Icons.Of(spec.IconSource);
        foreach (var fact in new BlueprintUnitFact[] { baseCopy, plainCopy, featureCopy })
        {
            fact.m_DisplayName = LocalizationTool.GetString(spec.NameKey);
            fact.m_Description = LocalizationTool.GetString(spec.DescriptionKey);
            fact.m_Icon = icon;
        }
        // The blade damage names its blast in saving throws and the combat log (Kinetic Blade, Charged Steel).
        variantCopies.First(v => v.Source == templateBladeDamage).Copy.m_DisplayName = LocalizationTool.GetString(spec.NameKey);
        toggleCopy.m_DisplayName = LocalizationTool.GetString(spec.BladeNameKey);
        foreach (var enchantment in enchantmentCopies)
        {
            enchantment.m_EnchantName = LocalizationTool.GetString(spec.BladeNameKey);
            enchantment.m_Prefix = LocalizationTool.GetString(spec.NameKey);
        }

        foreach (var copy in all)
        {
            BlueprintCopier.Finish(copy);
        }

        var variants = variantCopies.Where(v => v.Infusion != null).ToDictionary(v => v.Infusion.Value, v => v.Copy);
        Main.Log.Log($"Blasts: built {spec.Key} from {templateBase.name}: {variantCopies.Count} variants " +
            $"({string.Join(", ", variants.Keys)}), {areaCopies.Count} areas");
        return new BuiltBlast(spec, featureCopy, baseCopy, plainCopy, variantCopies.First(v => v.Source == templateBladeDamage).Copy,
            buffCopy, toggleCopy, burnCopy, bladeFeatureCopy, variants, areaCopies);
    }

    /// <summary>The area effects a variant spawns or names as its damage source.</summary>
    private static IEnumerable<BlueprintScriptableObject> AreasOf(BlueprintAbility variant)
    {
        var source = variant.GetComponent<AbilityKineticist>()?.CachedDamageSource?.Get();
        if (source is BlueprintAbilityAreaEffect area)
        {
            yield return area;
        }
        foreach (var spawn in ActionLists(variant).SelectMany(l => l.Actions ?? new GameAction[0]).OfType<ContextActionSpawnAreaEffect>())
        {
            if (spawn.m_AreaEffect?.Get() is { } spawned)
            {
                yield return spawned;
            }
        }
    }

    private static void RewriteAbility(BlueprintAbility ability, BlastSpec spec, bool rider)
    {
        RewriteActions(ability, spec, rider);
        SetDescriptor(ability, spec.Descriptor);
        if (ability.GetComponent<AbilityKineticist>() is { } kineticist)
        {
            kineticist.CachedDamageInfo = kineticist.CachedDamageInfo.SelectMany(info => spec.Damage(new ContextActionDealDamage
            {
                DamageType = info.Type,
                Value = info.Value,
                Half = info.Half,
                UseWeaponDamageModifiers = info.UseWeaponDamageModifiers,
            }).Select(action => new AbilityKineticist.DamageInfo
            {
                Type = action.DamageType,
                Value = action.Value,
                Half = action.Half,
                UseWeaponDamageModifiers = action.UseWeaponDamageModifiers,
            })).ToList();
        }
    }

    /// <summary>Rewrites every damage action in the blueprint's action lists, and adds the rider after damage.</summary>
    private static void RewriteActions(BlueprintScriptableObject blueprint, BlastSpec spec, bool rider)
    {
        foreach (var list in ActionLists(blueprint).ToList())
        {
            if (list.Actions == null)
            {
                continue;
            }
            bool dealsDamage = false;
            list.Actions = list.Actions.SelectMany(action =>
            {
                if (action is ContextActionDealDamage damage)
                {
                    dealsDamage = true;
                    return spec.Damage(damage).Cast<GameAction>();
                }
                return new[] { action };
            }).ToArray();
            if (rider && dealsDamage && spec.Rider != null)
            {
                list.Actions = list.Actions.Concat(spec.Rider().Actions).ToArray();
            }
        }
    }

    private static void SetDescriptor(BlueprintScriptableObject blueprint, SpellDescriptor descriptor)
    {
        if (blueprint.GetComponent<SpellDescriptorComponent>() is { } component)
        {
            component.Descriptor = descriptor;
        }
    }

    /// <summary>Every action list in the blueprint's components, nested ones included (conditionals, saves).</summary>
    private static IEnumerable<ActionList> ActionLists(BlueprintScriptableObject blueprint)
    {
        var found = new List<ActionList>();
        foreach (var component in blueprint.ComponentsArray.Where(c => c != null))
        {
            CollectLists(component, found, 0);
        }
        return found;
    }

    private static void CollectLists(object owner, List<ActionList> found, int depth)
    {
        if (depth > 24)
        {
            return;
        }
        for (var type = owner.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            {
                switch (field.GetValue(owner))
                {
                    case ActionList list:
                        found.Add(list);
                        foreach (var action in list.Actions ?? new GameAction[0])
                        {
                            if (action != null)
                            {
                                CollectLists(action, found, depth + 1);
                            }
                        }
                        break;
                    case Element element:
                        CollectLists(element, found, depth + 1);
                        break;
                }
            }
        }
    }
}
