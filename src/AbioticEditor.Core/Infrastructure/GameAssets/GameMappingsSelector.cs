using System.Security.Cryptography;

namespace AbioticEditor.Core.Assets;

internal static class GameMappingsSelector
{
    internal const string FestiveFeastMappingsFile = "Mappings-steam-27212066.usmap";
    private const long FestiveFeastTocLength = 6_710_441;
    private static readonly byte[] FestiveFeastTocHash =
        Convert.FromHexString("53635B3982E231C1A6D1AA6278B7FC5FCE1D0FFEDE7677AF8033ECB41979101E");

    internal const string FestiveHotfixMappingsFile = "Mappings-steam-27221829.usmap";
    private const long FestiveHotfixTocLength = 6_710_564;
    private static readonly byte[] FestiveHotfixTocHash =
        Convert.FromHexString("1A97ED23B815490AB9D465DB61E359DBA846F198952F1CBECFD0934F9DC79070");

    private const long LegacyMappingsLength = 1_792_668;
    private static readonly byte[] LegacyMappingsHash =
        Convert.FromHexString("14BA0140B2B6016705293D9567175EC9511D9436CBC4E4690EBADA973296EC3E");

    private static string? FindBuildMapping(string paksDirectory)
    {
        var toc = Path.Combine(paksDirectory, "pakchunk0-Windows.utoc");
        if (Matches(toc, FestiveHotfixTocLength, FestiveHotfixTocHash))
            return FestiveHotfixMappingsFile;
        if (Matches(toc, FestiveFeastTocLength, FestiveFeastTocHash))
            return FestiveFeastMappingsFile;
        return null;
    }

    // These older mappings still read the item table, but cannot describe the Festive Feast tables.
    internal static bool IsKnownStale(string paksDirectory, string mappingsPath) =>
        Matches(mappingsPath, LegacyMappingsLength, LegacyMappingsHash) && FindBuildMapping(paksDirectory) is not null;

    internal static string? Find(string? paksDirectory, string bundledDirectory, string userPath)
    {
        var mapping = paksDirectory is null ? null : FindBuildMapping(paksDirectory);
        var bundled = Path.Combine(bundledDirectory, mapping ?? "Mappings.usmap");
        if (mapping is not null && !File.Exists(bundled))
        {
            // The original Festive mapping also decodes the verified hotfix's game tables.
            var compatible = Path.Combine(bundledDirectory, FestiveFeastMappingsFile);
            bundled = mapping == FestiveHotfixMappingsFile && File.Exists(compatible)
                ? compatible
                : Path.Combine(bundledDirectory, "Mappings.usmap");
        }
        return GameAssetProvider.FindConventionalMappings(userPath, bundled);
    }

    internal static bool Matches(string path, long expectedLength, ReadOnlySpan<byte> expectedHash)
    {
        try
        {
            using var toc = File.OpenRead(path);
            return toc.Length == expectedLength && SHA256.HashData(toc).AsSpan().SequenceEqual(expectedHash);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
