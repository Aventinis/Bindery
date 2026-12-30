using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Text.Derivation;

/// <inheritdoc cref="IPageDerivation"/>
internal sealed class PageDerivation(IReadingOrder readingOrder, IPageRoleClassifier classifier) : IPageDerivation
{
    /// <summary>
    /// Raise this whenever the reading order (<c>ReadingOrder/</c>) or the role suggestion (<c>PageRoles/</c>)
    /// changes what they produce: existing pages are then derived again from their stored layouts. The book text
    /// (post-processing, chapters) needs no version; it is composed from the layouts on demand.
    /// </summary>
    public const int CurrentVersion = 1;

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
