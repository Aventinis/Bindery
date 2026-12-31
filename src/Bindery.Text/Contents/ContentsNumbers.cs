using Bindery.Core.Text;

namespace Bindery.Text.Contents;

/// <summary>
/// Restores page numbers of a table of contents whose leading digits the engine lost: the entries' numbers rise
/// through the book, so a number below the one before it (<c>90</c>, then <c>09</c>) gets back the hundreds that
/// bring it to or just above its predecessor (<c>109</c>); two chapters may start on one page.
/// </summary>
internal static class ContentsNumbers
{
    /// <summary>The digits that may get lost: hundreds.</summary>
    private const int Step = 100;

    /// <summary>Returns the entries with rising page numbers; an entry no number of the kind fits stays as it is.</summary>
    public static List<ContentsEntry> Repair(IReadOnlyList<ContentsEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var repaired = new List<ContentsEntry>(entries.Count);
        var previous = 0;

        foreach (var entry in entries)
        {
            var number = entry.PageNumber;

            if (number < previous && number < Step)
            {
                number += Step * ((previous - number + Step - 1) / Step);
            }

            repaired.Add(number == entry.PageNumber ? entry : entry with { PageNumber = number });
            previous = Math.Max(previous, number);
        }

        return repaired;
    }
}
