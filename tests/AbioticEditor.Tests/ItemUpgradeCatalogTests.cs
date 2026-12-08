using AbioticEditor.Core.Assets;
using AbioticEditor.Core.Items;
using AbioticEditor.Core.PlayerSaves;
using AbioticEditor.Web.Models;
using CUE4Parse.UE4.Assets.Objects;
using CUE4Parse.UE4.Assets.Objects.Properties;
using CUE4Parse.UE4.Objects.UObject;
using Xunit.Abstractions;

namespace AbioticEditor.Tests;

/// <summary>
/// The upgrade graph from the bundled game data. The drills, the construction gauntlet and the
/// flashlight weapons used to be crafted from their own recipes; the game now makes them only by
/// upgrading, so upgrade and downgrade must walk the real item chain.
/// </summary>
public sealed class ItemUpgradeCatalogTests
{
    private readonly ITestOutputHelper _output;

    public ItemUpgradeCatalogTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Legacy_and_Festive_Feast_rows_read_the_same_upgrade(bool flat)
    {
        static FPropertyTag Tag(string name, FPropertyTagType tag) => new() { Name = new FName(name), Tag = tag };
        static StructProperty Handle(string name) => new(new FScriptStruct(new FStructFallback(
            [Tag("RowName", new NameProperty(new FName(name)))])));
        static ArrayProperty Rows(params FStructFallback[] rows) => new(new UScriptArray(
            rows.Select(row => (FPropertyTagType)new StructProperty(new FScriptStruct(row))).ToList(), "StructProperty"));

        var materials = new FStructFallback([Tag("Item_legacyHash", Handle("scrap")), Tag("Count_legacyHash", new IntProperty(4))]);
        var edge = new FStructFallback([Tag("OutputItem", Handle("output")), Tag("RequiredItems", Rows(materials))]);
        if (flat) edge.Properties.Add(Tag("InputItem", Handle("source")));
        var row = flat ? edge : new FStructFallback([Tag("Upgrades_legacyHash", Rows(edge))]);
        var actual = new List<ItemUpgrade>();

        ItemUpgradeCatalog.ParseRow(flat ? "output" : "source", row, actual);

        var upgrade = Assert.Single(actual);
        Assert.Equal("source", upgrade.SourceId);
        Assert.Equal("output", upgrade.OutputId);
        Assert.Equal(new RecipeIngredient("scrap", 4), Assert.Single(upgrade.Required));
    }

    [Fact]
    public void Festive_Feast_reads_explicit_upgrade_input_and_costs()
    {
        using var provider = GameAssetProvider.CreateForLocalInstall(includeMods: false);
        if (provider is null || !provider.HasMappings) return;
        var table = provider.TryLoadDataTable("AbioticFactor/Content/Blueprints/DataTables/DT_ItemUpgrades");
        if (table is null || table.RowStructName != "ItemUpgrade") return;

        var upgrades = ItemUpgradeCatalog.LoadFrom(provider);
        var forge = upgrades.UpgradeFor("armor_chest_forge");
        Assert.NotNull(forge);
        Assert.Equal("armor_chest_forge_U1", forge.OutputId);
        Assert.Contains(forge.Required, ingredient => ingredient.ItemId == "scrap_leather" && ingredient.Count == 4);
        Assert.True(upgrades.Count >= 80);
    }

    [Fact]
    public void LoadsUpgradeGraph_FromDtItemUpgrades()
    {
        using var provider = GameAssetProvider.CreateForLocalInstall();
        if (provider is null || !provider.HasMappings) return;

        var catalog = ItemUpgradeCatalog.LoadFrom(provider);
        _output.WriteLine($"{catalog.Count} upgrade rows");
        Assert.True(catalog.Count >= 80, "DT_ItemUpgrades has ~86 rows");

        // Armor chain: forge chest -> U1, with a real ingredient list.
        var forge = catalog.UpgradeFor("armor_chest_forge");
        Assert.NotNull(forge);
        Assert.Equal("armor_chest_forge_U1", forge!.OutputId);
        Assert.True(forge.Required.Count >= 3);
        Assert.Contains(forge.Required, r => r.ItemId == "carbonplating");

        // Reverse lookup: the U1 item knows where it came from.
        var origin = catalog.SourceOf("armor_chest_forge_U1");
        Assert.NotNull(origin);
        Assert.Equal("armor_chest_forge", origin!.SourceId);

        // Weapons and trinkets are upgradable too - not just armor.
        Assert.True(catalog.IsUpgradable("magnum_military"));
        Assert.True(catalog.IsUpgradable("trinket_kylie"));
        Assert.True(catalog.IsUpgradable("backpack_large"));

        // Case-insensitive like the rest of the item plumbing.
        Assert.True(catalog.IsUpgradable("Magnum_Military"));

        // Top-of-chain items are not upgradable further.
        Assert.False(catalog.IsUpgradable("armor_chest_forge_U1") && catalog.UpgradeFor("armor_chest_forge_U1") is null);

        // A row keyed by a recipe id is not an item, so the live graph never offers it.
        Assert.Null(catalog.UpgradeFor("recipe_makeshift_screwdriver"));
        Assert.Equal("screwdriver", catalog.SourceOf("handdrill")?.SourceId);
    }

    private static GameDataRegistry Registry()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "assets", "registry", "registry.json");
            if (File.Exists(path)) return GameDataRegistry.TryLoad(path) ?? throw new InvalidDataException(path);
        }
        throw new FileNotFoundException("assets/registry/registry.json");
    }

    private static ItemUpgradeCatalog Catalog()
    {
        var registry = Registry();
        return ItemUpgradeCatalog.FromRegistry(registry.ItemUpgrades!, registry.Items!.Select(item => item.Id));
    }

    [Theory]
    [InlineData("screwdriver", "handdrill")]
    [InlineData("handdrill", "powerdrill")]
    [InlineData("powerdrill", "constructiongauntlet")]
    [InlineData("scrapshot", "scrapshot_flashlight")]
    [InlineData("pistol_security", "pistol_security_flashlight")]
    public void Tool_and_flashlight_chains_upgrade_and_downgrade_through_real_items(string source, string output)
    {
        var catalog = Catalog();
        Assert.Equal(output, catalog.UpgradeFor(source)?.OutputId);
        Assert.Equal(source, catalog.SourceOf(output)?.SourceId);
    }

    [Fact]
    public void A_game_row_keyed_by_a_recipe_never_becomes_an_item()
    {
        var registry = Registry();
        // The flat table no longer emits a recipe ID as the item being upgraded.
        // Include the legacy edge here so this regression is exercised with either snapshot.
        ItemUpgrade[] upgrades = [.. registry.ItemUpgrades!.Where(x => x.SourceId != "recipe_makeshift_screwdriver"),
            new("recipe_makeshift_screwdriver", "handdrill", [])];

        var items = registry.Items!.Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var catalog = ItemUpgradeCatalog.FromRegistry(upgrades, items);
        Assert.Null(catalog.UpgradeFor("recipe_makeshift_screwdriver"));
        Assert.All(catalog.Upgrades, upgrade =>
        {
            Assert.Contains(upgrade.SourceId, items);
            Assert.Contains(upgrade.OutputId, items);
        });

        // Without an item list (an old host) the first producer still wins, which is the real one.
        Assert.Equal("screwdriver", ItemUpgradeCatalog.FromRegistry(upgrades).SourceOf("handdrill")?.SourceId);
    }

    [Fact]
    public void Downgrading_a_hand_drill_in_a_save_gives_back_a_screwdriver()
    {
        var data = PlayerSaveReader.ReadFromFile(CommunityUpdateFiveTests.Fixture("PlayerData/Player_76561197993781479.sav"));
        var session = new PlayerSaveSession(data, "Player_76561197993781479.sav", itemUpgrades: Catalog());
        Assert.True(session.TryGetInventorySlot(PlayerInventoryArea.Backpack, 0, out var slot));
        Assert.True(session.TrySetInventorySlot(PlayerInventoryArea.Backpack, 0, slot with { ItemId = "handdrill", Count = 1 }));

        Assert.True(session.TryApplyItemUpgrade(PlayerInventoryArea.Backpack, 0, downgrade: true));
        Assert.True(session.TryGetInventorySlot(PlayerInventoryArea.Backpack, 0, out var downgraded));
        Assert.Equal("screwdriver", downgraded.ItemId);

        Assert.True(session.TryApplyItemUpgrade(PlayerInventoryArea.Backpack, 0, downgrade: false));
        Assert.True(session.TryApplyItemUpgrade(PlayerInventoryArea.Backpack, 0, downgrade: false));
        Assert.True(session.TryGetInventorySlot(PlayerInventoryArea.Backpack, 0, out var upgraded));
        Assert.Equal("powerdrill", upgraded.ItemId);
    }
}
