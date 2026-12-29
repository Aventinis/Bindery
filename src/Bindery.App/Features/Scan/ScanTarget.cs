using System.Globalization;

namespace Bindery.App.Features.Scan;

/// <summary>
/// The book a scan screen works on and where its photos go, read from the navigation query.
/// </summary>
public sealed class ScanTarget
{
    public const string BookIdParameter = "bookId";
    public const string InsertAtParameter = "insertAt";
    public const string ReplaceParameter = "replace";

    private ScanTarget(Guid bookId, ScanTargetKind kind, int insertPosition, Guid replacedCaptureId)
    {
        BookId = bookId;
        Kind = kind;
        InsertPosition = insertPosition;
        ReplacedCaptureId = replacedCaptureId;
    }

    public Guid BookId { get; }

    public ScanTargetKind Kind { get; }

    /// <summary>Position the next photo is inserted at; only meaningful for <see cref="ScanTargetKind.Insert"/>.</summary>
    public int InsertPosition { get; private set; }

    /// <summary>The capture being retaken; only meaningful for <see cref="ScanTargetKind.Replace"/>.</summary>
    public Guid ReplacedCaptureId { get; }

    /// <summary>Reads the target from Shell query parameters; without extra parameters photos are appended.</summary>
    public static ScanTarget FromQuery(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        var bookId = ReadGuid(query, BookIdParameter) ?? Guid.Empty;

        if (ReadGuid(query, ReplaceParameter) is { } captureId)
        {
            return new ScanTarget(bookId, ScanTargetKind.Replace, 0, captureId);
        }

        if (query.TryGetValue(InsertAtParameter, out var value)
            && int.TryParse(value?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var position))
        {
            return new ScanTarget(bookId, ScanTargetKind.Insert, position, Guid.Empty);
        }

        return new ScanTarget(bookId, ScanTargetKind.Append, 0, Guid.Empty);
    }

    /// <summary>Moves the insert position behind a photo that was just inserted, so pages stay in order.</summary>
    public void AdvanceInsertPosition()
    {
        InsertPosition++;
    }

    private static Guid? ReadGuid(IDictionary<string, object> query, string name)
    {
        return query.TryGetValue(name, out var value) && Guid.TryParse(value?.ToString(), out var id) ? id : null;
    }
}
