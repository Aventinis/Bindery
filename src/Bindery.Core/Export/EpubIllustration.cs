namespace Bindery.Core.Export;

/// <summary>The picture of an illustration page for the e-book.</summary>
/// <param name="PageId">The illustration page.</param>
/// <param name="ImagePath">A JPEG file with the picture.</param>
public sealed record EpubIllustration(Guid PageId, string ImagePath);
