namespace KineticExpansions;

/// <summary>
/// GUIDs of existing game blueprints the mod reads or modifies, taken from the game's blueprints.zip.
/// </summary>
internal static class GameRefs
{
    public const string KineticistClass = "42a455d9ec1ad924d889272429eb8391";
    public const string InfusionSelection = "58d6f8e9eea63f6418b107ce64f315ea";
    public const string WildTalentSelection = "5c883ae0cd6d7d5448b7a420f51f8459";
    public const string KineticBlastFeature = "93efbde2764b5504e98e6824cab3d27c";
    public const string KineticHealerFeature = "3ef666973adfa8f40af6c0679bd98ba5";

    // Kinetic Cutthroat
    public const string RogueClass = "299aa766dee3cbf4790da4efb8c72484";
    public const string RogueTalentSelection = "c074a5d615200494b8f2a9c845799d93";
    public const string AdvanceTalents = "a33b99f95322d6741af83e9381b2391c";
    public const string SneakAttack = "9b9eac6709e1c084cb18c3a366e0ec87";
    public const string WeaponFinesse = "90e54424d682d104ab36436bd527af09";
    public const string GatherPowerAbilitiesFeature = "71f526b1d4b50b94582b0b9cbe12b0e0";
    public const string GatherPowerBuffI = "e6b8b31e1f8c524458dc62e8a763cfb1";
    public const string GatherPowerBuffII = "3a2bfdc8bf74c5c4aafb97591f6e4282";
    public const string BasicFeatSelection = "247a4068296e8be42890143f451b4b45";
    public const string ElementalOverflowProgression = "86beb0391653faf43aec60d5ec05b538";
    public const string ElementalOverflowBonusFeature = "2496916d8465dbb4b9ddeafdf28c67d8";
    public const string Supercharge = "5a13756fb4be25f46951bc3f16448276";
    public const string KineticBladeInfusion = "9ff81732daddb174aa8138ad1297c787";
    public const string ExtendedRangeInfusion = "cb2d9e6355dd33940b2bef49e544b0bf";
    public const string BladeWhirlwindInfusion = "80fdf049d396c33408a805d9e21a42e1";

    public const string MetakinesisEmpowerFeature = "70322f5a2a294e54a9552f77ee85b0a7";
    public const string MetakinesisMaximizedFeature = "0306bc7c6930a5c4b879c7dea78208c2";
    public const string MetakinesisQuickenFeature = "4bb9d2328a3fdca419243d6116b337ac";
    public const string MetakinesisMaster = "8c33002186eb2fd45a140eed1301e207";

    public const string ElementalFocusFire = "3d8d3d6678b901444a07984294a1bc24";
    public const string ElementalFocusEarth = "c6816ad80a3df9c4ea7d3b012b06bacd";
    public const string AirBlastProgression = "6f1d86ae43adf1049834457ce5264003";
    public const string ElectricBlastFeature = "c2c28b6f6f000314eb35fff49bb99920";

    // What the game's healing spells treat as "undead" (the Lich path grants it), and constructs.
    public const string NegativeEnergyAffinity = "d5ee498e19722854198439629c1841a5";
    public const string ConstructType = "fd389783027d63343b4a5634bd81645f";

    // Healing-element blasts: the blast feature (granted to the character) and its main damage ability.
    public const string WaterBlastFeature = "560887b5187098b428364de03e628b53";
    public const string WaterBlastAbility = "e3f41966c2d662a4e9582a0497621c46";
    public const string ColdBlastFeature = "ce625487d909b154c9305e60e4fc7d60";
    public const string ColdBlastAbility = "f6d32ecd20ebacb4e964e2ece1c70826";
    public const string ElectricBlastAbility = "24f26ac07d21a0e4492899085d1302f6";
    public const string IceBlastFeature = "a8cc34ca1a5e55a4e8aa5394efe2678e";
    public const string IceBlastAbility = "519e36decde7c964d87c2ffe4d3d8459";
    public const string BlizzardBlastFeature = "52292a32bb5d0ab45a86621bac2c4c9a";
    public const string BlizzardBlastAbility = "27f582dcef8206142b01e27ad521e6a4";
    public const string SteamBlastFeature = "29e4076127a404e4ab1cde7e967e1047";
    public const string SteamBlastAbility = "08eb2ade31670b843879d8841b32d629";
    public const string MudBlastFeature = "6e33cde96209b5a4f9596a6e509de532";
    public const string MudBlastAbility = "3236a9e26e23b364e8951ee9e92554e8";
    public const string ChargedWaterBlastFeature = "9b7bf2754e2012e4dac135fd6c782fac";
    public const string ChargedWaterBlastAbility = "40681ea748d98f54ba7f5dc704507f39";
    public const string ThunderstormBlastFeature = "295080cf4691df9438f58ff5ce79ee65";
    public const string ThunderstormBlastAbility = "fc432e7a63f5a3545a93118af13bcb89";
}
