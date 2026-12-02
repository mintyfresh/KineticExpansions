using BlueprintCore.Blueprints.Configurators.UnitLogic.ActivatableAbilities;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Charged Steel: one toggle per blast the Cutthroat knows, like the game's Kinetic Blade toggles, each
/// charging qualifying weapon hits with that blast. Built after other mods have added their blasts.
/// </summary>
internal static class ChargedSteel
{
    /// <summary>The toggles are exclusive with each other; ActivatableGroupPatch handles the custom group.</summary>
    private const ActivatableAbilityGroup ToggleGroup = (ActivatableAbilityGroup)0x4B45;

    private const string BurnFeature = "57e3577a0eb53294e9d7cc649d5239a3";

    private static readonly List<string> toggleBuffs = new();
    private static readonly List<ChargedSteelToggleGrants.Grant> grants = new();

    /// <summary>Every Charged Steel toggle buff, for infusions that need Charged Steel active.</summary>
    public static IReadOnlyList<string> ToggleBuffs => toggleBuffs;

    public static bool Qualifies(ItemEntityWeapon weapon)
    {
        var type = weapon.Blueprint.Type;
        return CutthroatMath.QualifiesForChargedSteel(type.IsLight, type.IsNatural, type.IsUnarmed, type.Category == WeaponCategory.KineticBlast);
    }

    /// <summary>Fixed blueprints. Runs from Cutthroat.Configure.</summary>
    public static void Configure()
    {
        FeatureConfigurator.New("ChargedSteelFeature", Guids.ChargedSteelFeature)
            .SetDisplayName("Cutthroat.ChargedSteel.Name")
            .SetDescription("Cutthroat.ChargedSteel.Description")
            .SetIcon(Icons.Of(Icons.ChargedSteelSource))
            .SetIsClassFeature(true)
            .Configure();

        BuffConfigurator.New("ChargedSteelPaidBuff", Guids.ChargedSteelPaidBuff)
            .SetFlags(BlueprintBuff.Flags.HiddenInUi)
            .Configure();

        BuffConfigurator.New("OpportunistsEdgeBuff", Guids.OpportunistsEdgeBuff)
            .SetDisplayName("Cutthroat.OpportunistsEdge.Name")
            .SetDescription("Cutthroat.OpportunistsEdgeBuff.Description")
            .SetIcon(Icons.Of(Icons.OpportunistsEdgeSource))
            .Configure();
    }

    /// <summary>Per-blast toggles and charged-damage copies. Runs after discovery.</summary>
    public static void ConfigureLate()
    {
        // Created early (Configure); the per-blast toggles are added here once every mod has added its blasts.
        var feature = FeatureConfigurator.For(Guids.ChargedSteelFeature);
        grants.Clear();

        var blasts = BlueprintTool.Get<BlueprintFeature>(BurnFeature).GetComponent<AddKineticistPart>().Blasts.Where(b => b != null).ToList();
        int built = 0;
        int failed = 0;
        foreach (var blast in blasts)
        {
            // Blasts from other mods are copied without having been seen; one that can't be copied loses only
            // its own toggle. The toggle is granted last, so a failure never grants a half-built one.
            try
            {
                if (BuildBlast(blast))
                {
                    built++;
                }
            }
            catch (Exception e)
            {
                failed++;
                Main.Log.Warning($"Kinetic Cutthroat: no Charged Steel for {blast.name} ({blast.AssetGuid}): {e}");
            }
        }
        feature.AddComponent(new ChargedSteelToggleGrants { m_Grants = grants.ToArray() });
        feature.Configure();
        Main.Log.Log($"Kinetic Cutthroat: Charged Steel for {built} blasts" + (failed > 0 ? $", {failed} failed" : ""));
    }

    /// <summary>One blast's charged-damage copies, buff and toggle. False when the blast has no blade version.</summary>
    private static bool BuildBlast(BlueprintAbility blast)
    {
        var variants = blast.GetComponent<AbilityVariants>()?.Variants.Where(v => v != null).ToList() ?? new List<BlueprintAbility>();
        var bladeDamage = variants.FirstOrDefault(v => v.GetComponent<AbilityDeliveredByWeapon>() != null);
        if (bladeDamage == null)
        {
            return false;
        }
        int blastBurn = PlainBlastBurn(variants);
        string source = blast.AssetGuid.ToString();
        string main = DerivedGuids.Of("Cutthroat.ChargedDamage", source);
        string off = DerivedGuids.Of("Cutthroat.ChargedDamageOffHand", source);
        string toggle = DerivedGuids.Of("Cutthroat.ChargedSteelToggle", source);
        string buff = DerivedGuids.Of("Cutthroat.ChargedSteelBuff", source);

        ChargedDamage(bladeDamage, blast, main, $"ChargedSteelDamage{blast.name}", offHand: false, blastBurn);
        ChargedDamage(bladeDamage, blast, off, $"ChargedSteelOffHandDamage{blast.name}", offHand: true, blastBurn);

        // "Charged Steel: Temporal Blast", for both the toggle and the effect it applies, so each names its blast.
        var name = LocalizationTool.CreateString($"Cutthroat.ChargedSteelToggle.{blast.name}",
            $"{LocalizationTool.GetString("Cutthroat.ChargedSteel.Name")}: {blast.Name}", tagEncyclopediaEntries: false);

        BuffConfigurator.New($"ChargedSteelBuff{blast.name}", buff)
            .SetDisplayName(name)
            .SetDescription("Cutthroat.ChargedSteel.Description")
            .SetIcon(blast.Icon)
            .AddComponent(new ChargedSteelStrike
            {
                m_Blast = blast.ToReference<BlueprintAbilityReference>(),
                m_MainHandDamage = BlueprintTool.GetRef<BlueprintAbilityReference>(main),
                m_OffHandDamage = BlueprintTool.GetRef<BlueprintAbilityReference>(off),
            })
            .Configure();

        ActivatableAbilityConfigurator.New($"ChargedSteelToggle{blast.name}", toggle)
            .SetDisplayName(name)
            .SetDescription("Cutthroat.ChargedSteel.Description")
            .SetIcon(blast.Icon)
            .SetBuff(buff)
            .SetGroup(ToggleGroup)
            .SetWeightInGroup(1)
            .SetIsOnByDefault(false)
            .SetDeactivateImmediately(true)
            .SetActivationType(AbilityActivationType.Immediately)
            .SetActivateWithUnitCommand(UnitCommand.CommandType.Free)
            .Configure();

        grants.Add(new ChargedSteelToggleGrants.Grant
        {
            m_Blast = blast.ToReference<BlueprintUnitFactReference>(),
            m_Toggle = BlueprintTool.GetRef<BlueprintUnitFactReference>(toggle),
        });
        toggleBuffs.Add(buff);
        return true;
    }

    /// <summary>
    /// The blast's own burn, read from its plain variant (no infusion): 0 for simple blasts, 2 for composites.
    /// Other variants are unreliable: the game's Spindle variants store the infusion's cost as blast burn (2),
    /// and some blade-damage variants of composites store 0.
    /// </summary>
    private static int PlainBlastBurn(List<BlueprintAbility> variants)
    {
        var plain = variants.FirstOrDefault(v =>
        {
            if (v.GetComponent<AbilityDeliveredByWeapon>() != null)
            {
                return false;
            }
            var shownWith = v.GetComponent<AbilityShowIfCasterHasFact>()?.m_UnitFact?.deserializedGuid.ToString();
            return shownWith == null || shownWith == Blasts.BlastCloner.KineticBladeHideFeature;
        });
        return plain?.GetComponent<AbilityKineticist>()?.BlastBurnCost ?? 0;
    }

    /// <summary>
    /// A copy of a blast's blade-damage ability for Charged Steel: the weapon already dealt its own damage, so
    /// the copy doesn't add the weapon's damage modifiers again; the off-hand copy rolls half the dice.
    /// </summary>
    private static void ChargedDamage(BlueprintAbility bladeDamage, BlueprintAbility blast, string guid, string name, bool offHand, int blastBurn)
    {
        var ability = AbilityConfigurator.New(name, guid)
            .CopyFrom(bladeDamage, (Predicate<BlueprintComponent>)(_ => false))
            .SetParent(blast);
        foreach (var source in bladeDamage.ComponentsArray.Where(c => c != null))
        {
            var component = ElementCloner.Clone(source);
            if (component is AbilityEffectRunAction run)
            {
                foreach (var dealDamage in DamageActions(run.Actions))
                {
                    dealDamage.UseWeaponDamageModifiers = false;
                }
            }
            if (offHand && component is ContextRankConfig rank && rank.m_Type == AbilityRankType.DamageDice)
            {
                var (progression, step) = CutthroatMath.OffHandRankStep(
                    rank.m_Progression == ContextRankProgression.MultiplyByModifier, rank.m_StepLevel);
                rank.m_Progression = progression switch
                {
                    OffHandProgression.Div2 => ContextRankProgression.Div2,
                    OffHandProgression.AsIs => ContextRankProgression.AsIs,
                    _ => ContextRankProgression.MultiplyByModifier,
                };
                rank.m_StepLevel = step;
            }
            // The copy costs what the blast costs, so the game's burn pipeline (substance infusions, composite
            // specialization, Opportunist's Flow) prices a charged hit like the blast itself.
            if (component is AbilityKineticist kinetic)
            {
                kinetic.BlastBurnCost = blastBurn;
                kinetic.InfusionBurnCost = 0;
                kinetic.WildTalentBurnCost = 0;
            }
            ability.AddComponent(component);
        }
        ElementCloner.Adopt(ability.Configure());
    }

    private static IEnumerable<ContextActionDealDamage> DamageActions(Kingmaker.ElementsSystem.ActionList list) =>
        Conduit.DraconicCatalog.DamageActions(list);
}
