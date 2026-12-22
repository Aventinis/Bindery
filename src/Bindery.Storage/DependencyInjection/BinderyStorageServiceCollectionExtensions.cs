namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Storage</c> library.
/// </summary>
public static class BinderyStorageServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Storage</c> to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyStorage(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }
}
