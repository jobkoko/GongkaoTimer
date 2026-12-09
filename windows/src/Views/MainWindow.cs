using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using GongkaoTimer.Controls;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Views
{
    public class MainWindow : Window
    {
        private readonly TimerEngine _engine;
        private readonly PersistenceManager _store;

        private readonly TimerWorkspaceView _timerView;
        private readonly HistoryStatsView _historyView;
        private readonly CelebrationOverlay _celebrationOverlay;

        // Top Bar Controls
        private readonly FlatButton _sidebarToggleBtn;
        private readonly ContentPresenter _sidebarIconHost;
        private readonly FlatButton _tabTimerBtn;
        private readonly TextBlock _tabTimerLabel;
        private readonly FlatButton _tabHistoryBtn;
        private readonly TextBlock _tabHistoryLabel;
        private readonly FlatButton _soundBtn;
        private readonly ContentPresenter _soundIconHost;
        private readonly FlatButton _pinBtn;
        private readonly ContentPresenter _pinIconHost;

        private FloatingMiniWindow _floatingWindow;
        private bool _isDialogOpen;

        public MainWindow(TimerEngine engine, PersistenceManager store)
        {
            _engine = engine;
            _store = store;

            Title = "公考计时器";
            Width = 900;
            Height = 620;
            MinWidth = 660;
            MinHeight = 500;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = ThemeManager.Brush(ThemeManager.WindowBg);
            FontFamily = ThemeManager.UiFont;

            // Custom frameless chrome with native Windows resize border & Win11 snap
            var chrome = new WindowChrome
            {
                CaptionHeight = 0,
                ResizeBorderThickness = new Thickness(6),
                CornerRadius = new CornerRadius(10),
                GlassFrameThickness = new Thickness(0),
                UseAeroCaptionButtons = false
            };
            WindowChrome.SetWindowChrome(this, chrome);
            WindowStyle = WindowStyle.SingleBorderWindow;

            SourceInitialized += delegate { ThemeManager.ApplyWin11WindowEffects(this); };

            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (var ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                {
                    if (ico != null)
                    {
                        Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle,
                            Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                    }
                }
            }
            catch { }

            var rootOverlay = new Grid();

            var mainLayout = new Grid();
            mainLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
            mainLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // ========== Unified 44px Top Bar ==========
            var topBar = new Grid
            {
                Background = Brushes.Transparent
            };
            topBar.MouseLeftButtonDown += OnTopBarMouseDown;

            // Left: Sidebar Toggle
            var leftControls = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 0, 0)
            };

            _sidebarIconHost = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _sidebarToggleBtn = new FlatButton(_sidebarIconHost, 6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 28,
                Height = 28,
                ToolTip = "隐藏侧边栏（专注模式）"
            };
            _sidebarToggleBtn.Clicked += delegate
            {
                _timerView.ShowSidebar = !_timerView.ShowSidebar;
                UpdateTopBarState();
            };
            leftControls.Children.Add(_sidebarToggleBtn);
            topBar.Children.Add(leftControls);

            // Center: Capsule Tabs ("计时" / "记录")
            var centerTabs = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _tabTimerLabel = new TextBlock { Text = "计时", FontSize = 12.5 };
            _tabTimerBtn = new FlatButton(_tabTimerLabel, 13, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Padding = new Thickness(16, 5, 16, 5),
                Margin = new Thickness(0, 0, 2, 0)
            };
            _tabTimerBtn.Clicked += delegate { SwitchTab(MainTab.Timer); };

            _tabHistoryLabel = new TextBlock { Text = "记录", FontSize = 12.5 };
            _tabHistoryBtn = new FlatButton(_tabHistoryLabel, 13, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Padding = new Thickness(16, 5, 16, 5)
            };
            _tabHistoryBtn.Clicked += delegate { SwitchTab(MainTab.History); };

            centerTabs.Children.Add(_tabTimerBtn);
            centerTabs.Children.Add(_tabHistoryBtn);
            topBar.Children.Add(centerTabs);

            // Right: Sound + Pin + Floating Mini Pill + Native Window Buttons
            var rightControls = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };

            _soundIconHost = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _soundBtn = new FlatButton(_soundIconHost, 6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 0, 2, 0)
            };
            _soundBtn.Clicked += delegate
            {
                _engine.SoundEnabled = !_engine.SoundEnabled;
                UpdateTopBarState();
            };
            rightControls.Children.Add(_soundBtn);

            _pinIconHost = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _pinBtn = new FlatButton(_pinIconHost, 6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 0, 4, 0)
            };
            _pinBtn.Clicked += delegate
            {
                _engine.AlwaysOnTopMainWindow = !_engine.AlwaysOnTopMainWindow;
                Topmost = _engine.AlwaysOnTopMainWindow;
                UpdateTopBarState();
            };
            rightControls.Children.Add(_pinBtn);

            var floatContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var pipIcon = Icons.Stroked(Icons.PipEnter, 12, ThemeManager.Brush(ThemeManager.TextPrimary), 1.6);
            pipIcon.Margin = new Thickness(0, 0, 5, 0);
            floatContent.Children.Add(pipIcon);
            floatContent.Children.Add(new TextBlock
            {
                Text = "悬浮窗",
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
            });
            var floatBtn = new FlatButton(floatContent, 13, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Padding = new Thickness(10, 4.5, 10, 4.5),
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = "切换置顶迷你悬浮窗 (Ctrl+Shift+M)"
            };
            floatBtn.Clicked += EnterFloatingMiniMode;
            rightControls.Children.Add(floatBtn);

            // Subtle divider before Win caption buttons
            var capDiv = UiFactory.CreateDivider(true);
            capDiv.Height = 14;
            capDiv.Margin = new Thickness(0, 0, 6, 0);
            rightControls.Children.Add(capDiv);

            var minBtn = new FlatButton(
                Icons.Stroked(Icons.Minimize, 10, ThemeManager.Brush(ThemeManager.TextSecondary), 1.5),
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 28,
                Height = 28,
                ToolTip = "最小化"
            };
            minBtn.Clicked += delegate { WindowState = WindowState.Minimized; };
            rightControls.Children.Add(minBtn);

            var maxBtn = new FlatButton(
                Icons.Stroked(Icons.Maximize, 9.5, ThemeManager.Brush(ThemeManager.TextSecondary), 1.5),
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 28,
                Height = 28,
                ToolTip = "铺满屏幕 / 还原"
            };
            maxBtn.Clicked += ToggleFillScreen;
            rightControls.Children.Add(maxBtn);

            var closeBtn = new FlatButton(
                Icons.Stroked(Icons.Close, 10, ThemeManager.Brush(ThemeManager.TextSecondary), 1.6),
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.AccentRed, 0.85))
            {
                Width = 28,
                Height = 28,
                ToolTip = "关闭"
            };
            closeBtn.Clicked += delegate { Close(); };
            rightControls.Children.Add(closeBtn);

            topBar.Children.Add(rightControls);

            Grid.SetRow(topBar, 0);
            mainLayout.Children.Add(topBar);

            var topDiv = UiFactory.CreateDivider(false);
            Grid.SetRow(topDiv, 1);
            mainLayout.Children.Add(topDiv);

            // ========== Content Pages ==========
            var pageHost = new Grid();
            _timerView = new TimerWorkspaceView(this, _engine, _store);
            _historyView = new HistoryStatsView(this, _store) { Visibility = Visibility.Collapsed };
            pageHost.Children.Add(_timerView);
            pageHost.Children.Add(_historyView);

            Grid.SetRow(pageHost, 2);
            mainLayout.Children.Add(pageHost);

            rootOverlay.Children.Add(mainLayout);

            // Full-Window Silent Confetti Celebration Overlay
            _celebrationOverlay = new CelebrationOverlay(false);
            rootOverlay.Children.Add(_celebrationOverlay);

            Content = rootOverlay;

            // Adjust padding when maximized so content never clips beyond screen edges
            StateChanged += delegate
            {
                rootOverlay.Margin = WindowState == WindowState.Maximized
                    ? new Thickness(7)
                    : new Thickness(0);
            };

            PreviewKeyDown += OnMainKeyDown;
            Closed += delegate
            {
                if (_floatingWindow != null)
                {
                    _floatingWindow.Close();
                    _floatingWindow = null;
                }
                if (Application.Current != null)
                {
                    Application.Current.Shutdown();
                }
            };

            _engine.CelebrationTriggered += OnCelebrationTriggered;
            _engine.CelebrationCleared += OnCelebrationCleared;
            _engine.DraftReady += OnDraftReady;

            UpdateTopBarState();
        }

        private void OnTopBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.ClickCount == 2)
            {
                ToggleFillScreen();
            }
            else
            {
                try { DragMove(); } catch { }
            }
        }

        private void ToggleFillScreen()
        {
            WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
        }

        private void SwitchTab(MainTab tab)
        {
            _engine.ActiveTab = tab;
            _timerView.Visibility = tab == MainTab.Timer ? Visibility.Visible : Visibility.Collapsed;
            _historyView.Visibility = tab == MainTab.History ? Visibility.Visible : Visibility.Collapsed;
            if (tab == MainTab.History)
            {
                _historyView.RefreshAll();
            }
            UpdateTopBarState();
        }

        private void UpdateTopBarState()
        {
            bool isTimerTab = _engine.ActiveTab == MainTab.Timer;
            _sidebarToggleBtn.Visibility = isTimerTab ? Visibility.Visible : Visibility.Collapsed;
            _sidebarIconHost.Content = Icons.Stroked(
                Icons.Sidebar, 14,
                _timerView.ShowSidebar ? ThemeManager.Brush(ThemeManager.TextPrimary) : ThemeManager.Brush(ThemeManager.TextSecondary),
                1.6);
            _sidebarToggleBtn.ToolTip = _timerView.ShowSidebar ? "隐藏侧边栏（专注模式）" : "显示侧边栏";

            // Center tabs
            _tabTimerBtn.SetBrushes(
                isTimerTab ? ThemeManager.Brush(ThemeManager.SelectedSurface) : Brushes.Transparent,
                ThemeManager.Brush(ThemeManager.HoverSurface));
            _tabTimerLabel.FontWeight = isTimerTab ? FontWeights.SemiBold : FontWeights.Normal;
            _tabTimerLabel.Foreground = isTimerTab
                ? ThemeManager.Brush(ThemeManager.TextPrimary)
                : ThemeManager.Brush(ThemeManager.TextSecondary);

            _tabHistoryBtn.SetBrushes(
                !isTimerTab ? ThemeManager.Brush(ThemeManager.SelectedSurface) : Brushes.Transparent,
                ThemeManager.Brush(ThemeManager.HoverSurface));
            _tabHistoryLabel.FontWeight = !isTimerTab ? FontWeights.SemiBold : FontWeights.Normal;
            _tabHistoryLabel.Foreground = !isTimerTab
                ? ThemeManager.Brush(ThemeManager.TextPrimary)
                : ThemeManager.Brush(ThemeManager.TextSecondary);

            // Sound button
            _soundIconHost.Content = Icons.Stroked(
                _engine.SoundEnabled ? Icons.SpeakerOn : Icons.SpeakerOff, 13,
                _engine.SoundEnabled ? ThemeManager.Brush(ThemeManager.TextSecondary) : ThemeManager.Brush(ThemeManager.TextSecondary, 0.45),
                1.6);
            _soundBtn.ToolTip = _engine.SoundEnabled ? "关闭提示音" : "开启提示音";

            // Pin button
            _pinIconHost.Content = _engine.AlwaysOnTopMainWindow
                ? Icons.Filled(Icons.Pin, 13, ThemeManager.Brush(ThemeManager.AccentBlue))
                : Icons.Stroked(Icons.Pin, 13, ThemeManager.Brush(ThemeManager.TextSecondary), 1.5);
            _pinBtn.ToolTip = _engine.AlwaysOnTopMainWindow ? "取消窗口置顶" : "窗口置顶";
        }

        private void OnMainKeyDown(object sender, KeyEventArgs e)
        {
            if (_isDialogOpen || _engine.PendingDraft != null) return;

            // Ctrl+Shift+M toggles floating mini window
            if (e.Key == Key.M && (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                if (_engine.IsFloatingMiniMode) ExitFloatingMiniMode();
                else EnterFloatingMiniMode();
                e.Handled = true;
                return;
            }

            // Do not hijack Space/Enter while typing inside a TextBox
            if (Keyboard.FocusedElement is TextBox) return;
            if (Keyboard.Modifiers != ModifierKeys.None) return;

            if (e.Key == Key.Space && _engine.ActiveTab == MainTab.Timer)
            {
                _engine.StartOrToggle();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && _engine.ActiveTab == MainTab.Timer && _engine.RunState != TimerRunState.Idle)
            {
                _engine.RecordSplitOrNextSegment();
                e.Handled = true;
            }
        }

        private void OnCelebrationTriggered(CelebrationEvent ev)
        {
            if (IsVisible)
            {
                _celebrationOverlay.Show(ev);
            }
        }

        private void OnCelebrationCleared()
        {
            _celebrationOverlay.Hide();
        }

        private void OnDraftReady(PendingSessionDraft draft)
        {
            if (_engine.IsFloatingMiniMode)
            {
                ExitFloatingMiniMode();
            }

            _isDialogOpen = true;
            var dlg = new FinishSessionDialog(this, draft, _engine, _store);
            dlg.ShowDialog();
            _isDialogOpen = false;
        }

        public void EnterFloatingMiniMode()
        {
            _engine.IsFloatingMiniMode = true;
            Hide();

            if (_floatingWindow == null)
            {
                _floatingWindow = new FloatingMiniWindow(
                    _engine,
                    delegate { ExitFloatingMiniMode(); },
                    delegate
                    {
                        ExitFloatingMiniMode();
                        _engine.FinishAndPrepareSave();
                    });
            }
            _floatingWindow.RefreshAll();
            _floatingWindow.Show();
            _floatingWindow.Activate();
        }

        public void ExitFloatingMiniMode()
        {
            _engine.IsFloatingMiniMode = false;
            if (_floatingWindow != null)
            {
                _floatingWindow.Hide();
            }
            Show();
            Activate();
        }
    }
}
