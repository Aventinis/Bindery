namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Core</c> library.
/// </summary>
public static class BinderyCoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Core</c> to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull( services );

        return services;
    }
}
