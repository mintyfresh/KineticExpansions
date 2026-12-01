namespace System.Runtime.CompilerServices;

/// <summary>Lets C# records and init-only setters compile on net472, which lacks this type.</summary>
internal static class IsExternalInit
{
}
