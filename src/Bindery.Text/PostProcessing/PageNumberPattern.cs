using System.Text.RegularExpressions;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Recognizes a printed page number: arabic digits – also as the engine misreads them in old-style numerals
/// (<c>I2</c>, <c>I09</c>, <c>1O</c>), as long as one real digit is left – or small roman numerals of the front
/// matter (<c>i</c> to <c>xxxix</c>), optionally between dashes or dots (<c>– 12 –</c>).
/// </summary>
internal static partial class PageNumberPattern
{
    public static bool IsPageNumber(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return PageNumber().IsMatch(text.Trim());
    }

    [GeneratedRegex(@"^[\s\-–—.·]*(?:(?=[^0-9]*[0-9])[0-9lIO|]{1,4}|(?=[ivx])x{0,3}(?:ix|iv|v?i{0,3}))[\s\-–—.·]*$")]
    private static partial Regex PageNumber();
}
