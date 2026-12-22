namespace Bindery.Pipeline.Tests.Capturing;

/// <summary>
/// Capture tests share the staging files in the temporary directory, and the first photo of a service
/// removes all of them; the tests therefore must not run in parallel.
/// </summary>
[CollectionDefinition(Name)]
public sealed class CapturingCollection
{
    public const string Name = "Capturing";
}
