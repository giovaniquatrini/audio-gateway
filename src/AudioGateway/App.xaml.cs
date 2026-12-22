using System.Windows;

namespace AudioGateway;

public partial class App : Application
{
    private Mutex? single;
    private EventWaitHandle? showSignal;
    private RegisteredWaitHandle? showWait;
    private GatewayController? controller;
    private TrayIcon? tray;
    private MainWindow? window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "AudioGateway.Show");
        single = new Mutex(true, "AudioGateway.SingleInstance", out var first);
        if (!first)
        {
            // Opening the app again brings up the window of the copy already running.
            showSignal.Set();
            Shutdown();
            return;
        }
        showWait = ThreadPool.RegisterWaitForSingleObject(showSignal, (_, _) => Dispatcher.BeginInvoke(ShowWindow), null, -1, false);

        controller = new GatewayController();
        tray = new TrayIcon(controller, ShowWindow, Shutdown);
        controller.Start();
        if (!e.Args.Contains(AudioGateway.Startup.BackgroundFlag)) ShowWindow();
    }

    private void ShowWindow()
    {
        if (window is null)
        {
            window = new MainWindow(controller!);
            window.Closed += (_, _) => window = null;
            window.Show();
        }
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        showWait?.Unregister(null);
        tray?.Dispose();
        controller?.Dispose();
        showSignal?.Dispose();
        single?.Dispose();
        base.OnExit(e);
    }
}
