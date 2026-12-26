using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// A rule that removes page furniture – lines that are printed on the page but are not book text, such as
/// page numbers or running headers. Rules run in the order they are registered, each on what the previous
/// ones left.
/// </summary>
internal interface IPageFurnitureRule
{
    /// <summary>Removes the lines the rule finds from <paramref name="pages"/> and returns them.</summary>
    IReadOnlyList<RemovedLine> Apply(IReadOnlyList<PageDraft> pages);
}
