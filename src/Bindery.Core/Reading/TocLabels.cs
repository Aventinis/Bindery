namespace Bindery.Core.Reading;

/// <summary>
/// What a list of the table of contents shows for each entry, so that every entry can be told apart by its text: an
/// entry below a part is indented, and a label that occurs more than once – chapters numbered anew in each part –
/// names the entry it stands below. Whatever still repeats is numbered.
/// </summary>
public static class TocLabels
{
    /// <summary>The indent per level: an em space, which a list does not trim away.</summary>
    public const string Indent = "\u2003";

    /// <summary>One distinct label per entry, in the order of <paramref name="entries"/>.</summary>
    public static IReadOnlyList<string> For(IReadOnlyList<TocEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var repeated = entries
            .GroupBy(entry => entry.Label, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);
        var labels = new List<string>(entries.Count);
        var parents = new List<string>();

        foreach (var entry in entries)
        {
            var depth = Math.Max(0, entry.Depth);
            var parent = depth > 0 && depth <= parents.Count ? parents[depth - 1] : null;
            var text = repeated.Contains(entry.Label) && parent is not null ? $"{entry.Label} ({parent})" : entry.Label;

            labels.Add(string.Concat(Enumerable.Repeat(Indent, depth)) + text);
            Remember(parents, depth, entry.Label);
        }

        return Numbered(labels);
    }

    /// <summary>Keeps the label of the latest entry at each depth, as the parent of the deeper entries after it.</summary>
    private static void Remember(List<string> parents, int depth, string label)
    {
        if (depth < parents.Count)
        {
            parents.RemoveRange(depth, parents.Count - depth);
        }

        if (depth == parents.Count)
        {
            parents.Add(label);
        }
    }

    /// <summary>Numbers the second and later occurrences of a label that still repeats: "Notes (2)".</summary>
    private static List<string> Numbered(List<string> labels)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var result = new List<string>(labels.Count);

        foreach (var label in labels)
        {
            var count = seen.GetValueOrDefault(label) + 1;
            seen[label] = count;
            result.Add(count == 1 ? label : $"{label} ({count})");
        }

        return result;
    }
}
