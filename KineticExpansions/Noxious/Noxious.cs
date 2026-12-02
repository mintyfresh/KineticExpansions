using BlueprintCore.Utils;
using Kingmaker.Blueprints.Classes;
using KineticExpansions.Blasts;

namespace KineticExpansions.Noxious;

/// <summary>
/// Noxious Blast and poison (docs/superpowers/specs/2026-12-01-noxious-poison-design.md): Earth's second simple
/// blast, its composites, the shared poison, and Ascendant Element (Poison). Runs after the acid element (Venom
/// is an acid composite) and before the archetypes, so their discovery sees it.
/// </summary>
internal static class Noxious
{
    private const string EarthBlastProgression = "d945ac76fc6a06e44b890252824db30a";
    private const string EarthBlastFeature = "7f5f82c1108b961459c9884a0fa0f5c4";
    private const string EarthKineticBladeFeature = "cfb2ef3aacffde141915a7d5464d3bb3";

    public static void Configure()
    {
        NoxiousVisuals.Configure();
        NoxiousPoison.Configure();
        if (NoxiousBlasts.Build(NoxiousBlastKey.Noxious, NoxiousBlasts.NoxiousBlast) == null)
        {
            throw new InvalidOperationException("Noxious Blast failed to build, so earth stays unchanged");
        }
        ConfigureProgression();
        EarthChoice.Configure();
        NoxiousComposites.Configure();
        AscendantPoison.Configure();
    }

    /// <summary>Noxious's blast progression, copied from Earth Blast's, as acid's is from fire's.</summary>
    private static void ConfigureProgression()
    {
        var progression = BlueprintCopier.Copy(BlueprintTool.Get<BlueprintProgression>(EarthBlastProgression), "NoxiousBlastProgression", Guids.NoxiousBlastProgression);
        BlueprintCopier.Repoint(progression, new Dictionary<string, string>
        {
            [EarthBlastFeature] = Guids.NoxiousBlastFeature,
            [EarthKineticBladeFeature] = Guids.NoxiousKineticBladeFeature,
        }, new Dictionary<string, string>());
        progression.LevelEntries = new[] { Acid.Acid.Entry(1, Guids.NoxiousBlastFeature) };
        progression.m_DisplayName = LocalizationTool.GetString("Noxious.Name");
        progression.m_Description = LocalizationTool.GetString("Noxious.Description");
        progression.m_Icon = Icons.Of(NoxiousBlasts.PoisonSpell);
        BlueprintCopier.Finish(progression);
    }
}
