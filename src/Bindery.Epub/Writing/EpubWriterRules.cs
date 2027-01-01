using Bindery.Core.Export;

namespace Bindery.Epub.Writing;

/// <summary>
/// The version of the rules that write an e-book: its documents, table of contents and stylesheet.
/// </summary>
internal sealed class EpubWriterRules : IEbookRulesVersion
{
    /// <summary>
    /// Raise this whenever <see cref="EpubWriter"/> changes what an e-book holds or how it looks: existing e-books
    /// then count as improvable.
    /// </summary>
    /// <remarks>
    /// 2: the table of contents lists chapters below their part (#52). 3: illustration pages are shown as pictures
    /// (#48).
    /// </remarks>
    public const int CurrentVersion = 3;

    public string Name => "epub";

    public int Version => CurrentVersion;
}
