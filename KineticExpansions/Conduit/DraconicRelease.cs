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
using Kingmaker.UnitLogic.Buffs.Components;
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
            .AddComponent(new DraconicReleaseTrigger())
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
            .Configure();
    }
}

[TypeId(Guids.TypeIdDraconicReleaseTrigger)]
public class DraconicReleaseTrigger : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleCastSpell>
{
    private static BlueprintSpellbook spellbook;

    public void OnEventAboutToTrigger(RuleCastSpell evt)
    {
    }

    public void OnEventDidTrigger(RuleCastSpell evt)
    {
        spellbook ??= BlueprintTool.Get<BlueprintSpellbook>(Guids.ConduitSpellbook);
        if (!evt.Success || evt.Spell?.Spellbook?.Blueprint != spellbook || ConduitState.ReleasedThisRound(Owner))
        {
            return;
        }
        int shed = ConduitMath.ReleaseShed(evt.Spell.SpellLevel, ConduitState.Burn(Owner));
        if (shed > 0)
        {
            Owner.Get<UnitPartKineticist>()?.HealBurn(shed);
            ConduitState.MarkReleased(Owner);
        }
    }
}
