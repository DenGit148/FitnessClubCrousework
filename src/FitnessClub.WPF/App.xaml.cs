using System.Windows;
using System.Windows.Threading;

namespace FitnessClub.WPF;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnError;
    }

    private void OnError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show("Произошла ошибка: " + e.Exception.Message, "Фитнес-клуб",
            MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
