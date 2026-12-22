using Bindery.App.Services;

namespace Bindery.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly StartupMaintenance _maintenance;

    public App(IServiceProvider services, StartupMaintenance maintenance)
    {
        InitializeComponent();
        _services = services;
        _maintenance = maintenance;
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
    }
}
