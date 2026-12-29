using Bindery.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Services;

/// <summary>
/// Cleans up what a killed or crashed app may have left in storage, once per app start and in the
/// background. Only files written before the app started are considered, so scanning can begin right away.
/// </summary>
public sealed partial class StartupMaintenance
{
    private readonly IStorageMaintenance _maintenance;
    private readonly ILogger<StartupMaintenance> _logger;
    private readonly DateTimeOffset _startedAt;
    private int _started;

    public StartupMaintenance(IStorageMaintenance maintenance, TimeProvider timeProvider, ILogger<StartupMaintenance> logger)
    {
        _maintenance = maintenance;
        _logger = logger;
        _startedAt = timeProvider.GetUtcNow();
    }

    /// <summary>Starts the clean-up; later calls do nothing.</summary>
    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            return;
        }

        _ = Task.Run(RunAsync);
    }

    private async Task RunAsync()
    {
        try
        {
            var result = await _maintenance.CleanUpAsync(_startedAt);

            if (result == StorageCleanupResult.Empty)
            {
                LogNothingToCleanUp();
            }
            else
            {
                LogCleanedUp(result.DeletedFiles, result.DeletedBookDirectories);
            }
        }
        catch (Exception exception)
        {
            LogFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Storage clean-up removed {Files} files and {Directories} book directories.")]
    private partial void LogCleanedUp(int files, int directories);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Storage clean-up found nothing to remove.")]
    private partial void LogNothingToCleanUp();

    [LoggerMessage(Level = LogLevel.Error, Message = "Storage clean-up failed.")]
    private partial void LogFailed(Exception exception);
}
