using Bindery.Core.Export;

namespace Bindery.Text.Rules;

/// <summary>
/// The version of the rules that turn recognized pages into the book text and its chapters.
/// </summary>
internal sealed class BookTextRules : IEbookRulesVersion
{
    /// <summary>
    /// Raise this whenever a change to <c>ReadingOrder/</c>, <c>PostProcessing/</c>, <c>Chapters/</c> or
    /// <c>Contents/</c> changes the composed book text or the chapters: existing e-books then count as improvable.
    /// </summary>
    /// <remarks>
    /// 2: dropped opening quotation marks of dialogue are restored (#50). 3: numbered parts of the book are suggested
    /// as parts that hold the chapters after them (#52). 4: dropped closing quotation marks before speech tags, and
    /// both marks of dialogue that lost them all, are restored (#87).
    /// </remarks>
    public const int CurrentVersion = 4;

    public string Name => "text";

    public int Version => CurrentVersion;
}
