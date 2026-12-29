using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Marks the paper of a photographed page on a grid of small cells. A cell is paper if the brighter half of
/// its pixels has the paper's colour: about as bright and of the same hue, after balancing the photo's white
/// on the paper in the middle of the page. Text keeps a cell paper (its bright half is the paper around the
/// letters), while patterned, coloured or grey backgrounds, fingers and the book's cover do not.
/// The paper is grown from the middle of the page across cells whose brightness changes only gently, so a
/// shadow towards the fold stays paper while the edge of the page stops the growth even where the
/// background is as light as paper.
/// </summary>
internal sealed class PaperMask
{
    /// <summary>The cell's edge as a share of the image's longer edge: 8 px at 1000 px.</summary>
    private const double CellShare = 1.0 / 125;

    private const int MinCellSize = 4;

    /// <summary>The paper's colour is measured in this middle part of the page (share of each edge).</summary>
    private const double CentreMargin = 0.25;

    /// <summary>
    /// A cell is too colourful for paper above this spread of the balanced colour channels. Paper in shadow
    /// takes on the colour of other light, so this is generous; coloured backgrounds lie far above.
    /// </summary>
    private const double MaxChroma = 0.3;

    /// <summary>The paper grows from cells in the middle at most this colourful.</summary>
    private const double MaxSeedChroma = 0.12;

    /// <summary>A cell darker than this share of the paper is not paper, even in shadow.</summary>
    private const double MinLevel = 0.4;

    /// <summary>The paper grows from cells in the middle at least this bright.</summary>
    private const double MinSeedLevel = 0.9;

    /// <summary>Neighbouring paper cells differ by at most this much brightness (share of the paper's).</summary>
    private const double MaxStep = 0.1;

    /// <summary>Neighbouring paper cells differ by at most this much chroma: shadows tint the paper gradually.</summary>
    private const double MaxChromaStep = 0.08;

    /// <summary>Less paper than this share of the image is no page; the whole image is taken.</summary>
    private const double MinPaperShare = 0.1;

    private readonly bool[] _paper;
    private readonly bool[] _grown;
    private readonly double[] _level;

    private PaperMask(
        int width,
        int height,
        int cellSize,
        int columns,
        int rows,
        CellLayers layers,
        SKColor colour,
        bool isFound)
    {
        Width = width;
        Height = height;
        CellSize = cellSize;
        Columns = columns;
        Rows = rows;
        _paper = layers.Paper;
        _grown = layers.Grown;
        _level = layers.Level;
        Colour = colour;
        IsFound = isFound;
    }

    /// <summary>Width of the measured image in pixels.</summary>
    public int Width { get; }

    /// <summary>Height of the measured image in pixels.</summary>
    public int Height { get; }

    public int CellSize { get; }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>The paper's colour as photographed (brighter half of the cells in the middle).</summary>
    public SKColor Colour { get; }

    /// <summary>Whether a page was found; otherwise every cell counts as paper.</summary>
    public bool IsFound { get; }

    /// <summary>Whether the cell at <paramref name="column"/>, <paramref name="row"/> is paper.</summary>
    public bool this[int column, int row] => _paper[(row * Columns) + column];

    /// <summary>
    /// Whether the cell was reached as paper itself, not only enclosed by paper like a large letter or a
    /// picture; only such cells have a meaningful <see cref="Level"/>.
    /// </summary>
    public bool IsGrown(int column, int row) => _grown[(row * Columns) + column];

    /// <summary>The cell's brightness as a share of the paper's.</summary>
    public double Level(int column, int row) => _level[(row * Columns) + column];

    /// <summary>Whether the pixel at <paramref name="x"/>, <paramref name="y"/> lies in a paper cell.</summary>
    public bool ContainsPixel(int x, int y)
    {
        var column = Math.Min(x / CellSize, Columns - 1);
        var row = Math.Min(y / CellSize, Rows - 1);

        return this[column, row];
    }

    /// <summary>Finds the paper in <paramref name="image"/>, a small colour copy of the page.</summary>
    public static PaperMask Find(SKBitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var cellSize = Math.Max(MinCellSize, (int)Math.Round(Math.Max(image.Width, image.Height) * CellShare));
        var columns = Math.Max(1, image.Width / cellSize);
        var rows = Math.Max(1, image.Height / cellSize);
        var cells = CellColours.Measure(image, cellSize, columns, rows);
        var paper = PaperColour(cells, columns, rows);
        var balanced = BalancedCells.Create(cells, paper);
        var grown = Grow(balanced, columns, rows);
        var filled = (bool[])grown.Clone();
        FillHoles(filled, columns, rows);

        var share = filled.Count(cell => cell) / (double)filled.Length;
        var isFound = share >= MinPaperShare;

        if (!isFound)
        {
            Array.Fill(filled, true);
        }

        var colour = new SKColor(ToByte(paper.Red), ToByte(paper.Green), ToByte(paper.Blue));
        var layers = new CellLayers(filled, grown, balanced.Level);

        return new PaperMask(image.Width, image.Height, cellSize, columns, rows, layers, colour, isFound);
    }

    /// <summary>A mask that takes the whole image as paper, for when cropping is off.</summary>
    public static PaperMask Whole(SKBitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var cellSize = Math.Max(MinCellSize, (int)Math.Round(Math.Max(image.Width, image.Height) * CellShare));
        var columns = Math.Max(1, image.Width / cellSize);
        var rows = Math.Max(1, image.Height / cellSize);
        var cells = CellColours.Measure(image, cellSize, columns, rows);
        var paper = PaperColour(cells, columns, rows);
        var all = new bool[columns * rows];
        Array.Fill(all, true);
        var colour = new SKColor(ToByte(paper.Red), ToByte(paper.Green), ToByte(paper.Blue));
        var layers = new CellLayers(all, all, BalancedCells.Create(cells, paper).Level);

        return new PaperMask(image.Width, image.Height, cellSize, columns, rows, layers, colour, isFound: false);
    }

    /// <summary>The average of the brighter half of the cells in the middle of the page.</summary>
    private static CellColour PaperColour(CellColour[] cells, int columns, int rows)
    {
        var middle = new List<CellColour>();
        var left = (int)(columns * CentreMargin);
        var right = Math.Max(left + 1, (int)Math.Ceiling(columns * (1 - CentreMargin)));
        var top = (int)(rows * CentreMargin);
        var bottom = Math.Max(top + 1, (int)Math.Ceiling(rows * (1 - CentreMargin)));

        for (var row = top; row < Math.Min(bottom, rows); row++)
        {
            for (var column = left; column < Math.Min(right, columns); column++)
            {
                middle.Add(cells[(row * columns) + column]);
            }
        }

        var brighter = middle.OrderByDescending(cell => cell.Sum).Take(Math.Max(1, middle.Count / 2)).ToList();

        return new CellColour(
            brighter.Average(cell => cell.Red),
            brighter.Average(cell => cell.Green),
            brighter.Average(cell => cell.Blue));
    }

    /// <summary>Grows the paper from bright cells in the middle across gentle changes of brightness.</summary>
    private static bool[] Grow(BalancedCells cells, int columns, int rows)
    {
        var paper = new bool[columns * rows];
        var queue = new Queue<int>();

        for (var row = (int)(rows * CentreMargin); row < Math.Ceiling(rows * (1 - CentreMargin)); row++)
        {
            for (var column = (int)(columns * CentreMargin); column < Math.Ceiling(columns * (1 - CentreMargin)); column++)
            {
                var index = (row * columns) + column;

                if (cells.Chroma[index] <= MaxSeedChroma && cells.Level[index] >= MinSeedLevel)
                {
                    paper[index] = true;
                    queue.Enqueue(index);
                }
            }
        }

        while (queue.TryDequeue(out var index))
        {
            var column = index % columns;
            var row = index / columns;

            TryGrow(cells, paper, queue, index, column > 0 ? index - 1 : -1);
            TryGrow(cells, paper, queue, index, column < columns - 1 ? index + 1 : -1);
            TryGrow(cells, paper, queue, index, row > 0 ? index - columns : -1);
            TryGrow(cells, paper, queue, index, row < rows - 1 ? index + columns : -1);
        }

        return paper;
    }

    private static void TryGrow(BalancedCells cells, bool[] paper, Queue<int> queue, int from, int to)
    {
        if (to < 0 || paper[to] || !IsPaperLike(cells, to))
        {
            return;
        }

        var isGentle = Math.Abs(cells.Level[to] - cells.Level[from]) <= MaxStep
            && Math.Abs(cells.Chroma[to] - cells.Chroma[from]) <= MaxChromaStep;

        if (!isGentle)
        {
            return;
        }

        paper[to] = true;
        queue.Enqueue(to);
    }

    private static bool IsPaperLike(BalancedCells cells, int index)
    {
        return cells.Chroma[index] <= MaxChroma && cells.Level[index] >= MinLevel;
    }

    /// <summary>
    /// Marks cells enclosed by paper as paper: large or bold letters, pictures and stains on the page.
    /// Everything not reachable from the image's border without crossing paper is enclosed.
    /// </summary>
    private static void FillHoles(bool[] paper, int columns, int rows)
    {
        var outside = new bool[paper.Length];
        var queue = new Queue<int>();

        for (var index = 0; index < paper.Length; index++)
        {
            var column = index % columns;
            var row = index / columns;
            var isBorder = column == 0 || row == 0 || column == columns - 1 || row == rows - 1;

            if (isBorder && !paper[index])
            {
                outside[index] = true;
                queue.Enqueue(index);
            }
        }

        while (queue.TryDequeue(out var index))
        {
            var column = index % columns;
            var row = index / columns;

            MarkOutside(paper, outside, queue, column > 0 ? index - 1 : -1);
            MarkOutside(paper, outside, queue, column < columns - 1 ? index + 1 : -1);
            MarkOutside(paper, outside, queue, row > 0 ? index - columns : -1);
            MarkOutside(paper, outside, queue, row < rows - 1 ? index + columns : -1);
        }

        for (var index = 0; index < paper.Length; index++)
        {
            paper[index] = !outside[index];
        }
    }

    private static void MarkOutside(bool[] paper, bool[] outside, Queue<int> queue, int index)
    {
        if (index < 0 || paper[index] || outside[index])
        {
            return;
        }

        outside[index] = true;
        queue.Enqueue(index);
    }

    /// <summary>The per-cell results: paper (with holes filled), reached as paper, brightness.</summary>
    private readonly record struct CellLayers(bool[] Paper, bool[] Grown, double[] Level);

    private static byte ToByte(double value)
    {
        return (byte)Math.Clamp(Math.Round(value), 0, 255);
    }
}
