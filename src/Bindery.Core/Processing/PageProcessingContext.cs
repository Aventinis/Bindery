using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Core.Processing;

/// <summary>
/// What the processing steps of one page hand on to each other.
/// </summary>
/// <param name="page">The page being processed.</param>
/// <param name="workFilePath">A file the steps may write intermediate images to; deleted afterwards.</param>
public sealed class PageProcessingContext(Page page, string workFilePath)
{
    public Page Page { get; } = page;

    /// <summary>A file the steps may write intermediate images to; the worker deletes it afterwards.</summary>
    public string WorkFilePath { get; } = workFilePath;

    /// <summary>The image to recognize, once a step prepared it.</summary>
    public string? ImagePath { get; set; }

    /// <summary>The recognized layout, once a step recognized it.</summary>
    public OcrResult? Recognition { get; set; }

    /// <summary>
    /// Text in reading order, confidence and suggested role, once a step derived them from the layout; otherwise
    /// the engine's order is stored and the page is text.
    /// </summary>
    public DerivedPage? Derived { get; set; }

    /// <summary>The version of the rules that produced <see cref="Derived"/>; 0 while nothing was derived.</summary>
    public int DerivationVersion { get; set; }
}
