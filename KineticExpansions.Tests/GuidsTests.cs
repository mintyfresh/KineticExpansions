using System.Reflection;
using System.Text.RegularExpressions;

namespace KineticExpansions.Tests;

public class GuidsTests
{
    private static List<(string Name, string Value)> AllGuids() =>
        typeof(Guids)
            .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, (string)f.GetRawConstantValue()))
            .ToList();

    [Fact]
    public void EveryGuidIsLowercase32Hex()
    {
        foreach (var (name, value) in AllGuids())
        {
            Assert.True(Regex.IsMatch(value, "^[0-9a-f]{32}$"), $"{name} = '{value}' is not 32 lowercase hex chars");
        }
    }

    [Fact]
    public void NoTwoGuidsAreEqual()
    {
        var duplicates = AllGuids().GroupBy(g => g.Value).Where(g => g.Count() > 1)
            .Select(g => string.Join(", ", g.Select(x => x.Name))).ToList();
        Assert.Empty(duplicates);
    }
}
