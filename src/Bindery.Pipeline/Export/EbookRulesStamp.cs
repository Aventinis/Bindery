using System.Globalization;
using Bindery.Core.Export;

namespace Bindery.Pipeline.Export;

/// <summary>
/// Writes the versions of all rules that shape an e-book as one fixed text, e.g. <c>content:1;epub:1;text:1</c>:
/// ordered by name, so the same rules always give the same stamp.
/// </summary>
internal static class EbookRulesStamp
{
    public static string From(IEnumerable<IEbookRulesVersion> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var parts = rules
            .OrderBy(rule => rule.Name, StringComparer.Ordinal)
            .Select(rule => string.Create(CultureInfo.InvariantCulture, $"{rule.Name}:{rule.Version}"));

        return string.Join(';', parts);
    }
}
