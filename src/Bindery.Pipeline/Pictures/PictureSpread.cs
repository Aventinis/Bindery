using Bindery.Core.Models;

namespace Bindery.Pipeline.Pictures;

/// <summary>
/// A picture across both pages of a double page (#102): the e-book shows it once, at the place of its left half.
/// </summary>
/// <param name="Left">The half on the left page.</param>
/// <param name="Right">The half on the right page of the same capture.</param>
internal sealed record PictureSpread(PagePicture Left, PagePicture Right);
