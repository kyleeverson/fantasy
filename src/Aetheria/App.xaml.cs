using System.Threading;
using System.Windows;

namespace Aetheria;

public partial class App : Application
{
    private Mutex? instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instance = new Mutex(true, @"Local\Aetheria.EightfoldPath", out var created);
        if (!created)
        {
            MessageBox.Show("Aetheria is already running. Return to its existing window to continue your journey.",
                "Aetheria", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }
        MainWindow = new MainWindow();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        instance?.Dispose();
        base.OnExit(e);
    }
}
