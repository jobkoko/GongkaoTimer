using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Controls
{
    /// <summary>
    /// Minimalist Apple-style 3-row scrollable drum wheel column.
    /// Supports mouse wheel scrolling and clicking the top/bottom neighbor rows.
    /// </summary>
    public class WheelColumnPicker : Grid
    {
        private const double RowHeight = 32.0;

        private List<string> _labels = new List<string>();
        private int _selectedIndex;
        private Color _accentColor;
        private readonly Border _rowPrev;
        private readonly Border _rowCurr;
        private readonly Border _rowNext;
        private readonly TextBlock _txtPrev;
        private readonly TextBlock _txtCurr;
        private readonly TextBlock _txtNext;

        public event Action<int> SelectedIndexChanged;

        public WheelColumnPicker(double width, Color accentColor)
        {
            _accentColor = accentColor;
            Width = width;
            Height = RowHeight * 3;
            ClipToBounds = true;
            Background = Brushes.Transparent;

            // Center highlight pill
            var pill = new Border
            {
                Height = RowHeight,
                CornerRadius = new CornerRadius(8),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong),
                VerticalAlignment = VerticalAlignment.Center
            };
            Children.Add(pill);

            var stack = new StackPanel { Orientation = Orientation.Vertical };

            _txtPrev = CreateRowText(false);
            _txtCurr = CreateRowText(true);
            _txtNext = CreateRowText(false);

            _rowPrev = WrapRow(_txtPrev, -1);
            _rowCurr = WrapRow(_txtCurr, 0);
            _rowNext = WrapRow(_txtNext, +1);

            stack.Children.Add(_rowPrev);
            stack.Children.Add(_rowCurr);
            stack.Children.Add(_rowNext);
            Children.Add(stack);

            PreviewMouseWheel += OnWheel;
        }

        private TextBlock CreateRowText(bool isCenter)
        {
            var tb = new TextBlock
            {
                FontFamily = ThemeManager.UiFont,
                FontSize = isCenter ? 13.5 : 12.0,
                FontWeight = isCenter ? FontWeights.SemiBold : FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Typography.SetNumeralAlignment(tb, FontNumeralAlignment.Tabular);
            return tb;
        }

        private Border WrapRow(TextBlock tb, int offset)
        {
            var b = new Border
            {
                Height = RowHeight,
                Background = Brushes.Transparent,
                Child = tb,
                Cursor = offset == 0 ? Cursors.Arrow : Cursors.Hand
            };
            if (offset != 0)
            {
                b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    StepBy(offset);
                    e.Handled = true;
                };
            }
            return b;
        }

        public void SetItems(List<string> labels, int selectedIndex, Color accentColor)
        {
            _labels = labels ?? new List<string>();
            _accentColor = accentColor;
            _selectedIndex = _labels.Count == 0 ? 0 : Math.Max(0, Math.Min(_labels.Count - 1, selectedIndex));
            RefreshRows();
        }

        private void OnWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta < 0) StepBy(+1);
            else if (e.Delta > 0) StepBy(-1);
            e.Handled = true;
        }

        private void StepBy(int delta)
        {
            if (_labels.Count == 0) return;
            int next = Math.Max(0, Math.Min(_labels.Count - 1, _selectedIndex + delta));
            if (next == _selectedIndex) return;
            _selectedIndex = next;
            RefreshRows();
            if (SelectedIndexChanged != null) SelectedIndexChanged(_selectedIndex);
        }

        private void RefreshRows()
        {
            Brush dimBrush = ThemeManager.Brush(ThemeManager.TextSecondary, 0.55);
            Brush activeBrush = ThemeManager.Brush(_accentColor);

            _txtPrev.Text = (_selectedIndex - 1 >= 0 && _selectedIndex - 1 < _labels.Count) ? _labels[_selectedIndex - 1] : "";
            _txtPrev.Foreground = dimBrush;

            _txtCurr.Text = (_selectedIndex >= 0 && _selectedIndex < _labels.Count) ? _labels[_selectedIndex] : "";
            _txtCurr.Foreground = activeBrush;

            _txtNext.Text = (_selectedIndex + 1 >= 0 && _selectedIndex + 1 < _labels.Count) ? _labels[_selectedIndex + 1] : "";
            _txtNext.Foreground = dimBrush;
        }
    }

    /// <summary>
    /// Combined two-column wheel selector for Module Drill:
    /// Left = Sub-module (e.g. 选词填空 / 片段阅读), Right = Question count (e.g. 20 题 / 30 题)
    /// </summary>
    public class ModuleDrillWheelSelector : Border
    {
        private readonly WheelColumnPicker _subWheel;
        private readonly WheelColumnPicker _countWheel;
        private List<string> _subModules = new List<string>();
        private List<int> _questionOptions = new List<int>();

        public event Action<string> SubModuleChanged;
        public event Action<int> QuestionCountChanged;

        public ModuleDrillWheelSelector()
        {
            CornerRadius = new CornerRadius(14);
            Padding = new Thickness(16, 10, 16, 10);
            Background = ThemeManager.Brush(ThemeManager.SubtleSurface);
            BorderBrush = ThemeManager.Brush(ThemeManager.BorderSubtle);
            BorderThickness = new Thickness(1);
            HorizontalAlignment = HorizontalAlignment.Center;

            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            // Left column: Sub-module
            var leftCol = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            leftCol.Children.Add(new TextBlock
            {
                Text = "子模块",
                FontFamily = ThemeManager.UiFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            });
            _subWheel = new WheelColumnPicker(146, ThemeManager.TextPrimary);
            _subWheel.SelectedIndexChanged += delegate(int idx)
            {
                if (idx >= 0 && idx < _subModules.Count && SubModuleChanged != null)
                    SubModuleChanged(_subModules[idx]);
            };
            leftCol.Children.Add(_subWheel);

            var divider = new Border
            {
                Width = 1,
                Height = 68,
                Background = ThemeManager.Brush(ThemeManager.DividerColor),
                Margin = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            // Right column: Question count
            var rightCol = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            rightCol.Children.Add(new TextBlock
            {
                Text = "题数",
                FontFamily = ThemeManager.UiFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            });
            _countWheel = new WheelColumnPicker(96, ThemeManager.AccentBlue);
            _countWheel.SelectedIndexChanged += delegate(int idx)
            {
                if (idx >= 0 && idx < _questionOptions.Count && QuestionCountChanged != null)
                    QuestionCountChanged(_questionOptions[idx]);
            };
            rightCol.Children.Add(_countWheel);

            row.Children.Add(leftCol);
            row.Children.Add(divider);
            row.Children.Add(rightCol);

            Child = row;
        }

        public void Configure(ModuleCategory category, string selectedSubModule, int questionCount)
        {
            _subModules = category.SubModules();
            int subIdx = _subModules.IndexOf(selectedSubModule);
            if (subIdx < 0) subIdx = 0;
            _subWheel.SetItems(_subModules, subIdx, ThemeManager.TextPrimary);

            _questionOptions = category.RecommendedQuestionCounts();
            if (questionCount > 0 && !_questionOptions.Contains(questionCount))
            {
                _questionOptions.Add(questionCount);
                _questionOptions.Sort();
            }

            int qIdx = _questionOptions.IndexOf(questionCount);
            if (qIdx < 0) qIdx = 0;
            var qLabels = new List<string>(_questionOptions.Count);
            for (int i = 0; i < _questionOptions.Count; i++)
                qLabels.Add(string.Format("{0} 题", _questionOptions[i]));

            _countWheel.SetItems(qLabels, qIdx, category.GetColor());
        }
    }
}
