using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Tests.Analysis;

public sealed class InkMaskTests
{
    private const int Size = 60;

    [Fact]
    public void Create_MarksDarkStrokesOnPaper()
    {
        var mask = InkMask.Create(Image((x, y) => y is >= 29 and < 31 ? 40 : 230));

        Assert.True(mask[30, 30]);
        Assert.False(mask[30, 10]);
    }

    [Fact]
    public void Create_IgnoresEvenlyDarkAreas()
    {
        var mask = InkMask.Create(Image((x, y) => 60));

        Assert.False(mask[30, 30]);
    }

    [Fact]
    public void Create_IgnoresTheBorderOfPaperAndBackground()
    {
        var mask = InkMask.Create(Image((x, y) => x < 30 ? 50 : 230));

        for (var x = 0; x < Size; x++)
        {
            Assert.False(mask[x, 30], $"Column {x} of the border counts as ink.");
        }
    }

    [Fact]
    public void Create_CopesWithLightThatFadesAcrossThePage()
    {
        // Paper fades from 120 on the left to 240 on the right; a stroke is 35% darker than its paper.
        var mask = InkMask.Create(Image(Shaded));

        Assert.True(mask[5, 30], "The stroke in the dark part is missed.");
        Assert.True(mask[55, 30], "The stroke in the bright part is missed.");
        Assert.False(mask[5, 10], "Shaded paper counts as ink.");
    }

    private static float Shaded(int x, int y)
    {
        var paper = 120f + (120f * x / Size);

        return y is >= 29 and < 31 ? paper * 0.65f : paper;
    }

    private static LuminanceImage Image(Func<int, int, float> brightness)
    {
        var values = new float[Size * Size];

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                values[(y * Size) + x] = brightness(x, y);
            }
        }

        return new LuminanceImage(Size, Size, values);
    }
}
