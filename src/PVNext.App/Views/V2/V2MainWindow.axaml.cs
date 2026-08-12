using Avalonia.Controls;
using PVNext.App.ViewModels.V2;

namespace PVNext.App.Views.V2;

public partial class V2MainWindow : Window
{
    public V2MainWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    private async void OnClosed(object? sender, EventArgs args)
    {
        if (DataContext is ShellViewModel viewModel)
        {
            await viewModel.DisposeAsync();
        }
    }
}
