using Bindery.App.Services;
using Bindery.Core.Processing;

namespace Bindery.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly StartupMaintenance _maintenance;
    private readonly IBackgroundProcessing _processing;

    public App(IServiceProvider services, StartupMaintenance maintenance, IBackgroundProcessing processing)
    {
        InitializeComponent();
        _services = services;
        _maintenance = maintenance;
        _processing = processing;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // A new shell per window: Android may recreate the window, and a shell cannot have two parents.
        var shell = _services.GetRequiredService<AppShell>();

        return new Window(shell);
    }

    protected override void OnStart()
    {
        base.OnStart();
        _maintenance.Start();
        _processing.Start();
    }

    /// <summary>Processing the user paused from the notification goes on once the app is opened again.</summary>
    protected override void OnResume()
    {
        base.OnResume();
        _processing.Start();
    }
}
