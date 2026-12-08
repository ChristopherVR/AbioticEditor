using AbioticEditor.Core.Assets;
using CUE4Parse.UE4.Assets.Objects;

namespace AbioticEditor.Core.Items;

/// <summary>One optional liquid variant from the brewing station's kicker table.</summary>
public sealed record BrewingKicker(string Id, string DisplayName, IReadOnlyList<string> BuffIds);

public static class BrewingKickerCatalog
{
    private const string Table = "AbioticFactor/Content/Blueprints/DataTables/DT_Kickers";

    public static IReadOnlyList<BrewingKicker> LoadFrom(GameAssetProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var table = provider.TryLoadDataTable(Table);
        if (table is null) return [];
        var results = new List<BrewingKicker>();
        foreach (var (row, value) in table.RowMap)
        {
            var name = value.Properties.FirstOrDefault(p => p.Name.Text.MatchesUnrealProperty("DisplayName_"))
                ?.Tag?.GenericValue?.ToString();
            if (string.IsNullOrWhiteSpace(name)) continue;
            var effects = value.Properties.FirstOrDefault(p => p.Name.Text.MatchesUnrealProperty("BuffsToApply_"))
                ?.Tag?.GenericValue as UScriptArray;
            var ids = new List<string>();
            foreach (var entry in effects?.Properties ?? [])
            {
                var handle = entry.GenericValue;
                if (handle is FScriptStruct wrapper) handle = wrapper.StructType;
                if (handle is not FStructFallback rowHandle) continue;
                var id = rowHandle.Properties.FirstOrDefault(p => p.Name.Text == "RowName")?.Tag?.GenericValue?.ToString();
                if (!string.IsNullOrWhiteSpace(id) && id != "None") ids.Add(id);
            }
            results.Add(new BrewingKicker(row.Text, name, ids));
        }
        return results;
    }
}
