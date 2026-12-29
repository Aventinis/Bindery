namespace Bindery.Imaging.Splitting;

/// <summary>
/// The most fold-like line in a range of columns.
/// </summary>
/// <param name="X">The line's column at mid height of the band.</param>
/// <param name="Score">How much darker the line is than the paper right next to it (brightness levels).</param>
/// <param name="Competitor">The best score of a line elsewhere in the range, away from <see cref="X"/>.</param>
internal readonly record struct CreaseCandidate(double X, double Score, double Competitor);
