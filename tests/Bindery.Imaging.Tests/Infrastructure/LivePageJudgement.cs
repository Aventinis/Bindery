using Bindery.Imaging.Preparation;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// How well the preparer's page area fits a hand-measured <see cref="LivePageSample"/>.
/// </summary>
/// <param name="AngleError">Degrees between the corrected angle and the measured line slope; null without lines.</param>
/// <param name="TextOutside">How far the furthest text point lies outside the area, as a share of the page's longer edge.</param>
/// <param name="BackgroundShare">Share of the area that shows background (inside the photo, outside the paper).</param>
internal sealed record LivePageJudgement(double? AngleError, double TextOutside, double BackgroundShare)
{
    /// <summary>Points per side of the grid that measures the background inside the area.</summary>
    private const int GridSize = 60;

    public static LivePageJudgement Judge(LivePageSample sample, PageAnalysis analysis, SKSizeI analysedSize)
    {
        ArgumentNullException.ThrowIfNull(sample);

        var corrected = analysis.Skew.IsReliable ? analysis.Skew.Degrees : 0;
        double? angleError = sample.SlopeDegrees is { } slope ? Math.Abs(corrected - slope) : null;

        return new LivePageJudgement(
            angleError,
            MeasureTextOutside(sample, analysis.Area, analysedSize),
            MeasureBackground(sample, analysis.Area, analysedSize));
    }

    private static double MeasureTextOutside(LivePageSample sample, PageArea area, SKSizeI size)
    {
        var worst = 0.0;

        foreach (var point in sample.Text)
        {
            var inArea = area.ToArea(new SKPoint(point.X * size.Width, point.Y * size.Height));
            var dx = Math.Max(0, Math.Max(-inArea.X, inArea.X - area.Size.Width));
            var dy = Math.Max(0, Math.Max(-inArea.Y, inArea.Y - area.Size.Height));
            worst = Math.Max(worst, Math.Max(dx, dy));
        }

        return worst / Math.Max(size.Width, size.Height);
    }

    private static double MeasureBackground(LivePageSample sample, PageArea area, SKSizeI size)
    {
        var background = 0;

        for (var row = 0; row < GridSize; row++)
        {
            for (var column = 0; column < GridSize; column++)
            {
                var inArea = new SKPoint(
                    (column + 0.5f) / GridSize * area.Size.Width,
                    (row + 0.5f) / GridSize * area.Size.Height);
                var inPage = area.FromArea(inArea);
                var x = inPage.X / size.Width;
                var y = inPage.Y / size.Height;
                var isInPhoto = x is >= 0 and <= 1 && y is >= 0 and <= 1;

                if (isInPhoto && !IsInside(sample.Paper, x, y))
                {
                    background++;
                }
            }
        }

        return background / (double)(GridSize * GridSize);
    }

    /// <summary>Whether the point lies inside the polygon (even-odd rule).</summary>
    private static bool IsInside(IReadOnlyList<SKPoint> polygon, double x, double y)
    {
        var inside = false;

        for (int index = 0, previous = polygon.Count - 1; index < polygon.Count; previous = index++)
        {
            var a = polygon[index];
            var b = polygon[previous];
            var crosses = (a.Y > y) != (b.Y > y) && x < ((b.X - a.X) * (y - a.Y) / (b.Y - a.Y)) + a.X;

            if (crosses)
            {
                inside = !inside;
            }
        }

        return inside;
    }
}
