using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using GongkaoTimer.Controls;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Views
{
    public class TimerWorkspaceView : Grid
    {
        private readonly TimerEngine _engine;
        private readonly PersistenceManager _store;
        private readonly Window _ownerWindow;

        private bool _showSidebar = true;

        // Sidebar
        private readonly Border _sidebarBorder;
        private readonly Border _sidebarDivider;
        private readonly SegmentedSwitch _modeSwitch;
        private readonly StackPanel _presetListPanel;
        private readonly TextBlock _newPresetLabel;

        // Stage Top
        private readonly Grid _stageRoot;
        private readonly Ellipse _titleCategoryDot;
        private readonly TextBox _titleTextBox;
        private readonly TextBlock _titlePlaceholder;
        private readonly ModuleDrillWheelSelector _wheelSelector;
        private readonly FlatButton _customCountLinkBtn;
        private readonly FlatButton _configPillBtn;
        private readonly TextBlock _configPillText;
        private readonly Path _configPillChevron;
        private readonly Popup _quickConfigPopup;

        // Stage Center Clock
        private readonly Border _overtimePill;
        private readonly TextBlock _overtimePillText;
        private readonly TextBlock _activeSegmentBannerText;
        private readonly TextBlock _clockText;
        private readonly TextBlock _currentLapText;
        private readonly StackPanel _progressBlock;
        private readonly Grid _progressBarTrack;
        private readonly Border _progressBarFill;
        private readonly TextBlock _progressElapsedText;
        private readonly TextBlock _progressAvgText;
        private readonly TextBlock _progressPercentText;

        // Stage Controls
        private readonly FlatButton _primaryBtn;
        private readonly ContentPresenter _primaryIconHost;
        private readonly TextBlock _primaryBtnText;
        private readonly FlatButton _splitBtn;
        private readonly ContentPresenter _splitIconHost;
        private readonly TextBlock _splitBtnText;
        private readonly FlatButton _finishBtn;
        private readonly FlatButton _stopResetBtn;

        // Stage Bottom (Segments or Laps)
        private readonly ScrollViewer _segmentsScroll;
        private readonly StackPanel _segmentsRow;
        private readonly Border _lapsContainer;
        private readonly StackPanel _lapsListPanel;

        // Floating Alert Banner
        private readonly Border _alertBanner;
        private readonly TextBlock _alertBannerText;

        private bool _syncingTitle;

        public TimerWorkspaceView(Window ownerWindow, TimerEngine engine, PersistenceManager store)
        {
            _ownerWindow = ownerWindow;
            _engine = engine;
            _store = store;

            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ========== 1. Minimal Left Sidebar ==========
            var sidebarGrid = new Grid { Width = 226 };
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _modeSwitch = new SegmentedSwitch(new[] { "套卷", "模块" }, 0)
            {
                Margin = new Thickness(12, 12, 12, 12)
            };
            _modeSwitch.SelectionChanged += delegate(int idx)
            {
                PracticeMode target = idx == 0 ? PracticeMode.ExamPaper : PracticeMode.ModuleDrill;
                _engine.SwitchMode(target, _store.Presets);
            };
            Grid.SetRow(_modeSwitch, 0);
            sidebarGrid.Children.Add(_modeSwitch);

            _presetListPanel = new StackPanel { Margin = new Thickness(8, 0, 8, 12) };
            var presetScroll = new ScrollViewer
            {
                Content = _presetListPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            Grid.SetRow(presetScroll, 1);
            sidebarGrid.Children.Add(presetScroll);

            var sbDiv = UiFactory.CreateDivider(false);
            Grid.SetRow(sbDiv, 2);
            sidebarGrid.Children.Add(sbDiv);

            var newRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var plusIcon = Icons.Stroked(Icons.Plus, 11, ThemeManager.Brush(ThemeManager.TextSecondary), 1.8);
            plusIcon.Margin = new Thickness(0, 0, 5, 0);
            _newPresetLabel = new TextBlock
            {
                Text = "新建套卷",
                FontSize = 12,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary)
            };
            newRow.Children.Add(plusIcon);
            newRow.Children.Add(_newPresetLabel);

            var newPresetBtn = new FlatButton(newRow, 0, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Padding = new Thickness(0, 10, 0, 10)
            };
            newPresetBtn.Clicked += delegate
            {
                var dlg = new PresetEditorDialog(_ownerWindow, _engine.SelectedMode, null, _store, delegate(PracticePreset newPreset)
                {
                    _store.SavePreset(newPreset);
                    if (_engine.RunState == TimerRunState.Idle)
                    {
                        _engine.ApplyPreset(newPreset);
                    }
                });
                dlg.ShowDialog();
            };
            Grid.SetRow(newPresetBtn, 3);
            sidebarGrid.Children.Add(newPresetBtn);

            _sidebarBorder = new Border
            {
                Child = sidebarGrid,
                Background = ThemeManager.Brush(ThemeManager.SidebarBg)
            };
            Grid.SetColumn(_sidebarBorder, 0);
            Children.Add(_sidebarBorder);

            _sidebarDivider = UiFactory.CreateDivider(true);
            Grid.SetColumn(_sidebarDivider, 1);
            Children.Add(_sidebarDivider);

            // ========== 2. Airy Main Timer Stage ==========
            _stageRoot = new Grid();
            Grid.SetColumn(_stageRoot, 2);
            Children.Add(_stageRoot);

            var stageLayout = new Grid();
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // top spacer
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1. title + wheel/pill
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.9, GridUnitType.Star) }); // mid spacer
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2. clock + progress
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) }); // spacer
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3. controls
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.1, GridUnitType.Star) }); // spacer
            stageLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4. bottom strip

            // -- Section 1: Title + Wheel / Config Pill --
            var topSection = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(20, 16, 20, 0)
            };

            var titleRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            _titleCategoryDot = new Ellipse
            {
                Width = 7,
                Height = 7,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            titleRow.Children.Add(_titleCategoryDot);

            var titleInputHost = new Grid { VerticalAlignment = VerticalAlignment.Center };
            _titlePlaceholder = new TextBlock
            {
                FontFamily = ThemeManager.UiFont,
                FontSize = 16,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            _titleTextBox = new TextBox
            {
                FontFamily = ThemeManager.UiFont,
                FontSize = 16,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                CaretBrush = ThemeManager.Brush(ThemeManager.TextPrimary),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                MinWidth = 24,
                Padding = new Thickness(4, 1, 4, 1),
                ToolTip = "点击可自定义本次练习名称"
            };
            _titleTextBox.TextChanged += delegate
            {
                if (_syncingTitle) return;
                _engine.CustomSessionTitle = _titleTextBox.Text;
                _titlePlaceholder.Visibility = string.IsNullOrEmpty(_titleTextBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            titleInputHost.Children.Add(_titlePlaceholder);
            titleInputHost.Children.Add(_titleTextBox);
            titleRow.Children.Add(titleInputHost);
            topSection.Children.Add(titleRow);

            // Wheel Selector (Module Drill when idle)
            _wheelSelector = new ModuleDrillWheelSelector { Margin = new Thickness(0, 0, 0, 6) };
            _wheelSelector.SubModuleChanged += delegate(string sub)
            {
                _engine.SelectedSubModule = sub;
                _engine.NotifyConfigChanged();
            };
            _wheelSelector.QuestionCountChanged += delegate(int q)
            {
                _engine.TargetQuestions = q;
                _engine.NotifyConfigChanged();
            };
            topSection.Children.Add(_wheelSelector);

            // "自定义题数" subtle button under wheel
            _customCountLinkBtn = new FlatButton(
                new TextBlock
                {
                    Text = "自定义题数",
                    FontSize = 11,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary)
                },
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Padding = new Thickness(8, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _customCountLinkBtn.Clicked += delegate { OpenQuickConfigPopup(_customCountLinkBtn); };
            topSection.Children.Add(_customCountLinkBtn);

            // Compact Config Pill (Exam Paper mode or while active)
            var pillRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _configPillText = new TextBlock
            {
                FontSize = 12,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            };
            Typography.SetNumeralAlignment(_configPillText, FontNumeralAlignment.Tabular);
            _configPillChevron = Icons.Stroked(Icons.ChevronDown, 9, ThemeManager.Brush(ThemeManager.TextSecondary), 2.0);
            _configPillChevron.Margin = new Thickness(6, 1, 0, 0);
            pillRow.Children.Add(_configPillText);
            pillRow.Children.Add(_configPillChevron);

            _configPillBtn = new FlatButton(pillRow, 12, ThemeManager.Brush(ThemeManager.SubtleSurface), ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Padding = new Thickness(11, 4, 11, 4),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _configPillBtn.Clicked += delegate
            {
                if (_engine.RunState == TimerRunState.Idle)
                    OpenQuickConfigPopup(_configPillBtn);
            };
            topSection.Children.Add(_configPillBtn);

            Grid.SetRow(topSection, 1);
            stageLayout.Children.Add(topSection);

            // Quick Config Popover
            _quickConfigPopup = new Popup
            {
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                VerticalOffset = 6
            };

            // -- Section 2: Centerpiece Clock --
            var clockSection = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(20, 4, 20, 4)
            };

            _overtimePillText = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.AccentRed)
            };
            Typography.SetNumeralAlignment(_overtimePillText, FontNumeralAlignment.Tabular);
            _overtimePill = new Border
            {
                Child = _overtimePillText,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 3, 10, 3),
                Background = ThemeManager.Brush(ThemeManager.AccentRed, 0.12),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            clockSection.Children.Add(_overtimePill);

            _activeSegmentBannerText = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            Typography.SetNumeralAlignment(_activeSegmentBannerText, FontNumeralAlignment.Tabular);
            clockSection.Children.Add(_activeSegmentBannerText);

            _clockText = new TextBlock
            {
                FontFamily = ThemeManager.ClockFont,
                FontSize = 82,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Typography.SetNumeralAlignment(_clockText, FontNumeralAlignment.Tabular);
            clockSection.Children.Add(_clockText);

            _currentLapText = new TextBlock
            {
                FontFamily = ThemeManager.ClockFont,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
                Visibility = Visibility.Collapsed
            };
            Typography.SetNumeralAlignment(_currentLapText, FontNumeralAlignment.Tabular);
            clockSection.Children.Add(_currentLapText);

            // Sleek Countdown Progress Line
            _progressBlock = new StackPanel
            {
                Width = 420,
                Margin = new Thickness(0, 14, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            _progressBarTrack = new Grid { Height = 5 };
            _progressBarTrack.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(2.5),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong)
            });
            _progressBarFill = new Border
            {
                CornerRadius = new CornerRadius(2.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            _progressBarTrack.Children.Add(_progressBarFill);
            _progressBlock.Children.Add(_progressBarTrack);

            var progMeta = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            progMeta.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            progMeta.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            progMeta.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _progressElapsedText = new TextBlock
            {
                FontSize = 11,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Typography.SetNumeralAlignment(_progressElapsedText, FontNumeralAlignment.Tabular);
            Grid.SetColumn(_progressElapsedText, 0);
            progMeta.Children.Add(_progressElapsedText);

            _progressAvgText = new TextBlock
            {
                FontSize = 11,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Typography.SetNumeralAlignment(_progressAvgText, FontNumeralAlignment.Tabular);
            Grid.SetColumn(_progressAvgText, 1);
            progMeta.Children.Add(_progressAvgText);

            _progressPercentText = new TextBlock
            {
                FontSize = 11,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Typography.SetNumeralAlignment(_progressPercentText, FontNumeralAlignment.Tabular);
            Grid.SetColumn(_progressPercentText, 2);
            progMeta.Children.Add(_progressPercentText);

            _progressBlock.Children.Add(progMeta);
            clockSection.Children.Add(_progressBlock);

            Grid.SetRow(clockSection, 3);
            stageLayout.Children.Add(clockSection);

            // -- Section 3: Minimal Controls Row --
            var controlsRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var primaryInner = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _primaryIconHost = new ContentPresenter
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            };
            _primaryBtnText = new TextBlock
            {
                Text = "开始",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            };
            primaryInner.Children.Add(_primaryIconHost);
            primaryInner.Children.Add(_primaryBtnText);

            _primaryBtn = new FlatButton(primaryInner, 20, ThemeManager.Brush(ThemeManager.AccentBlue), ThemeManager.Brush(ThemeManager.AccentBlue, 0.88))
            {
                MinWidth = 118,
                Padding = new Thickness(22, 10, 22, 10),
                ToolTip = "快捷键：Space"
            };
            _primaryBtn.Clicked += delegate { _engine.StartOrToggle(); };
            controlsRow.Children.Add(_primaryBtn);

            var splitInner = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            _splitIconHost = new ContentPresenter
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            _splitBtnText = new TextBlock
            {
                Text = "下一模块",
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            };
            splitInner.Children.Add(_splitIconHost);
            splitInner.Children.Add(_splitBtnText);

            _splitBtn = new FlatButton(splitInner, 20, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(10, 0, 0, 0),
                ToolTip = "快捷键：Enter",
                Visibility = Visibility.Collapsed
            };
            _splitBtn.Clicked += delegate { _engine.RecordSplitOrNextSegment(); };
            controlsRow.Children.Add(_splitBtn);

            _finishBtn = new FlatButton(
                new TextBlock
                {
                    Text = "交卷",
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Brush(ThemeManager.AccentGreenDark)
                },
                20, ThemeManager.Brush(ThemeManager.AccentGreen, 0.15), ThemeManager.Brush(ThemeManager.AccentGreen, 0.25))
            {
                Padding = new Thickness(18, 10, 18, 10),
                Margin = new Thickness(10, 0, 0, 0),
                Visibility = Visibility.Collapsed
            };
            _finishBtn.Clicked += delegate { _engine.FinishAndPrepareSave(); };
            controlsRow.Children.Add(_finishBtn);

            _stopResetBtn = new FlatButton(
                Icons.Filled(Icons.Stop, 11, ThemeManager.Brush(ThemeManager.TextSecondary)),
                18, ThemeManager.Brush(ThemeManager.SubtleSurface), ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 36,
                Height = 36,
                Margin = new Thickness(10, 0, 0, 0),
                ToolTip = "停止并重置",
                Visibility = Visibility.Collapsed
            };
            _stopResetBtn.Clicked += delegate { _engine.Reset(true); };
            controlsRow.Children.Add(_stopResetBtn);

            Grid.SetRow(controlsRow, 5);
            stageLayout.Children.Add(controlsRow);

            // -- Section 4: Bottom Rhythm Strip (Exam Segments OR Stopwatch Laps) --
            var bottomHost = new Grid { Margin = new Thickness(28, 0, 28, 22) };

            _segmentsRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _segmentsScroll = new ScrollViewer
            {
                Content = _segmentsRow,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxWidth = 780,
                HorizontalAlignment = HorizontalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            bottomHost.Children.Add(_segmentsScroll);

            // Stopwatch Laps Card
            var lapsRoot = new Grid();
            lapsRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            lapsRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            lapsRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var lapsHeader = new Grid { Margin = new Thickness(14, 6, 14, 6) };
            lapsHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            lapsHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lapsHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });
            lapsHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });

            var lh1 = MakeLapHeader("计次", HorizontalAlignment.Left); Grid.SetColumn(lh1, 0); lapsHeader.Children.Add(lh1);
            var lh2 = MakeLapHeader("单圈用时", HorizontalAlignment.Right); Grid.SetColumn(lh2, 2); lapsHeader.Children.Add(lh2);
            var lh3 = MakeLapHeader("累计用时", HorizontalAlignment.Right); Grid.SetColumn(lh3, 3); lapsHeader.Children.Add(lh3);
            Grid.SetRow(lapsHeader, 0);
            lapsRoot.Children.Add(lapsHeader);

            var lapsDiv = UiFactory.CreateDivider(false);
            Grid.SetRow(lapsDiv, 1);
            lapsRoot.Children.Add(lapsDiv);

            _lapsListPanel = new StackPanel();
            var lapsScroll = new ScrollViewer
            {
                Content = _lapsListPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            Grid.SetRow(lapsScroll, 2);
            lapsRoot.Children.Add(lapsScroll);

            _lapsContainer = new Border
            {
                Child = lapsRoot,
                Width = 460,
                MaxHeight = 176,
                CornerRadius = new CornerRadius(12),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface),
                HorizontalAlignment = HorizontalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            bottomHost.Children.Add(_lapsContainer);

            Grid.SetRow(bottomHost, 7);
            stageLayout.Children.Add(bottomHost);

            _stageRoot.Children.Add(stageLayout);

            // Floating Alert Banner Pill (Top Overlay)
            var alertRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var bellIcon = Icons.Filled(Icons.Bell, 12, ThemeManager.Brush(ThemeManager.AccentOrange));
            bellIcon.Margin = new Thickness(0, 0, 8, 0);
            _alertBannerText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            };
            var dismissBtn = new FlatButton(
                Icons.Stroked(Icons.Close, 10, ThemeManager.Brush(ThemeManager.TextSecondary), 2.0),
                8, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 18,
                Height = 18,
                Margin = new Thickness(8, 0, 0, 0)
            };
            dismissBtn.Clicked += delegate { _engine.DismissBanner(); };
            alertRow.Children.Add(bellIcon);
            alertRow.Children.Add(_alertBannerText);
            alertRow.Children.Add(dismissBtn);

            _alertBanner = new Border
            {
                Child = alertRow,
                Padding = new Thickness(14, 8, 12, 8),
                CornerRadius = new CornerRadius(18),
                Background = ThemeManager.Brush(ThemeManager.CardBg),
                BorderBrush = ThemeManager.Brush(ThemeManager.AccentOrange, 0.35),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(16, 12, 16, 0),
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    Opacity = 0.14,
                    BlurRadius = 12,
                    ShadowDepth = 3,
                    Direction = 270
                }
            };
            _stageRoot.Children.Add(_alertBanner);

            // Responsive font scaling on canvas resize
            _stageRoot.SizeChanged += delegate { UpdateResponsiveSizing(); };

            // Subscribe to engine & store
            _engine.StateChanged += RefreshAll;
            _engine.TickUpdated += RefreshTick;
            _store.PresetsChanged += RebuildSidebarPresets;

            RefreshAll();
        }

        public bool ShowSidebar
        {
            get { return _showSidebar; }
            set
            {
                _showSidebar = value;
                _sidebarBorder.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                _sidebarDivider.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void UpdateResponsiveSizing()
        {
            bool isLarge = _stageRoot.ActualWidth > 820 && _stageRoot.ActualHeight > 620;
            _clockText.FontSize = isLarge ? 108 : 82;
            _lapsContainer.MaxHeight = isLarge ? 240 : 168;
        }

        private void OpenQuickConfigPopup(UIElement target)
        {
            var stack = new StackPanel { Width = 250 };

            if (_engine.SelectedMode == PracticeMode.ExamPaper)
            {
                var dirSwitch = new SegmentedSwitch(
                    new[] { "倒计时", "正计时" },
                    _engine.Direction == TimerCountDirection.Countdown ? 0 : 1)
                {
                    Margin = new Thickness(0, 0, 0, 12)
                };
                dirSwitch.SelectionChanged += delegate(int idx)
                {
                    _engine.Direction = idx == 0 ? TimerCountDirection.Countdown : TimerCountDirection.Stopwatch;
                    _engine.NotifyConfigChanged();
                    // Re-open refreshed content
                    OpenQuickConfigPopup(target);
                };
                stack.Children.Add(dirSwitch);

                if (_engine.Direction == TimerCountDirection.Countdown)
                {
                    var minRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
                    minRow.Children.Add(new TextBlock
                    {
                        Text = "限时时长",
                        FontSize = 12.5,
                        Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    var minStep = new NumericStepper(_engine.TargetMinutes, 1, 300, 5, " 分钟")
                    {
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    minStep.ValueChanged += delegate(int v)
                    {
                        _engine.TargetMinutes = v;
                        _engine.NotifyConfigChanged();
                    };
                    minRow.Children.Add(minStep);
                    stack.Children.Add(minRow);
                }
            }

            var qRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            qRow.Children.Add(new TextBlock
            {
                Text = "计划题量",
                FontSize = 12.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            });
            var qStep = new NumericStepper(_engine.TargetQuestions, 0, 200, 1, " 题")
            {
                HorizontalAlignment = HorizontalAlignment.Right
            };
            qStep.ValueChanged += delegate(int v)
            {
                _engine.TargetQuestions = v;
                _engine.NotifyConfigChanged();
            };
            qRow.Children.Add(qStep);
            stack.Children.Add(qRow);

            if (_engine.SelectedMode == PracticeMode.ExamPaper && _engine.Direction == TimerCountDirection.Countdown)
            {
                var div = UiFactory.CreateDivider(false);
                div.Margin = new Thickness(0, 10, 0, 10);
                stack.Children.Add(div);

                var cb = new CheckBox
                {
                    Content = "超时后继续正计时",
                    IsChecked = _engine.AllowOvertimeTracking,
                    FontFamily = ThemeManager.UiFont,
                    FontSize = 12.5,
                    Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                };
                cb.Checked += delegate { _engine.AllowOvertimeTracking = true; };
                cb.Unchecked += delegate { _engine.AllowOvertimeTracking = false; };
                stack.Children.Add(cb);
            }

            var popCard = new Border
            {
                Child = stack,
                Padding = new Thickness(16),
                CornerRadius = new CornerRadius(12),
                Background = ThemeManager.Brush(ThemeManager.CardBg),
                BorderBrush = ThemeManager.Brush(ThemeManager.BorderSubtle),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(8),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    Opacity = 0.18,
                    BlurRadius = 16,
                    ShadowDepth = 4,
                    Direction = 270
                }
            };

            _quickConfigPopup.PlacementTarget = target;
            _quickConfigPopup.Child = popCard;
            _quickConfigPopup.IsOpen = true;
        }

        public void RefreshAll()
        {
            bool isIdle = _engine.RunState == TimerRunState.Idle;
            bool isRunning = _engine.RunState == TimerRunState.Running;
            bool isExam = _engine.SelectedMode == PracticeMode.ExamPaper;

            // Sidebar state
            _modeSwitch.SelectedIndex = isExam ? 0 : 1;
            _modeSwitch.IsSwitchDisabled = !isIdle;
            _newPresetLabel.Text = isExam ? "新建套卷" : "新建专项";
            RebuildSidebarPresets();

            // Title & category dot
            _titleCategoryDot.Fill = ThemeManager.Brush(_engine.ActivePreset.Category.GetColor());
            _titlePlaceholder.Text = _engine.SessionDisplayTitle;
            _syncingTitle = true;
            if (_titleTextBox.Text != (_engine.CustomSessionTitle ?? ""))
                _titleTextBox.Text = _engine.CustomSessionTitle ?? "";
            _titlePlaceholder.Visibility = string.IsNullOrEmpty(_titleTextBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            _syncingTitle = false;

            // Wheel vs Config Pill
            bool showWheel = _engine.SelectedMode == PracticeMode.ModuleDrill && isIdle;
            _wheelSelector.Visibility = showWheel ? Visibility.Visible : Visibility.Collapsed;
            _customCountLinkBtn.Visibility = showWheel ? Visibility.Visible : Visibility.Collapsed;
            _configPillBtn.Visibility = showWheel ? Visibility.Collapsed : Visibility.Visible;

            if (showWheel)
            {
                _wheelSelector.Configure(_engine.ActivePreset.Category, _engine.SelectedSubModule, _engine.TargetQuestions);
            }
            else
            {
                _configPillText.Text = BuildConfigSummaryText();
                _configPillChevron.Visibility = isIdle ? Visibility.Visible : Visibility.Collapsed;
                _configPillBtn.Cursor = isIdle ? Cursors.Hand : Cursors.Arrow;
            }

            // Progress bar visibility
            _progressBlock.Visibility = _engine.Direction == TimerCountDirection.Countdown ? Visibility.Visible : Visibility.Collapsed;

            // Control buttons
            _primaryBtn.SetBrushes(
                ThemeManager.Brush(isRunning ? ThemeManager.AccentOrange : ThemeManager.AccentBlue),
                ThemeManager.Brush(isRunning ? ThemeManager.AccentOrange : ThemeManager.AccentBlue, 0.88));
            _primaryIconHost.Content = Icons.Filled(isRunning ? Icons.Pause : Icons.Play, 12, Brushes.White);
            _primaryBtnText.Text = isIdle ? "开始" : (isRunning ? "暂停" : "继续");

            _splitBtn.Visibility = isIdle ? Visibility.Collapsed : Visibility.Visible;
            _finishBtn.Visibility = isIdle ? Visibility.Collapsed : Visibility.Visible;
            _stopResetBtn.Visibility = isIdle ? Visibility.Collapsed : Visibility.Visible;

            _splitIconHost.Content = Icons.Filled(isExam ? Icons.ForwardEnd : Icons.Flag, 11, ThemeManager.Brush(ThemeManager.TextPrimary));
            _splitBtnText.Text = isExam ? "下一模块" : "计次";

            // Alert banner
            if (!string.IsNullOrEmpty(_engine.ActiveBannerAlert))
            {
                _alertBannerText.Text = _engine.ActiveBannerAlert;
                _alertBanner.Visibility = Visibility.Visible;
            }
            else
            {
                _alertBanner.Visibility = Visibility.Collapsed;
            }

            // Bottom strip (segments vs laps)
            if (isExam && _engine.ActiveSegments.Count > 0)
            {
                _segmentsScroll.Visibility = Visibility.Visible;
                _lapsContainer.Visibility = Visibility.Collapsed;
                RebuildSegmentsStrip();
            }
            else if (_engine.Splits.Count > 0)
            {
                _segmentsScroll.Visibility = Visibility.Collapsed;
                _lapsContainer.Visibility = Visibility.Visible;
                RebuildLapsList();
            }
            else
            {
                _segmentsScroll.Visibility = Visibility.Collapsed;
                _lapsContainer.Visibility = Visibility.Collapsed;
            }

            RefreshTick();
        }

        private void RefreshTick()
        {
            // Clock readout
            _clockText.Text = _engine.IsStopwatchMode
                ? TimeFormatterUtil.FormatStopwatch(_engine.ElapsedSeconds)
                : TimeFormatterUtil.FormatClock(
                    _engine.IsOvertime ? _engine.ElapsedSeconds : _engine.DisplaySeconds,
                    _engine.TargetMinutes >= 60 || _engine.ElapsedSeconds >= 3600);

            Color clockCol = ThemeManager.TextPrimary;
            if (_engine.Urgency == UrgencyLevel.Warning) clockCol = ThemeManager.AccentOrange;
            else if (_engine.Urgency == UrgencyLevel.Critical || _engine.Urgency == UrgencyLevel.Overtime) clockCol = ThemeManager.AccentRed;
            _clockText.Foreground = ThemeManager.Brush(clockCol);

            // Overtime pill or current segment indicator
            if (_engine.IsOvertime)
            {
                _overtimePill.Visibility = Visibility.Visible;
                _overtimePillText.Text = "已超时 +" + TimeFormatterUtil.FormatClock(_engine.ElapsedSeconds - _engine.TargetSeconds);
                _activeSegmentBannerText.Visibility = Visibility.Collapsed;
            }
            else if (_engine.CurrentSegment != null && _engine.SelectedMode == PracticeMode.ExamPaper && _engine.RunState != TimerRunState.Idle)
            {
                _overtimePill.Visibility = Visibility.Collapsed;
                _activeSegmentBannerText.Visibility = Visibility.Visible;
                var seg = _engine.CurrentSegment;
                _activeSegmentBannerText.Text = string.Format("{0} · 本段已用 {1} / {2}分",
                    seg.Name, TimeFormatterUtil.FormatClock(_engine.CurrentSegmentElapsed), seg.PlannedMinutes);
                _activeSegmentBannerText.Foreground = _engine.CurrentSegmentElapsed > seg.PlannedSeconds
                    ? ThemeManager.Brush(ThemeManager.AccentRed)
                    : ThemeManager.Brush(ThemeManager.TextSecondary);
            }
            else
            {
                _overtimePill.Visibility = Visibility.Collapsed;
                _activeSegmentBannerText.Visibility = Visibility.Collapsed;
            }

            // Stopwatch current lap
            if (_engine.IsStopwatchMode && (_engine.RunState != TimerRunState.Idle || _engine.Splits.Count > 0))
            {
                _currentLapText.Visibility = Visibility.Visible;
                _currentLapText.Text = "当前单圈  " + TimeFormatterUtil.FormatStopwatch(_engine.CurrentSegmentElapsed);
            }
            else
            {
                _currentLapText.Visibility = Visibility.Collapsed;
            }

            // Progress bar
            if (_engine.Direction == TimerCountDirection.Countdown)
            {
                double trackW = _progressBarTrack.ActualWidth > 0 ? _progressBarTrack.ActualWidth : 420;
                _progressBarFill.Width = trackW * _engine.Progress;
                Color progCol = _engine.Urgency == UrgencyLevel.Normal
                    ? _engine.ActivePreset.Category.GetColor()
                    : (_engine.Urgency == UrgencyLevel.Warning ? ThemeManager.AccentOrange : ThemeManager.AccentRed);
                _progressBarFill.Background = ThemeManager.Brush(progCol);

                _progressElapsedText.Text = "已用 " + TimeFormatterUtil.FormatClock(_engine.ElapsedSeconds);
                _progressAvgText.Text = _engine.TargetQuestions > 0
                    ? "均时 " + TimeFormatterUtil.FormatPerQuestion(_engine.TargetSeconds / _engine.TargetQuestions)
                    : "";
                _progressPercentText.Text = string.Format("{0}%", (int)Math.Round(_engine.Progress * 100.0));
            }

            // Update active segment card timer text if visible
            if (_segmentsScroll.Visibility == Visibility.Visible && _engine.RunState != TimerRunState.Idle)
            {
                UpdateActiveSegmentCardClock();
            }
        }

        private TextBlock _activeSegCardClockText;
        private ExamSegment _activeSegCardModel;

        private void UpdateActiveSegmentCardClock()
        {
            if (_activeSegCardClockText != null && _activeSegCardModel != null)
            {
                _activeSegCardClockText.Text = string.Format("{0} / {1}分",
                    TimeFormatterUtil.FormatClock(_engine.CurrentSegmentElapsed),
                    _activeSegCardModel.PlannedMinutes);
                _activeSegCardClockText.Foreground = _engine.CurrentSegmentElapsed > _activeSegCardModel.PlannedSeconds
                    ? ThemeManager.Brush(ThemeManager.AccentRed)
                    : ThemeManager.Brush(ThemeManager.AccentBlue);
            }
        }

        private void RebuildSidebarPresets()
        {
            _presetListPanel.Children.Clear();
            bool isLocked = _engine.RunState != TimerRunState.Idle;
            var filtered = _store.Presets.Where(p => p.Mode == _engine.SelectedMode).ToList();

            for (int i = 0; i < filtered.Count; i++)
            {
                PracticePreset preset = filtered[i];
                bool isSelected = _engine.ActivePreset != null && _engine.ActivePreset.Id == preset.Id;

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var dot = new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = ThemeManager.Brush(preset.Category.GetColor()),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                Grid.SetColumn(dot, 0);
                rowGrid.Children.Add(dot);

                var nameTxt = new TextBlock
                {
                    Text = preset.Name,
                    FontSize = 12.5,
                    FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = isSelected ? ThemeManager.Brush(ThemeManager.TextPrimary) : ThemeManager.Brush(ThemeManager.TextPrimary, 0.82),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(nameTxt, 1);
                rowGrid.Children.Add(nameTxt);

                string badgeStr = preset.Mode == PracticeMode.ModuleDrill
                    ? (preset.QuestionCount > 0 ? string.Format("{0}题", preset.QuestionCount) : "秒表")
                    : string.Format("{0}分", preset.DurationMinutes);

                var rightHost = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
                var badgeTxt = new TextBlock
                {
                    Text = badgeStr,
                    FontSize = 11,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(badgeTxt, FontNumeralAlignment.Tabular);

                var editBtn = new FlatButton(
                    Icons.Filled(Icons.Ellipsis, 12, ThemeManager.Brush(ThemeManager.TextSecondary)),
                    5, Brushes.Transparent, ThemeManager.Brush(ThemeManager.SelectedSurface))
                {
                    Width = 22,
                    Height = 20,
                    ToolTip = "编辑预设",
                    Visibility = Visibility.Collapsed
                };
                editBtn.Clicked += delegate
                {
                    var dlg = new PresetEditorDialog(_ownerWindow, preset.Mode, preset, _store, delegate(PracticePreset updated)
                    {
                        _store.SavePreset(updated);
                        if (_engine.RunState == TimerRunState.Idle && _engine.ActivePreset.Id == updated.Id)
                        {
                            _engine.ApplyPreset(updated);
                        }
                    });
                    dlg.ShowDialog();
                };

                rightHost.Children.Add(badgeTxt);
                rightHost.Children.Add(editBtn);
                Grid.SetColumn(rightHost, 2);
                rowGrid.Children.Add(rightHost);

                var rowBorder = new Border
                {
                    Child = rowGrid,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 1, 0, 1),
                    Background = isSelected ? ThemeManager.Brush(ThemeManager.SelectedSurface) : Brushes.Transparent,
                    Opacity = (isLocked && !isSelected) ? 0.45 : 1.0,
                    Cursor = isLocked ? Cursors.Arrow : Cursors.Hand
                };

                rowBorder.MouseEnter += delegate
                {
                    if (!isSelected && !isLocked)
                        rowBorder.Background = ThemeManager.Brush(ThemeManager.HoverSurface);
                    if (!isLocked)
                    {
                        badgeTxt.Visibility = Visibility.Collapsed;
                        editBtn.Visibility = Visibility.Visible;
                    }
                };
                rowBorder.MouseLeave += delegate
                {
                    rowBorder.Background = isSelected ? ThemeManager.Brush(ThemeManager.SelectedSurface) : Brushes.Transparent;
                    badgeTxt.Visibility = Visibility.Visible;
                    editBtn.Visibility = Visibility.Collapsed;
                };
                rowBorder.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    if (!isLocked)
                    {
                        _engine.ApplyPreset(preset);
                        e.Handled = true;
                    }
                };

                _presetListPanel.Children.Add(rowBorder);
            }
        }

        private void RebuildSegmentsStrip()
        {
            _segmentsRow.Children.Clear();
            _activeSegCardClockText = null;
            _activeSegCardModel = null;

            var segs = _engine.ActiveSegments;
            for (int i = 0; i < segs.Count; i++)
            {
                var seg = segs[i];
                var recorded = _engine.Splits.FirstOrDefault(s => s.Label == seg.Name);
                bool isDone = recorded != null;
                bool isCurrent = _engine.RunState != TimerRunState.Idle && i == _engine.CurrentSegmentIndex && !isDone;

                var cardStack = new StackPanel();

                var topLine = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
                if (isDone)
                {
                    var chk = Icons.Stroked(Icons.CheckCircle, 11, ThemeManager.Brush(ThemeManager.AccentGreen), 2.0);
                    chk.Margin = new Thickness(0, 0, 5, 0);
                    topLine.Children.Add(chk);
                }
                else if (isCurrent)
                {
                    topLine.Children.Add(new Ellipse
                    {
                        Width = 6,
                        Height = 6,
                        Fill = ThemeManager.Brush(ThemeManager.AccentBlue),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 5, 0)
                    });
                }

                topLine.Children.Add(new TextBlock
                {
                    Text = seg.Name,
                    FontSize = 12,
                    FontWeight = isCurrent ? FontWeights.SemiBold : FontWeights.Medium,
                    Foreground = isCurrent ? ThemeManager.Brush(ThemeManager.TextPrimary) : ThemeManager.Brush(ThemeManager.TextSecondary)
                });
                cardStack.Children.Add(topLine);

                if (isDone)
                {
                    var botRow = new StackPanel { Orientation = Orientation.Horizontal };
                    var durTb = new TextBlock
                    {
                        Text = TimeFormatterUtil.FormatClock(recorded.ActualSeconds),
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                    };
                    Typography.SetNumeralAlignment(durTb, FontNumeralAlignment.Tabular);
                    botRow.Children.Add(durTb);

                    if (recorded.DeltaSeconds.HasValue)
                    {
                        double d = recorded.DeltaSeconds.Value;
                        botRow.Children.Add(new TextBlock
                        {
                            Text = TimeFormatterUtil.FormatDelta(d),
                            FontSize = 10,
                            Foreground = ThemeManager.Brush(d > 30 ? ThemeManager.AccentRed : ThemeManager.AccentGreen),
                            Margin = new Thickness(5, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    }
                    cardStack.Children.Add(botRow);
                }
                else if (isCurrent)
                {
                    var curTb = new TextBlock
                    {
                        Text = string.Format("{0} / {1}分", TimeFormatterUtil.FormatClock(_engine.CurrentSegmentElapsed), seg.PlannedMinutes),
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = _engine.CurrentSegmentElapsed > seg.PlannedSeconds
                            ? ThemeManager.Brush(ThemeManager.AccentRed)
                            : ThemeManager.Brush(ThemeManager.AccentBlue)
                    };
                    Typography.SetNumeralAlignment(curTb, FontNumeralAlignment.Tabular);
                    _activeSegCardClockText = curTb;
                    _activeSegCardModel = seg;
                    cardStack.Children.Add(curTb);
                }
                else
                {
                    cardStack.Children.Add(new TextBlock
                    {
                        Text = string.Format("计划 {0}分", seg.PlannedMinutes),
                        FontSize = 11,
                        Foreground = ThemeManager.Brush(ThemeManager.TextTertiary)
                    });
                }

                var card = new Border
                {
                    Child = cardStack,
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(4, 2, 4, 2),
                    CornerRadius = new CornerRadius(10),
                    Background = isCurrent ? ThemeManager.Brush(ThemeManager.AccentBlue, 0.09) : ThemeManager.Brush(ThemeManager.SubtleSurface),
                    BorderBrush = isCurrent ? ThemeManager.Brush(ThemeManager.AccentBlue, 0.35) : Brushes.Transparent,
                    BorderThickness = new Thickness(1)
                };
                _segmentsRow.Children.Add(card);
            }
        }

        private void RebuildLapsList()
        {
            _lapsListPanel.Children.Clear();
            string fastestId = _engine.FastestSplitId;
            string slowestId = _engine.SlowestSplitId;

            for (int i = _engine.Splits.Count - 1; i >= 0; i--)
            {
                var split = _engine.Splits[i];
                bool isFastest = split.Id == fastestId;
                bool isSlowest = split.Id == slowestId;

                var row = new Grid { Margin = new Thickness(14, 7, 14, 7) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });

                var lblStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                lblStack.Children.Add(new TextBlock
                {
                    Text = split.Label,
                    FontSize = 12,
                    FontWeight = FontWeights.Medium,
                    Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                });
                if (isFastest)
                {
                    lblStack.Children.Add(new TextBlock
                    {
                        Text = "最快",
                        FontSize = 10,
                        Foreground = ThemeManager.Brush(ThemeManager.AccentGreen),
                        Margin = new Thickness(6, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                else if (isSlowest)
                {
                    lblStack.Children.Add(new TextBlock
                    {
                        Text = "最慢",
                        FontSize = 10,
                        Foreground = ThemeManager.Brush(ThemeManager.AccentRed),
                        Margin = new Thickness(6, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                Grid.SetColumn(lblStack, 0);
                row.Children.Add(lblStack);

                var lapTxt = new TextBlock
                {
                    Text = TimeFormatterUtil.FormatStopwatch(split.ActualSeconds),
                    FontFamily = ThemeManager.ClockFont,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isFastest
                        ? ThemeManager.Brush(ThemeManager.AccentGreen)
                        : (isSlowest ? ThemeManager.Brush(ThemeManager.AccentRed) : ThemeManager.Brush(ThemeManager.TextPrimary)),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                Typography.SetNumeralAlignment(lapTxt, FontNumeralAlignment.Tabular);
                Grid.SetColumn(lapTxt, 1);
                row.Children.Add(lapTxt);

                var cumTxt = new TextBlock
                {
                    Text = TimeFormatterUtil.FormatStopwatch(split.CumulativeSeconds),
                    FontFamily = ThemeManager.ClockFont,
                    FontSize = 12,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                Typography.SetNumeralAlignment(cumTxt, FontNumeralAlignment.Tabular);
                Grid.SetColumn(cumTxt, 2);
                row.Children.Add(cumTxt);

                _lapsListPanel.Children.Add(row);

                if (i > 0)
                {
                    var d = UiFactory.CreateDivider(false);
                    d.Margin = new Thickness(14, 0, 0, 0);
                    d.Opacity = 0.6;
                    _lapsListPanel.Children.Add(d);
                }
            }
        }

        private string BuildConfigSummaryText()
        {
            if (_engine.SelectedMode == PracticeMode.ModuleDrill)
            {
                string sub = _engine.SelectedSubModule;
                return _engine.TargetQuestions > 0
                    ? string.Format("秒表 · {0} · {1} 题", sub, _engine.TargetQuestions)
                    : string.Format("秒表 · {0}", sub);
            }
            var parts = new List<string> { _engine.Direction.ToDisplayName() };
            if (_engine.Direction == TimerCountDirection.Countdown)
                parts.Add(string.Format("{0} 分钟", _engine.TargetMinutes));
            if (_engine.TargetQuestions > 0)
                parts.Add(string.Format("{0} 题", _engine.TargetQuestions));
            return string.Join(" · ", parts.ToArray());
        }

        private static TextBlock MakeLapHeader(string text, HorizontalAlignment align)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                HorizontalAlignment = align
            };
        }
    }
}
