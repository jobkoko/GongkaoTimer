using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using GongkaoTimer.Services;

namespace GongkaoTimer.Controls
{
    public static class Icons
    {
        public static Path Create(string pathData, double size, Brush fillOrStroke, bool isStroke, double strokeThickness)
        {
            var p = new Path
            {
                Data = Geometry.Parse(pathData),
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (isStroke)
            {
                p.Stroke = fillOrStroke;
                p.StrokeThickness = strokeThickness;
                p.StrokeStartLineCap = PenLineCap.Round;
                p.StrokeEndLineCap = PenLineCap.Round;
                p.StrokeLineJoin = PenLineJoin.Round;
            }
            else
            {
                p.Fill = fillOrStroke;
            }
            return p;
        }

        public static Path Filled(string data, double size, Brush brush)
        {
            return Create(data, size, brush, false, 0);
        }

        public static Path Stroked(string data, double size, Brush brush, double thickness)
        {
            return Create(data, size, brush, true, thickness);
        }

        // Crisp 16x16 / 24x24 geometric icon paths
        public const string Sidebar = "M3,4 H17 A2,2 0 0 1 19,6 V16 A2,2 0 0 1 17,18 H3 A2,2 0 0 1 1,16 V6 A2,2 0 0 1 3,4 Z M7,4 V18";
        public const string SpeakerOn = "M11,5 L6,9 H2 V15 H6 L11,19 Z M15.5,8.5 A5,5 0 0 1 15.5,15.5 M18.5,6 A8.5,8.5 0 0 1 18.5,18";
        public const string SpeakerOff = "M11,5 L6,9 H2 V15 H6 L11,19 Z M16,9 L22,15 M22,9 L16,15";
        public const string Pin = "M16,3 L21,8 L17,12 L17,16 L13,12 L6,19 L5,18 L12,11 L8,7 L12,7 Z";
        public const string PipEnter = "M3,5 H21 V19 H3 Z M12,11 H19 V17 H12 Z";
        public const string PipExit = "M3,5 H21 V19 H3 Z M7,9 L13,15 M13,9 H7 V15";
        public const string Play = "M6,4 L20,12 L6,20 Z";
        public const string Pause = "M6,4 H10 V20 H6 Z M14,4 H18 V20 H14 Z";
        public const string ForwardEnd = "M4,5 L14,12 L4,19 Z M16,5 H19 V19 H16 Z";
        public const string Flag = "M5,3 V21 M5,4 H18 L15,9 L18,14 H5";
        public const string Stop = "M5,5 H19 V19 H5 Z";
        public const string Check = "M4,12 L9.5,17.5 L20,6.5";
        public const string Plus = "M12,5 V19 M5,12 H19";
        public const string MinusCircle = "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M7.5,12 H16.5";
        public const string Ellipsis = "M5,12 A1.6,1.6 0 1 1 5,11.99 M12,12 A1.6,1.6 0 1 1 12,11.99 M19,12 A1.6,1.6 0 1 1 19,11.99";
        public const string ChevronDown = "M6,9 L12,15 L18,9";
        public const string ChevronUp = "M6,15 L12,9 L18,15";
        public const string ChevronRight = "M9,6 L15,12 L9,18";
        public const string Pencil = "M15.5,4.5 L19.5,8.5 L8,20 H4 V16 Z";
        public const string Trash = "M4,6 H20 M9,6 V4 H15 V6 M6,6 L7,20 H17 L18,6 M10,10 V16 M14,10 V16";
        public const string Bell = "M18,16 V11 A6,6 0 0 0 6,11 V16 L4,18 H20 Z M10,20 A2,2 0 0 0 14,20";
        public const string Close = "M6,6 L18,18 M18,6 L6,18";
        public const string Minimize = "M5,12 H19";
        public const string Maximize = "M5,5 H19 V19 H5 Z";
        public const string Sparkles = "M12,2 L14.2,9.2 L21.5,11.5 L14.2,13.8 L12,21 L9.8,13.8 L2.5,11.5 L9.8,9.2 Z";
        public const string CheckCircle = "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M7.5,12 L10.5,15 L16.5,9";
        public const string CircleHalf = "M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3 Z M12,3 V21";
        public const string CircleSolid = "M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3 Z";
    }

    /// <summary>
    /// Minimal flat interactive button (pill / rounded / circle) with subtle hover feedback.
    /// </summary>
    public class FlatButton : Border
    {
        private Brush _normalBg;
        private Brush _hoverBg;
        private Brush _pressedBg;
        private bool _isPressed;
        private bool _isDisabled;

        public event Action Clicked;

        public FlatButton(UIElement content, double cornerRadius, Brush normalBg, Brush hoverBg)
        {
            _normalBg = normalBg ?? Brushes.Transparent;
            _hoverBg = hoverBg ?? ThemeManager.Brush(ThemeManager.HoverSurface);
            _pressedBg = ThemeManager.Brush(ThemeManager.SelectedSurface);

            Child = content;
            CornerRadius = new CornerRadius(cornerRadius);
            Background = _normalBg;
            Cursor = Cursors.Hand;
            SnapsToDevicePixels = true;

            MouseEnter += OnEnter;
            MouseLeave += OnLeave;
            MouseLeftButtonDown += OnDown;
            MouseLeftButtonUp += OnUp;
        }

        public void SetBrushes(Brush normalBg, Brush hoverBg)
        {
            _normalBg = normalBg ?? Brushes.Transparent;
            _hoverBg = hoverBg ?? ThemeManager.Brush(ThemeManager.HoverSurface);
            RefreshVisual();
        }

        public bool IsButtonDisabled
        {
            get { return _isDisabled; }
            set
            {
                _isDisabled = value;
                Cursor = value ? Cursors.Arrow : Cursors.Hand;
                Opacity = value ? 0.45 : 1.0;
                RefreshVisual();
            }
        }

        private void OnEnter(object sender, MouseEventArgs e)
        {
            RefreshVisual();
        }

        private void OnLeave(object sender, MouseEventArgs e)
        {
            _isPressed = false;
            RefreshVisual();
        }

        private void OnDown(object sender, MouseButtonEventArgs e)
        {
            if (_isDisabled) return;
            _isPressed = true;
            CaptureMouse();
            RefreshVisual();
            e.Handled = true;
        }

        private void OnUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isPressed) return;
            _isPressed = false;
            ReleaseMouseCapture();
            RefreshVisual();

            Point pt = e.GetPosition(this);
            if (!_isDisabled && pt.X >= 0 && pt.Y >= 0 && pt.X <= ActualWidth && pt.Y <= ActualHeight)
            {
                if (Clicked != null) Clicked();
            }
            e.Handled = true;
        }

        private void RefreshVisual()
        {
            if (_isDisabled)
            {
                Background = _normalBg;
                return;
            }
            if (_isPressed)
            {
                Background = _pressedBg;
            }
            else if (IsMouseOver)
            {
                Background = _hoverBg;
            }
            else
            {
                Background = _normalBg;
            }
        }
    }

    /// <summary>
    /// Clean macOS-style segmented toggle control.
    /// </summary>
    public class SegmentedSwitch : Border
    {
        private readonly Grid _grid;
        private readonly Border[] _segments;
        private readonly TextBlock[] _labels;
        private int _selectedIndex;
        private bool _disabled;

        public event Action<int> SelectionChanged;

        public SegmentedSwitch(string[] titles, int initialIndex)
        {
            _selectedIndex = initialIndex;
            CornerRadius = new CornerRadius(8);
            Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong);
            Padding = new Thickness(2);
            SnapsToDevicePixels = true;

            _grid = new Grid();
            _segments = new Border[titles.Length];
            _labels = new TextBlock[titles.Length];

            for (int i = 0; i < titles.Length; i++)
            {
                int idx = i;
                _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var lbl = new TextBlock
                {
                    Text = titles[i],
                    FontFamily = ThemeManager.UiFont,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                _labels[i] = lbl;

                var seg = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 4, 8, 4),
                    Child = lbl,
                    Cursor = Cursors.Hand
                };
                seg.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    if (_disabled) return;
                    if (_selectedIndex != idx)
                    {
                        _selectedIndex = idx;
                        UpdateVisuals();
                        if (SelectionChanged != null) SelectionChanged(idx);
                    }
                    e.Handled = true;
                };
                Grid.SetColumn(seg, i);
                _grid.Children.Add(seg);
                _segments[i] = seg;
            }

            Child = _grid;
            UpdateVisuals();
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (_selectedIndex == value) return;
                _selectedIndex = value;
                UpdateVisuals();
            }
        }

        public bool IsSwitchDisabled
        {
            get { return _disabled; }
            set
            {
                _disabled = value;
                Opacity = value ? 0.5 : 1.0;
                for (int i = 0; i < _segments.Length; i++)
                    _segments[i].Cursor = value ? Cursors.Arrow : Cursors.Hand;
            }
        }

        private void UpdateVisuals()
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                bool active = (i == _selectedIndex);
                _segments[i].Background = active ? ThemeManager.Brush(ThemeManager.CardBg) : Brushes.Transparent;
                _labels[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
                _labels[i].Foreground = active
                    ? ThemeManager.Brush(ThemeManager.TextPrimary)
                    : ThemeManager.Brush(ThemeManager.TextSecondary);
            }
        }
    }

    /// <summary>
    /// Compact numeric stepper (- value +) matching macOS Stepper ergonomics.
    /// </summary>
    public class NumericStepper : StackPanel
    {
        private int _value;
        private readonly int _min;
        private readonly int _max;
        private readonly int _step;
        private readonly string _suffix;
        private readonly TextBlock _valueText;

        public event Action<int> ValueChanged;

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    _valueText.Text = string.Format("{0}{1}", _value, _suffix);
                }
            }
        }

        public NumericStepper(int initialValue, int min, int max, int step, string suffix)
        {
            _value = Math.Max(min, Math.Min(max, initialValue));
            _min = min;
            _max = max;
            _step = step;
            _suffix = suffix ?? "";

            Orientation = Orientation.Horizontal;
            VerticalAlignment = VerticalAlignment.Center;

            _valueText = new TextBlock
            {
                Text = string.Format("{0}{1}", _value, _suffix),
                FontFamily = ThemeManager.UiFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                MinWidth = 46,
                TextAlignment = TextAlignment.Right
            };
            Typography.SetNumeralAlignment(_valueText, FontNumeralAlignment.Tabular);

            var minusLbl = new TextBlock
            {
                Text = "−",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var minusBtn = new FlatButton(minusLbl, 6, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(0, 0, 3, 0)
            };
            minusBtn.Clicked += delegate { Adjust(-_step); };

            var plusLbl = new TextBlock
            {
                Text = "+",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var plusBtn = new FlatButton(plusLbl, 6, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Width = 24,
                Height = 24
            };
            plusBtn.Clicked += delegate { Adjust(+_step); };

            Children.Add(_valueText);
            Children.Add(minusBtn);
            Children.Add(plusBtn);
        }

        private void Adjust(int delta)
        {
            int next = Math.Max(_min, Math.Min(_max, _value + delta));
            if (next != _value)
            {
                _value = next;
                _valueText.Text = string.Format("{0}{1}", _value, _suffix);
                if (ValueChanged != null) ValueChanged(_value);
            }
        }
    }

    public static class UiFactory
    {
        public static TextBox CreateStyledTextBox(string initialText, string placeholder, bool multiline)
        {
            var tb = new TextBox
            {
                Text = initialText ?? "",
                FontFamily = ThemeManager.UiFont,
                FontSize = 12.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                Background = ThemeManager.Brush(ThemeManager.ControlBg),
                BorderBrush = ThemeManager.Brush(ThemeManager.BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                CaretBrush = ThemeManager.Brush(ThemeManager.TextPrimary),
                AcceptsReturn = multiline,
                TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
                VerticalContentAlignment = multiline ? VerticalAlignment.Top : VerticalAlignment.Center
            };
            if (!string.IsNullOrEmpty(placeholder))
            {
                tb.ToolTip = placeholder;
            }
            return tb;
        }

        public static Border WrapWithPlaceholder(TextBox tb, string placeholder)
        {
            var grid = new Grid();
            var hint = new TextBlock
            {
                Text = placeholder ?? "",
                FontFamily = ThemeManager.UiFont,
                FontSize = 12,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                Margin = new Thickness(10, 6, 10, 6),
                IsHitTestVisible = false,
                VerticalAlignment = tb.AcceptsReturn ? VerticalAlignment.Top : VerticalAlignment.Center,
                Visibility = string.IsNullOrEmpty(tb.Text) ? Visibility.Visible : Visibility.Collapsed
            };
            tb.TextChanged += delegate
            {
                hint.Visibility = string.IsNullOrEmpty(tb.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            grid.Children.Add(tb);
            grid.Children.Add(hint);

            return new Border
            {
                Child = grid,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(0)
            };
        }

        public static ComboBox CreateStyledComboBox(double width)
        {
            var cb = new ComboBox
            {
                FontFamily = ThemeManager.UiFont,
                FontSize = 12,
                Padding = new Thickness(8, 4, 8, 4),
                Height = 28,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            if (width > 0) cb.Width = width;
            return cb;
        }

        public static Border CreateDivider(bool vertical)
        {
            if (vertical)
            {
                return new Border
                {
                    Width = 1,
                    Background = ThemeManager.Brush(ThemeManager.DividerColor),
                    SnapsToDevicePixels = true
                };
            }
            return new Border
            {
                Height = 1,
                Background = ThemeManager.Brush(ThemeManager.DividerColor),
                SnapsToDevicePixels = true
            };
        }
    }
}
