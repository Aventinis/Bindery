using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Review;

/// <inheritdoc cref="IPageReviewService"/>
/// <remarks>
/// A recognized page is shown with the paragraphs and headings of its layout (<see cref="IEditableTextFormatter"/>),
/// so saving it unchanged apart from a typo keeps them. Restoring the recognized text derives it from the stored
/// layout again (<see cref="IPageDerivation"/>), the same way processing does – instantly, without the photo. The
/// layout's words come along with their places, so the review can mark the doubtful ones in the image.
/// </remarks>
internal sealed class PageReviewService(
    IPageRepository pages,
    IPageTextRepository texts,
    IPageLayoutRepository layouts,
    IPageLineExtractor extractor,
    IEditableTextFormatter formatter,
    IPageDerivation derivation) : IPageReviewService
{
    public async Task<PageReview> LoadAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        var page = await pages.GetAsync(pageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), pageId);
        var text = await texts.GetAsync(pageId, cancellationToken);
        var layout = await layouts.GetAsync(pageId, cancellationToken);

        var words = text?.Source == PageTextSource.UserEdited ? null : WordsOf(layout);

        return new PageReview(page, EditableText(pageId, text, layout), text?.Source, text?.Confidence, layout is not null, words);
    }

    public async Task<bool> SaveAsync(Guid pageId, string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        var current = await LoadAsync(pageId, cancellationToken);
        var normalized = Normalize(text);

        if (normalized == Normalize(current.Text))
        {
            return false;
        }

        await texts.SaveAsync(pageId, normalized, PageTextSource.UserEdited, current.Confidence, cancellationToken);

        return true;
    }

    public async Task<PageReview> RevertAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        _ = await pages.GetAsync(pageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), pageId);
        var layout = await layouts.GetAsync(pageId, cancellationToken)
            ?? throw new InvalidOperationException($"Page {pageId} has no stored layout to restore its text from.");

        var derived = derivation.Derive(layout);

        await texts.SaveAsync(pageId, derived.Text, PageTextSource.Ocr, derived.Confidence, cancellationToken);

        return await LoadAsync(pageId, cancellationToken);
    }

    /// <summary>The user's text, else the layout's lines with paragraphs and headings, else the recognized text.</summary>
    private string EditableText(Guid pageId, PageText? text, OcrResult? layout)
    {
        if (text?.Source == PageTextSource.UserEdited)
        {
            return text.Text;
        }

        if (layout is not null)
        {
            return formatter.Format(extractor.FromLayout(pageId, layout));
        }

        return text?.Text ?? string.Empty;
    }

    /// <summary>Unix line endings, no spaces at the ends of lines and no blank lines at the start or end.</summary>
    /// <summary>The words of the layout with their place, to mark them in the review; <see langword="null"/> without one.</summary>
    private static ReviewWords? WordsOf(OcrResult? layout)
    {
        if (layout is null)
        {
            return null;
        }

        var words = layout.Blocks
            .SelectMany(block => block.Lines)
            .SelectMany(line => line.Words)
            .Select(word => new ReviewWord(WordText.Core(word.Text), word.Confidence, word.Bounds))
            .ToList();

        return new ReviewWords(new PixelSize(layout.ImageWidth, layout.ImageHeight), words);
    }

    private static string Normalize(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd());

        return string.Join('\n', lines).Trim('\n');
    }
}
