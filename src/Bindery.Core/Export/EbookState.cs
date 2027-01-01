namespace Bindery.Core.Export;

/// <summary>
/// Whether a book's stored e-book matches the book and the app's rules. A change to the book outweighs newer rules.
/// </summary>
public enum EbookState
{
    /// <summary>The book has no e-book yet.</summary>
    None = 0,

    /// <summary>The e-book was made from the book as it is now.</summary>
    Current = 1,

    /// <summary>The book changed since the e-book was made, or it is not known what the e-book was made from.</summary>
    Outdated = 2,

    /// <summary>
    /// The e-book was made from the book as it is now, but with older rules (<see cref="IEbookRulesVersion"/>) than
    /// the app's: made again, it would be better.
    /// </summary>
    Improvable = 3,
}
