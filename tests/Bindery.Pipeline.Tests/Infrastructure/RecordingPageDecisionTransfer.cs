using Bindery.Core.Models;
using Bindery.Pipeline.Capturing;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Records which captures' decisions were read and where they were applied; <see cref="BeforeApply"/> lets a test
/// look at the state at that moment.
/// </summary>
internal sealed class RecordingPageDecisionTransfer : IPageDecisionTransfer
{
    public List<Guid> ReadCaptures { get; } = [];

    public List<(Guid ReadFrom, Guid AppliedTo)> Applied { get; } = [];

    public Action? BeforeApply { get; set; }

    public Task<CapturedDecisions> ReadAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        ReadCaptures.Add(capture.Id);

        // The page list carries the capture the decisions were read from, so a test can match read and apply.
        var marker = new PageDecisions(PageSide.Single, null, false, []);
        return Task.FromResult(new CapturedDecisions(capture.Id, [marker]));
    }

    public Task ApplyAsync(CapturedDecisions decisions, Guid captureId, CancellationToken cancellationToken)
    {
        BeforeApply?.Invoke();
        Applied.Add((decisions.BookId, captureId));

        return Task.CompletedTask;
    }
}
