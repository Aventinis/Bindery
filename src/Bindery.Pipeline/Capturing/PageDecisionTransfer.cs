using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Capturing;

/// <inheritdoc cref="IPageDecisionTransfer"/>
/// <remarks>
/// Suggested chapters and roles are not carried over: the next recognition and chapter suggestion find them again.
/// </remarks>
internal sealed class PageDecisionTransfer(
    IPageRepository pages,
    IChapterRepository chapters,
    IBookRepository books) : IPageDecisionTransfer
{
    public async Task<CapturedDecisions> ReadAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var capturePages = await pages.GetByCaptureAsync(capture.Id, cancellationToken);

        if (capturePages.Count == 0)
        {
            return new CapturedDecisions(capture.BookId, []);
        }

        var book = await books.GetAsync(capture.BookId, cancellationToken);
        var bookChapters = await chapters.GetByBookAsync(capture.BookId, cancellationToken);
        var decisions = capturePages
            .Select(page => Decide(page, book?.CoverPageId, bookChapters))
            .Where(decision => !decision.IsEmpty)
            .ToList();

        return new CapturedDecisions(capture.BookId, decisions);
    }

    public async Task ApplyAsync(CapturedDecisions decisions, Guid captureId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(decisions);

        if (decisions.IsEmpty)
        {
            return;
        }

        var newPages = await pages.GetByCaptureAsync(captureId, cancellationToken);

        if (newPages.Count == 0)
        {
            return;
        }

        var rolesSet = new HashSet<Guid>();

        foreach (var decision in decisions.Pages)
        {
            var target = newPages.FirstOrDefault(page => page.Side == decision.Side) ?? newPages[0];

            if (decision.Role is { } role && rolesSet.Add(target.Id))
            {
                await pages.SetRoleAsync(target.Id, role, cancellationToken);
            }

            if (decision.IsCover)
            {
                await SetCoverAsync(decisions.BookId, target.Id, cancellationToken);
            }

            foreach (var chapter in decision.Chapters)
            {
                await AddChapterAsync(target.Id, chapter, cancellationToken);
            }
        }
    }

    private static PageDecisions Decide(Page page, Guid? coverPageId, IReadOnlyList<Chapter> bookChapters)
    {
        var role = page.RoleSource == PageRoleSource.User ? page.Role : (PageRole?)null;
        var pageChapters = bookChapters
            .Where(chapter => chapter.StartPageId == page.Id && chapter.Source == ChapterSource.User)
            .ToList();

        return new PageDecisions(page.Side, role, page.Id == coverPageId, pageChapters);
    }

    private async Task SetCoverAsync(Guid bookId, Guid pageId, CancellationToken cancellationToken)
    {
        if (await books.GetAsync(bookId, cancellationToken) is { } book)
        {
            await books.UpdateAsync(book with { CoverPageId = pageId }, cancellationToken);
        }
    }

    private async Task AddChapterAsync(Guid pageId, Chapter chapter, CancellationToken cancellationToken)
    {
        try
        {
            await chapters.AddAsync(pageId, chapter.StartParagraph, chapter.Title, chapter.Level, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            // A chapter of the user already starts there (two pages folded into one); the first one stays.
        }
    }
}
