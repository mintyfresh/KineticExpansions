using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Cutthroat;

/// <summary>
/// Kinetic Misdirection: a general feat requiring the Cutthroat's Feint infusion. It adds current burn to
/// Persuasion checks, or burn + 2 with 10 or more ranks in Persuasion (docs/Archetypes.md).
/// </summary>
internal static class KineticMisdirection
{
    public static void Configure()
    {
        FeatureConfigurator.New("KineticMisdirection", Guids.KineticMisdirectionFeat)
            .SetDisplayName("Cutthroat.KineticMisdirection.Name")
            .SetDescription("Cutthroat.KineticMisdirection.Description")
            .SetIcon(Icons.Of(Icons.KineticMisdirectionSource))
            .SetGroups(FeatureGroup.Feat)
            .AddPrerequisiteFeature(Guids.CutthroatFeintInfusion)
            .AddComponent(new KineticMisdirectionBonus())
            .Configure();

        FeatureSelectionConfigurator.For(GameRefs.BasicFeatSelection)
            .AddToAllFeatures(Guids.KineticMisdirectionFeat)
            .Configure();
    }
}

/// <summary>
/// The Persuasion bonus: current burn, plus 2 with 10 or more ranks in Persuasion. Re-applied whenever burn
/// changes or the character gains a level (when ranks change).
/// </summary>
[TypeId(Guids.TypeIdKineticMisdirectionBonus)]
public class KineticMisdirectionBonus : UnitFactComponentDelegate, IKineticistBurnValueHandler, IOwnerGainLevelHandler
{
    public override void OnTurnOn() => Apply();

    public override void OnTurnOff() => Owner.Stats.GetStat(StatType.SkillPersuasion)?.RemoveModifiersFrom(Runtime);

    public void HandleKineticistBurnValueChanged(UnitPartKineticist kineticist, int prevBurnValue, AbilityData ability) => Reapply();

    public void HandleUnitGainLevel() => Reapply();

    private void Reapply()
    {
        Owner.Stats.GetStat(StatType.SkillPersuasion)?.RemoveModifiersFrom(Runtime);
        Apply();
    }

    private void Apply()
    {
        var persuasion = Owner.Stats.GetStat(StatType.SkillPersuasion);
        if (persuasion == null)
        {
            return;
        }
        int burn = Owner.Get<UnitPartKineticist>()?.AcceptedBurn ?? 0;
        // Base value is the skill's ranks; this feat's own modifier never counts toward them.
        int bonus = CutthroatMath.MisdirectionBonus(burn, persuasion.BaseValue);
        if (bonus > 0)
        {
            persuasion.AddModifier(bonus, Runtime, ModifierDescriptor.UntypedStackable);
        }
    }
}
