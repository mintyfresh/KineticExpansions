using BlueprintCore.Blueprints.Configurators.Classes.Spells;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;

namespace KineticExpansions.Conduit;

/// <summary>
/// The Conduit's small spontaneous Charisma spellbook: paladin slots (caster level = kineticist level - 3,
/// so 1st-level spells from kineticist level 4), one pick per spell level from the alchemist list, and the
/// draconic bloodline spell of each level. Using the alchemist list without the alchemist spellbook's
/// IsAlchemistSpellbook component keeps the spells' normal ranges instead of extract self-targeting.
/// </summary>
internal static class ConduitSpellbook
{
    private const string PaladinSpellLevels = "9aed4803e424ae8429c392d8fbfb88ff";
    private const string AlchemistSpellList = "f60d0cd93edc65c42ad31e34a905fb2f";

    // Draconic bloodline spells (shared by every colour in the game).
    private static readonly (int level, string spell)[] BloodlineSpells =
    {
        (1, "9e1ad5d6f87d19e4d8883d63a6e35568"), // Mage Armor
        (2, "21ffef7791ce73f468b6fca4d9371e8b"), // Resist Energy
        (3, "92681f181b507b34ea87018e8f7a528a"), // Dispel Magic (WotR has no Fly)
        (4, "d2aeac47450c76347aebbc02e4f463e0"), // Fear
    };

    public static void Configure()
    {
        SpellsTableConfigurator.New("ConduitSpellsKnownTable", Guids.ConduitSpellsKnownTable)
            .SetLevels(SpellsKnownTable())
            .Configure();

        SpellbookConfigurator.New("ConduitSpellbook", Guids.ConduitSpellbook)
            .SetName("Conduit.Spellbook.Name")
            .SetCharacterClass(GameRefs.KineticistClass)
            .SetSpellsPerDay(PaladinSpellLevels)
            .SetSpellsKnown(Guids.ConduitSpellsKnownTable)
            .SetSpellList(AlchemistSpellList)
            .SetSpontaneous(true)
            .SetCastingAttribute(StatType.Charisma)
            .SetCasterLevelModifier(-3)
            .SetAllSpellsKnown(false)
            .SetIsArcane(false)
            .Configure();

        var spells = FeatureConfigurator.New("ConduitBloodlineSpells", Guids.ConduitBloodlineSpells)
            .SetDisplayName("Conduit.BloodlineSpells.Name")
            .SetDescription("Conduit.BloodlineSpells.Description")
            .SetIcon(Icons.Of(Icons.DraconicBloodlineSource))
            .SetIsClassFeature(true);
        foreach (var (level, spell) in BloodlineSpells)
        {
            spells.AddKnownSpell(characterClass: GameRefs.KineticistClass, spell: spell, spellLevel: level);
        }
        spells.Configure();
    }

    /// <summary>
    /// Spells known by caster level (the book's base level): one per spell level, available from the caster
    /// level at which the paladin table first lists that spell level (1, 4, 7, 10).
    /// </summary>
    private static SpellsLevelEntry[] SpellsKnownTable()
    {
        var levels = new SpellsLevelEntry[21];
        for (int casterLevel = 0; casterLevel <= 20; casterLevel++)
        {
            int maxSpellLevel = casterLevel switch
            {
                >= 10 => 4,
                >= 7 => 3,
                >= 4 => 2,
                >= 1 => 1,
                _ => 0,
            };
            var count = new int[maxSpellLevel + 1];
            for (int spellLevel = 1; spellLevel <= maxSpellLevel; spellLevel++)
            {
                count[spellLevel] = 1;
            }
            levels[casterLevel] = new SpellsLevelEntry { Count = count };
        }
        return levels;
    }
}

/// <summary>
/// Each active bloodline tier gives Conduit spells +1 caster level and +1 DC; Ascendance adds a further +2
/// caster levels. The game has no per-spellbook DC component, so this handles both, as
/// AddCasterLevelForSpellbook does for caster level.
/// </summary>
[TypeId(Guids.TypeIdConduitSpellBonus)]
public class ConduitSpellBonus : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateAbilityParams>
{
    private static BlueprintSpellbook spellbook;

    public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
    {
        spellbook ??= BlueprintTool.Get<BlueprintSpellbook>(Guids.ConduitSpellbook);
        if (evt.Spellbook?.Blueprint != spellbook)
        {
            return;
        }
        var (casterLevel, dc) = ConduitMath.SpellBonus(ConduitState.Tiers(Owner));
        if (casterLevel > 0)
        {
            evt.AddBonusCasterLevel(casterLevel);
        }
        if (dc > 0)
        {
            evt.AddBonusDC(dc);
        }
    }

    public void OnEventDidTrigger(RuleCalculateAbilityParams evt)
    {
    }
}
