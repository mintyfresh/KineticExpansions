namespace KineticExpansions.Chirurgeon;

/// <summary>
/// Text for the action bar's burn indicator. The first part reproduces the game's own format exactly;
/// a character with a Healing Buffer also sees its remaining points beside it. Free of game types so the
/// test project can compile it.
/// </summary>
internal static class BurnLabel
{
    private const string BufferColor = "#7EC8E3";

    public static string Format(int acceptedBurn, int maxBurn, int? healingBuffer)
    {
        string text = $"<size=120%><b>{acceptedBurn}</b></size>/{maxBurn}";
        return healingBuffer is int buffer ? $"{text} <color={BufferColor}>+{buffer}</color>" : text;
    }
}
