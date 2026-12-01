using KineticExpansions.Conduit;

namespace KineticExpansions.Tests;

public class DraconicPairingTests
{
    private static Dictionary<string, IReadOnlyCollection<string>> BaseElements() => new()
    {
        ["fire"] = new[] { "Fire" },
        ["water"] = new[] { "Cold" },
        ["air"] = new[] { "Electricity" },
        ["earth"] = Array.Empty<string>(),
        ["wood"] = new[] { "PositiveEnergy" },
    };

    private static readonly Dictionary<string, string> Bloodlines = new()
    {
        ["red"] = "Fire", ["gold"] = "Fire", ["brass"] = "Fire",
        ["blue"] = "Electricity", ["bronze"] = "Electricity",
        ["white"] = "Cold", ["silver"] = "Cold",
        ["black"] = "Acid", ["green"] = "Acid", ["copper"] = "Acid",
    };

    [Fact]
    public void BaseContent_ReproducesSpecTable()
    {
        var pairs = DraconicPairing.Compute(BaseElements(), Bloodlines);
        Assert.Equal(new[] { "fire" }, pairs["red"]);
        Assert.Equal(new[] { "fire" }, pairs["gold"]);
        Assert.Equal(new[] { "fire" }, pairs["brass"]);
        Assert.Equal(new[] { "air" }, pairs["blue"]);
        Assert.Equal(new[] { "air" }, pairs["bronze"]);
        Assert.Equal(new[] { "water" }, pairs["white"]);
        Assert.Equal(new[] { "water" }, pairs["silver"]);
        Assert.False(pairs.ContainsKey("black"));
        Assert.False(pairs.ContainsKey("green"));
        Assert.False(pairs.ContainsKey("copper"));
    }

    [Fact]
    public void AllowedElements_OnlyThoseWithAColour()
    {
        var pairs = DraconicPairing.Compute(BaseElements(), Bloodlines);
        Assert.Equal(new[] { "air", "fire", "water" }, DraconicPairing.AllowedElements(pairs).OrderBy(e => e));
    }

    [Fact]
    public void ModdedElement_UnlocksMatchingColours()
    {
        var elements = BaseElements();
        elements["swamp"] = new[] { "Acid" };
        var pairs = DraconicPairing.Compute(elements, Bloodlines);
        Assert.Equal(new[] { "swamp" }, pairs["black"]);
        Assert.Equal(new[] { "swamp" }, pairs["green"]);
        Assert.Equal(new[] { "swamp" }, pairs["copper"]);
    }

    [Fact]
    public void BlastChoice_PhysicalOptionNeedsPairedSibling()
    {
        var options = new Dictionary<string, IReadOnlyCollection<string>>
        {
            ["waterBlast"] = Array.Empty<string>(),
            ["coldBlast"] = new[] { "Cold" },
        };
        var restricted = DraconicPairing.RestrictedOptions(options, new[] { "cold" });
        Assert.Equal(new[] { "coldBlast" }, restricted["waterBlast"]);
        Assert.False(restricted.ContainsKey("coldBlast"));
    }

    [Fact]
    public void BlastChoice_NoPairedOption_RestrictsNothing()
    {
        var options = new Dictionary<string, IReadOnlyCollection<string>>
        {
            ["a"] = Array.Empty<string>(),
            ["b"] = new[] { "Fire" },
        };
        Assert.Empty(DraconicPairing.RestrictedOptions(options, new[] { "Cold" }));
    }

    [Fact]
    public void Energies_CompareIgnoringCase()
    {
        var elements = new Dictionary<string, IReadOnlyCollection<string>> { ["fire"] = new[] { "fire" } };
        var pairs = DraconicPairing.Compute(elements, new Dictionary<string, string> { ["red"] = "FIRE" });
        Assert.Equal(new[] { "fire" }, pairs["red"]);
    }
}
