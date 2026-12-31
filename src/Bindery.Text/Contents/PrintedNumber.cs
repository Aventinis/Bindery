using System.Globalization;

namespace Bindery.Text.Contents;

/// <summary>
/// Reads a printed arabic page number as the engine recognized it: l, I and | stand for 1, O for 0, and dashes or
/// dots around it are left out (<c>– l2 –</c> is 12). Roman numerals of the front matter are not read.
/// </summary>
internal static class PrintedNumber
{
    /// <summary>The longest number read, in digits.</summary>
    private const int MaxDigits = 4;

    public static bool TryParse(string text, out int number)
    {
        ArgumentNullException.ThrowIfNull(text);

        number = 0;
        var core = text.Trim().Trim('-', '–', '—', '.', '·', ' ');

        if (core.Length == 0 || core.Length > MaxDigits || !core.Any(char.IsAsciiDigit))
        {
            return false;
        }

        var digits = new char[core.Length];

        for (var index = 0; index < core.Length; index++)
        {
            if (Digit(core[index]) is not { } digit)
            {
                return false;
            }

            digits[index] = digit;
        }

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;
    }

    private static char? Digit(char character)
    {
        return character switch
        {
            >= '0' and <= '9' => character,
            'l' or 'I' or '|' => '1',
            'O' => '0',
            _ => null,
        };
    }
}
