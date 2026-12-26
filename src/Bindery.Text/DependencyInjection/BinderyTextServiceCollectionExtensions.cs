using Bindery.Core.Text;
using Bindery.Text.PageRoles;
using Bindery.Text.ReadingOrder;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Text</c> library.
/// </summary>
public static class BinderyTextServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Text</c> to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyText(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IReadingOrder, ReadingOrderArranger>();
        services.AddSingleton<IPageRoleClassifier, PageRoleClassifier>();

        return services;
    }
}
