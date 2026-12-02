using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;

namespace KineticExpansions.Cutthroat;

/// <summary>Kinetic Cutthroat: a light-weapon striker with burn-scaled sneak attack (docs/Archetypes.md).</summary>
internal static class Cutthroat
{
    /// <summary>Blueprints that don't depend on other mods' content. Runs from BlueprintsCache.Init.</summary>
    public static void Configure()
    {
        FeatureConfigurator.New("CutthroatProficiencies", Guids.CutthroatProficiencies)
            .SetDisplayName("Cutthroat.Proficiencies.Name")
            .SetDescription("Cutthroat.Proficiencies.Description")
            .SetIcon(Icons.Of(Icons.CutthroatProficiencySource))
            .SetIsClassFeature(true)
            .AddProficiencies(weaponProficiencies: new[] { WeaponCategory.Kukri, WeaponCategory.Shortsword, WeaponCategory.Starknife })
            .Configure();

        // Precision Overflow's dice are 0 at rest, so the flag stands in for sneak attack in prerequisites:
        // stat checks see the kineticist level (Arcane Trickster needs 2), and Task 3 rewrites feature checks.
        // Kineticist level also counts as rogue level for class-level prerequisites (Uncanny Dodge at 4).
        FeatureConfigurator.New("CutthroatSneakFlag", Guids.CutthroatSneakFlag)
            .SetDisplayName("Cutthroat.SneakFlag.Name")
            .SetDescription("Cutthroat.SneakFlag.Description")
            .SetHideInUI(true)
            .SetHideInCharacterSheetAndLevelUp(true)
            .SetIsClassFeature(true)
            .AddComponent(new ReplaceStatForPrerequisites
            {
                OldStat = StatType.SneakAttack,
                Policy = ReplaceStatForPrerequisites.StatReplacementPolicy.ClassLevel,
                m_CharacterClass = BlueprintTool.GetRef<BlueprintCharacterClassReference>(GameRefs.KineticistClass),
            })
            .AddComponent(new ClassLevelsForPrerequisites
            {
                m_FakeClass = BlueprintTool.GetRef<BlueprintCharacterClassReference>(GameRefs.RogueClass),
                m_ActualClass = BlueprintTool.GetRef<BlueprintCharacterClassReference>(GameRefs.KineticistClass),
                Modifier = 1.0,
            })
            .Configure();

        CutthroatOverflow.Configure();
        ChargedSteel.Configure();
        CutthroatInfusions.Configure();
        KineticMisdirection.Configure();
        ConfigureArchetype();
    }

    /// <summary>Blueprints built from other mods' content. Runs after every mod has loaded (LoadAllJson postfix).</summary>
    public static void ConfigureLate()
    {
        // Separate steps: a failure in one (each logged) doesn't skip the others.
        Main.Run("Kinetic Cutthroat Charged Steel", ChargedSteel.ConfigureLate);
        Main.Run("Kinetic Cutthroat infusion requirements", CutthroatInfusions.ConfigureLate);
        Main.Run("Kinetic Cutthroat infusion exclusions", CutthroatInfusionExclusions.Configure);
        Main.Run("Kinetic Cutthroat rogue compatibility", CutthroatRogueCompat.Configure);
    }

    private static readonly int[] TalentLevels = { 2, 6, 10, 14, 18 };

    internal static void ConfigureArchetype()
    {
        var archetype = ArchetypeConfigurator.New("KineticCutthroatArchetype", Guids.CutthroatArchetype, GameRefs.KineticistClass)
            .SetLocalizedName("Cutthroat.Archetype.Name")
            .SetLocalizedDescription("Cutthroat.Archetype.Description")
            .AddToRemoveFeatures(1, GameRefs.InfusionSelection, GameRefs.GatherPowerAbilitiesFeature, GameRefs.ElementalOverflowProgression)
            // Elemental Overflow is lost at every level: the class progression also grants its bonus at 3rd.
            .AddToRemoveFeatures(3, GameRefs.ElementalOverflowBonusFeature)
            // Supercharge is part of Gather Power, which Opportunist's Flow replaces (as Kinetic Sharpshooter does).
            .AddToRemoveFeatures(11, GameRefs.Supercharge)
            // Weapon Finesse at 1st level, granted the same way the rogue progression grants it.
            .AddToAddFeatures(1, GameRefs.WeaponFinesse)
            .AddToAddFeatures(1, Guids.CutthroatProficiencies, Guids.CutthroatSneakFlag, Guids.PrecisionOverflowFeature, Guids.OpportunistsFlowFeature, Guids.ChargedSteelFeature)
            // Feint as a bonus infusion: the Cutthroat's sneak dice come only from burn, and without it nothing
            // gives burn before the 3rd-level infusion.
            .AddToAddFeatures(1, Guids.CutthroatFeintInfusion)
            .AddToAddFeatures(10, GameRefs.AdvanceTalents);
        foreach (int level in TalentLevels)
        {
            archetype
                .AddToRemoveFeatures(level, GameRefs.WildTalentSelection)
                .AddToAddFeatures(level, GameRefs.RogueTalentSelection);
        }
        archetype.Configure();
    }
}
