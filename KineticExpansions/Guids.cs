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
}
