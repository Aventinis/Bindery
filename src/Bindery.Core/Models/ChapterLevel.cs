namespace Bindery.Core.Models;

/// <summary>
/// Where an entry stands in the table of contents: a part ("Part One", "Zweiter Teil") holds the chapters that follow
/// it up to the next part. Values are persisted – never renumber them.
/// </summary>
public enum ChapterLevel
{
    /// <summary>A chapter: below the part before it, or at the top if no part comes before it.</summary>
    Chapter = 0,

    /// <summary>A part of the book that holds the chapters after it.</summary>
    Part = 1,
}
