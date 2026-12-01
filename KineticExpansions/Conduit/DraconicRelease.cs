using BlueprintCore.Blueprints.Configurators.UnitLogic.ActivatableAbilities;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Controllers.Units;
using Kingmaker.UnitLogic;
using Newtonsoft.Json;
using Kingmaker.UnitLogic.Class.Kineticist;
using Kingmaker.UnitLogic.Commands.Base;

namespace KineticExpansions.Conduit;

/// <summary>
/// Draconic Release: a free toggle. While it is on, the first Conduit spell the character casts each round
/// sheds burn equal to the spell's level. Burn above maximum goes first, because healing burn removes it
/// from the top. Leaving it off lets the Conduit cast without dropping a tier.
/// </summary>
internal static class DraconicRelease
{
    public static void Configure()
    {
        BuffConfigurator.New("DraconicReleaseBuff", Guids.DraconicReleaseBuff)
            .SetDisplayName("Conduit.DraconicRelease.Name")
            .SetDescription("Conduit.DraconicRelease.Description")
            .SetIcon(Icons.Of(Icons.DraconicReleaseSource))
            .SetFlags(BlueprintBuff.Flags.HiddenInUi, BlueprintBuff.Flags.StayOnDeath)
            .Configure();

        ActivatableAbilityConfigurator.New("DraconicReleaseAbility", Guids.DraconicReleaseAbility)
            .SetDisplayName("Conduit.DraconicRelease.Name")
            .SetDescription("Conduit.DraconicRelease.Description")
            .SetIcon(Icons.Of(Icons.DraconicReleaseSource))
            .SetBuff(Guids.DraconicReleaseBuff)
            .SetIsOnByDefault(false)
            .SetDeactivateImmediately(true)
            .SetActivationType(AbilityActivationType.Immediately)
            .SetActivateWithUnitCommand(UnitCommand.CommandType.Free)
            .Configure();

        FeatureConfigurator.New("DraconicReleaseFeature", Guids.DraconicReleaseFeature)
            .SetDisplayName("Conduit.DraconicRelease.Name")
            .SetDescription("Conduit.DraconicRelease.Description")
            .SetIcon(Icons.Of(Icons.DraconicReleaseSource))
            .SetIsClassFeature(true)
            .AddFacts(new() { Guids.DraconicReleaseAbility })
            .AddComponent(new DraconicReleaseTrigger())
            .Configure();
    }
}

/// <summary>
/// Draconic Release's effect, on the Draconic Release feature rather than the toggle's buff. While the toggle
/// is on, the first Conduit spell each round sheds burn. The once-per-round flag is component data, so it
/// is saved and loaded with the game; it lives on the feature so switching the toggle off and on can't
/// clear it. The feature ticks each round (every 6 seconds in real time, at turn start in turn-based mode)
/// and clears the flag.
/// </summary>
[TypeId(Guids.TypeIdDraconicReleaseTrigger)]
public class DraconicReleaseTrigger
    : UnitFactComponentDelegate<DraconicReleaseTrigger.ComponentData>, IInitiatorRulebookHandler<RuleCastSpell>, ITickEachRound
{
    public class ComponentData
    {
        [JsonProperty]
        public bool ReleasedThisRound;
    }

    private static BlueprintSpellbook spellbook;
    private static BlueprintBuff toggle;

    public void OnNewRound() => Data.ReleasedThisRound = false;

    public void OnEventAboutToTrigger(RuleCastSpell evt)
    {
    }

    public void OnEventDidTrigger(RuleCastSpell evt)
    {
        spellbook ??= BlueprintTool.Get<BlueprintSpellbook>(Guids.ConduitSpellbook);
        toggle ??= BlueprintTool.Get<BlueprintBuff>(Guids.DraconicReleaseBuff);
        if (!evt.Success || evt.Spell?.Spellbook?.Blueprint != spellbook || Data.ReleasedThisRound || !Owner.Buffs.HasFact(toggle))
        {
            return;
        }
        int shed = ConduitMath.ReleaseShed(evt.Spell.SpellLevel, ConduitState.Burn(Owner));
        if (shed > 0)
        {
            Owner.Get<UnitPartKineticist>()?.HealBurn(shed);
            Data.ReleasedThisRound = true;
        }
    }
}
