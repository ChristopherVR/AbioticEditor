using System.Reflection;
using System.Text.RegularExpressions;

namespace AbioticEditor.Web.Services;

/// <summary>One released version's player-facing notes, in release order (newest first, matching
/// <see cref="ChangelogService.Releases"/>).</summary>
public sealed record ChangelogRelease(string Version, string Date, IReadOnlyList<string> Highlights);

/// <summary>
/// Parses the repo's own <c>CHANGELOG.md</c> (git-cliff output, already written for players - see
/// CLAUDE.md's "Commit message tone") for the "what's new" dialog. Embedded into this assembly at
/// build time (see the csproj) rather than read from disk at runtime: a published build has no
/// guarantee the repo root is anywhere nearby, and the file never changes after publish anyway.
/// </summary>
public static class ChangelogService
{
    // git-cliff's own section headings this dialog is worth showing a player - everything else
    // (Build, CI, Documentation, Miscellaneous Tasks, Refactor, Styling, Testing) is dev-only
    // housekeeping with nothing a player would recognize as a change to the editor they use.
    private static readonly HashSet<string> PlayerFacingSections = new(StringComparer.OrdinalIgnoreCase)
    {
        "Security", "Features", "Bug Fixes", "Performance",
    };

    private static readonly Regex VersionHeading = new(@"^##\s*\[(?<version>[^\]]+)\]\s*-\s*(?<date>\S+)\s*$", RegexOptions.Compiled);
    private static readonly Regex SectionHeading = new(@"^###\s*(?<section>.+?)\s*$", RegexOptions.Compiled);
    private static readonly Regex BulletLine = new(@"^-\s*(?<text>.+?)\s*$", RegexOptions.Compiled);

    private static readonly Lazy<IReadOnlyList<ChangelogRelease>> History = new(() => Parse(ReadEmbedded()));

    /// <summary>Every release with player-facing highlights, newest first.</summary>
    public static IReadOnlyList<ChangelogRelease> Releases => Since(null);

    /// <summary>
    /// Highlights newer than <paramref name="version"/>, newest first. A null or unknown
    /// version returns all highlights. Even a documentation-only update marks where to stop.
    /// </summary>
    public static IReadOnlyList<ChangelogRelease> Since(string? version) =>
        History.Value
            .TakeWhile(release => !string.Equals(release.Version, version, StringComparison.OrdinalIgnoreCase))
            .Where(release => release.Highlights.Count > 0)
            .ToArray();

    private static string ReadEmbedded()
    {
        using var stream = typeof(ChangelogService).Assembly.GetManifestResourceStream("CHANGELOG.md")
            ?? throw new InvalidOperationException("CHANGELOG.md was not embedded in this build.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    internal static List<ChangelogRelease> Parse(string text)
    {
        var releases = new List<ChangelogRelease>();
        string? version = null, date = null;
        string? section = null;
        var highlights = new List<string>();

        void Flush()
        {
            if (version is not null) releases.Add(new(version, date ?? "", highlights.ToArray()));
            highlights = new List<string>();
        }

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (VersionHeading.Match(line) is { Success: true } versionMatch)
            {
                Flush();
                version = versionMatch.Groups["version"].Value;
                date = versionMatch.Groups["date"].Value;
                section = null;
                continue;
            }
            if (SectionHeading.Match(line) is { Success: true } sectionMatch)
            {
                section = sectionMatch.Groups["section"].Value;
                continue;
            }
            if (version is null || section is null || !PlayerFacingSections.Contains(section)) continue;
            if (BulletLine.Match(line) is { Success: true } bulletMatch) highlights.Add(bulletMatch.Groups["text"].Value);
        }
        Flush();
        return releases;
    }
}
