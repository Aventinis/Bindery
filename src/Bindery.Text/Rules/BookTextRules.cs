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
    public const int CurrentVersion = 1;

    public string Name => "text";

    public int Version => CurrentVersion;
}
