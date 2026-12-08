using System.Text.Json;
using AbioticEditor.Core.LiveEditing;
using AbioticEditor.Core.LiveEditing.World;
using AbioticEditor.Web.Models;

namespace AbioticEditor.Tests;

public sealed class LiveDeployedCareSessionTests
{
    [Fact]
    public async Task Garden_edits_validate_ranges_send_numbers_and_refresh()
    {
        var channel = new FakeChannel();
        var session = await LiveDeployedCareSession.ConnectAsync(new(channel), "garden-plots");
        var changed = 0;
        session.Changed += () => changed++;
        Assert.False((await session.SetMapFeatureField("garden-plots", "garden", "water", "401")).Changed);
        Assert.Equal(0, channel.Writes);
        Assert.True((await session.SetMapFeatureField("garden-plots", "garden", "water", "350")).Changed);
        Assert.Equal(350, channel.LastValue.GetInt32());
        Assert.Equal("350", session.MapFeature("garden-plots")!.Entries[0].Fields[0].Value);
        Assert.Equal(1, changed);
        Assert.False((await session.SetMapFeatureField("garden-plots", "garden", "water", "350")).Changed);
        Assert.Equal(1, channel.Writes);
    }

    [Fact]
    public async Task Client_cannot_write_and_unloaded_entries_do_not_send_requests()
    {
        var channel = new FakeChannel { Host = false };
        var session = await LiveDeployedCareSession.ConnectAsync(new(channel), "garden-plots");
        Assert.All(session.MapFeature("garden-plots")!.Entries[0].Fields, f => Assert.False(f.Editable));
        Assert.False((await session.SetMapFeatureField("garden-plots", "garden", "water", "12")).Changed);
        channel.Host = true;
        await session.RefreshAsync();
        Assert.False((await session.SetMapFeatureField("garden-plots", "missing", "water", "12")).Changed);
        Assert.Equal(0, channel.Writes);
    }

    [Fact]
    public async Task Failed_write_keeps_last_observed_state()
    {
        var channel = new FakeChannel { FailWrite = true };
        var session = await LiveDeployedCareSession.ConnectAsync(new(channel), "garden-plots");
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.SetMapFeatureField("garden-plots", "garden", "water", "12"));
        Assert.Equal("10", session.MapFeature("garden-plots")!.Entries[0].Fields[0].Value);
    }

    [Fact]
    public async Task Brewing_station_stops_an_active_brew_and_refreshes_the_available_action()
    {
        var channel = new FakeChannel("brewing-stations", "brew", "process", "Brewing", "active");
        var session = await LiveDeployedCareSession.ConnectAsync(new(channel), "brewing-stations");
        Assert.Equal("Brewing stations", session.MapFeature("brewing-stations")!.DisplayName);
        Assert.False((await session.SetMapFeatureField("brewing-stations", "brew", "process", "start")).Changed);
        Assert.False((await session.SetMapFeatureField("brewing-stations", "brew", "mixing", "idle")).Changed);
        Assert.True((await session.SetMapFeatureField("brewing-stations", "brew", "process", "stop")).Changed);
        Assert.Equal("stop", channel.LastValue.GetString());
        var fields = session.MapFeature("brewing-stations")!.Entries[0].Fields;
        Assert.Equal("idle", fields[0].Value);
        Assert.Equal("start", Assert.Single(fields[1].Options!));
        Assert.False((await session.SetMapFeatureField("brewing-stations", "brew", "process", "stop")).Changed);
        Assert.Equal(1, channel.Writes);
    }

    [Fact]
    public async Task Tree_plot_shares_garden_panel_and_applies_the_selected_tree_fields()
    {
        var channel = new FakeChannel("garden-plots", "tree", "growth:0", "Tree growth", "10", 99);
        var session = await LiveDeployedCareSession.ConnectAsync(new(channel), "garden-plots");
        Assert.False((await session.SetMapFeatureField("garden-plots", "tree", "stage:0", "2")).Changed);
        Assert.True((await session.SetMapFeatureField("garden-plots", "tree", "growth:0", "45")).Changed);
        Assert.Equal(45, channel.LastValue.GetInt32());
        Assert.Equal("45", session.MapFeature("garden-plots")!.Entries[0].Fields[0].Value);
    }
    private sealed class FakeChannel(string feature = "garden-plots", string entry = "garden",
        string field = "water", string label = "Water", string initial = "10", int maximum = 400) : ILiveGameChannel
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        public bool Host { get; set; } = true;
        public bool FailWrite { get; init; }
        public int Writes { get; private set; }
        public JsonElement LastValue { get; private set; }
        private string _value = initial;
        public LiveConnectionState State => LiveConnectionState.Connected;
        public event Action<LiveConnectionState>? StateChanged { add { } remove { } }
        public Task ConnectAsync(LiveConnectionInfo info, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DisconnectAsync() => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public Task<T> RequestAsync<T>(string command, object? payload = null, CancellationToken cancellationToken = default)
        {
            if (command == "care.list")
            {
                IReadOnlyList<LiveCareField> fields = feature == "brewing-stations"
                    ? [new("mixing", "State", _value, "text", false),
                       new(field, label, null, "enum", true, [_value == "active" ? "stop" : "start"])]
                    : [new(field, label, _value, "integer", true, Maximum: maximum)];
                var response = new LiveCareDirectory([new(entry, "Deployed object", fields)], Host);
                return Task.FromResult((T)(object)response);
            }
            Assert.Equal("care.set", command);
            if (FailWrite) throw new InvalidOperationException("Rejected by game");
            var wire = JsonSerializer.SerializeToElement(payload, JsonOptions);
            Assert.Equal(feature, wire.GetProperty("featureId").GetString());
            Assert.Equal(entry, wire.GetProperty("id").GetString());
            Assert.Equal(field, wire.GetProperty("fieldId").GetString());
            LastValue = wire.GetProperty("value");
            _value = feature == "brewing-stations" ? (LastValue.GetString() == "stop" ? "idle" : "active") : LastValue.GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture);
            Writes++;
            return Task.FromResult(default(T)!);
        }
    }
}
