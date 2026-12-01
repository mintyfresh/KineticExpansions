using BlueprintCore.Blueprints.CustomConfigurators;
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Healing Buffer: a pool of burn, twice tabletop Internal Buffer (2 at 6th level, 4 at 11th, 6 at 16th),
/// that pays burn for Restorative abilities only. The pool is a resource refilled on rest; the level
/// increases are separate features, since the resource step formula cannot express +2 every 5 levels.
/// </summary>
internal static class HealingBuffer
{
    private static BlueprintAbilityResource resource;
    private static HashSet<BlueprintGuid> restorative;

    public static void Configure()
    {
        AbilityResourceConfigurator.New("HealingBufferResource", Guids.HealingBufferResource)
            .SetMaxAmount(ResourceAmountBuilder.New(2))
            .Configure();

        FeatureConfigurator.New("HealingBufferFeature", Guids.HealingBufferFeature)
            .SetDisplayName("Chirurgeon.HealingBuffer.Name")
            .SetIcon(Icons.Of(Icons.KineticHealerFeature))
            .SetDescription("Chirurgeon.HealingBuffer.Description")
            .SetIsClassFeature(true)
            .AddAbilityResources(resource: Guids.HealingBufferResource, restoreAmount: true)
            .Configure();

        foreach (var guid in new[] { Guids.HealingBufferIncrease11, Guids.HealingBufferIncrease16 })
        {
            FeatureConfigurator.New(guid == Guids.HealingBufferIncrease11 ? "HealingBufferIncrease11" : "HealingBufferIncrease16", guid)
                .SetDisplayName("Chirurgeon.HealingBuffer.Name")
                .SetIcon(Icons.Of(Icons.KineticHealerFeature))
                .SetDescription("Chirurgeon.HealingBuffer.Description")
                .SetIsClassFeature(true)
                .SetHideInUI(true)
                .AddIncreaseResourceAmount(Guids.HealingBufferResource, 2)
                .Configure();
        }
    }

    internal static BlueprintAbilityResource Resource =>
        resource ??= BlueprintTool.Get<BlueprintAbilityResource>(Guids.HealingBufferResource);

    /// <summary>
    /// Whether an ability is a Restorative base or variant. Built on first use in play, after every
    /// configure step (including KEE's) has added its abilities.
    /// </summary>
    internal static bool IsRestorative(BlueprintGuid guid)
    {
        restorative ??= new HashSet<BlueprintGuid>(
            HealingBlasts.AllRestorativeBases.Concat(HealingBlasts.AllRestorativeAbilities).Select(BlueprintGuid.Parse));
        return restorative.Contains(guid);
    }
}
