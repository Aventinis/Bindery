namespace Bindery.Epub.Writing;

/// <summary>
/// The e-book's stylesheet: reflowable text that leaves font, size and margins to the reader. Paragraphs are
/// told apart by an indent, not by blank space; the paragraph after a heading or a picture starts without indent.
/// An illustration's picture fits the page and is not broken across pages.
/// </summary>
internal static class Stylesheet
{
    public const string Content = """
        h1, h2 {
          text-align: center;
          font-weight: bold;
          margin: 2em 0 1em 0;
          page-break-after: avoid;
        }

        h1 {
          font-size: 1.5em;
        }

        h2 {
          font-size: 1.2em;
        }

        p {
          margin: 0;
          text-indent: 1.5em;
        }

        h1 + p,
        h2 + p,
        figure + p,
        section > p:first-child {
          text-indent: 0;
        }

        figure.illustration {
          margin: 1em 0;
          text-align: center;
          page-break-inside: avoid;
        }

        figure.illustration img {
          max-width: 100%;
          height: auto;
        }

        body.cover {
          margin: 0;
          padding: 0;
          text-align: center;
        }

        body.cover img {
          max-width: 100%;
          max-height: 100%;
        }

        """;
}
