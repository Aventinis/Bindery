using Bindery.Core.Export;
using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.Epub.Tests.Writing;

/// <summary>Made-up books for the writer tests and the epubcheck samples.</summary>
internal static class SampleBooks
{
    /// <summary>A 60 × 90 px JPEG: a plain cover with a dark band.</summary>
    public const string CoverJpegBase64 = "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAA0JCgsKCA0LCgsODg0PEyAVExISEyccHhcgLikxMC4pLSwzOko+MzZGNywtQFdBRkxOUlNSMj5aYVpQYEpRUk//2wBDAQ4ODhMREyYVFSZPNS01T09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT09PT0//wAARCABaADwDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDoaKK5z/hKf+nL/wAi/wD1q4krnQdHRXOf8JT/ANOX/kX/AOtR/wAJT/05f+Rf/rU7MLHR0Vzn/CU/9OX/AJF/+tR/wlP/AE5f+Rf/AK1FmFjo6KydK1r+0blofs/l7ULZ357genvWtSAK84r0euB/s++/587j/v03+FVEaK1FWf7Pvv8AnzuP+/Tf4Uf2fff8+dx/36b/AAqhlairP9n33/Pncf8Afpv8KP7Pvv8AnzuP+/Tf4UAaXhX/AJCcn/XE/wDoS11lcx4atbiDUJGmt5Y1MRGXQgZyPWunqJbksKKKKQgooooAKKKKACiiigAooooAKKKKACiiigAooooAKKKKACiiigAooooAKKKKACiiigAooooAKKKKACiiigD/2Q==";

    public static readonly DateTimeOffset Modified = new(2026, 12, 27, 10, 30, 15, TimeSpan.FromHours(1));

    /// <summary>A title page and two chapters with headings, dialogue and characters XML must escape.</summary>
    public static EpubDocument WithChapters(string? coverImagePath)
    {
        var page = Guid.CreateVersion7();
        var sections = new List<ChapterText>
        {
            new(null, null, [Heading(page, "The Silver Lake"), Body(page, "A story by Anna Beispiel")]),
            new(
                Guid.CreateVersion7(),
                "Chapter One – The Boat",
                [
                    Heading(page, "Chapter One"),
                    Heading(page, "The Boat"),
                    Body(page, "‘Don’t wait,’ she said. “It’s late.” The boat drifted slowly – too slowly – towards the shore, where nobody saw it come in…"),
                    Body(page, "»Look!« said Anna. \"Tom & Jerry <both> were there\" – and the gulls rose."),
                ]),
            new(
                Guid.CreateVersion7(),
                "Kapitel 2: Über den See",
                [Heading(page, "Kapitel 2"), Body(page, "„Größere Wellen“, rief sie, ‚schlugen’s ans Ufer‘; die Möwen schrien.")]),
        };

        return new EpubDocument(
            Guid.Parse("0184dd00-0000-7000-8000-000000000001"),
            "The Silver Lake & Other Stories",
            "Anna Beispiel",
            "en",
            Modified,
            coverImagePath,
            sections,
            []);
    }

    /// <summary>
    /// A book in parts: the text before the first chapter, a prologue before the first part, two parts with chapters
    /// and a last part without any.
    /// </summary>
    public static EpubDocument WithParts()
    {
        var page = Guid.CreateVersion7();
        var sections = new List<ChapterText>
        {
            new(null, null, [Heading(page, "The Long Winter")]),
            Section(page, "Prologue", ChapterLevel.Chapter),
            Section(page, "Part One", ChapterLevel.Part),
            Section(page, "Chapter 1", ChapterLevel.Chapter),
            Section(page, "Chapter 2", ChapterLevel.Chapter),
            Section(page, "Part Two", ChapterLevel.Part),
            Section(page, "Chapter 3", ChapterLevel.Chapter),
            Section(page, "Part Three", ChapterLevel.Part),
        };

        return new EpubDocument(
            Guid.Parse("0184dd00-0000-7000-8000-000000000002"),
            "The Long Winter",
            "Anna Beispiel",
            "en",
            Modified,
            null,
            sections,
            []);
    }

    /// <summary>
    /// A German book with two illustration pages in its chapter – a map after the first paragraph and a drawing at
    /// the end –, a picture within a text page after the second paragraph (#92) and one illustration whose picture is
    /// missing. <paramref name="picturePath"/> is a JPEG for all pictures.
    /// </summary>
    public static EpubDocument WithIllustrations(string picturePath)
    {
        var page = Guid.CreateVersion7();
        var map = Guid.CreateVersion7();
        var drawing = Guid.CreateVersion7();
        var missing = Guid.CreateVersion7();
        var inText = Guid.CreateVersion7();
        var chapter = new ChapterText(
            Guid.CreateVersion7(),
            "Kapitel 1",
            [
                Heading(page, "Kapitel 1"),
                Body(page, "Die Karte zeigte den See und das Dorf dahinter."),
                Illustration(map),
                Body(page, "Anna faltete sie zusammen."),
                Picture(page, inText),
                Illustration(missing),
                Body(page, "Dann ging sie los."),
                Illustration(drawing),
            ]);

        return new EpubDocument(
            Guid.Parse("0184dd00-0000-7000-8000-000000000003"),
            "Der Silbersee",
            "Anna Beispiel",
            "de",
            Modified,
            null,
            [chapter],
            [
                new EpubIllustration(map, picturePath),
                new EpubIllustration(page, picturePath, inText),
                new EpubIllustration(drawing, picturePath),
            ]);
    }

    /// <summary>A book without chapters, author, language or cover.</summary>
    public static EpubDocument Plain()
    {
        var page = Guid.CreateVersion7();
        var text = new ChapterText(null, null, [Body(page, "One long text without any chapter."), Body(page, "And a second paragraph.")]);

        return new EpubDocument(Guid.CreateVersion7(), "Untitled notes", null, null, Modified, null, [text], []);
    }

    /// <summary>A book whose pages have no text yet.</summary>
    public static EpubDocument Empty()
    {
        return new EpubDocument(Guid.CreateVersion7(), "Empty book", "Anna Beispiel", "de", Modified, null, [], []);
    }

    /// <summary>Writes the sample cover to a file and returns its path.</summary>
    public static string WriteCover(string directory)
    {
        var path = Path.Combine(directory, "cover.jpg");
        File.WriteAllBytes(path, Convert.FromBase64String(CoverJpegBase64));

        return path;
    }

    public static ChapterText Section(Guid page, string title, ChapterLevel level)
    {
        return new ChapterText(
            Guid.CreateVersion7(),
            title,
            [Heading(page, title), Body(page, "Snow fell on the lake the whole night.")],
            level);
    }

    public static TextParagraph Illustration(Guid page)
    {
        return new TextParagraph(page, string.Empty, TextParagraphKind.Illustration, StartsPage: true);
    }

    /// <summary>A picture within a text page (#92).</summary>
    public static TextParagraph Picture(Guid page, Guid picture)
    {
        return new TextParagraph(page, string.Empty, TextParagraphKind.Illustration, PictureId: picture);
    }

    public static TextParagraph Body(Guid page, string text)
    {
        return new TextParagraph(page, text, TextParagraphKind.Paragraph);
    }

    public static TextParagraph Heading(Guid page, string text)
    {
        return new TextParagraph(page, text, TextParagraphKind.Heading);
    }
}
