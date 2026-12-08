using AbioticEditor.Core.Assets;

namespace AbioticEditor.Web.Services;

/// <summary>
/// Process-wide gate for mounting the game paks. Several vocabularies load lazily the
/// first time a tab needs them; when two loads raced on first use, CUE4Parse's global
/// initialization could fail one of them and the empty result was then cached for the
/// whole session ("game data unavailable" on a machine with the game installed).
/// Serializing the mounts (and retrying a failed load on the next request instead of
/// caching the failure) makes first-tab-visit loads deterministic.
///
/// Taking the lock around a load is not enough on its own: the race is in the MOUNT, so
/// every provider in the app has to be created through <see cref="CreateProvider"/>. Two
/// services holding their own locks still collide. This is why the recipe list could come
/// back empty on the General tab (and only that tab) while item icons were extracting -
/// the icon service built its provider outside the gate.
/// </summary>
internal static class GameDataGate
{
    public static readonly object Sync = new();
    private static readonly Dictionary<string, GameAssetProvider> Providers = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<GameAssetProvider> RetiredProviders = [];
    private static string? _inputFingerprint;
    private static long _revision;

    /// <summary>
    /// A short stable hash of the current game-data inputs (paks, mods, language, registry files).
    /// Unlike the in-process revision it survives restarts, so it can key an on-disk cache.
    /// </summary>
    public static string? InputFingerprintHash
    {
        get
        {
            lock (Sync)
            {
                return _inputFingerprint is null ? null
                    : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                        System.Text.Encoding.UTF8.GetBytes(_inputFingerprint)));
            }
        }
    }

    /// <summary>Checks inputs only at an explicit workflow boundary, never during rendering.</summary>
    public static (long Revision, string? PaksDirectory) EnsureCurrentInputs()
    {
        lock (Sync)
        {
            var culture = GameDataLanguageStore.Saved ?? "en";
            var supplied = OperatingSystem.IsBrowser() || GameDataRegistry.SuppliedRegistry is not null;
            var paks = supplied ? null : AfInstallLocator.FindPaksDirectory();
            var context = string.Join('|', culture, GameDataRegistry.SupplyRevision,
                supplied ? "supplied" : ModLoadStore.ModsEnabled.ToString());
            string[] files = supplied ? [] : GameDataRegistry.RegistryCandidates()
                .Concat(GameAssetProvider.ConventionalMappingsCandidates).Concat([
                ModLoadStore.ConfigPath, ModLoadStore.DisabledModsPath, ModLoadStore.EnabledOfficialModsPath])
                // The game's own EnabledMods decides mods the player has not chosen for here.
                .Concat(ModIoInstallLocator.GameUserSettingsPaths())
                .Concat(ModIoInstallLocator.FindInstalled().SelectMany(mod => mod.Files.SelectMany(file =>
                    new[] { file, Path.ChangeExtension(file, ".ucas") }))).ToArray();
            var fingerprint = GameDataFingerprint.Capture(paks, files, context);
            if (!string.Equals(_inputFingerprint, fingerprint, StringComparison.Ordinal))
            {
                Invalidate();
                _inputFingerprint = fingerprint;
            }
            return (_revision, paks);
        }
    }

    static GameDataGate() => AppDomain.CurrentDomain.ProcessExit += (_, _) => DisposeProviders();

    /// <summary>
    /// Mounts the installed game's paks, serialized against every other mount in the
    /// process. Returns null when there is no readable install. The gate owns shared
    /// providers; callers must not dispose them.
    /// </summary>
    public static GameAssetProvider? CreateProvider(string? culture = null)
    {
        lock (Sync)
        {
            // Null and English both use the same baked-in game text.
            culture = string.IsNullOrWhiteSpace(culture) ? "en" : culture;
            if (OperatingSystem.IsBrowser() || GameDataRegistry.SuppliedRegistry is not null) return null;
            // Establish the input stamp before the first mount, so the first recipe workflow
            // does not retire a healthy provider merely because its stamp was uninitialized.
            if (_inputFingerprint is null) _ = EnsureCurrentInputs();
            var paks = AfInstallLocator.FindPaksDirectory();
            if (paks is null) return null;
            var mappings = GameAssetProvider.FindConventionalMappings(paks) ?? string.Empty;
            var disabledModsStamp = File.Exists(ModLoadStore.DisabledModsPath)
                ? File.GetLastWriteTimeUtc(ModLoadStore.DisabledModsPath).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : string.Empty;
            var key = string.Join("|", paks, mappings, culture ?? string.Empty,
                ModLoadStore.ModsEnabled, disabledModsStamp);
            if (!Providers.TryGetValue(key, out var provider))
            {
                provider = GameAssetProvider.CreateForLocalInstall(mappingsPath: mappings.Length == 0 ? null : mappings, culture: culture);
                if (provider is not null) Providers[key] = provider;
            }

            // Providers are process-scoped. Callers must not dispose this result: the
            // singleton vocabularies share it for the lifetime of the desktop host.
            return provider;
        }
    }

    /// <summary>Drops cached mounts after game-data settings change.</summary>
    public static void Invalidate()
    {
        lock (Sync)
        {
            // Existing consumers may still be reading a provider. Retain retired mounts
            // until process exit instead of disposing underneath an in-flight catalog read.
            RetiredProviders.AddRange(Providers.Values);
            Providers.Clear();
            _revision++;
        }
    }

    private static void DisposeProviders()
    {
        lock (Sync)
        {
            foreach (var provider in Providers.Values.Concat(RetiredProviders).Distinct())
            {
                try { provider.Dispose(); } catch { }
            }
            Providers.Clear();
            RetiredProviders.Clear();
        }
    }
}
