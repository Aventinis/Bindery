namespace Bindery.Imaging.Preparation;

/// <summary>The average colour of the brighter half of a cell's pixels, per channel from 0 to 255.</summary>
internal readonly record struct CellColour(double Red, double Green, double Blue)
{
    public double Sum => Red + Green + Blue;
}
