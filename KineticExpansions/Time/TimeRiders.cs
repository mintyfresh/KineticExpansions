using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.BasicEx;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Utils.Types;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.ElementsSystem;

namespace KineticExpansions.Time;

/// <summary>
/// The Time blasts' riders. The condition buffs use the game's Prolong stacking, so a repeated hit refreshes
/// the duration and never stacks.
/// </summary>
internal static class TimeRiders
{
    private const string Slowed = "488e53ede2802ff4da9372c6a494fb66";
    private const string Staggered = "df3950af5a783bd4d91ab73eb8fa0fd3";
    private const string Fatigued = "e6f2fc5d73d88064583cb828801212f4";

    /// <summary>Temporal: Will or slowed for 1 round.</summary>
    public static ActionList Slow() => SaveOr(SavingThrowType.Will, Slowed, 1);

    /// <summary>Paradox: Will or staggered for 1 round.</summary>
    public static ActionList Stagger() => SaveOr(SavingThrowType.Will, Staggered, 1);

    /// <summary>Withering: Fortitude or fatigued for 3 rounds.</summary>
    public static ActionList Fatigue() => SaveOr(SavingThrowType.Fortitude, Fatigued, 3);

    private static ActionList SaveOr(SavingThrowType save, string buff, int rounds) =>
        ActionsBuilder.New().SavingThrow(save, onResult: ActionsBuilder.New().ConditionalSaved(
            failed: ActionsBuilder.New().ApplyBuff(buff, ContextDuration.Fixed(rounds)))).Build();
}
