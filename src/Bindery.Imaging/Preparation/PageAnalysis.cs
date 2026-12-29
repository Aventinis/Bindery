using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>What the analysis of a small copy of a page found, in that copy's pixels.</summary>
/// <param name="Area">The part that becomes the prepared page, turned to level the text lines.</param>
/// <param name="Skew">The measured slant of the text lines.</param>
/// <param name="Paper">The paper's colour, used for parts of the area outside the photo.</param>
internal readonly record struct PageAnalysis(PageArea Area, SkewEstimate Skew, SKColor Paper);
