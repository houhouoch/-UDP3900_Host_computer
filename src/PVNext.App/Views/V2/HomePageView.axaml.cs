using Avalonia.Controls;
using Avalonia.Threading;
using PVNext.App.ViewModels.V2;
using ScottPlot.Avalonia;

namespace PVNext.App.Views.V2;

public partial class HomePageView : UserControl
{
    private readonly DispatcherTimer _refreshTimer;
    private HomePageViewModel? _viewModel;

    public HomePageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        DetachedFromVisualTree += (_, _) => DetachViewModel();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _refreshTimer.Tick += (_, _) => RefreshPlot();
        _refreshTimer.Start();
    }

    private void OnDataContextChanged(object? sender, EventArgs eventArgs)
    {
        DetachViewModel();
        _viewModel = DataContext as HomePageViewModel;
        if (_viewModel is not null)
        {
            _viewModel.TrendChanged += OnTrendChanged;
            _viewModel.ResetViewRequested += OnResetViewRequested;
            _viewModel.ExportImageRequested += OnExportImageRequested;
        }
        RefreshPlot();
    }

    private void OnResetViewRequested(object? sender, EventArgs eventArgs)
    {
        var plot = this.FindControl<AvaPlot>("TrendPlot");
        if (plot is null)
        {
            return;
        }

        plot.Plot.Axes.AutoScale();
        plot.Refresh();
    }

    private void OnExportImageRequested(string path)
    {
        var plot = this.FindControl<AvaPlot>("TrendPlot");
        if (plot is null)
        {
            return;
        }

        plot.Plot.SavePng(path, 1600, 900);
        _viewModel?.NotifyImageExported(path);
    }

    private void OnTrendChanged(object? sender, EventArgs eventArgs)
    {
        if (_viewModel?.ShowTrend == true)
        {
            RefreshPlot();
        }
    }

    private void RefreshPlot()
    {
        if (_viewModel?.ShowTrend != true)
        {
            return;
        }
        var plot = this.FindControl<AvaPlot>("TrendPlot");
        if (plot is null)
        {
            return;
        }
        var samples = _viewModel.GetTrendSnapshot();
        if (samples.Count == 0)
        {
            return;
        }

        plot.Plot.Clear();
        if (_viewModel.ShowVoltage)
        {
            plot.Plot.Add.Signal(samples.Select(point => point.Voltage).ToArray());
        }
        if (_viewModel.ShowCurrent)
        {
            plot.Plot.Add.Signal(samples.Select(point => point.Current).ToArray());
        }
        if (_viewModel.ShowPower)
        {
            plot.Plot.Add.Signal(samples.Select(point => point.Power).ToArray());
        }
        plot.Plot.Axes.AutoScale();
        plot.Refresh();
    }

    private void DetachViewModel()
    {
        if (_viewModel is not null)
        {
            _viewModel.TrendChanged -= OnTrendChanged;
            _viewModel.ResetViewRequested -= OnResetViewRequested;
            _viewModel.ExportImageRequested -= OnExportImageRequested;
            _viewModel = null;
        }
    }
}
