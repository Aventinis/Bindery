using Bindery.Core.Export;

namespace Bindery.Text.Rules;

/// <summary>
/// The version of the rules that turn recognized pages into the book text and its chapters.
/// </summary>
internal sealed class BookTextRules : IEbookRulesVersion
{
    /// <summary>
    /// Raise this whenever a change to <c>ReadingOrder/</c>, <c>PostProcessing/</c>, <c>Chapters/</c>,
    /// <c>Contents/</c> or <c>Typography/</c> changes the composed book text, the chapters or the e-book's marks:
    /// existing e-books then count as improvable.
    /// </summary>
    /// <remarks>
    /// 2: dropped opening quotation marks of dialogue are restored (#50). 3: numbered parts of the book are suggested
    /// as parts that hold the chapters after them (#52). 4: dropped closing quotation marks before speech tags, and
    /// both marks of dialogue that lost them all, are restored (#87). 5: straight quotation marks and apostrophes
    /// become typographic ones in the e-book (#88). 6: hyphens between spaces become dashes and three dots an ellipsis
    /// in the e-book (#97). 7: the labels within pictures on text pages are left out, the pictures are placed after the
    /// paragraphs that begin above them, and a picture right before a chapter's first paragraph opens the chapter (#92).
    /// 8: a word recognized twice where the engine split a bent line is dropped, and the pieces join (#94).
    /// </remarks>
    public const int CurrentVersion = 8;

    public string Name => "text";

    public int Version => CurrentVersion;
}
