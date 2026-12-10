using System.Security.Cryptography;
using AbioticEditor.Core.Assets;
using Xunit;

namespace AbioticEditor.Tests;

public class GameMappingsSelectorTests
{
    [Fact]
    public void ArchiveFingerprintRequiresExactBytesAndLength()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var toc = Path.Combine(folder.FullName, "pakchunk0-Windows.utoc");
            var expected = SHA256.HashData("v1.6 toc"u8);
            File.WriteAllBytes(toc, "v1.6 toc"u8.ToArray());

            Assert.True(GameMappingsSelector.Matches(toc, 8, expected));
            Assert.False(GameMappingsSelector.Matches(toc, 7, expected));
            File.WriteAllBytes(toc, "v1.5 toc"u8.ToArray());
            Assert.False(GameMappingsSelector.Matches(toc, 8, expected));
            Assert.False(GameMappingsSelector.Matches(toc + ".missing", 8, expected));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(6_710_441L)]
    [InlineData(6_710_564L)]
    public void UnknownArchivesRetainLegacyAndNewerUserOverride(long tocLength)
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var legacy = Path.Combine(folder.FullName, "Mappings.usmap");
            var versioned = Path.Combine(folder.FullName, GameMappingsSelector.FestiveFeastMappingsFile);
            var user = Path.Combine(folder.FullName, "Imported.usmap");
            File.WriteAllBytes(legacy, []);
            File.WriteAllBytes(versioned, []);
            File.WriteAllBytes(Path.Combine(folder.FullName, GameMappingsSelector.FestiveHotfixMappingsFile), []);
            using (var toc = File.Create(Path.Combine(folder.FullName, "pakchunk0-Windows.utoc")))
                toc.SetLength(tocLength);

            Assert.Equal(legacy, GameMappingsSelector.Find(folder.FullName, folder.FullName, user));
            Assert.Equal(legacy, GameMappingsSelector.Find(null, folder.FullName, user));

            File.WriteAllBytes(user, []);
            File.SetLastWriteTimeUtc(legacy, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(user, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
            Assert.Equal(user, GameMappingsSelector.Find(folder.FullName, folder.FullName, user));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
