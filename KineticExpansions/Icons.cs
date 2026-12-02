using BlueprintCore.Utils;
using Kingmaker.Blueprints.Facts;
using UnityEngine;

namespace KineticExpansions;

/// <summary>
/// Reuses base-game icons, as many game abilities share sprites. Icons are read from the source blueprint
/// at load time, so they follow any art change in a game update.
/// </summary>
internal static class Icons
{
    // Sources, chosen for matching effects.
    public const string FalseLifeBuff = "0fdb3cca6744fd94b9436459e6d9b947";
    public const string ResistanceBuff = "df680f6687f935e408eba6fb5124930e";
    public const string FastHealing1 = "7b66e71d153c47b459d06cc53285ffe6";
    public const string ExtendedRangeInfusion = "cb2d9e6355dd33940b2bef49e544b0bf";
    public const string CureLightWoundsMass = "5d3d689392e4ff740a761ef346815074";
    public const string RemoveSickness = "f6f95242abdfac346befd6f4f6222140";
    public const string BreathOfLifeTouch = "cbd03c874e39e6c4795fe0093544f2a2";
    public const string RestorationLesser = "e84fc922ccf952943b5240293669b171";
    public const string Restoration = "f2115ac1148256b4ba20788f7e966830";
    public const string RestorationGreater = "fafd77c6bfa85c04ba31fdc1c962c914";
    public const string KineticHealerFeature = "3ef666973adfa8f40af6c0679bd98ba5";
    public const string MetakinesisEmpowerAbility = "c93c0217b3e0b4441a4f789dfb95fc8b";
    public const string MetakinesisMaximizedAbility = "bb4369a9be4406147ad4f1a1f05adccf";
    public const string MetakinesisQuickenAbility = "990dd3388df6a8d4cad1429380e71853";

    // Draconic Conduit
    public const string BurnSource = "806cd859b9b942978a842b619503a2b8"; // KineticistBurn
    public const string MindOverMatterSource = "b315c56f75f679b4a9b600fbfaf36bda"; // MentalProwessAbility (Overwhelming Soul)
    public const string DraconicBloodlineSource = "3c2bd17e635d4afe936cd0dbbff233c8"; // BloodlineDraconicBaseFeature
    public const string ScalesSource = "67979ecc80c4fed40954d62e3844583e"; // BloodlineDraconicRedResistancesAbilityLevel1
    public const string WyrmfireSource = "a8baee8eb681d53438cc17bd1d125890"; // BloodlineDraconicRedArcana
    public const string AscendanceSource = "a18ab74c10933e84daf76afdaabc28dd"; // Power of Wyrms (red)
    public const string FrightfulPresenceSource = "f5f005850225dc94787a45447827db7e"; // FormOfTheDragonIIIFrightfulPresenceBuff
    public const string DraconicReleaseSource = "5e826bcdfde7f82468776b55315b2403"; // DragonsBreath spell
    public const string BreathBurstSource = "3f31704e595e78942b3640cdc9b95d8b"; // BloodlineDraconicRedBreathWeaponAbility

    // Kinetic Cutthroat
    public const string CutthroatProficiencySource = "a7e822a8507e44b0a981ca55586dfad9"; // KukriProficiency
    public const string PrecisionOverflowSource = "9b9eac6709e1c084cb18c3a366e0ec87"; // SneakAttack
    public const string OpportunistsFlowSource = "0601925a028b788469365d5f8f39e14a"; // GatherPowerFeature (GatherPowerAbilitiesFeature has no icon)
    public const string ChargedSteelSource = "9ff81732daddb174aa8138ad1297c787"; // KineticBladeInfusion
    public const string KineticMisdirectionSource = "86d93a5891d299d4983bdc6ef3987afd"; // Persuasive
    public const string OpportunistsEdgeSource = "5bb6dc5ce00550441880a6ff8ad4c968"; // Rogue Opportunist talent
    public const string FanOfKnivesSource = "8896ac251d394dceaf650793aa85e177"; // ClusterArrowsInfusion
    public const string WhirlingSteelSource = "80f10dc9181a0f64f97a9f7ac9f47d65"; // BladeWhirlwindAbility
    public const string ThousandCutsSource = "b696bd7cb38da194fa3404032483d1db"; // CripplingStrike
    public const string SorcerousSurgeSource = "a8baee8eb681d53438cc17bd1d125890"; // BloodlineDraconicRedArcana
    public const string WyrmsMantleSource = "67979ecc80c4fed40954d62e3844583e"; // draconic resistances

    /// <summary>
    /// The icon of a game unit fact (ability, buff, feature). A missing source only costs the icon, never
    /// the blueprint that wanted it.
    /// </summary>
    public static Sprite Of(string guid)
    {
        if (BlueprintTool.TryGet<BlueprintUnitFact>(guid, out var fact))
        {
            return fact.Icon;
        }
        Main.Log.Warning($"Icon source {guid} not found; leaving the icon blank.");
        return null;
    }
}
