using Bindery.Core.Ocr;
using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Pictures;

/// <summary>
/// One page prepared for the picture search: its cells, its text column, where a picture may be, and the groups of
/// ink outside the text that may be pictures.
/// </summary>
internal sealed class PicturePage
{
    /// <summary>A cell is half a line high: fine enough to follow the edge of a picture.</summary>
    private const double CellLines = 0.5;

    private const int MinCellSize = 3;

    /// <summary>A cell with at least this share of ink pixels holds print.</summary>
    internal const float MinCellInk = 0.06f;

    /// <summary>Ink this many cells apart (a line) belongs to the same picture.</summary>
    private const int Closing = 2;

    /// <summary>Without running text a page is taken to have this many lines.</summary>
    private const double FallbackLinesPerPage = 50;

    private PicturePage(PictureGrid grid, TextColumn? column, SearchArea area, IReadOnlyList<OcrLine> lines, double scale, double lineHeight)
    {
        Grid = grid;
        Column = column;
        Area = area;
        Lines = lines;
        Scale = scale;
        LineHeight = lineHeight;
    }

    public PictureGrid Grid { get; }

    /// <summary>The running text's column in layout pixels, if the page has running text.</summary>
    public TextColumn? Column { get; }

    public SearchArea Area { get; }

    public IReadOnlyList<OcrLine> Lines { get; }

    /// <summary>Layout pixels × scale = pixels of the grid's image.</summary>
    public double Scale { get; }

    /// <summary>The height of a line in layout pixels.</summary>
    public double LineHeight { get; }

    /// <summary>The page of <paramref name="ink"/> (the prepared page, downscaled) with its <paramref name="layout"/>.</summary>
    public static PicturePage Create(InkMask ink, OcrResult layout)
    {
        ArgumentNullException.ThrowIfNull(ink);
        ArgumentNullException.ThrowIfNull(layout);

        var lines = layout.Blocks.SelectMany(block => block.Lines).ToList();
        var column = TextColumn.Of(lines);
        var scale = (double)ink.Width / layout.ImageWidth;
        var lineHeight = column?.LineHeight ?? (layout.ImageHeight / FallbackLinesPerPage);
        var cellSize = Math.Max(MinCellSize, (int)Math.Round(lineHeight * scale * CellLines));
        var grid = PictureGrid.Create(ink, lines, scale, cellSize);

        return new PicturePage(grid, column, SearchArea.Of(grid, column, scale), lines, scale, lineHeight);
    }

    /// <summary>The groups of ink cells outside the text within the search area.</summary>
    public List<CellBox> Groups()
    {
        var cells = new bool[Grid.Columns * Grid.Rows];

        for (var row = 0; row < Grid.Rows; row++)
        {
            for (var column = 0; column < Grid.Columns; column++)
            {
                cells[(row * Grid.Columns) + column] = Area.Contains(column, row)
                    && !Grid.IsText(column, row)
                    && Grid.Ink(column, row) >= MinCellInk;
            }
        }

        return CellGroups.Find(cells, Grid.Columns, Grid.Rows, Closing);
    }
}
