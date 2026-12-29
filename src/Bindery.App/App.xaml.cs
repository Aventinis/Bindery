using Bindery.App.Services;

namespace Bindery.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly StartupMaintenance _maintenance;
    private readonly BackgroundProcessing _processing;

    public App(IServiceProvider services, StartupMaintenance maintenance, BackgroundProcessing processing)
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
}
