using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// Derives what is stored for a page from its recognized layout: the text in reading order, its confidence
/// and the suggested role. Processing uses it after OCR, and existing pages are derived again from their
/// stored layouts whenever <see cref="Version"/> grows, so better rules reach books without OCR (#46).
/// </summary>
public interface IPageDerivation
{
    /// <summary>
    /// The version of the rules behind <see cref="Derive"/>; stored with every page. It grows whenever the reading
    /// order or the role suggestion changes.
    /// </summary>
    int Version { get; }

    /// <summary>Derives the page's text, confidence and suggested role from its layout.</summary>
    DerivedPage Derive(OcrResult layout);
}
