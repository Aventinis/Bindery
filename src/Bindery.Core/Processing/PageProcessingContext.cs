using Bindery.Core.Models;
using Bindery.Core.Ocr;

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

    /// <summary>The page's text in reading order, once a step arranged it; otherwise the engine's order is used.</summary>
    public string? Text { get; set; }

    /// <summary>The role suggested from the layout, once a step classified the page; otherwise the page is text.</summary>
    public PageRole? SuggestedRole { get; set; }
}
