using System.Text;
using Bindery.Core.Export;
using Bindery.Core.Text;

namespace Bindery.Epub.Tests.Writing;

/// <summary>
/// A book of about 500 printed pages (30 chapters, about a million characters) of made-up words, to check that
/// large e-books stay valid and open quickly in the reader.
/// </summary>
internal static class LongSampleBook
{
    public const int Chapters = 30;

    public const int ParagraphsPerChapter = 100;

    private static readonly string[] _words =
    [
        "Anna", "lief", "über", "den", "Steg", "zum", "Wasser", "und", "sah", "das", "Boot", "am", "Ufer", "liegen",
        "the", "wind", "turned", "slowly", "while", "evening", "light", "fell", "across", "quiet", "fields", "Möwen",
        "schrien", "Wellen", "kamen", "näher", "niemand", "wusste", "warum", "Lehrerin", "Dorf", "Brücke", "Abend",
    ];

    public static EpubDocument Create(string? coverImagePath)
    {
        var random = new Random(15);
        var page = Guid.CreateVersion7();
        var sections = new List<ChapterText>(Chapters);

        for (var chapter = 1; chapter <= Chapters; chapter++)
        {
            var paragraphs = new List<TextParagraph>(ParagraphsPerChapter + 1) { SampleBooks.Heading(page, $"Kapitel {chapter}") };

            for (var paragraph = 0; paragraph < ParagraphsPerChapter; paragraph++)
            {
                paragraphs.Add(SampleBooks.Body(page, Sentence(random, 50 + random.Next(20))));
            }

            sections.Add(new ChapterText(Guid.CreateVersion7(), $"Kapitel {chapter}", paragraphs));
        }

        return new EpubDocument(
            Guid.CreateVersion7(),
            "Langes Beispielbuch",
            "Anna Beispiel",
            "de",
            SampleBooks.Modified,
            coverImagePath,
            sections,
            []);
    }

    private static string Sentence(Random random, int wordCount)
    {
        var text = new StringBuilder();

        for (var word = 0; word < wordCount; word++)
        {
            text.Append(word == 0 ? string.Empty : word % 12 == 0 ? ". " : " ");
            text.Append(_words[random.Next(_words.Length)]);
        }

        return text.Append('.').ToString();
    }
}
