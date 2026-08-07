using Avalonia.Controls;
using Avalonia.Threading;
using PVNext.App.ViewModels;
using PVNext.Core.Testing;
using ScottPlot.Avalonia;

namespace PVNext.App.Views;

public partial class MainWindow : Window
{
    private const int MaximumPoints = 10_000;
    private readonly object _plotGate = new();
    private readonly Queue<double> _plotValues = new(MaximumPoints);
    private readonly DispatcherTimer _plotTimer;
    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnClosed;
        _plotTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _plotTimer.Tick += (_, _) => RefreshPlot();
        _plotTimer.Start();
    }

    private void OnDataContextChanged(object? sender, EventArgs eventArgs)
    {
        if (_viewModel is not null)
        {
            _viewModel.MeasurementReceived -= OnMeasurementReceived;
        }

        _viewModel = DataContext as MainViewModel;
        if (_viewModel is not null)
        {
            _viewModel.MeasurementReceived += OnMeasurementReceived;
        }
    }

    private void OnMeasurementReceived(object? sender, MeasurementRecord measurement)
    {
        if (!measurement.Channel.Contains("voltage", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        lock (_plotGate)
        {
            _plotValues.Enqueue(measurement.Value);
            while (_plotValues.Count > MaximumPoints)
            {
                _plotValues.Dequeue();
            }
        }
    }

    private void RefreshPlot()
    {
        double[] values;
        lock (_plotGate)
        {
            values = [.. _plotValues];
        }

        if (values.Length == 0)
        {
            return;
        }

        var plot = this.FindControl<AvaPlot>("LivePlot");
        if (plot is null)
        {
            return;
        }

        plot.Plot.Clear();
        plot.Plot.Add.Signal(values);
        plot.Plot.Axes.AutoScale();
        plot.Refresh();
    }

    private async void OnClosed(object? sender, EventArgs eventArgs)
    {
        _plotTimer.Stop();
        if (_viewModel is not null)
        {
            _viewModel.MeasurementReceived -= OnMeasurementReceived;
            await _viewModel.DisposeAsync();
        }
    }
}
