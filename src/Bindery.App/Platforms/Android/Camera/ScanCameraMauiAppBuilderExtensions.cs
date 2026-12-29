using Bindery.App.Controls;
using Bindery.Core.Scanning;

namespace Bindery.App.Camera;

/// <summary>
/// Registers the CameraX scan camera and the handler of <see cref="CameraPreview"/>.
/// </summary>
public static class ScanCameraMauiAppBuilderExtensions
{
    public static MauiAppBuilder UseAndroidScanCamera(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddSingleton<CameraXScanCamera>();
        builder.Services.AddSingleton<IScanCamera>(GetCamera);
        builder.ConfigureMauiHandlers(AddHandlers);

        return builder;
    }

    private static CameraXScanCamera GetCamera(IServiceProvider services)
    {
        return services.GetRequiredService<CameraXScanCamera>();
    }

    private static void AddHandlers(IMauiHandlersCollection handlers)
    {
        handlers.AddHandler<CameraPreview, CameraPreviewHandler>();
    }
}
