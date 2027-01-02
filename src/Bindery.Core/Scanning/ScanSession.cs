namespace Bindery.Core.Scanning;

/// <summary>
/// The scan screen that is open: which book it photographs and where the photos go. Remembered while the screen
/// is open, so it can be offered again after the app was ended.
/// </summary>
/// <param name="BookId">The book being photographed.</param>
/// <param name="InsertPosition">Where the next photo is inserted; <see langword="null"/> when photos are appended.</param>
/// <param name="LastActive">When the session was last remembered.</param>
public sealed record ScanSession(Guid BookId, int? InsertPosition, DateTimeOffset LastActive);
