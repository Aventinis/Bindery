using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>The part of a picture across a double page (#102) that one page contributes.</summary>
/// <param name="InArea">The part in pixels of the page's area: the half of the picture, widened to the fold.</param>
/// <param name="AreaToOutput">The transformation from area pixels to pixels of the joined picture.</param>
/// <param name="InOutput">Where the part lies in the joined picture; nothing of the page is drawn outside it.</param>
internal readonly record struct SpreadStrip(SKRect InArea, SKMatrix AreaToOutput, SKRect InOutput);
