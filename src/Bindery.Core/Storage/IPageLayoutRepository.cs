using Bindery.Core.Ocr;

namespace Bindery.Core.Storage;

/// <summary>
/// The recognized layout of pages: blocks, lines and words with their positions in the prepared image, as
/// the engine reported them. The page's text is derived from it; the layout is stored together with the text
/// when a page is completed (<see cref="IPageProcessingRepository.CompleteAsync"/>).
/// </summary>
public interface IPageLayoutRepository
{
    /// <summary>Returns the layout of a page or <see langword="null"/> if it was not recognized yet.</summary>
    Task<OcrResult?> GetAsync(Guid pageId, CancellationToken cancellationToken = default);
}
