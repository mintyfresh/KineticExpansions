namespace KineticExpansions;

/// <summary>
/// Every blueprint and component-type GUID this mod creates. Saves reference blueprints by GUID, so a
/// value here must never change or be reused once it has shipped. Add new GUIDs; never regenerate
/// existing ones. Component type IDs are prefixed "TypeId" so BlueprintCheck can skip them.
/// </summary>
internal static class Guids
{
    // Kinetic Chirurgeon
    public const string ChirurgeonArchetype = "be9b3ca5b4ac4e0cbd4ce89e8acf8711";
    public const string RestorativeBlastFeature = "2d3b3fee4dd642efaa6a4184d6c57895";
    public const string TypeIdRestorativeTarget = "ef6e3cac807f452fb13478d0ac076e80";
    public const string TypeIdRestorativeHeal = "d8a481e37b8d401ea3faf1bfe18c0b22";

    // Restorative blasts: base ability (variant holder) and plain healing variant, per healing blast.
    public const string RestorativeWaterBase = "ad5aa8279dd04dffaf98e7bf978dfbf8";
    public const string RestorativeWaterAbility = "fa28d9a5cd514f6f954ac568d3204ba2";
    public const string RestorativeColdBase = "aa004c690d83434180c17327539ee4ae";
    public const string RestorativeColdAbility = "ac01a5474706400986b79b5af954b0a6";
    public const string RestorativeElectricBase = "d993caa744d140718acf6beec601e959";
    public const string RestorativeElectricAbility = "bea47b45d4654e20a22d2fcce7e9a9b2";
    public const string RestorativeIceBase = "8d99253bc4d142e594c7e248699c6bb9";
    public const string RestorativeIceAbility = "9412c3b35a424c7ea18a87f9c5884318";
    public const string RestorativeBlizzardBase = "4afc5430689943359eca23e181ffb367";
    public const string RestorativeBlizzardAbility = "d4fb00c3d5b24f189df0e47e5e372051";
    public const string RestorativeSteamBase = "b2adaed42cfb48eea1121c70c044b6cd";
    public const string RestorativeSteamAbility = "d8be1d5db6ed49c485fc6ca91c6cf34a";
    public const string RestorativeMudBase = "29c9d71b91204c2e9d9aba44e29c65c7";
    public const string RestorativeMudAbility = "9447b5a871d74fe6b51050fc502cf9c7";
    public const string RestorativeChargedWaterBase = "f58b20da4da148a4b88054f9bf1e6e0c";
    public const string RestorativeChargedWaterAbility = "500ef693f5654704a482b518acaa4401";
    public const string RestorativeThunderstormBase = "cf67a64ba7c14f9b9d3f6b2778ff347a";
    public const string RestorativeThunderstormAbility = "e2dbf4ac62434522971c369c4a0e563c";
}
