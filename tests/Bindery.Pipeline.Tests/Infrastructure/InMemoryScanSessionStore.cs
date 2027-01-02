using Bindery.Core.Scanning;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Keeps the scan session in memory; shared by two recovery instances it stands in for an app restart.</summary>
internal sealed class InMemoryScanSessionStore : IScanSessionStore
{
    public ScanSession? Session { get; set; }

    public void Save(ScanSession session)
    {
        Session = session;
    }

    public ScanSession? Load()
    {
        return Session;
    }

    public void Clear()
    {
        Session = null;
    }
}
