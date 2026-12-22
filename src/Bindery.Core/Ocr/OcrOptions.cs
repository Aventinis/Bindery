namespace Bindery.Core.Ocr;

/// <summary>
/// Settings for one recognition run.
/// </summary>
/// <param name="Languages">
/// Expected languages as ISO 639-2 codes (e.g. <c>deu</c>, <c>eng</c>), most likely first. Engines that do not
/// need language hints ignore them.
/// </param>
public sealed record OcrOptions(IReadOnlyList<string> Languages)
{
    /// <summary>German and English, the default for new books.</summary>
    public static OcrOptions Default { get; } = new(["deu", "eng"]);
}
