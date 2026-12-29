namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Resident memory of the app process in KiB: current (<c>VmRSS</c>) and peak since start (<c>VmHWM</c>).
/// </summary>
internal readonly record struct ProcessMemory(long ResidentKiB, long PeakResidentKiB)
{
    public static ProcessMemory Read()
    {
        long resident = 0;
        long peak = 0;

        foreach (var line in File.ReadLines("/proc/self/status"))
        {
            if (line.StartsWith("VmRSS:", StringComparison.Ordinal))
            {
                resident = ParseKiB(line);
            }
            else if (line.StartsWith("VmHWM:", StringComparison.Ordinal))
            {
                peak = ParseKiB(line);
            }
        }

        return new ProcessMemory(resident, peak);
    }

    private static long ParseKiB(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return long.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
    }
}
