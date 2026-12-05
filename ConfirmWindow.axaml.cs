using Avalonia.Controls;
using Avalonia.Interactivity;

namespace OsuChokeTracker;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow()
    {
        InitializeComponent();
    }
    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
    private void ConfirmButton_Click(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }
}