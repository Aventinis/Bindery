using Bindery.Core.Preparation;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Preparation;
using Bindery.Pipeline.Splitting;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Pipeline</c> library.
/// </summary>
public static class BinderyPipelineServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Pipeline</c> to the service collection. They rely on the storage
    /// (<c>AddBinderyStorage</c>), imaging (<c>AddBinderyImaging</c>) and a platform <c>IScanCamera</c>.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyPipeline(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IPageSplitService, PageSplitService>();
        services.AddSingleton<ICaptureService, CaptureService>();
        services.AddSingleton<IPageImageService, PageImageService>();

        return services;
    }
}
