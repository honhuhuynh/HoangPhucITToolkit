using HoangPhucITToolkit.ViewModels;
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Animation;

namespace HoangPhucITToolkit.Views
{
    public partial class NetworkMonitorView : UserControl
    {
        private NetworkMonitorViewModel? _viewModel;

        public NetworkMonitorView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            
            // Xử lý trường hợp Prism AutoWireViewModel đã set DataContext ngay trong InitializeComponent()
            if (DataContext is NetworkMonitorViewModel vm)
            {
                _viewModel = vm;
                _viewModel.OnDataUpdated += RedrawCharts;
                _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            }
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.OnDataUpdated -= RedrawCharts;
                _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            }

            _viewModel = e.NewValue as NetworkMonitorViewModel;

            if (_viewModel != null)
            {
                _viewModel.OnDataUpdated += RedrawCharts;
                _viewModel.PropertyChanged += ViewModel_PropertyChanged;
                RedrawCharts();
            }
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NetworkMonitorViewModel.IsAlerting))
            {
                var storyboard = (Storyboard)Resources["AlertBlink"];
                if (_viewModel?.IsAlerting == true)
                {
                    storyboard.Begin(this);
                }
                else
                {
                    storyboard.Stop(this);
                }
            }
        }

        private void PingCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RedrawCharts();
        }

        private void TrafficCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RedrawCharts();
        }

        private void RedrawCharts()
        {
            if (_viewModel == null || PingCanvas.ActualWidth == 0) return;

            DrawPingChart();
            DrawTrafficChart();
        }

        private void DrawPingChart()
        {
            double width = PingCanvas.ActualWidth;
            double height = PingCanvas.ActualHeight;
            var history = _viewModel!.PingHistory;
            int count = history.Count;
            if (count < 2) return;

            // Auto scale Y axis
            var validPings = history.Where(p => p >= 0).ToList();
            double maxPing = validPings.Any() ? validPings.Max() : 100;
            if (maxPing < 100) maxPing = 100; // Minimum scale 100ms
            
            // Add 20% padding to top
            maxPing *= 1.2;

            double stepX = width / (count - 1);
            
            var linePoints = new PointCollection();
            var lossGeometry = new GeometryGroup();

            for (int i = 0; i < count; i++)
            {
                int ping = history[i];
                double x = i * stepX;
                
                if (ping >= 0)
                {
                    double y = height - (ping / maxPing * height);
                    if (y < 0) y = 0;
                    linePoints.Add(new Point(x, y));
                }
                else
                {
                    var line = new LineGeometry(new Point(x, 0), new Point(x, height));
                    lossGeometry.Children.Add(line);
                    linePoints.Add(new Point(x, height)); 
                }
            }

            PingLine.Points = linePoints;
            PingLossPath.Data = lossGeometry;

            // Update Y-axis labels
            PingYMaxText.Text = $"{Math.Round(maxPing)} ms";
            PingYMidText.Text = $"{Math.Round(maxPing / 2)} ms";
            
            // Position Mid line and text
            Canvas.SetTop(PingYMidText, height / 2 - 8);
            PingMidLine.X1 = 0;
            PingMidLine.X2 = width;
            PingMidLine.Y1 = height / 2;
            PingMidLine.Y2 = height / 2;
        }

        private void DrawTrafficChart()
        {
            double width = TrafficCanvas.ActualWidth;
            double height = TrafficCanvas.ActualHeight;
            
            var downHistory = _viewModel!.TrafficDownHistory;
            var upHistory = _viewModel!.TrafficUpHistory;
            int count = downHistory.Count;
            if (count < 2) return;

            double maxTraffic = Math.Max(downHistory.Max(), upHistory.Max());
            if (maxTraffic < 1.0) maxTraffic = 1.0; // Min scale 1 MB/s
            maxTraffic *= 1.2;

            double stepX = width / (count - 1);

            // Draw Down
            var downPoints = new PointCollection();
            var downPolyPoints = new PointCollection();
            downPolyPoints.Add(new Point(0, height)); // Bottom left

            for (int i = 0; i < count; i++)
            {
                double x = i * stepX;
                double y = height - (downHistory[i] / maxTraffic * height);
                downPoints.Add(new Point(x, y));
                downPolyPoints.Add(new Point(x, y));
            }
            downPolyPoints.Add(new Point(width, height)); // Bottom right

            TrafficDownLine.Points = downPoints;
            TrafficDownPolygon.Points = downPolyPoints;

            // Draw Up
            var upPoints = new PointCollection();
            var upPolyPoints = new PointCollection();
            upPolyPoints.Add(new Point(0, height)); // Bottom left

            for (int i = 0; i < count; i++)
            {
                double x = i * stepX;
                double y = height - (upHistory[i] / maxTraffic * height);
                upPoints.Add(new Point(x, y));
                upPolyPoints.Add(new Point(x, y));
            }
            upPolyPoints.Add(new Point(width, height)); // Bottom right

            TrafficUpLine.Points = upPoints;
            TrafficUpPolygon.Points = upPolyPoints;

            // Update Y-axis labels
            TrafficYMaxText.Text = $"{Math.Round(maxTraffic, 2)} MB/s";
            TrafficYMidText.Text = $"{Math.Round(maxTraffic / 2, 2)} MB/s";

            // Position Mid line and text
            Canvas.SetTop(TrafficYMidText, height / 2 - 8);
            TrafficMidLine.X1 = 0;
            TrafficMidLine.X2 = width;
            TrafficMidLine.Y1 = height / 2;
            TrafficMidLine.Y2 = height / 2;
        }
    }
}
