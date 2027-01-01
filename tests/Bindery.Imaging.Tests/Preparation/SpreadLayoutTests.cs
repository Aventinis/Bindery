using Bindery.Core.Imaging;
using Bindery.Imaging.Preparation;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

/// <summary>
/// Joining the halves of a picture across a double page (#102). The photo is 1600 × 1000 pixels with the fold at
/// 800; unless a test says otherwise each page is its half of the photo, unturned, analysed at full size.
/// </summary>
public sealed class SpreadLayoutTests
{
    private const float Fold = 800;
    private const float Tolerance = 0.5f;

    private static readonly PageArea _page = new(new SKPoint(400, 500), new SKSize(800, 1000), 0);

    /// <summary>Photo x 300–760, y 500–900 on the left page.</summary>
    private static readonly PictureRegion _leftHalf = new(0.375, 0.5, 0.575, 0.4);

    /// <summary>Photo x 840–1300, y 500–900 on the right page.</summary>
    private static readonly PictureRegion _rightHalf = new(0.05, 0.5, 0.575, 0.4);

    [Fact]
    public void Create_WidensBothHalvesToTheFold()
    {
        var layout = SpreadLayout.Create(Left(_leftHalf), Right(_rightHalf), Fold, 4000);

        Assert.Equal(new SKSizeI(1000, 400), layout.Size);
        AssertNear(new SKRect(0, 0, 500, 400), layout.Left.InOutput);
        AssertNear(new SKRect(500, 0, 1000, 400), layout.Right.InOutput);
    }

    [Fact]
    public void Create_DrawsEachHalfOnlyWithinItsOwnHeight()
    {
        var taller = _rightHalf with { Top = 0.3, Height = 0.6 };

        var layout = SpreadLayout.Create(Left(_leftHalf), Right(taller), Fold, 4000);

        Assert.Equal(new SKSizeI(1000, 600), layout.Size);
        AssertNear(new SKRect(0, 200, 500, 600), layout.Left.InOutput);
        AssertNear(new SKRect(500, 0, 1000, 600), layout.Right.InOutput);
    }

    [Fact]
    public void Create_AppliesTheSizeLimitToTheWholePicture()
    {
        var layout = SpreadLayout.Create(Left(_leftHalf), Right(_rightHalf), Fold, 500);

        Assert.Equal(new SKSizeI(500, 200), layout.Size);
        Assert.Equal(0.5, layout.Scale, 3);
    }

    [Fact]
    public void Create_JoinsPagesAnalysedAtDifferentSizes()
    {
        var halfSize = new PageArea(new SKPoint(200, 250), new SKSize(400, 500), 0);
        var right = new SpreadHalf(halfSize, 2, Fold, _rightHalf);

        var layout = SpreadLayout.Create(Left(_leftHalf), right, Fold, 4000);

        Assert.Equal(new SKSizeI(1000, 400), layout.Size);
        AssertNear(new SKRect(500, 0, 1000, 400), layout.Right.InOutput);
    }

    [Theory]
    [InlineData(2.5, -3)]
    [InlineData(-1.5, 4)]
    public void Create_MeetsAtTheFoldWhenThePagesAreTurnedDifferently(double leftDegrees, double rightDegrees)
    {
        var left = new SpreadHalf(_page with { Centre = new SKPoint(420, 480), Degrees = leftDegrees }, 1, 0, _leftHalf);
        var right = new SpreadHalf(_page with { Centre = new SKPoint(390, 530), Degrees = rightDegrees }, 1, Fold, _rightHalf);

        var layout = SpreadLayout.Create(left, right, Fold, 4000);

        // The middle of the picture on the fold lands on the same pixel from either page.
        var middleOfTheFold = new SKPoint(Fold, 700);
        var fromLeft = layout.Left.AreaToOutput.MapPoint(left.ToArea(middleOfTheFold));
        var fromRight = layout.Right.AreaToOutput.MapPoint(right.ToArea(middleOfTheFold));
        Assert.Equal(layout.Left.InOutput.Right, layout.Right.InOutput.Left, Tolerance);
        Assert.InRange(SKPoint.Distance(fromLeft, fromRight), 0, 3);
    }

    [Fact]
    public void Create_ThrowsWhenAHalfLiesPastTheFold()
    {
        var pastTheFold = new PictureRegion(1, 0.5, 0.2, 0.4);

        Assert.Throws<InvalidDataException>(() => SpreadLayout.Create(Left(pastTheFold), Right(_rightHalf), Fold, 4000));
    }

    private static SpreadHalf Left(PictureRegion region)
    {
        return new SpreadHalf(_page, 1, 0, region);
    }

    private static SpreadHalf Right(PictureRegion region)
    {
        return new SpreadHalf(_page, 1, Fold, region);
    }

    private static void AssertNear(SKRect expected, SKRect actual)
    {
        Assert.True(
            Math.Abs(expected.Left - actual.Left) < Tolerance
                && Math.Abs(expected.Top - actual.Top) < Tolerance
                && Math.Abs(expected.Right - actual.Right) < Tolerance
                && Math.Abs(expected.Bottom - actual.Bottom) < Tolerance,
            $"Expected {expected}, got {actual}.");
    }
}
