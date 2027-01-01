using Bindery.Core.Export;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Rules with a given name and version, standing in for a library's rules.</summary>
internal sealed record FixedRulesVersion(string Name, int Version) : IEbookRulesVersion;
