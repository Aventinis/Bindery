namespace Bindery.Imaging.Splitting;

/// <summary>
/// Small helpers for one-dimensional profiles.
/// </summary>
internal static class ProfileMath
{
    /// <summary>Moving average over <c>2 × radius + 1</c> values; the window is cut at the ends.</summary>
    public static double[] Smooth(double[] values, int radius)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfNegative(radius);

        var prefix = PrefixSums(values);
        var smoothed = new double[values.Length];

        for (var index = 0; index < values.Length; index++)
        {
            smoothed[index] = Mean(prefix, index - radius, index + radius);
        }

        return smoothed;
    }

    /// <summary>Prefix sums: <c>result[i]</c> is the sum of the first <c>i</c> values.</summary>
    public static double[] PrefixSums(double[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var prefix = new double[values.Length + 1];

        for (var index = 0; index < values.Length; index++)
        {
            prefix[index + 1] = prefix[index] + values[index];
        }

        return prefix;
    }

    /// <summary>Mean of the values from <paramref name="first"/> to <paramref name="last"/>, clamped to the profile.</summary>
    public static double Mean(double[] prefix, int first, int last)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        var count = prefix.Length - 1;
        var from = Math.Clamp(first, 0, count - 1);
        var to = Math.Clamp(last, 0, count - 1);

        if (to < from)
        {
            return 0;
        }

        return (prefix[to + 1] - prefix[from]) / (to - from + 1);
    }

    /// <summary>Largest value from <paramref name="first"/> to <paramref name="last"/>, clamped to the profile.</summary>
    public static double Max(double[] values, int first, int last)
    {
        ArgumentNullException.ThrowIfNull(values);

        var from = Math.Clamp(first, 0, values.Length - 1);
        var to = Math.Clamp(last, 0, values.Length - 1);
        var max = 0.0;

        for (var index = from; index <= to; index++)
        {
            max = Math.Max(max, values[index]);
        }

        return max;
    }
}
