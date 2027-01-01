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
    /// <remarks>2: illustration pages are shown as pictures at their place in the text (#48).</remarks>
    public const int CurrentVersion = 2;

    public string Name => "content";

    public int Version => CurrentVersion;
}
