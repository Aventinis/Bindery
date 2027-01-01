using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;

namespace Bindery.Core.Processing;

/// <summary>
/// What processing found out about a page, stored when the page is completed.
/// </summary>
/// <param name="Text">The page's text in reading order.</param>
/// <param name="Confidence">Average word confidence between 0 and 1, if the engine reports one.</param>
/// <param name="Layout">The recognized blocks, lines and words with their positions.</param>
/// <param name="SuggestedRole">The role suggested from the layout; a role chosen by the user is kept.</param>
/// <param name="DerivationVersion">
/// The version of the rules that derived text, confidence and role from the layout (<c>IPageDerivation.Version</c>).
/// </param>
/// <param name="Pictures">
/// The pictures found on the page (#92), <see langword="null"/> if the page was not searched.
/// </param>
/// <param name="PictureVersion">
/// The version of the rules that found <paramref name="Pictures"/> (<c>IPictureRegionFinder.Version</c>).
/// </param>
public sealed record PageRecognition(
    string Text,
    double? Confidence,
    OcrResult Layout,
    PageRole SuggestedRole,
    int DerivationVersion,
    IReadOnlyList<PictureRegion>? Pictures = null,
    int PictureVersion = 0);
