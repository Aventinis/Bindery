using Bindery.Core.Export;

namespace Bindery.App.Export;

/// <summary>
/// Registers how exported files reach the user on Android.
/// </summary>
public static class ExportServiceCollectionExtensions
{
    public static IServiceCollection AddAndroidExport(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IDocumentSharing, AndroidDocumentSharing>();

        return services;
    }
}
