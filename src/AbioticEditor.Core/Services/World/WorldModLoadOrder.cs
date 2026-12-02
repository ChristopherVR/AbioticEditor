using System.Globalization;
using System.Text;

namespace AbioticEditor.Core.WorldSaves;

/// <summary>Reorders enabled mod.io mods and exchanges their order as plain text.</summary>
public static class WorldModLoadOrder
{
    public static bool HasSameMods(IReadOnlyList<long> first, IReadOnlyList<long> second)
        => first.Count == second.Count && first.Order().SequenceEqual(second.Order());

    /// <summary>Moves the selected IDs as a group, keeping their relative order.</summary>
    public static IReadOnlyList<long>? MoveGroup(IReadOnlyList<long> order, IReadOnlySet<long> selected, long target, bool after)
    {
        if (selected.Count == 0 || selected.Contains(target)) return null;
        var group = order.Where(selected.Contains).ToArray();
        if (group.Length != selected.Count) return null;

        var remaining = order.Where(id => !selected.Contains(id)).ToList();
        var index = remaining.IndexOf(target);
        if (index < 0) return null;
        remaining.InsertRange(after ? index + 1 : index, group);
        return remaining;
    }

    /// <summary>Writes one ID per line with an optional display name after a tab.</summary>
    public static string Format(IReadOnlyList<long> order, IReadOnlyDictionary<long, string> names)
    {
        var text = new StringBuilder("# Abiotic Factor mod load order\n");
        foreach (var id in order)
        {
            text.Append(id.ToString(CultureInfo.InvariantCulture));
            if (names.TryGetValue(id, out var name) && !string.IsNullOrWhiteSpace(name))
                text.Append('\t').Append(name.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim());
            text.Append('\n');
        }
        return text.ToString();
    }

    /// <summary>Reads IDs from top to bottom. Display names, blank lines, and comments are ignored.</summary>
    public static IReadOnlyList<long>? Parse(string text)
    {
        using var reader = new StringReader(text);
        var order = new List<long>();
        var seen = new HashSet<long>();
        while (reader.ReadLine() is { } raw)
        {
            var line = raw.AsSpan().Trim();
            if (line.IsEmpty || line[0] == '#') continue;
            var tab = line.IndexOf('\t');
            var idText = tab < 0 ? line : line[..tab].TrimEnd();
            if (!long.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                || id <= 0 || !seen.Add(id)) return null;
            order.Add(id);
        }
        return order.Count == 0 ? null : order;
    }
}
