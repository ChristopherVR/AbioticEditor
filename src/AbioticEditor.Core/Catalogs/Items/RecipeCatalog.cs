using AbioticEditor.Core.Assets;
using CUE4Parse.UE4.Assets.Exports.Engine;
using CUE4Parse.UE4.Assets.Objects;

namespace AbioticEditor.Core.Items;

/// <summary>
/// One recipe row: which item it crafts and where it comes from. The crafted item id is
/// a row name into <c>ItemTable_Global</c>, so display names/icons resolve through
/// <see cref="ItemCatalog"/>.
/// </summary>
/// <param name="Id">Recipe row name, e.g. <c>recipe_bandage</c>.</param>
/// <param name="CreatesItemId">Row name of the crafted item (null if unreadable).</param>
/// <param name="Count">How many items one craft produces.</param>
/// <param name="Category">Recipe category enum value name, e.g. <c>Tools</c>.</param>
/// <param name="Source">Which table the row came from: Crafting, Soup, Chemistry, Brewing, or
/// Misc for rows from dynamically discovered <c>DT_*Recipes</c> tables.</param>
/// <param name="Ingredients">What the craft consumes.</param>
/// <param name="Benches">Item rows of required benches, e.g. <c>Deployable_Bench_Crafting</c>.</param>
/// <param name="CraftDurationSeconds">How long one craft of this recipe takes once the game
/// actually starts mixing/crafting it, read from the row's own <c>CraftDuration_</c> field
/// (present on chemistry, soup, and crafting recipes alike - not chemistry-specific). Null when
/// the row carries none (an older bundled registry entry from before this was read, or a genuinely
/// absent column on a modded table). This is a property of the RECIPE, not of a placed bench - a
/// bench has no separate, live-readable timer of its own beyond this (see
/// <c>DeployedCareFeatures.cs</c>'s own note that mixing progress "is available only while the
/// game is running" and is not stored in a save at all).</param>
public sealed record RecipeInfo(
    string Id,
    string? CreatesItemId,
    int Count,
    string? Category,
    string Source,
    IReadOnlyList<RecipeIngredient>? Ingredients = null,
    IReadOnlyList<string>? Benches = null,
    double? CraftDurationSeconds = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool RequiresBrewingLiquid => Source == RecipeCatalog.BrewingSource;

    // Derived from the fields above, so writing them into the bundled registry would only make
    // the download bigger and could not be read back (they have no setter).
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<RecipeIngredient> IngredientList => Ingredients ?? Array.Empty<RecipeIngredient>();
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> BenchList => Benches ?? Array.Empty<string>();
}

/// <summary>One recipe input: an item row and how many of it the craft consumes.</summary>
public sealed record RecipeIngredient(string ItemId, int Count);

/// <summary>
/// The complete recipe vocabulary, read from the game's three recipe DataTables.
/// Player saves (<c>RecipesUnlock_</c>) and the world metadata save
/// (<c>GlobalRecipesUnlocked_</c>/<c>GlobalRecipesResearched_</c>) mix rows from all
/// three: crafting (<c>recipe_*</c>), soups (<c>srecipe_*</c>) and chemistry
/// (<c>frecipe_*</c>/<c>trecipe_*</c>/<c>crecipe_*</c>).
/// </summary>
public static class RecipeCatalog
{
    public const string BrewingSource = "Brewing";
    private const string BrewingTable = "AbioticFactor/Content/Blueprints/DataTables/DT_BrewingRecipes";
    private const string BrewingStation = "Deployable_Bench_Brewing";

    private static readonly (string Path, string Source)[] Tables =
    {
        ("AbioticFactor/Content/Blueprints/DataTables/DT_Recipes", "Crafting"),
        ("AbioticFactor/Content/Blueprints/DataTables/DT_SoupRecipes", "Soup"),
        ("AbioticFactor/Content/Blueprints/DataTables/DT_ChemistryRecipes", "Chemistry"),
        (BrewingTable, BrewingSource),
    };

    /// <summary>Source label given to rows from tables found by <see cref="DiscoverExtraTables"/>.</summary>
    public const string DiscoveredSource = "Misc";

    /// <summary>
    /// True when <paramref name="assetPath"/> (a mounted pak file path like
    /// <c>AbioticFactor/Content/Blueprints/DataTables/DT_FooRecipes.uasset</c>) is named like a
    /// base-game recipe DataTable we don't already load by name. Kept as a name-shape helper;
    /// actual discovery is now struct-based (see <see cref="DiscoverExtraTables"/>), which also
    /// catches mod recipe tables under their own content root.
    /// </summary>
    public static bool IsDiscoveredRecipeTable(string assetPath)
    {
        if (!assetPath.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)) return false;
        if (!assetPath.Contains("Blueprints/DataTables/", StringComparison.OrdinalIgnoreCase)) return false;

        var name = Path.GetFileNameWithoutExtension(assetPath);
        if (!name.StartsWith("DT_", StringComparison.OrdinalIgnoreCase)) return false;
        if (!name.EndsWith("Recipes", StringComparison.OrdinalIgnoreCase)) return false;

        // Already covered by the known table list?
        foreach (var (path, _) in Tables)
        {
            if (string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Finds recipe DataTables beyond the three known ones by matching their row struct
    /// (see <see cref="ModTableDiscovery"/>), returning their package paths (no extension).
    /// This picks up both future-patch tables and mod recipe tables under any content root.
    /// With a clean install it is typically empty.
    /// </summary>
    public static IReadOnlyList<string> DiscoverExtraTables(GameAssetProvider provider)
    {
        var knownPaths = Tables.Select(t => t.Path).ToArray();

        // The three known tables may use distinct recipe row structs (crafting vs soup vs
        // chemistry); discover for each so a mod table matching any of them is picked up.
        var structNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, _) in Tables)
        {
            var s = provider.TryLoadDataTable(path)?.RowStructName;
            if (!string.IsNullOrEmpty(s)) structNames.Add(s!);
        }

        var result = new List<string>();
        var seen = new HashSet<string>(knownPaths, StringComparer.OrdinalIgnoreCase);
        foreach (var structName in structNames)
        {
            foreach (var path in ModTableDiscovery.DiscoverTablesByRowStruct(provider, structName, knownPaths))
            {
                if (seen.Add(path)) result.Add(path);
            }
        }
        return result;
    }

    /// <summary>Every recipe row name across the three tables, in table order.</summary>
    public static IReadOnlyList<string> LoadFrom(GameAssetProvider provider)
        => LoadInfosFrom(provider).Select(r => r.Id).ToList();

    /// <summary>
    /// Full recipe rows across the three tables (in table order), or an empty list when
    /// the game assets aren't available.
    /// </summary>
    public static IReadOnlyList<RecipeInfo> LoadInfosFrom(GameAssetProvider provider)
    {
        if (!provider.HasMappings) return Array.Empty<RecipeInfo>();

        var result = new List<RecipeInfo>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (path, source) in Tables)
        {
            // Before 1.6 there is no brewing table. Absence is expected; unreadable present tables still log a warning.
            if (source == BrewingSource && !provider.AssetPaths.Contains(path + ".uasset", StringComparer.OrdinalIgnoreCase)) continue;
            LoadTableInto(provider, path, source, result, seen);
        }

        // Future-proofing: pull in any DT_*Recipes tables we don't know by name yet.
        var discovered = DiscoverExtraTables(provider);
        Diagnostics.EditorLog.Info(
            "RecipeCatalog",
            $"Loaded {result.Count} recipe rows from {Tables.Length} known tables; discovered {discovered.Count} extra recipe table(s).");
        foreach (var path in discovered)
        {
            LoadTableInto(provider, path, DiscoveredSource, result, seen);
        }

        return result;
    }

    private static void LoadTableInto(
        GameAssetProvider provider, string path, string source, List<RecipeInfo> result, HashSet<string> seen)
    {
        try
        {
            var pkg = provider.LoadPackageInternal(path);
            foreach (var dt in pkg.GetExports().OfType<UDataTable>())
            {
                foreach (var kv in dt.RowMap)
                {
                    var id = kv.Key.Text;
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    result.Add(BuildInfo(id, kv.Value, source));
                }
            }
        }
        catch (Exception ex)
        {
            // A missing/unreadable table just shrinks the vocabulary.
            Diagnostics.EditorLog.Warn("RecipeCatalog", $"Failed to load recipe table '{path}'.", ex);
        }
    }

    private static RecipeInfo BuildInfo(string id, FStructFallback row, string source)
    {
        string? createsItem = null;
        var count = 1;
        string? category = null;
        var ingredients = new List<RecipeIngredient>();
        var benches = new List<string>();
        double? craftDuration = null;

        foreach (var p in row.Properties)
        {
            var name = p.Name.Text;
            if (name.MatchesUnrealProperty("CraftDuration_"))
            {
                craftDuration = p.Tag?.GenericValue switch
                {
                    int i => i,
                    float f => f,
                    double d => d,
                    byte b => b,
                    _ => (double?)null,
                };
            }
            else if (name.MatchesUnrealProperty("ItemToCreate_"))
            {
                createsItem = RowNameOf(p.Tag?.GenericValue);
            }
            else if (name.MatchesUnrealProperty("CountToCreate_"))
            {
                count = p.Tag?.GenericValue switch { int i => i, byte b => b, _ => 1 };
            }
            else if (name.MatchesUnrealProperty("Category_"))
            {
                // Enum renders as "E_RecipeCategory::NewEnumeratorX" or a friendly name
                // depending on mappings; keep the tail segment.
                var s = p.Tag?.GenericValue?.ToString();
                if (!string.IsNullOrEmpty(s))
                {
                    var idx = s.LastIndexOf(':');
                    category = idx >= 0 ? s[(idx + 1)..] : s;
                }
            }
            else if (name.MatchesUnrealProperty("RecipeItems_"))
            {
                // Array of { Item_ = row handle, Count_ = int }.
                foreach (var entry in StructArray(p.Tag?.GenericValue))
                {
                    string? itemId = null;
                    var n = 1;
                    foreach (var ep in entry.Properties)
                    {
                        if (ep.Name.Text.MatchesUnrealProperty("Item_"))
                        {
                            itemId = RowNameOf(ep.Tag?.GenericValue);
                        }
                        else if (ep.Name.Text.MatchesUnrealProperty("Count_"))
                        {
                            n = ep.Tag?.GenericValue switch { int i => i, byte b => b, _ => 1 };
                        }
                    }
                    if (!string.IsNullOrEmpty(itemId)) ingredients.Add(new RecipeIngredient(itemId!, n));
                }
            }
            else if (name.MatchesUnrealProperty("BenchesRequired_"))
            {
                if (p.Tag?.GenericValue is UScriptArray arr)
                {
                    foreach (var bp in arr.Properties)
                    {
                        var bench = RowNameOf(bp.GenericValue);
                        if (!string.IsNullOrEmpty(bench)) benches.Add(bench!);
                    }
                }
            }
        }
        // The shared row struct says Crafting for base brewing rows, but these rows are run by the
        // Brewing Station. Liquid is selected by the player, not a fixed item-table ingredient.
        if (source == BrewingSource)
        {
            benches.Clear();
            benches.Add(BrewingStation);
        }
        return new RecipeInfo(id, createsItem, count, category, source, ingredients, benches, craftDuration);
    }

    private static IEnumerable<FStructFallback> StructArray(object? value)
    {
        if (value is not UScriptArray arr) yield break;
        foreach (var p in arr.Properties)
        {
            var v = p.GenericValue;
            if (v is FScriptStruct ss) v = ss.StructType;
            if (v is FStructFallback sf) yield return sf;
        }
    }

    private static string? RowNameOf(object? value)
    {
        if (value is FScriptStruct ss) value = ss.StructType;
        if (value is not FStructFallback sf) return null;
        return sf.Properties.FirstOrDefault(p => p.Name.Text == "RowName")?.Tag?.GenericValue?.ToString();
    }
}
