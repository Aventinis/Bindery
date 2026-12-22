namespace Bindery.Storage;

/// <summary>
/// Where Bindery keeps its data: the SQLite database and one directory per book.
/// </summary>
/// <param name="RootDirectory">App data directory, e.g. <c>FileSystem.AppDataDirectory</c>.</param>
internal sealed record StorageOptions(string RootDirectory)
{
    public string DatabasePath => Path.Combine(RootDirectory, "bindery.db");

    public string BooksDirectory => Path.Combine(RootDirectory, "books");
}
