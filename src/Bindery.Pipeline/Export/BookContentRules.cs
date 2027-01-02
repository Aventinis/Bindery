using Bindery.Core.Export;

namespace Bindery.Pipeline.Export;

/// <summary>
/// The version of the rules that put a stored book together for its e-book: which pages, the chapters checked against
/// the printed contents, the cover.
/// </summary>
internal sealed class BookContentRules : IEbookRulesVersion
{
    /// <summary>
    /// Raise this whenever a change to the pipeline's <c>Text/</c> or <c>Export/</c> services changes what an e-book
    /// holds: existing e-books then count as improvable.
    /// </summary>
    /// <remarks>
    /// 2: illustration pages are shown as pictures at their place in the text (#48). 3: the sections get typographic
    /// quotation marks (#88). 4: pictures within text pages are cut from their pages and shown at their place (#92). 5: a picture across a
    /// double page is shown once, joined at the fold (#102). 6: so is one across two illustration pages or an
    /// illustration page and a text page (#103).
    /// </remarks>
    public const int CurrentVersion = 6;

    public string Name => "content";

    public int Version => CurrentVersion;
}
