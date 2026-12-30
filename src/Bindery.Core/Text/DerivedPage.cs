using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// What is stored for a page, derived from its recognized layout without running OCR again.
/// </summary>
/// <param name="Text">The page's text in reading order.</param>
/// <param name="Confidence">Average word confidence between 0 and 1, if the engine reported one.</param>
/// <param name="SuggestedRole">The role suggested from the layout; a role chosen by the user is kept.</param>
public sealed record DerivedPage(string Text, double? Confidence, PageRole SuggestedRole);
