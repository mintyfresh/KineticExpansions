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
    public const string TypeIdRecentlyDeadAllyTarget = "7aca6b640fa34010b0614e2df9cff1c1";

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

    // Healing form infusions: features, Lingering Mend's fast-healing buff, and one variant per blast.
    public const string LifelineInfusion = "a54398c23e5d4978a0aa3415ad11c1a2";
    public const string MendingWaveInfusion = "0add9c0411144c0bb68084e3564f128c";
    public const string LingeringMendInfusion = "6e5234189d014208a7923bb8f0d8979d";
    public const string PurgingFlowInfusion = "89d682ba7c364364a46e0a08f2a88323";
    public const string SecondBreathInfusion = "79ef66a5d21f4fb79cdba4c65baa5b69";
    public const string LingeringMendBuff = "ff1cdacfb3d347f1b59208d0fd5222b6";
    public const string RestorativeWaterLifeline = "ac59d4f65deb43679732f7e6881618e9";
    public const string RestorativeWaterMendingWave = "96d4d897a77440dc903111ee4173255b";
    public const string RestorativeWaterLingeringMend = "654b20f87dbe40caa0378d21303cd3a7";
    public const string RestorativeWaterPurgingFlow = "8335964fbf17499fb1a766e364c66a0b";
    public const string RestorativeWaterSecondBreath = "b20615236a614aeb93b14c6be030edde";
    public const string RestorativeColdLifeline = "cb6495c35e4d477fa886c5ed5e82385b";
    public const string RestorativeColdMendingWave = "767c2e444f3941c4aa0f87cd5a216517";
    public const string RestorativeColdLingeringMend = "9015d2a4b2f248e88422d80a6c256962";
    public const string RestorativeColdPurgingFlow = "8138c654d313428697d2c602f7f38407";
    public const string RestorativeColdSecondBreath = "8f59ca2d4b47403fa7b986dc8a3fc493";
    public const string RestorativeElectricLifeline = "8e9f7398e89f462d9730074a97edc60f";
    public const string RestorativeElectricMendingWave = "2d9d7bacbbdb4a1fada79c0e2fbce6f4";
    public const string RestorativeElectricLingeringMend = "5723f5e7d2be4f15b34c4d0783014e7d";
    public const string RestorativeElectricPurgingFlow = "29c675f8a7dd49ceb440a51bb47cdc11";
    public const string RestorativeElectricSecondBreath = "9efb91e9b7124c00a8bb32bdac4c9139";
    public const string RestorativeIceLifeline = "7ec427f9e33f4d228b9aac656938d0b3";
    public const string RestorativeIceMendingWave = "2160f727b1484642a428d50f36420973";
    public const string RestorativeIceLingeringMend = "a5daba646f8b41d6b828cb62f91d122e";
    public const string RestorativeIcePurgingFlow = "d76f429e3deb4c378aa4df5b72129dcd";
    public const string RestorativeIceSecondBreath = "fadaaeb9ccd045d88926ed06690ed9a9";
    public const string RestorativeBlizzardLifeline = "5f24274382b34dd791927ec94cc46d82";
    public const string RestorativeBlizzardMendingWave = "f9c95b50dc4f4339a24930ba09c4f012";
    public const string RestorativeBlizzardLingeringMend = "beb9c6c5e5284d17a2c540b9674c9592";
    public const string RestorativeBlizzardPurgingFlow = "9480748840d945b09ec1fdd0fa22cbd0";
    public const string RestorativeBlizzardSecondBreath = "a363e8a78b1647c99549459e75ecba7b";
    public const string RestorativeSteamLifeline = "279430909cd04c82822e453018439ea8";
    public const string RestorativeSteamMendingWave = "a3b776c5f383450694f6c9e804fdd271";
    public const string RestorativeSteamLingeringMend = "ade4fa2df3174f85b121c544834c4128";
    public const string RestorativeSteamPurgingFlow = "c84ad71a9682455bac6cf375f11ced21";
    public const string RestorativeSteamSecondBreath = "308719fdd0824dd5a57fc73c3d1cbaf5";
    public const string RestorativeMudLifeline = "858f8f31161b4097aaa13586c74a2af8";
    public const string RestorativeMudMendingWave = "bdd4f2c344a44fcf8c770a6620afc7ed";
    public const string RestorativeMudLingeringMend = "38208df01d754e418087b6988915e4fd";
    public const string RestorativeMudPurgingFlow = "2b620070cdad418c871b215ac96670e5";
    public const string RestorativeMudSecondBreath = "c029312133c04920acc6e1abd4f5a221";
    public const string RestorativeChargedWaterLifeline = "20f3b240d858406fb0831477ba025798";
    public const string RestorativeChargedWaterMendingWave = "59d2d6fb99e948bb8621e5a22e4ffd8c";
    public const string RestorativeChargedWaterLingeringMend = "c672775940844e54a6a29b199285507c";
    public const string RestorativeChargedWaterPurgingFlow = "a21de949f9774dedbc95b9e42ba77438";
    public const string RestorativeChargedWaterSecondBreath = "5ec4804580c741d2a41441e724a1b01e";
    public const string RestorativeThunderstormLifeline = "20a2bdc73d07491d8bca7d6973aa0856";
    public const string RestorativeThunderstormMendingWave = "a2294476819f49248a4858116ac829f4";
    public const string RestorativeThunderstormLingeringMend = "9e183b4c6e9945969393486e9efb7420";
    public const string RestorativeThunderstormPurgingFlow = "8fb27ff9720d459aa6e57a88bdae9fc2";
    public const string RestorativeThunderstormSecondBreath = "09809190d07b4b859860b9b96c5663f8";

    // Healing substance infusions: feature, toggle ability and toggle buff each, plus effect buffs.
    public const string BolsteringInfusion = "9b93c0e379554582902f915d526db1b8";
    public const string BolsteringAbility = "d32b884a0cbc45278fc019b35c1dcf01";
    public const string BolsteringBuff = "4a32a5a241c146fda63c5c9fcc6297a6";
    public const string WardingInfusion = "a7c1f44a170248f5a64f8906bf4e5d76";
    public const string WardingAbility = "f4dccb8b2b824fd8b98965fb9e227f11";
    public const string WardingBuff = "80cf09fa3a7748bf8fe5190476c02375";
    public const string RestorativeLesserInfusion = "639168af32fc4bbcb2d63ba4fe0de77d";
    public const string RestorativeLesserAbility = "3c81af7864874edeabbbe66a03dffe5f";
    public const string RestorativeLesserBuff = "a3e533f3f5494eda9bdf082c9a1f971a";
    public const string RestorativeInfusion = "3682d0b29b4746bfb38b628559ef81c2";
    public const string RestorativeAbility = "a5c8add72187445d93e654c2fb367b39";
    public const string RestorativeBuff = "e91c50de91114f0b801499f8f75f5e10";
    public const string RestorativeGreaterInfusion = "99dfb4edb67f42a9a3a4a41e28ec1af0";
    public const string RestorativeGreaterAbility = "1287fed5513b4927adf7db7d171926e7";
    public const string RestorativeGreaterBuff = "1a8844003b704fbebfd59b4a47e33ee7";
    public const string WardingEffectBuff = "5087926be22f457ea7194c5a03a207de";
    public const string BolsteringTempHpBuff = "66906370958847f9ae0ea3244c177390";

    // Metahealer: metakinesis restricted to Restorative abilities, and its level-19 master selection.
    public const string MetahealerEmpowerFeature = "a9f1a25b8d6b45c0bcd073071f25801a";
    public const string MetahealerEmpowerAbility = "36015d2bb8a145c39a141a10e5ccdf86";
    public const string MetahealerEmpowerBuff = "aa5d681599884ff5b7af44b4badc6381";
    public const string MetahealerEmpowerCheaperAbility = "59d146b464f24f7e88b63b9b5ec9e902";
    public const string MetahealerEmpowerCheaperBuff = "b59cff95caa4458a8ad4c95c6ed79dd8";
    public const string MetahealerMasterEmpower = "5203fe969862441d887b844dabdfb4cc";
    public const string MetahealerMaximizeFeature = "50c0184944224509a2446171237314db";
    public const string MetahealerMaximizeAbility = "4917ebe85c88462a820f75417e9b5910";
    public const string MetahealerMaximizeBuff = "67201e901bf048afbe26fbb3a91b6299";
    public const string MetahealerMaximizeCheaperAbility = "a9d3fb70811c4cc5a655a396e535aadc";
    public const string MetahealerMaximizeCheaperBuff = "33e9618b95d445a4b59b96be99250fcb";
    public const string MetahealerMasterMaximize = "ae7e8b06d9d64729a9b5dd0525c29f7f";
    public const string MetahealerQuickenFeature = "7301a0c895144afabcb9e1b1e41ccb4d";
    public const string MetahealerQuickenAbility = "a5894fce8eaf400992afa729baf3de7f";
    public const string MetahealerQuickenBuff = "8dfccabae1904e7ba3a2ccf841db04fe";
    public const string MetahealerQuickenCheaperAbility = "2f67467467274779babb2149b3a4e810";
    public const string MetahealerQuickenCheaperBuff = "af4628621b0b47c1bb1d05ac72b33969";
    public const string MetahealerMasterQuicken = "dfcd334838324fea8e2742fe64388c7d";
    public const string MetahealerMasterSelection = "55c9bf08eafd4e4f811782f89f58e7fe";

    // Healing Buffer: burn pool for Restorative abilities (2 at 6, +2 at 11 and 16).
    public const string HealingBufferResource = "b24e62afa39a4fe397b6633ba579b174";
    public const string HealingBufferFeature = "0763782ace8047378d7d676fa47ceb38";
    public const string HealingBufferIncrease11 = "0cbad35e920c4476afcfefb2e37952cb";
    public const string HealingBufferIncrease16 = "0a69442621ff49148734b89325b97fa6";

    // KEE (optional): Restorative blasts for the wood element's blasts.
    [NeedsKee] public const string RestorativeWoodBase = "78fc91024d184469b7d438358bc2062e";
    [NeedsKee] public const string RestorativeWoodAbility = "99370532459848ba90dfe927cdaed5c4";
    [NeedsKee] public const string RestorativeWoodLifeline = "64c3b2859690456baa5008044c442ede";
    [NeedsKee] public const string RestorativeWoodMendingWave = "dc4f9af7830c4bfdbdfa6bbc854062f6";
    [NeedsKee] public const string RestorativeWoodLingeringMend = "1996c6c937cb49218d31d77034b12bd8";
    [NeedsKee] public const string RestorativeWoodPurgingFlow = "0c44135c2b4f44a18e456f40bedab919";
    [NeedsKee] public const string RestorativeWoodSecondBreath = "015eb89cb0c247d1950e0614284a2c82";
    [NeedsKee] public const string RestorativePositiveBase = "2cdcfc25bcb84764a0bae99d16f08999";
    [NeedsKee] public const string RestorativePositiveAbility = "2b45062e02e04a4aa021fff314e06637";
    [NeedsKee] public const string RestorativePositiveLifeline = "19823bd31c80405598916e8378e1b685";
    [NeedsKee] public const string RestorativePositiveMendingWave = "a3dc55d257144f2e8c9e6df981d73ffd";
    [NeedsKee] public const string RestorativePositiveLingeringMend = "5432a5cc189348bda8cb64702227258d";
    [NeedsKee] public const string RestorativePositivePurgingFlow = "c5acd621faab4579b80e8bcdac157ec8";
    [NeedsKee] public const string RestorativePositiveSecondBreath = "b25f9b08cf5649dcabbd341989e800e9";
    [NeedsKee] public const string RestorativeVerdantBase = "a9bb58bdc7594ebc8c96b22c574fd27d";
    [NeedsKee] public const string RestorativeVerdantAbility = "3b06e4bf5f534cac9cd5e3e73aaf7669";
    [NeedsKee] public const string RestorativeVerdantLifeline = "01ed0ebc1155482cbb9778941dc1656d";
    [NeedsKee] public const string RestorativeVerdantMendingWave = "3920ca262bae428e80225e66cccf2832";
    [NeedsKee] public const string RestorativeVerdantLingeringMend = "17d29df313c942399ed282dfbea57afe";
    [NeedsKee] public const string RestorativeVerdantPurgingFlow = "711848396cff41daa2a5586c0ed4af12";
    [NeedsKee] public const string RestorativeVerdantSecondBreath = "545c0ef844f84011ba456d6f12a3be66";
    [NeedsKee] public const string RestorativeAutumnBase = "922970446dd4415aa1a0ec9b969a47a8";
    [NeedsKee] public const string RestorativeAutumnAbility = "b49c1f80f6134a4cafda9f5d2dbea8eb";
    [NeedsKee] public const string RestorativeAutumnLifeline = "5ea324f0ea1d4fd4b6802ba021da8acf";
    [NeedsKee] public const string RestorativeAutumnMendingWave = "b03b5e349e25487f81a2166b170d5261";
    [NeedsKee] public const string RestorativeAutumnLingeringMend = "4571fc692bb54cce9b4258979fdeef3b";
    [NeedsKee] public const string RestorativeAutumnPurgingFlow = "ab3b0860e71342da978eec4c6250a5d4";
    [NeedsKee] public const string RestorativeAutumnSecondBreath = "9d1c92b03ca3466699165da8630d0a3f";
    [NeedsKee] public const string RestorativeSpringBase = "b7f435c51a5d4a018739a0ebceb9540f";
    [NeedsKee] public const string RestorativeSpringAbility = "3a182bb86f9f454db92633d58ffe11b2";
    [NeedsKee] public const string RestorativeSpringLifeline = "387a5b3552b8465cbdc622c48453fa81";
    [NeedsKee] public const string RestorativeSpringMendingWave = "cd70c385242943dab1f76a3a6d9a896b";
    [NeedsKee] public const string RestorativeSpringLingeringMend = "1977918247ff45ae91da1a4fb37260e4";
    [NeedsKee] public const string RestorativeSpringPurgingFlow = "aa9f30b145c74847acea0c78d9dbb476";
    [NeedsKee] public const string RestorativeSpringSecondBreath = "99d965f2bf6d4df7a34794c9a30e7093";
    [NeedsKee] public const string RestorativeSummerBase = "9bdae0bf327b41a794d9e956a328c0f6";
    [NeedsKee] public const string RestorativeSummerAbility = "f8d106eca32d4e6b8296b606a0eca244";
    [NeedsKee] public const string RestorativeSummerLifeline = "f88a1d97bcd4447caa8517ea49a827fa";
    [NeedsKee] public const string RestorativeSummerMendingWave = "bfcddfeaa91948428ead901bc3ac1508";
    [NeedsKee] public const string RestorativeSummerLingeringMend = "28d985d6660241fcbaeaed0ea26e3264";
    [NeedsKee] public const string RestorativeSummerPurgingFlow = "a7e63f8cbc164e6e9337d15c5308bcab";
    [NeedsKee] public const string RestorativeSummerSecondBreath = "64865f1c86ba48c8b58e0c38649e1d8c";
    [NeedsKee] public const string RestorativeWinterBase = "94a5eb48761f4ff3a9d002c161f8183f";
    [NeedsKee] public const string RestorativeWinterAbility = "0d082f4e7bc04956b5ccc58560ed74c4";
    [NeedsKee] public const string RestorativeWinterLifeline = "979e59ae8e15404ab40553672b37d983";
    [NeedsKee] public const string RestorativeWinterMendingWave = "896ef2ebb9a74a88a443ee30abd63a6e";
    [NeedsKee] public const string RestorativeWinterLingeringMend = "8046287460ac490dac795f0746d168db";
    [NeedsKee] public const string RestorativeWinterPurgingFlow = "b924e6f811cd4aacb573d896178f1831";
    [NeedsKee] public const string RestorativeWinterSecondBreath = "c313503077514427a71844a757e529e1";

    // Draconic Conduit
    public const string ConduitArchetype = "4e2ccafab4fb4575ae6dc25066b38e12";
    public const string ConduitBurnFeature = "7a9cf6fb927042d4bf3cdef899f75562";
    public const string ConduitMaxBurnResource = "bb53c89084644c16bfb8aa9982e03741";
    public const string ConduitBurnBuff = "5ec5b891b9194e7c9734bcb8bf6bc7a2";
    public const string ConduitMindOverMatter = "f717bc6727644611a34e1d1623511717";
    public const string ConduitColourSelection = "1ed491f689274a9786b3e65bdc27beed";
    public const string ConduitFrightfulPresenceArea = "f018d76ab54d4212ad981fc5bf59c2e8";
    public const string ConduitFrightfulPresenceBuff = "adc50812a5984e9395dabe8f79479583";
    public const string ConduitFrightfulPresenceCooldown = "78c6104da1ab45f48ac0baadd56d27bf";
    public const string TypeIdConduitTierController = "eb9f3a21a63d40d29fbaa4c55013aaa3";
    public const string TypeIdBurnScaledStatBonus = "ab03a4382b214499a9eb559879d3dd28";
    public const string ConduitOverburnBuff = "880ae769a83d4643b708dfc6586644ad";
    public const string TypeIdOverburnStats = "adedd8e57cd04ebab37e0035200bb7bb";
    public const string ConduitSpellbook = "354ad40daafd4489a98c8055440d3d17";
    public const string ConduitSpellsKnownTable = "29c2922192194b7a9ea885081bd861b3";
    public const string ConduitBloodlineSpells = "0fa38566c52149e59717973b6c5bd0f3";
    public const string TypeIdConduitSpellBonus = "7ff70c4c2f8f49619468e3560a7c5043";
    public const string DraconicReleaseFeature = "bb774399976945efab81140efd788602";
    public const string DraconicReleaseAbility = "11cb90e5cc1049db93f08786418b9b83";
    public const string DraconicReleaseBuff = "7baeffc2d67b4e939848d9f8fd9cdc61";
    public const string TypeIdDraconicReleaseTrigger = "62ee2ab8fd454ab4accad97eaea51308";

    // Conduit infusions
    public const string SorcerousSurgeFeature = "10f2acb1540643c48eabf9a57ba087e3";
    public const string SorcerousSurgeAbility1 = "66790a63d8a1488a84d2540f7b2c3024";
    public const string SorcerousSurgeAbility2 = "46c76ca6236f4406b955a1dc974431fe";
    public const string SorcerousSurgeAbility3 = "0a5e837645694f6e81f7eca11c8397dc";
    public const string SorcerousSurgeAbility4 = "172c60ac738d4dbda6a131aca7ff3632";
    public const string SorcerousSurgeBuff1 = "2316acb4371d4869a97abbf7c6853df3";
    public const string SorcerousSurgeBuff2 = "cb9707c7949c486ebcf904e4ec24c17d";
    public const string SorcerousSurgeBuff3 = "a147d800430d46bdb2644d4f2463a3c9";
    public const string SorcerousSurgeBuff4 = "7457c148e2274e29b947c26595fedf78";
    public const string FrightfulBlastFeature = "ee4c09c72d16458c861a4faefd604712";
    public const string FrightfulBlastAbility = "532204c2cb5744d4840a0832636376d5";
    public const string FrightfulBlastBuff = "61b53554d8824f94aeb4df5d05f54ca4";
    public const string BreathBurstFeature = "8dc3d6fa66b94908b8120dd58b902e59";
    public const string WyrmsMantleFeature = "040d0300e2a045f0a70d5ff5a3973c27";
    public const string WyrmsMantleAbility = "c7abc326d7724186a757370ad550da3c";
    public const string TypeIdSorcerousSurgeAction = "4ba91798eea8405b9bbaeca58891db1b";
    public const string TypeIdConduitSlotRestriction = "14479cc3651b47219ac4dda53b881c67";
    public const string TypeIdCasterAscendant = "f8ecad87edb04a099c1bc6e61ace8a97";
    public const string TypeIdWyrmsMantleAction = "8aa50964907c4b618be19837516ce4e9";
    public const string TypeIdAscendanceTick = "74c7188141574a02ba20f8e320509c59";
    public const string TypeIdPrerequisiteArchetypeNeedsFeature = "0ae29da649a54b38a77e429e0182be97";

    // Kinetic Cutthroat
    public const string CutthroatArchetype = "3c91fbc434f34777872a3fd665c258ff";
    public const string CutthroatProficiencies = "54356f2933264282a6da2f7bd0641646";
    public const string CutthroatSneakFlag = "e9533ee93f4f40ed8f9caa4759c59927";
    public const string TypeIdRogueOrCutthroatParams = "2f3e0c02d73d49e48c46e46547b2b54a";
    public const string PrecisionOverflowFeature = "f907e82bc2204122b1f145d9ad76e6d2";
    public const string TypeIdPrecisionOverflowBonus = "0c6e6633e9614355bd542af54a09b881";
    public const string OpportunistsFlowFeature = "c2cdc99ba9fe49f78cf8400bdc0c2743";
    public const string OpportunistsFlowBuff = "426c9a553c30401ebd40d261c93fe763";
    public const string TypeIdOpportunistsFlowTrigger = "e152c09c5b984536ad0907120fecb962";
    public const string TypeIdOpportunistsFlowDiscount = "189725667c4843f8b965245a29107cd8";
    public const string TypeIdOpportunistsFlowGatheredPower = "1f5cb977042949da96015adaa0a49de8";
    public const string ChargedSteelFeature = "410695c7c9ed4d4499aa4c853506368a";
    public const string ChargedSteelPaidBuff = "97ddb2fb0e284e38b6ef2b962e544ef4";
    public const string OpportunistsEdgeBuff = "81365cc81fa14c3ea89869116562aa6d";
    public const string TypeIdChargedSteelStrike = "27f0346be63f4e6ab3d74826ee17b8f2";
    public const string TypeIdQualifyingWeaponRestriction = "19be602a4fcb4153b340211eb3fe897b";
    public const string TypeIdChargedSteelToggleGrants = "7ab94a95f05449c898c2e1d6df24fe9a";
    public const string KineticMisdirectionFeat = "37280d4af64c425bb7aac1339e9da90a";
    public const string TypeIdKineticMisdirectionBonus = "a1821ed467d74b7db002f6cf72d8ccf7";

    // Cutthroat infusions
    public const string CutthroatFeintInfusion = "cadfde554a664350b0ae183e68c230c4";
    public const string CutthroatFeintAbility = "81b690606593440d96397444ab89732d";
    public const string CutthroatFanOfKnivesInfusion = "35ce54baae6d473f96de82757592834b";
    public const string CutthroatFanOfKnivesAbility = "cc5889f7802c45fa89683f65c951ab1f";
    public const string CutthroatShadowstepStrikeInfusion = "a09d6ccd1a0d418fb601ac75efac3376";
    public const string CutthroatShadowstepStrikeAbility = "6abba9f52bfa418eaa258f3cfaf9ad18";
    public const string CutthroatOpportunistsEdgeInfusion = "79d82b8c0f7a4d59a2eac67cb3c53cfd";
    public const string CutthroatOpportunistsEdgeAbility = "d392ebd4cc0b4b81aefbb6863371c077";
    public const string CutthroatWhirlingSteelInfusion = "319088f107114e9d811ec0f23f723a8c";
    public const string CutthroatWhirlingSteelAbility = "424ef6309aee4d168dd61cbd9f873b55";
    public const string CutthroatThousandCutsInfusion = "6a3e4b7cac2a445d80076fe46f3edb13";
    public const string CutthroatThousandCutsAbility = "7ec313eeccb24670be8fee5d5c8ca189";
    public const string ThousandCutsBuff = "0e05577b8f32491e93484dd44ab5e9c8";
    public const string ThousandCutsPenaltyBuff = "72323b692f5d40f2a48c3d555a099fbd";
    public const string TypeIdFanOfKnivesAttack = "9d66e7592d1641d0b102dfdb49974843";
    public const string TypeIdThousandCutsTrigger = "c20df7d8463440ff85281f74850c8043";
    public const string TypeIdOpportunistsEdgeExpiry = "97836d05ab0e4b7897b34ccabe33b050";

    // Acid element
    public const string AcidFocus = "a890757b33584638b81a732041a7e7c6";
    public const string AcidKnightFocus = "f2a5f310dfa74da5a4f542b52679203e";
    public const string AcidBlastProgression = "aa29cba49db142f69e091d1b1b518674";
    public const string AcidBlastFeature = "39baa1e03aa543d7964ab436673a334e";
    public const string AcidBlastBase = "1e32f312d91a4717bd783f421dc5fa7d";
    public const string AcidKineticBladeFeature = "51967a56f8d1426db124b79b696347f0";
    public const string AcidClassSkills = "3194b54c7911431cb3c3c7b47a066c8f";
    public const string AcidSecondaryElement = "8b931eb7895646a7a278682c700d1140";
    public const string AcidThirdElement = "ebefb5ae917f440e96decc508c1e71d6";
    public const string AcidProjectile = "8cdccbaccae44819bfe8711e66572d30";
    public const string AcidLineProjectile = "f7db35feb2024f8f839f9617ae12aaad";
    public const string AcidConeProjectile = "4745d9c725a34b19aeceb35d13c80c16";
    public const string CausticBlastBase = "8acb9b6ca991419089845b1ba4bfd229";
    public const string CausticBlastFeature = "a237d4763587426b8b03384dc87fa8f8";
    public const string CausticKineticBladeFeature = "3401806ebd9c49cca047d7b2810d13c0";
    public const string SearingAcidBlastBase = "5660ad81525d4774a6f4c95f36f0aaac";
    public const string SearingAcidBlastFeature = "ed3004fb35ee4d46bea3c2c7390538ac";
    public const string SearingAcidKineticBladeFeature = "02502995f90f4be981d60ba40cb29a86";
    public const string DissolutionBuff = "469e7f4a3d7e44f89d131a87184c00e8";
    public const string SludgeBlastBase = "e43163648ac94e4d92d8a0415e0c63d8";
    public const string SludgeBlastFeature = "9989b48e9c4f4d67a1e9b948e09111c2";
    public const string SludgeKineticBladeFeature = "5973bb6c3f13450dadbbcdec78ea6986";
    public const string CorrosiveTideBlastBase = "f5348f3206b34d36939a4a9cb2827338";
    public const string CorrosiveTideBlastFeature = "6d0e5c6309c54dab9ec184e0016b6310";
    public const string CorrosiveTideKineticBladeFeature = "e893cb7129ef4a04afc17bc372593a97";
    public const string AcidStormBlastBase = "fb5a56035e3e4a36be66e70a7a8dbb42";
    public const string AcidStormBlastFeature = "19f97b25587a4514ae3a804f957efe44";
    public const string AcidStormKineticBladeFeature = "539ffde953d949e5b28d7ca31a52e8b7";
    public const string CausticHide = "0e1550774898412f8e6b0125312aa98a";
    public const string CausticHideAbility = "6f15b4c92ddd423a91ebed08cadcf707";
    public const string CausticHideBuff = "378e64670f5e47b0b19a4aaf5bfffd7f";
    public const string CausticHideEffect = "b92f8783d89a44aba9ce92d980b4b39d";
    public const string CausticHideResource = "e9f38f18cc1c4400bf0946de8ef31a8d";
    public const string CorrodingFeature = "ba28001f5ef144f391c7c3656d2e0ede";
    public const string CorrodingAbility = "1cb3bb0a0d7346d4a7ed734af13e6086";
    public const string CorrodingBuff = "f18277c80bbc4ceca1717715486b1722";
    public const string CorrodingPenaltyBuff = "bf5ca6d6f7294887a19602fd35631bf4";
    public const string AcidPoolFeature = "e5341ad8169741f08a471cda044d172e";
    public const string TypeIdRefreshBuffEndTime = "020f82b92f534278a550b198eae73820";
    [NeedsKee] public const string DecayBlastBase = "f2777645048c47a68ef345cfec03ddbd";
    [NeedsKee] public const string DecayBlastFeature = "4baeabbfd40c444282012a8ff04572f6";
    [NeedsKee] public const string DecayKineticBladeFeature = "374cda306bdd43c2a4e59d528503458d";
    [NeedsKee] public const string RotBlastBase = "7a85cb1b8b36466d8acea627996b2ca9";
    [NeedsKee] public const string RotBlastFeature = "6fae539a456543d1ac8fa03a3c202af8";
    [NeedsKee] public const string RotKineticBladeFeature = "1a5a41d36cfd46b9b0ae1f1860038397";
    public const string RestorativeCorrosiveTideBase = "726300d97a7b453f9b029ea5405e667f";
    public const string RestorativeCorrosiveTideAbility = "c9f94fcad6df47088bfa17f05b2cd27f";
    public const string RestorativeCorrosiveTideLifeline = "cd0c2146cb3046b68788af2978ef4b8e";
    public const string RestorativeCorrosiveTideMendingWave = "fd4e13ece6394723ab37bd1eedca9bea";
    public const string RestorativeCorrosiveTideLingeringMend = "c76472e0e9e34e1f8f60f9f8784f97cc";
    public const string RestorativeCorrosiveTidePurgingFlow = "10f39ecac24c435dbb6ebc4572be8744";
    public const string RestorativeCorrosiveTideSecondBreath = "fda213f9955b412bb799841ae8d76249";
    [NeedsKee] public const string RestorativeRotBase = "19b1942a694848f399d550d6fdf4d6c3";
    [NeedsKee] public const string RestorativeRotAbility = "c8524223b9ad446e84da9f0264321faf";
    [NeedsKee] public const string RestorativeRotLifeline = "5fcc7d73602045bc82c19c0aa714d632";
    [NeedsKee] public const string RestorativeRotMendingWave = "5e419aa11413487dafd09773f801cb27";
    [NeedsKee] public const string RestorativeRotLingeringMend = "abfedd879856439884a32bdfb11e15fa";
    [NeedsKee] public const string RestorativeRotPurgingFlow = "053d2df3774e403bb45141854c999c20";
    [NeedsKee] public const string RestorativeRotSecondBreath = "640fd6adbd7e498e90db5e58d42ab911";
    public const string AcidGatherPowerBuff = "8d6f00139bcc4b899177519210fcdf53";
    public const string AcidGatherPowerBuffEmpowered = "d65733d2548e4118b12d510249f61a0e";
    public const string AcidBonusFeat = "7cdde0643c8b49dfab148ddbed2a6cf0";
    public const string AcidBonusFeat1 = "e12249d403bf482ba100f8349de71405";
    public const string AcidBonusFeat2 = "c9d21dd656b341408de687933d511a6d";
    public const string AcidBonusFeat3 = "78aa80459ea34ae0975cfb410c167cc5";

    // Noxious and poison
    public const string NoxiousPoisonBuff = "43e0597181a14442b72fa7cd2ea267fb";
    public const string TypeIdApplyNoxiousPoison = "fbb2927c5c5b4de4b5855610b000b90b";
    public const string NoxiousBlastBase = "deab404fb44f4b3289ee326e4deaf777";
    public const string NoxiousBlastFeature = "ad05e3d077364a97a3e9ff98d72acedb";
    public const string NoxiousBlastProgression = "39601c6575264b5491c455f11d8bf174";
    public const string NoxiousKineticBladeFeature = "5560da31f3b342d6bdbcfacf92aa315d";
    public const string NoxiousProjectile = "5efa5ccfbd184c91952d3db8055e16f1";
    public const string NoxiousSphereProjectile = "98ddd5254ca54d6fbc573595f13b786a";
    public const string EarthBlastSelection = "2e358c13de47474c966021746820886a";
    public const string MetalGrantFeature = "efd40137ab414a67bb5ea74e21299447";
    public const string MiasmaBlastBase = "b6445eb336e54717ac805f7d67d06c27";
    public const string MiasmaBlastFeature = "dc399d4491314b9b9b58f8cb3ebc4970";
    public const string MiasmaKineticBladeFeature = "a14ac2f7a8904b4da040493afd44fa46";
    public const string MiasmaProjectile = "e44f01100dbd494e9fd94bf15709f572";
    public const string MiasmaLineProjectile = "7c1aa2238fd04b8399ef9c356ebca961";
    public const string VenomBlastBase = "7df99cab7d0b43c499aad6dec42b4e3c";
    public const string VenomBlastFeature = "f45b2225411f4013a6624ddbc3aaed43";
    public const string VenomKineticBladeFeature = "84b54124b4c448df96f04b41713f1f8b";
    public const string AscendantElementPoison = "5c09f5fd15794fdc82620c65b74d2c02";

    // Time element
    public const string TimeFocus = "a973603e93f74527b963c5fbdf6a079c";
    public const string TimeKnightFocus = "3e1dae81081f41ed8c8a281e42f8e9db";
    public const string TimeClassSkills = "81a2657e9c8645978b628ca149aee92b";
    public const string TemporalBlastProgression = "17ab975b6b84426fb6131d136d6c5b94";
    public const string TemporalBlastFeature = "3f502ce48aa84e8ca15a10497072fc86";
    public const string TemporalBlastBase = "5ece5e732f5940a28b73a54e470a43f7";
    public const string TemporalKineticBladeFeature = "8cb539abbf774316854ec3765dc94d6d";
    public const string TimeSecondaryElement = "90ff0abd4c2e4ef5812e73aa2d1d4d34";
    public const string TimeThirdElement = "9de901e05bb14f23b4ee340ab2f2f203";
    public const string TimeProjectile = "c6217a90cf9748a8aeabf8637b51a3c9";
    public const string TimeLineProjectile = "be00c2c4bb2e410bb9cfff74a107f2f0";
    public const string TemporalBlur = "72bb8227ceab4f709edddbab2ed5d7ac";
    public const string TemporalBlurAbility = "ce8e67d5a5f04da4b4cf653268172d79";
    public const string TemporalBlurBuff = "45902c2573f847f89e817ae8d964e81a";
    public const string TemporalBlurEffect = "659b6adfd3084f9eb240c09b2b27791b";
    public const string TemporalBlurResource = "204bd86cbe50410e9fdbd84179b8abe5";
    public const string ParadoxBlastBase = "2f7dcc25caa14ed2b87cca24442b0318";
    public const string ParadoxBlastFeature = "1898aac52d2d475e9ad30196d2c63480";
    public const string ParadoxKineticBladeFeature = "18db05d1bf274c0f9dd2ae588c115149";
    public const string WitheringBlastBase = "621957b27223436a8bb0a16de6bdff3c";
    public const string WitheringBlastFeature = "daec0b203e3b4f3baa8bfd1f81f8e796";
    public const string WitheringKineticBladeFeature = "d0a4107c8a8748b98151de53d063d706";
    public const string ErosionBlastBase = "b6aa35ff608f4f4c9ce522ad87c9934a";
    public const string ErosionBlastFeature = "47bce2a6aeae4c30b33c831925449b10";
    public const string ErosionKineticBladeFeature = "323a20b1cae94594bc2cac8586f43500";
    [NeedsKee] public const string EntropicBlastBase = "642ee132c1094ac5b022def308b3907c";
    [NeedsKee] public const string EntropicBlastFeature = "1587f92bfe86449ca5c722a101d3628f";
    [NeedsKee] public const string EntropicKineticBladeFeature = "bc321cb054fd403d9b8a6f77cc05999f";
    public const string TypeIdIgnoreReductionForBlast = "a3cfc5692adf4743ab13941db559118a";
    public const string Foresight = "69a5d12e9009496090286ecd8265fd33";
    public const string Accelerate = "d0558dbb47ca497cb90a61c37fa4aa3a";
    public const string AccelerateAbility = "fe0170d7fdc04d4181325917a2236f34";
    public const string Rewind = "7ccb7a0eeb5d41eb9e8883824e4f1179";
    public const string RewindAbility = "094d9b58241c4e8e8c9b9552e651a2c5";
    public const string RewindCooldownBuff = "b6a92c89be7745e3bce28b645358af5c";
    public const string SpatialRewind = "96483cab1f1840e28757c54f5ad6f202";
    public const string TimeSkilledBuff = "8b06cb5fc901499b98be969c17c7c6ff";
    public const string TimeBonusFeat = "f513acda548d4f3090a6d4d971384087";
    public const string TimeBonusFeat2 = "8c7efffa0244466ea5d9fc0aafd0d2bc";
    public const string TimeGatherPowerBuff = "691c2f56263a435894b8a3a748df5c30";
    public const string TimeGatherPowerBuffEmpowered = "43939669b8124b7ea6aa11a354fd1754";
    public const string TypeIdRewindRecord = "50b888faa495421495db0f826b32901a";
    public const string TypeIdRewindAction = "a326d4a080de4d4ca1b4ed53d738400f";
}

/// <summary>Marks a GUID that only resolves when Kineticist Elements Expanded is installed.</summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class NeedsKeeAttribute : Attribute
{
}
