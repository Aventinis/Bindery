namespace Bindery.Core.Imaging;

/// <summary>
/// How sharp the text of one part of a photo is.
/// </summary>
/// <param name="EdgeWidth">
/// The width over which the text's edges change from paper to ink, in pixels of the downscaled image the
/// measurement runs on (about 2 for a sharp photo, more the blurrier it is); for a shake, the width in the
/// direction it blurs most. Without text the edges of the paper decide. <see langword="null"/> if the part shows
/// too few clear edges to tell (blank paper filling the whole part).
/// </param>
public sealed record PartSharpness(double? EdgeWidth);
