using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Optional Kineticist Elements Expanded support: the wood element heals the living, so wood becomes a
/// legal first element and every wood-family blast gets a Restorative version. KEE builds its blueprints
/// after BlueprintsCache.Init, so this runs from a later hook and patches the already-built Chirurgeon
/// blueprints that list Restorative abilities.
/// </summary>
internal static class ChirurgeonKee
{
    // GUIDs from KEE's blueprints.txt (KEE 3.3.2). Kept here, not in GameRefs, so BlueprintCheck does not
    // report them as missing when KEE is not installed.
    internal const string ElementalFocusWood = "738e456aa18543a88027e4e8459d3b87";
    private const string ElementalFocusAether = "6aa8a023fc1d4dadb6c27cc01b7bf48d";
    private const string ElementalFocusVoid = "8993ff38adce4d758e9f48cc010b930f";

    private static readonly HealingBlast[] Blasts =
    {
        new("Wood", "b8d12c67c67a44c383382b5e62b4460d", "97e5b81c049147418ab2faa05c45d19e", HealsWhom.Living,
            Guids.RestorativeWoodBase, Guids.RestorativeWoodAbility,
            new FormGuids(Guids.RestorativeWoodLifeline, Guids.RestorativeWoodMendingWave, Guids.RestorativeWoodLingeringMend, Guids.RestorativeWoodPurgingFlow, Guids.RestorativeWoodSecondBreath)),
        new("Positive", "e61724bb0727488f97b84164590846cd", "54beb778985445a0a89113ede52b313d", HealsWhom.Living,
            Guids.RestorativePositiveBase, Guids.RestorativePositiveAbility,
            new FormGuids(Guids.RestorativePositiveLifeline, Guids.RestorativePositiveMendingWave, Guids.RestorativePositiveLingeringMend, Guids.RestorativePositivePurgingFlow, Guids.RestorativePositiveSecondBreath)),
        new("Verdant", "46703587324247a08bc45992f77c8b16", "2862a629a1ad4ddb9439d287cbb2a48d", HealsWhom.Living,
            Guids.RestorativeVerdantBase, Guids.RestorativeVerdantAbility,
            new FormGuids(Guids.RestorativeVerdantLifeline, Guids.RestorativeVerdantMendingWave, Guids.RestorativeVerdantLingeringMend, Guids.RestorativeVerdantPurgingFlow, Guids.RestorativeVerdantSecondBreath)),
        new("Autumn", "47d82c872f87444bbe7a109fa086ba87", "b2a2f0376759441cba623407b094b14b", HealsWhom.Living,
            Guids.RestorativeAutumnBase, Guids.RestorativeAutumnAbility,
            new FormGuids(Guids.RestorativeAutumnLifeline, Guids.RestorativeAutumnMendingWave, Guids.RestorativeAutumnLingeringMend, Guids.RestorativeAutumnPurgingFlow, Guids.RestorativeAutumnSecondBreath)),
        new("Spring", "7b74373443c145a4b08e71c2bd8d5699", "0e8eef22108d45849f46e8bb512f1148", HealsWhom.Living,
            Guids.RestorativeSpringBase, Guids.RestorativeSpringAbility,
            new FormGuids(Guids.RestorativeSpringLifeline, Guids.RestorativeSpringMendingWave, Guids.RestorativeSpringLingeringMend, Guids.RestorativeSpringPurgingFlow, Guids.RestorativeSpringSecondBreath)),
        new("Summer", "133df13895884033b4e77b595c48ce68", "2e838c456419460c9e50a50a4b9d3daa", HealsWhom.Living,
            Guids.RestorativeSummerBase, Guids.RestorativeSummerAbility,
            new FormGuids(Guids.RestorativeSummerLifeline, Guids.RestorativeSummerMendingWave, Guids.RestorativeSummerLingeringMend, Guids.RestorativeSummerPurgingFlow, Guids.RestorativeSummerSecondBreath)),
        new("Winter", "b8cb2c99f1194de5af1109835ce7645b", "cab7dca922f94e3d971ce6b076b23750", HealsWhom.Living,
            Guids.RestorativeWinterBase, Guids.RestorativeWinterAbility,
            new FormGuids(Guids.RestorativeWinterLifeline, Guids.RestorativeWinterMendingWave, Guids.RestorativeWinterLingeringMend, Guids.RestorativeWinterPurgingFlow, Guids.RestorativeWinterSecondBreath)),
    };

    /// <summary>Entropic (time + void), built by the Time element's late step when KEE is present: rewinds any creature's harm.</summary>
    private static IEnumerable<HealingBlast> TimeEntropic()
    {
        if (Main.TimeReady && Time.TimeBlasts.Built.TryGetValue(Time.TimeBlastKey.Entropic, out var entropic))
        {
            yield return HealingBlasts.TimeHealingBlast("Entropic", entropic, HealingBlasts.TimeGuids.Entropic);
        }
    }

    /// <summary>Rot (acid + wood), built by the acid element's late step when KEE is present: heals the living.</summary>
    private static IEnumerable<HealingBlast> AcidRot()
    {
        if (Main.AcidReady && Acid.AcidBlasts.Built.TryGetValue(Acid.AcidBlastKey.Rot, out var rot))
        {
            yield return new HealingBlast("Rot", Guids.RotBlastFeature, rot.Plain.AssetGuid.ToString(), HealsWhom.Living,
                Guids.RestorativeRotBase, Guids.RestorativeRotAbility,
                new FormGuids(Guids.RestorativeRotLifeline, Guids.RestorativeRotMendingWave, Guids.RestorativeRotLingeringMend,
                    Guids.RestorativeRotPurgingFlow, Guids.RestorativeRotSecondBreath));
        }
    }

    public static void Configure()
    {
        if (!BlueprintTool.TryGet<BlueprintFeature>(ElementalFocusWood, out _))
        {
            Main.Log.Log("KEE not found, skipping wood/positive for the Kinetic Chirurgeon.");
            return;
        }

        foreach (var focus in new[] { ElementalFocusAether, ElementalFocusVoid })
        {
            if (BlueprintTool.TryGet<BlueprintProgression>(focus, out _))
            {
                ProgressionConfigurator.For(focus)
                    .AddPrerequisiteNoArchetype(Guids.ChirurgeonArchetype, GameRefs.KineticistClass)
                    .Configure();
            }
        }

        int basesBefore = HealingBlasts.AllRestorativeBases.Count;
        int abilitiesBefore = HealingBlasts.AllRestorativeAbilities.Count;
        var present = Blasts.Concat(AcidRot()).Concat(TimeEntropic()).Where(b => BlueprintTool.TryGet<BlueprintAbility>(b.BlastAbility, out _)).ToList();
        foreach (var blast in present)
        {
            HealingBlasts.Create(blast);
        }
        var newBases = HealingBlasts.AllRestorativeBases.Skip(basesBefore).ToList();
        var newAbilities = HealingBlasts.AllRestorativeAbilities.Skip(abilitiesBefore).ToList();

        var feature = FeatureConfigurator.For(Guids.RestorativeBlastFeature)
            .SetDescription("Chirurgeon.RestorativeBlast.DescriptionKee");
        foreach (var blast in present)
        {
            feature.AddFeatureIfHasFact(checkedFact: blast.BlastFeature, feature: blast.BaseGuid);
        }
        feature.Configure();

        foreach (var substance in new[] { Guids.BolsteringBuff, Guids.WardingBuff, Guids.RestorativeLesserBuff, Guids.RestorativeBuff, Guids.RestorativeGreaterBuff })
        {
            AppendBurnTargets(substance, newBases);
        }
        foreach (var kind in Metahealer.All)
        {
            foreach (var buff in new[] { kind.Buff, kind.CheaperBuff })
            {
                AppendBurnTargets(buff, newBases);
                AppendMetamagicTargets(buff, newBases.Concat(newAbilities));
            }
        }

        Main.Log.Log($"KEE found: added {present.Count} Restorative wood-family blasts.");
        BlueprintCheck.Run();
    }

    private static void AppendBurnTargets(string buffGuid, IEnumerable<string> abilities)
    {
        var modifier = BlueprintTool.Get<BlueprintBuff>(buffGuid).GetComponent<AddKineticistBurnModifier>();
        modifier.m_AppliableTo = modifier.m_AppliableTo
            .Concat(abilities.Select(BlueprintTool.GetRef<BlueprintAbilityReference>))
            .ToArray();
    }

    private static void AppendMetamagicTargets(string buffGuid, IEnumerable<string> abilities)
    {
        var metamagic = BlueprintTool.Get<BlueprintBuff>(buffGuid).GetComponent<AutoMetamagic>();
        metamagic.Abilities.AddRange(abilities.Select(BlueprintTool.GetRef<BlueprintAbilityReference>));
    }
}
