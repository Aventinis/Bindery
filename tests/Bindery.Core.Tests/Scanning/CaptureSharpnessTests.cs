using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Scanning;

namespace Bindery.Core.Tests.Scanning;

public sealed class CaptureSharpnessTests
{
    [Theory]
    [InlineData(2.0, false)]
    [InlineData(CaptureSharpness.MaxEdgeWidth, false)]
    [InlineData(CaptureSharpness.MaxEdgeWidth + 0.01, true)]
    [InlineData(null, false)]
    public void IsBlurry_FollowsTheLimit(double? edgeWidth, bool expected)
    {
        var page = new PageSharpness(PageSide.Single, new PartSharpness(edgeWidth));

        Assert.Equal(expected, page.IsBlurry);
    }

    [Fact]
    public void BlurrySides_ListsTheBlurryPagesInReadingOrder()
    {
        var sharpness = new CaptureSharpness(
            Guid.CreateVersion7(),
            [
                new PageSharpness(PageSide.Left, new PartSharpness(6)),
                new PageSharpness(PageSide.Right, new PartSharpness(7)),
            ]);

        Assert.Equal([PageSide.Left, PageSide.Right], sharpness.BlurrySides);
        Assert.True(sharpness.IsBlurry);
    }

    [Fact]
    public void IsBlurry_IsFalseWithoutPages()
    {
        var sharpness = new CaptureSharpness(Guid.CreateVersion7(), []);

        Assert.False(sharpness.IsBlurry);
        Assert.Empty(sharpness.BlurrySides);
    }
}
