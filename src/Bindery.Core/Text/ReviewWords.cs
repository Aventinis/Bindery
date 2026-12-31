using Bindery.Core.Imaging;

namespace Bindery.Core.Text;

/// <summary>
/// The recognized words of the page under review, from its stored layout.
/// </summary>
/// <param name="ImageSize">The size of the prepared image the word positions refer to.</param>
/// <param name="Words">The words in the order text recognition reported them.</param>
public sealed record ReviewWords(PixelSize ImageSize, IReadOnlyList<ReviewWord> Words);
