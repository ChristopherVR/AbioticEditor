using System.Security.Cryptography;

namespace AbioticEditor.Core.Assets;

internal static class GameMappingsSelector
{
    internal const string FestiveFeastMappingsFile = "Mappings-steam-27212066.usmap";
    private const long FestiveFeastTocLength = 6_710_441;
    private static readonly byte[] FestiveFeastTocHash =
        Convert.FromHexString("53635B3982E231C1A6D1AA6278B7FC5FCE1D0FFEDE7677AF8033ECB41979101E");

    private const long LegacyMappingsLength = 1_792_668;
    private static readonly byte[] LegacyMappingsHash =
        Convert.FromHexString("14BA0140B2B6016705293D9567175EC9511D9436CBC4E4690EBADA973296EC3E");

    private static bool IsFestiveFeast(string paksDirectory) =>
        Matches(Path.Combine(paksDirectory, "pakchunk0-Windows.utoc"), FestiveFeastTocLength, FestiveFeastTocHash);

    // These older mappings still read the item table, but cannot describe the Festive Feast tables.
    internal static bool IsKnownStale(string paksDirectory, string mappingsPath) =>
        Matches(mappingsPath, LegacyMappingsLength, LegacyMappingsHash) && IsFestiveFeast(paksDirectory);

    internal static string? Find(string? paksDirectory, string bundledDirectory, string userPath)
    {
        var versioned = Path.Combine(bundledDirectory, FestiveFeastMappingsFile);
        var bundled = paksDirectory is not null && File.Exists(versioned)
            && IsFestiveFeast(paksDirectory)
            ? versioned
            : Path.Combine(bundledDirectory, "Mappings.usmap");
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
