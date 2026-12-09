using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using GongkaoTimer.Controls;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Views
{
    public class FloatingMiniWindow : Window
    {
        private readonly TimerEngine _engine;
        private readonly Action _onReturnToMain;
        private readonly Action _onFinishAndReturn;

        private bool _isTranslucent;

        private readonly Border _cardBorder;
        private readonly Ellipse _statusDot;
        private readonly TextBlock _subtitleText;
        private readonly FlatButton _translucentBtn;
        private readonly ContentPresenter _translucentIconHost;

        private readonly TextBlock _clockText;
        private readonly TextBlock _detailText;

        private readonly FlatButton _playPauseBtn;
        private readonly ContentPresenter _playPauseIconHost;
        private readonly FlatButton _splitBtn;
        private readonly ContentPresenter _splitIconHost;
        private readonly FlatButton _finishBtn;

        private readonly Grid _progressContainer;
        private readonly Border _progressFill;

        private readonly CelebrationOverlay _celebrationOverlay;

        public FloatingMiniWindow(TimerEngine engine, Action onReturnToMain, Action onFinishAndReturn)
        {
            _engine = engine;
            _onReturnToMain = onReturnToMain;
            _onFinishAndReturn = onFinishAndReturn;

            Title = "公考计时器 - 悬浮窗";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = 288; // 268 card + 10px shadow margin each side
            FontFamily = ThemeManager.UiFont;

            // Default top-right position
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - 300;
            Top = workArea.Top + 20;

            var outer = new Grid { Margin = new Thickness(10) };

            _cardBorder = new Border
            {
                Width = 268,
                CornerRadius = new CornerRadius(13),
                Background = ThemeManager.Brush(ThemeManager.HudBg),
                BorderBrush = ThemeManager.Brush(ThemeManager.BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 10, 13, 10),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    Opacity = 0.22,
                    BlurRadius = 16,
                    ShadowDepth = 4,
                    Direction = 270
                }
            };

            var contentRoot = new Grid();
            var mainStack = new StackPanel();

            // Row 1: Status dot + Subtitle + Translucent Toggle + Return Button
            var topRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _statusDot = new Ellipse
            {
                Width = 6,
                Height = 6,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            Grid.SetColumn(_statusDot, 0);
            topRow.Children.Add(_statusDot);

            _subtitleText = new TextBlock
            {
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_subtitleText, 1);
            topRow.Children.Add(_subtitleText);

            var topBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _translucentIconHost = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _translucentBtn = new FlatButton(_translucentIconHost, 8, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 20,
                Height = 20,
                Margin = new Thickness(4, 0, 2, 0),
                ToolTip = "切换半透明"
            };
            _translucentBtn.Clicked += delegate
            {
                _isTranslucent = !_isTranslucent;
                _cardBorder.Opacity = _isTranslucent ? 0.72 : 1.0;
                _translucentBtn.ToolTip = _isTranslucent ? "恢复不透明" : "切换半透明";
                UpdateTranslucentIcon();
            };
            topBtns.Children.Add(_translucentBtn);

            var returnBtn = new FlatButton(
                Icons.Stroked(Icons.PipExit, 12, ThemeManager.Brush(ThemeManager.TextSecondary), 1.6),
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 22,
                Height = 20,
                ToolTip = "展开回主窗口 (Ctrl+Shift+M)"
            };
            returnBtn.Clicked += delegate { if (_onReturnToMain != null) _onReturnToMain(); };
            topBtns.Children.Add(returnBtn);

            Grid.SetColumn(topBtns, 2);
            topRow.Children.Add(topBtns);
            mainStack.Children.Add(topRow);

            // Row 2: Clock + Details + Action Buttons
            var midRow = new Grid();
            midRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            midRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var clockCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _clockText = new TextBlock
            {
                FontFamily = ThemeManager.ClockFont,
                FontSize = 27,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
            };
            Typography.SetNumeralAlignment(_clockText, FontNumeralAlignment.Tabular);
            clockCol.Children.Add(_clockText);

            _detailText = new TextBlock
            {
                FontSize = 10,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 4, 0),
                Visibility = Visibility.Collapsed
            };
            Typography.SetNumeralAlignment(_detailText, FontNumeralAlignment.Tabular);
            clockCol.Children.Add(_detailText);

            Grid.SetColumn(clockCol, 0);
            midRow.Children.Add(clockCol);

            var actionRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _playPauseIconHost = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _playPauseBtn = new FlatButton(_playPauseIconHost, 13, ThemeManager.Brush(ThemeManager.AccentBlue), ThemeManager.Brush(ThemeManager.AccentBlue, 0.85))
            {
                Width = 26,
                Height = 26,
                ToolTip = "开始 / 暂停 (Space)"
            };
            _playPauseBtn.Clicked += delegate { _engine.StartOrToggle(); };
            actionRow.Children.Add(_playPauseBtn);

            _splitIconHost = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _splitBtn = new FlatButton(_splitIconHost, 12, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(5, 0, 0, 0),
                Visibility = Visibility.Collapsed
            };
            _splitBtn.Clicked += delegate { _engine.RecordSplitOrNextSegment(); };
            actionRow.Children.Add(_splitBtn);

            _finishBtn = new FlatButton(
                Icons.Stroked(Icons.Check, 11, ThemeManager.Brush(ThemeManager.AccentGreenDark), 2.2),
                12, ThemeManager.Brush(ThemeManager.AccentGreen, 0.18), ThemeManager.Brush(ThemeManager.AccentGreen, 0.28))
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(5, 0, 0, 0),
                ToolTip = "交卷保存",
                Visibility = Visibility.Collapsed
            };
            _finishBtn.Clicked += delegate { if (_onFinishAndReturn != null) _onFinishAndReturn(); };
            actionRow.Children.Add(_finishBtn);

            Grid.SetColumn(actionRow, 1);
            midRow.Children.Add(actionRow);
            mainStack.Children.Add(midRow);

            // Row 3: Slim Progress Bar (Countdown only)
            _progressContainer = new Grid { Height = 3, Margin = new Thickness(0, 8, 0, 0) };
            _progressContainer.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(1.5),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong)
            });
            _progressFill = new Border
            {
                CornerRadius = new CornerRadius(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            _progressContainer.Children.Add(_progressFill);
            mainStack.Children.Add(_progressContainer);

            contentRoot.Children.Add(mainStack);

            // Compact Celebration Overlay inside mini card
            _celebrationOverlay = new CelebrationOverlay(true);
            contentRoot.Children.Add(_celebrationOverlay);

            _cardBorder.Child = contentRoot;
            outer.Children.Add(_cardBorder);
            Content = outer;

            // Drag anywhere on card background
            _cardBorder.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    try { DragMove(); } catch { }
                }
            };

            PreviewKeyDown += OnKeyDown;

            _engine.TickUpdated += RefreshTick;
            _engine.StateChanged += RefreshAll;
            _engine.CelebrationTriggered += OnCelebrationTriggered;
            _engine.CelebrationCleared += OnCelebrationCleared;

            UpdateTranslucentIcon();
            RefreshAll();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.M && (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                if (_onReturnToMain != null) _onReturnToMain();
                e.Handled = true;
                return;
            }
            if (Keyboard.Modifiers == ModifierKeys.None)
            {
                if (e.Key == Key.Space)
                {
                    _engine.StartOrToggle();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter && _engine.RunState != TimerRunState.Idle)
                {
                    _engine.RecordSplitOrNextSegment();
                    e.Handled = true;
                }
            }
        }

        private void UpdateTranslucentIcon()
        {
            _translucentIconHost.Content = _isTranslucent
                ? Icons.Stroked(Icons.CircleHalf, 10, ThemeManager.Brush(ThemeManager.TextSecondary), 1.8)
                : Icons.Filled(Icons.CircleSolid, 9, ThemeManager.Brush(ThemeManager.TextSecondary));
        }

        private void OnCelebrationTriggered(CelebrationEvent ev)
        {
            if (IsVisible) _celebrationOverlay.Show(ev);
        }

        private void OnCelebrationCleared()
        {
            _celebrationOverlay.Hide();
        }

        public void RefreshAll()
        {
            // Status dot color
            if (_engine.RunState == TimerRunState.Running)
                _statusDot.Fill = ThemeManager.Brush(_engine.IsOvertime ? ThemeManager.AccentRed : ThemeManager.AccentGreen);
            else if (_engine.RunState == TimerRunState.Paused)
                _statusDot.Fill = ThemeManager.Brush(ThemeManager.AccentOrange);
            else
                _statusDot.Fill = ThemeManager.Brush(ThemeManager.TextSecondary);

            string title = _engine.SessionDisplayTitle;
            _subtitleText.Text = title.Length > 14 ? title.Substring(0, 13) + "…" : title;

            bool isRunning = _engine.RunState == TimerRunState.Running;
            bool isActive = _engine.RunState != TimerRunState.Idle;

            _playPauseBtn.SetBrushes(
                ThemeManager.Brush(isRunning ? ThemeManager.AccentOrange : ThemeManager.AccentBlue),
                ThemeManager.Brush(isRunning ? ThemeManager.AccentOrange : ThemeManager.AccentBlue, 0.85));
            _playPauseIconHost.Content = Icons.Filled(isRunning ? Icons.Pause : Icons.Play, 10, Brushes.White);

            _splitBtn.Visibility = isActive ? Visibility.Visible : Visibility.Collapsed;
            _finishBtn.Visibility = isActive ? Visibility.Visible : Visibility.Collapsed;
            bool isExam = _engine.SelectedMode == PracticeMode.ExamPaper;
            _splitBtn.ToolTip = isExam ? "下一模块 (Enter)" : "计次 (Enter)";
            _splitIconHost.Content = Icons.Filled(isExam ? Icons.ForwardEnd : Icons.Flag, 10, ThemeManager.Brush(ThemeManager.TextPrimary));

            _progressContainer.Visibility = _engine.Direction == TimerCountDirection.Countdown ? Visibility.Visible : Visibility.Collapsed;

            RefreshTick();
        }

        private void RefreshTick()
        {
            _clockText.FontSize = _engine.IsStopwatchMode ? 25 : 27;
            _clockText.Text = _engine.IsStopwatchMode
                ? TimeFormatterUtil.FormatStopwatch(_engine.ElapsedSeconds)
                : TimeFormatterUtil.FormatClock(
                    _engine.IsOvertime ? _engine.ElapsedSeconds : _engine.DisplaySeconds,
                    _engine.TargetMinutes >= 60 || _engine.ElapsedSeconds >= 3600);

            Color clockCol = ThemeManager.TextPrimary;
            if (!_engine.IsStopwatchMode)
            {
                if (_engine.Urgency == UrgencyLevel.Warning) clockCol = ThemeManager.AccentOrange;
                else if (_engine.Urgency == UrgencyLevel.Critical || _engine.Urgency == UrgencyLevel.Overtime) clockCol = ThemeManager.AccentRed;
            }
            _clockText.Foreground = ThemeManager.Brush(clockCol);

            if (_engine.IsOvertime)
            {
                _detailText.Visibility = Visibility.Visible;
                _detailText.Text = "超时 +" + TimeFormatterUtil.FormatClock(_engine.ElapsedSeconds - _engine.TargetSeconds);
                _detailText.Foreground = ThemeManager.Brush(ThemeManager.AccentRed);
            }
            else if (_engine.CurrentSegment != null && _engine.SelectedMode == PracticeMode.ExamPaper)
            {
                _detailText.Visibility = Visibility.Visible;
                _detailText.Text = string.Format("{0} · {1}", _engine.CurrentSegment.Name, TimeFormatterUtil.FormatClock(_engine.CurrentSegmentElapsed));
                _detailText.Foreground = ThemeManager.Brush(ThemeManager.TextSecondary);
            }
            else if (_engine.IsStopwatchMode && _engine.Splits.Count > 0)
            {
                _detailText.Visibility = Visibility.Visible;
                _detailText.Text = string.Format("已计次 {0} · 单圈 {1}", _engine.Splits.Count, TimeFormatterUtil.FormatStopwatch(_engine.CurrentSegmentElapsed));
                _detailText.Foreground = ThemeManager.Brush(ThemeManager.TextSecondary);
            }
            else
            {
                _detailText.Visibility = Visibility.Collapsed;
            }

            if (_engine.Direction == TimerCountDirection.Countdown)
            {
                double totalW = _progressContainer.ActualWidth > 0 ? _progressContainer.ActualWidth : 242;
                _progressFill.Width = totalW * _engine.Progress;
                Color progCol = _engine.Urgency == UrgencyLevel.Normal
                    ? _engine.ActivePreset.Category.GetColor()
                    : (_engine.Urgency == UrgencyLevel.Warning ? ThemeManager.AccentOrange : ThemeManager.AccentRed);
                _progressFill.Background = ThemeManager.Brush(progCol);
            }
        }
    }
}
