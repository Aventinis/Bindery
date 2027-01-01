using Bindery.Core.Export;
using Bindery.Core.Reading;
using Bindery.Epub.Reading;
using Bindery.Epub.Writing;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Epub</c> library.
/// </summary>
public static class BinderyEpubServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Epub</c> to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyEpub(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IEpubWriter, EpubWriter>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEbookRulesVersion, EpubWriterRules>());
        services.AddSingleton<IEpubReader, EpubReader>();

        return services;
    }
}
