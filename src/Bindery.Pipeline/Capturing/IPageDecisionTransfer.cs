using Bindery.Core.Models;

namespace Bindery.Pipeline.Capturing;

/// <summary>
/// Carries what the user decided about the pages of a capture – chapters they chose, the cover and roles they
/// chose – over to the pages that replace them when the photo is retaken or its mode changes.
/// </summary>
internal interface IPageDecisionTransfer
{
    /// <summary>Reads the user's decisions about the pages of <paramref name="capture"/>.</summary>
    Task<CapturedDecisions> ReadAsync(ScanCapture capture, CancellationToken cancellationToken);

    /// <summary>
    /// Applies <paramref name="decisions"/> to the pages <paramref name="captureId"/> has now: to the page of the
    /// same side, else to its first page. A chapter that would start where one of the user already starts is
    /// dropped. Does nothing if the capture has no pages yet.
    /// </summary>
    Task ApplyAsync(CapturedDecisions decisions, Guid captureId, CancellationToken cancellationToken);
}
