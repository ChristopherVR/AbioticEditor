using AbioticEditor.Core.Compatibility;
using AbioticEditor.Core.Saves;
using UeSaveGame.PropertyTypes;

namespace AbioticEditor.Core.WorldSaves;

public static partial class WorldSaveWriter
{
    /// <summary>Whether this metadata save has an editable list of at least two mod.io mods.</summary>
    public static bool CanReorderMods(WorldSaveData data) => ModOrderProperty(data) is not null;

    /// <summary>Changes the world's gameplay mod order, preserving the enabled mod IDs.</summary>
    public static void ApplyModLoadOrder(WorldSaveData data, IReadOnlyList<long> order)
    {
        if (ModOrderProperty(data) is not { Value: long[] existing } property
            || !WorldModLoadOrder.HasSameMods(existing, order))
        {
            throw new InvalidOperationException("A mod load order must contain exactly the mods enabled for this world.");
        }

        property.Value = order.ToArray();
    }

    private static ArrayProperty? ModOrderProperty(WorldSaveData data)
    {
        if (SaveVersionRegistry.KindOf(data.Raw) != SaveKind.Metadata
            || data.Raw.Properties.FindByPrefix("LastUsedModIds")?.Property is not ArrayProperty
                { Value: long[] { Length: >= 2 } ids } property)
        {
            return null;
        }

        return ids.All(id => id > 0) && ids.Distinct().Count() == ids.Length ? property : null;
    }
}
