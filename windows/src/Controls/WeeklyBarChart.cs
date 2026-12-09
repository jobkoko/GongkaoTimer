using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GongkaoTimer.Services;

namespace GongkaoTimer.Controls
{
    public class DayBarPoint
    {
        public string DayLabel { get; set; }
        public double Minutes { get; set; }
    }

    /// <summary>
    /// Crisp minimalist 7-day bar chart with Y-axis ticks, gridlines, rounded bars, and hover tooltips.
    /// </summary>
    public class WeeklyBarChart : Grid
    {
        private List<DayBarPoint> _points = new List<DayBarPoint>();

        public WeeklyBarChart()
        {
            Height = 136;
            Margin = new Thickness(0, 4, 0, 0);
        }

        public void SetData(List<DayBarPoint> points)
        {
            _points = points ?? new List<DayBarPoint>();
            Rebuild();
        }

        private void Rebuild()
        {
            Children.Clear();
            RowDefinitions.Clear();
            ColumnDefinitions.Clear();

            if (_points.Count == 0) return;

            double maxVal = 0.0;
            for (int i = 0; i < _points.Count; i++)
            {
                if (_points[i].Minutes > maxVal) maxVal = _points[i].Minutes;
            }
            double niceMax = ComputeNiceMax(maxVal);

            // Layout: Column 0 = Y-axis labels, Column 1 = chart plot + X labels
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });

            // Y-axis ticks (top, middle, bottom)
            var yGrid = new Grid { Margin = new Thickness(0, 4, 6, 0) };
            yGrid.Children.Add(MakeAxisLabel(string.Format("{0:0}", niceMax), VerticalAlignment.Top));
            yGrid.Children.Add(MakeAxisLabel(string.Format("{0:0}", niceMax / 2.0), VerticalAlignment.Center));
            yGrid.Children.Add(MakeAxisLabel("0", VerticalAlignment.Bottom));
            Grid.SetColumn(yGrid, 0);
            Grid.SetRow(yGrid, 0);
            Children.Add(yGrid);

            // Plot area with horizontal gridlines + bars
            var plotArea = new Grid { Margin = new Thickness(0, 8, 8, 0) };

            // Gridlines
            plotArea.Children.Add(MakeGridLine(VerticalAlignment.Top));
            plotArea.Children.Add(MakeGridLine(VerticalAlignment.Center));
            plotArea.Children.Add(MakeGridLine(VerticalAlignment.Bottom));

            var barsGrid = new Grid();
            var xLabelsGrid = new Grid { Margin = new Thickness(0, 4, 8, 0) };

            for (int i = 0; i < _points.Count; i++)
            {
                barsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                xLabelsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var pt = _points[i];
                double ratio = niceMax > 0 ? Math.Max(0.0, Math.Min(1.0, pt.Minutes / niceMax)) : 0.0;

                // Proportional bar inside a 2-row grid
                var barSlot = new Grid { Margin = new Thickness(12, 0, 12, 0) };
                barSlot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Math.Max(0.001, 1.0 - ratio), GridUnitType.Star) });
                barSlot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Math.Max(0.0, ratio), GridUnitType.Star) });

                if (pt.Minutes > 0.01)
                {
                    var bar = new Border
                    {
                        Background = ThemeManager.Brush(ThemeManager.AccentBlue, 0.85),
                        CornerRadius = new CornerRadius(4, 4, 1, 1),
                        MaxWidth = 42,
                        MinHeight = 3,
                        ToolTip = string.Format(CultureInfo.InvariantCulture, "{0}：{1:0.1} 分钟", pt.DayLabel, pt.Minutes)
                    };
                    Grid.SetRow(bar, 1);
                    barSlot.Children.Add(bar);
                }

                Grid.SetColumn(barSlot, i);
                barsGrid.Children.Add(barSlot);

                var xLbl = new TextBlock
                {
                    Text = pt.DayLabel,
                    FontFamily = ThemeManager.UiFont,
                    FontSize = 10.5,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(xLbl, i);
                xLabelsGrid.Children.Add(xLbl);
            }

            plotArea.Children.Add(barsGrid);
            Grid.SetColumn(plotArea, 1);
            Grid.SetRow(plotArea, 0);
            Children.Add(plotArea);

            Grid.SetColumn(xLabelsGrid, 1);
            Grid.SetRow(xLabelsGrid, 1);
            Children.Add(xLabelsGrid);
        }

        private static TextBlock MakeAxisLabel(string text, VerticalAlignment va)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = ThemeManager.UiFont,
                FontSize = 10,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = va
            };
        }

        private static Border MakeGridLine(VerticalAlignment va)
        {
            return new Border
            {
                Height = 1,
                Background = ThemeManager.Brush(ThemeManager.DividerColor),
                VerticalAlignment = va,
                SnapsToDevicePixels = true
            };
        }

        private static double ComputeNiceMax(double maxVal)
        {
            if (maxVal <= 10) return 10;
            if (maxVal <= 30) return 30;
            if (maxVal <= 60) return 60;
            if (maxVal <= 120) return 120;
            return Math.Ceiling(maxVal / 30.0) * 30.0;
        }
    }
}
