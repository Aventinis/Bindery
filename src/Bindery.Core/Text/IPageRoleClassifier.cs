using Bindery.Core.Models;
using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// Suggests a page's role from its recognized layout. It only suggests a role other than
/// <see cref="PageRole.Text"/> when the page is clearly not book text; in doubt a page stays text.
/// </summary>
public interface IPageRoleClassifier
{
    /// <summary>Returns <see cref="PageRole.Text"/>, <see cref="PageRole.Illustration"/> or <see cref="PageRole.Contents"/>.</summary>
    PageRole Suggest(OcrResult recognition);
}
