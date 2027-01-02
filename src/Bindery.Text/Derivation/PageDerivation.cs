using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Text.Derivation;

/// <inheritdoc cref="IPageDerivation"/>
internal sealed class PageDerivation(IReadingOrder readingOrder, IPageRoleClassifier classifier) : IPageDerivation
{
    /// <summary>
    /// Raise this whenever the reading order (<c>ReadingOrder/</c>) or the role suggestion (<c>PageRoles/</c>)
    /// changes what they produce: existing pages are then derived again from their stored layouts. The book text
    /// (post-processing, chapters) is composed from the layouts on demand and needs no derivation; its changes raise
    /// <see cref="Rules.BookTextRules.CurrentVersion"/>, so existing e-books count as improvable.
    /// </summary>
    /// <remarks>2: a word recognized twice where the engine split a bent line is dropped, and the pieces join (#94).</remarks>
    public const int CurrentVersion = 2;

    public int Version => CurrentVersion;

    public DerivedPage Derive(OcrResult layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        return new DerivedPage(readingOrder.Arrange(layout), Confidence(layout), classifier.Suggest(layout));
    }

    /// <summary>The average word confidence, kept between 0 and 1; none if the engine reported none.</summary>
    private static double? Confidence(OcrResult layout)
    {
        return layout.AverageWordConfidence is { } value ? Math.Clamp(value, 0, 1) : null;
    }
}
