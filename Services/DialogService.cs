using System.Windows;

namespace LazerDifficultyCleaner.GUI;

public sealed class DialogService
{
    public void Information(string message, string title = "Osu Lazer Cleaner") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void Warning(string message, string title = "Osu Lazer Cleaner") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void Error(string message, string title = "Osu Lazer Cleaner") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string message, string title = "Confirmar") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning)
        == MessageBoxResult.Yes;
}
