namespace Bindery.Core.Processing;

/// <summary>
/// Runs the page processing worker in the background of the app: started at every app start and whenever the app
/// comes back to the foreground, paused when the user asks for it. Pausing loses nothing: the page in progress
/// returns to pending when the worker starts again.
/// </summary>
public interface IBackgroundProcessing
{
    /// <summary>Starts the worker unless it is already running.</summary>
    void Start();

    /// <summary>
    /// Stops the worker until the next <see cref="Start"/>. The returned task completes once the worker has stopped.
    /// </summary>
    Task PauseAsync();
}
