namespace AudioGateway;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var single = new Mutex(true, "AudioGateway.SingleInstance", out var first);
        if (!first) return;

        ApplicationConfiguration.Initialize();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        using var app = new TrayApp();
        Application.Run(app);
    }
}
