using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;

namespace KineticExpansions;

/// <summary>
/// "Not this archetype, unless the character already has one of these features." A single prerequisite,
/// rather than a NoArchetype/Feature pair in the shared Any group: every Any-group prerequisite on a feature
/// forms one OR group, so two archetypes each adding such a pair to the same blast would let each pass
/// through the other's "not this archetype" check.
/// </summary>
[AllowMultipleComponents]
[TypeId(Guids.TypeIdPrerequisiteArchetypeNeedsFeature)]
public class PrerequisiteArchetypeNeedsFeature : Prerequisite
{
    public BlueprintCharacterClassReference m_CharacterClass;
    public BlueprintArchetypeReference m_Archetype;
    public BlueprintFeatureReference[] m_Features = Array.Empty<BlueprintFeatureReference>();

    public override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
    {
        var classData = unit.Progression.GetClassData(m_CharacterClass?.Get());
        if (classData == null || !classData.Archetypes.Contains(m_Archetype?.Get()))
        {
            return true;
        }
        return m_Features.Any(f => f?.Get() != null && unit.Progression.Features.HasFact(f.Get()));
    }

    /// <summary>A Kineticist-archetype instance: the archetype may take the feature only with one of these.</summary>
    internal static PrerequisiteArchetypeNeedsFeature Create(string archetype, params string[] features) => new()
    {
        m_CharacterClass = BlueprintCore.Utils.BlueprintTool.GetRef<BlueprintCharacterClassReference>(GameRefs.KineticistClass),
        m_Archetype = BlueprintCore.Utils.BlueprintTool.GetRef<BlueprintArchetypeReference>(archetype),
        m_Features = features.Select(BlueprintCore.Utils.BlueprintTool.GetRef<BlueprintFeatureReference>).ToArray(),
    };

    public override string GetUITextInternal(UnitDescriptor unit)
    {
        string features = string.Join(", ", m_Features.Select(f => f?.Get()?.Name).Where(n => !string.IsNullOrEmpty(n)));
        return $"{UIStrings.Instance.Tooltips.NoArchetype}: {m_Archetype?.Get()?.Name} ({features})";
    }
}
