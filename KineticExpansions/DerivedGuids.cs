using System.Security.Cryptography;
using System.Text;

namespace KineticExpansions;

/// <summary>
/// Stable blueprint GUIDs for things generated per discovered source (a bloodline, an energy, a blast). The
/// same prefix and source always give the same GUID, so saves keep working. Never change the algorithm:
/// existing saves reference GUIDs it produced.
/// </summary>
internal static class DerivedGuids
{
    public static string Of(string prefix, string source)
    {
        using var md5 = MD5.Create();
        byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes($"KineticExpansions:{prefix}:{source.ToLowerInvariant()}"));
        var text = new StringBuilder(32);
        foreach (byte b in hash)
        {
            text.Append(b.ToString("x2"));
        }
        return text.ToString();
    }
}
