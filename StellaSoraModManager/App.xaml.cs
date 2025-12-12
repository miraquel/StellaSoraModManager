using System.Windows;
using StellaSoraModManager.ViewModels;

namespace StellaSoraModManager;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App
{
    protected override void OnExit(ExitEventArgs e)
    {
        // Dispose the MainViewModel to clean up FileSystemWatcher
        if (MainWindow?.DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }
        
        base.OnExit(e);
    }
}

