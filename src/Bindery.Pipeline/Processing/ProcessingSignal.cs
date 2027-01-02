namespace Bindery.Pipeline.Processing;

/// <summary>
/// The in-memory link between the processing worker and the services that feed or watch it: wakes the worker
/// when new work may exist, tells it which book goes first and passes its progress and whether it is working on to
/// the user interface.
/// Nothing here is persisted – the queue itself lives in the database.
/// </summary>
internal sealed class ProcessingSignal
{
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly Lock _lock = new();
    private Guid? _preferredBookId;
    private bool _isWorking;

    /// <summary>Raised with a book's id after its pages changed state; raised on the worker's thread.</summary>
    public event EventHandler<Guid>? ProgressChanged;

    /// <summary>Raised after <see cref="IsWorking"/> changed; raised on the worker's thread.</summary>
    public event EventHandler? WorkingChanged;

    /// <summary>Whether the worker is working through waiting pages or captures.</summary>
    public bool IsWorking
    {
        get
        {
            lock (_lock)
            {
                return _isWorking;
            }
        }
    }

    /// <summary>The book whose pages are processed first, if any.</summary>
    public Guid? PreferredBookId
    {
        get
        {
            lock (_lock)
            {
                return _preferredBookId;
            }
        }
    }

    /// <summary>Wakes the worker if it is waiting; otherwise its next wait returns at once.</summary>
    public void Wake()
    {
        lock (_lock)
        {
            if (_wake.CurrentCount == 0)
            {
                _wake.Release();
            }
        }
    }

    /// <summary>Waits until <see cref="Wake"/> is called (or was called since the last wait).</summary>
    public Task WaitAsync(CancellationToken cancellationToken)
    {
        return _wake.WaitAsync(cancellationToken);
    }

    public void Prefer(Guid bookId)
    {
        lock (_lock)
        {
            _preferredBookId = bookId;
        }
    }

    public void ReportProgress(Guid bookId)
    {
        ProgressChanged?.Invoke(this, bookId);
    }

    /// <summary>Sets <see cref="IsWorking"/> and raises <see cref="WorkingChanged"/> if it changed.</summary>
    public void ReportWorking(bool isWorking)
    {
        lock (_lock)
        {
            if (_isWorking == isWorking)
            {
                return;
            }

            _isWorking = isWorking;
        }

        WorkingChanged?.Invoke(this, EventArgs.Empty);
    }
}
