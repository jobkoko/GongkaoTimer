using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using GongkaoTimer.Controls;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Views
{
    public class HistoryStatsView : Grid
    {
        private readonly Window _ownerWindow;
        private readonly PersistenceManager _store;

        private PracticeMode? _modeFilter;
        private ModuleCategory? _categoryFilter;
        private string _subModuleFilter;
        private string _searchText = "";
        private readonly HashSet<string> _expandedRecordIds = new HashSet<string>();
        private readonly HashSet<ModuleCategory> _collapsedCategories = new HashSet<ModuleCategory>();

        // UI References
        private readonly TextBlock _kpiToday;
        private readonly TextBlock _kpiTotalTime;
        private readonly TextBlock _kpiCount;
        private readonly TextBlock _kpiAccuracy;

        private readonly StackPanel _accuracyBoardList;
        private readonly WeeklyBarChart _weeklyChart;

        private readonly TextBlock _recordsHeaderTitle;
        private readonly ComboBox _modeCombo;
        private readonly ComboBox _categoryCombo;
        private readonly ComboBox _subModuleCombo;
        private readonly TextBox _searchBox;
        private readonly FlatButton _exportBtn;
        private readonly Border _recordsCard;
        private readonly StackPanel _recordsListPanel;

        private readonly Border _exportToast;
        private readonly DispatcherTimer _toastTimer;

        private bool _updatingFilters;
        private List<string> _availableSubFilters = new List<string>();

        private class SubModuleStat
        {
            public string Name;
            public int Count;
            public double TotalMinutes;
            public int CorrectCount;
            public int AnsweredTotalCount;
            public double? AvgAccuracy;
            public double? AvgPerQuestion;
        }

        private class ModuleSummary
        {
            public ModuleCategory Category;
            public int Count;
            public double TotalMinutes;
            public int CorrectCount;
            public int AnsweredTotalCount;
            public double? AvgAccuracy;
            public double? AvgPerQuestion;
            public List<SubModuleStat> SubModules;
        }

        public HistoryStatsView(Window ownerWindow, PersistenceManager store)
        {
            _ownerWindow = ownerWindow;
            _store = store;

            var contentStack = new StackPanel
            {
                MaxWidth = 1040,
                Margin = new Thickness(24)
            };

            // ========== 1. Flat 4-KPI Summary Strip ==========
            var kpiGrid = new Grid();
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var c0 = MakeStatCell("今日刷题", out _kpiToday); Grid.SetColumn(c0, 0); kpiGrid.Children.Add(c0);
            var d1 = UiFactory.CreateDivider(true); d1.Height = 30; Grid.SetColumn(d1, 1); kpiGrid.Children.Add(d1);
            var c1 = MakeStatCell("累计时长", out _kpiTotalTime); Grid.SetColumn(c1, 2); kpiGrid.Children.Add(c1);
            var d2 = UiFactory.CreateDivider(true); d2.Height = 30; Grid.SetColumn(d2, 3); kpiGrid.Children.Add(d2);
            var c2 = MakeStatCell("累计练习", out _kpiCount); Grid.SetColumn(c2, 4); kpiGrid.Children.Add(c2);
            var d3 = UiFactory.CreateDivider(true); d3.Height = 30; Grid.SetColumn(d3, 5); kpiGrid.Children.Add(d3);
            var c3 = MakeStatCell("综合正确率", out _kpiAccuracy); Grid.SetColumn(c3, 6); kpiGrid.Children.Add(c3);

            contentStack.Children.Add(new Border
            {
                Child = kpiGrid,
                Padding = new Thickness(0, 14, 0, 14),
                Margin = new Thickness(0, 0, 0, 18),
                CornerRadius = new CornerRadius(12),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
            });

            // ========== 2. Hierarchical Module & Sub-Module Accuracy Board ==========
            var accBoardStack = new StackPanel();
            var accHeader = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            accHeader.Children.Add(new TextBlock
            {
                Text = "大模块与子模块正确率",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
            });

            var legendRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            legendRow.Children.Add(MakeLegendDot(ThemeManager.AccentGreen, "≥75%"));
            legendRow.Children.Add(MakeLegendDot(ThemeManager.AccentOrange, "60%-74%"));
            legendRow.Children.Add(MakeLegendDot(ThemeManager.AccentRed, "<60%"));
            accHeader.Children.Add(legendRow);
            accBoardStack.Children.Add(accHeader);

            _accuracyBoardList = new StackPanel();
            accBoardStack.Children.Add(_accuracyBoardList);

            contentStack.Children.Add(new Border
            {
                Child = accBoardStack,
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 18),
                CornerRadius = new CornerRadius(12),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
            });

            // ========== 3. 7-Day Trend Bar Chart ==========
            var chartCardStack = new StackPanel();
            chartCardStack.Children.Add(new TextBlock
            {
                Text = "近 7 天刷题时长（分钟）",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                Margin = new Thickness(0, 0, 0, 6)
            });
            _weeklyChart = new WeeklyBarChart();
            chartCardStack.Children.Add(_weeklyChart);

            contentStack.Children.Add(new Border
            {
                Child = chartCardStack,
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 18),
                CornerRadius = new CornerRadius(12),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
            });

            // ========== 4. Records Section ==========
            var recSection = new StackPanel();

            var filterBar = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            filterBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            filterBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _recordsHeaderTitle = new TextBlock
            {
                Text = "历史记录（0）",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_recordsHeaderTitle, 0);
            filterBar.Children.Add(_recordsHeaderTitle);

            var controlsWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _modeCombo = UiFactory.CreateStyledComboBox(94);
            _modeCombo.Margin = new Thickness(0, 0, 7, 0);
            _modeCombo.Items.Add("全部模式");
            for (int i = 0; i < ModelExtensions.AllPracticeModes.Length; i++)
                _modeCombo.Items.Add(ModelExtensions.AllPracticeModes[i].ToDisplayName());
            _modeCombo.SelectedIndex = 0;
            _modeCombo.SelectionChanged += delegate
            {
                if (_updatingFilters) return;
                _modeFilter = _modeCombo.SelectedIndex <= 0 ? (PracticeMode?)null : ModelExtensions.AllPracticeModes[_modeCombo.SelectedIndex - 1];
                RebuildRecordsList();
            };
            controlsWrap.Children.Add(_modeCombo);

            _categoryCombo = UiFactory.CreateStyledComboBox(108);
            _categoryCombo.Margin = new Thickness(0, 0, 7, 0);
            _categoryCombo.Items.Add("全部大模块");
            for (int i = 0; i < ModelExtensions.AllCategories.Length; i++)
                _categoryCombo.Items.Add(ModelExtensions.AllCategories[i].ToDisplayName());
            _categoryCombo.SelectedIndex = 0;
            _categoryCombo.SelectionChanged += delegate
            {
                if (_updatingFilters) return;
                _categoryFilter = _categoryCombo.SelectedIndex <= 0 ? (ModuleCategory?)null : ModelExtensions.AllCategories[_categoryCombo.SelectedIndex - 1];
                _subModuleFilter = null;
                RefreshSubModuleFilterCombo();
                RebuildRecordsList();
            };
            controlsWrap.Children.Add(_categoryCombo);

            _subModuleCombo = UiFactory.CreateStyledComboBox(108);
            _subModuleCombo.Margin = new Thickness(0, 0, 7, 0);
            _subModuleCombo.Visibility = Visibility.Collapsed;
            _subModuleCombo.SelectionChanged += delegate
            {
                if (_updatingFilters) return;
                int idx = _subModuleCombo.SelectedIndex;
                _subModuleFilter = (idx <= 0 || idx - 1 >= _availableSubFilters.Count) ? null : _availableSubFilters[idx - 1];
                RebuildRecordsList();
            };
            controlsWrap.Children.Add(_subModuleCombo);

            _searchBox = UiFactory.CreateStyledTextBox("", "搜索…", false);
            _searchBox.Width = 132;
            _searchBox.Height = 28;
            _searchBox.TextChanged += delegate
            {
                _searchText = _searchBox.Text ?? "";
                RebuildRecordsList();
            };
            var searchWrap = UiFactory.WrapWithPlaceholder(_searchBox, "搜索…");
            searchWrap.Margin = new Thickness(0, 0, 7, 0);
            controlsWrap.Children.Add(searchWrap);

            _exportBtn = new FlatButton(
                new TextBlock { Text = "导出 CSV", FontSize = 12, Foreground = ThemeManager.Brush(ThemeManager.TextPrimary) },
                7, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Padding = new Thickness(11, 5, 11, 5),
                Height = 28
            };
            _exportBtn.Clicked += delegate
            {
                if (_store.ExportRecordsToCSV())
                {
                    ShowExportToast();
                }
            };
            controlsWrap.Children.Add(_exportBtn);

            Grid.SetColumn(controlsWrap, 1);
            filterBar.Children.Add(controlsWrap);
            recSection.Children.Add(filterBar);

            _recordsListPanel = new StackPanel();
            _recordsCard = new Border
            {
                Child = _recordsListPanel,
                CornerRadius = new CornerRadius(12),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
            };
            recSection.Children.Add(_recordsCard);
            contentStack.Children.Add(recSection);

            var mainScroll = new ScrollViewer
            {
                Content = contentStack,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            Children.Add(mainScroll);

            // Export Success Toast Overlay (Bottom Right)
            var toastRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var toastIcon = Icons.Stroked(Icons.CheckCircle, 14, ThemeManager.Brush(ThemeManager.AccentGreen), 2.0);
            toastIcon.Margin = new Thickness(0, 0, 6, 0);
            toastRow.Children.Add(toastIcon);
            toastRow.Children.Add(new TextBlock
            {
                Text = "已导出 CSV",
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
            });

            _exportToast = new Border
            {
                Child = toastRow,
                Padding = new Thickness(14, 8, 14, 8),
                CornerRadius = new CornerRadius(18),
                Background = ThemeManager.Brush(ThemeManager.CardBg),
                BorderBrush = ThemeManager.Brush(ThemeManager.BorderSubtle),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(20),
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    Opacity = 0.16,
                    BlurRadius = 10,
                    ShadowDepth = 3,
                    Direction = 270
                }
            };
            Children.Add(_exportToast);

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                _exportToast.Visibility = Visibility.Collapsed;
            };

            _store.RecordsChanged += RefreshAll;
            RefreshAll();
        }

        private void ShowExportToast()
        {
            _exportToast.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        public void RefreshAll()
        {
            // 1. KPI Strip
            DateTime today = DateTime.Today;
            double todaySec = _store.Records.Where(r => r.Date.Date == today).Sum(r => r.ActualDurationSeconds);
            double totalSec = _store.Records.Sum(r => r.ActualDurationSeconds);

            int sumCorrect = 0;
            int sumTotal = 0;
            for (int i = 0; i < _store.Records.Count; i++)
            {
                var r = _store.Records[i];
                if (r.CorrectQuestions.HasValue && r.TotalQuestions > 0)
                {
                    sumCorrect += r.CorrectQuestions.Value;
                    sumTotal += r.TotalQuestions;
                }
            }

            _kpiToday.Text = todaySec > 0 ? TimeFormatterUtil.FormatHumanDuration(todaySec) : "0 分钟";
            _kpiTotalTime.Text = totalSec > 0 ? TimeFormatterUtil.FormatHumanDuration(totalSec) : "0 分钟";
            _kpiCount.Text = string.Format("{0} 次", _store.Records.Count);
            _kpiAccuracy.Text = sumTotal > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", ((double)sumCorrect / sumTotal) * 100.0)
                : "--";

            // 2. Accuracy Board
            RebuildAccuracyBoard();

            // 3. Weekly Chart
            var points = new List<DayBarPoint>();
            for (int offset = 6; offset >= 0; offset--)
            {
                DateTime day = today.AddDays(-offset);
                double sec = _store.Records.Where(r => r.Date.Date == day).Sum(r => r.ActualDurationSeconds);
                points.Add(new DayBarPoint
                {
                    DayLabel = string.Format("{0}/{1}", day.Month, day.Day),
                    Minutes = sec / 60.0
                });
            }
            _weeklyChart.SetData(points);

            // 4. Filters & Records
            RefreshSubModuleFilterCombo();
            _exportBtn.IsButtonDisabled = _store.Records.Count == 0;
            RebuildRecordsList();
        }

        private void RefreshSubModuleFilterCombo()
        {
            _updatingFilters = true;
            _subModuleCombo.Items.Clear();
            _availableSubFilters.Clear();

            if (!_categoryFilter.HasValue)
            {
                _subModuleCombo.Visibility = Visibility.Collapsed;
                _updatingFilters = false;
                return;
            }

            ModuleCategory cat = _categoryFilter.Value;
            var existing = new HashSet<string>(
                _store.Records
                    .Where(r => r.Category == cat && r.EffectiveSubModule != null)
                    .Select(r => r.EffectiveSubModule));

            var ordered = cat.SubModules().Where(s => existing.Contains(s)).ToList();
            foreach (var item in existing)
            {
                if (!ordered.Contains(item)) ordered.Add(item);
            }

            if (ordered.Count == 0)
            {
                _subModuleCombo.Visibility = Visibility.Collapsed;
                _updatingFilters = false;
                return;
            }

            _availableSubFilters = ordered;
            _subModuleCombo.Items.Add("全部子模块");
            int sel = 0;
            for (int i = 0; i < ordered.Count; i++)
            {
                _subModuleCombo.Items.Add(ordered[i]);
                if (ordered[i] == _subModuleFilter) sel = i + 1;
            }
            _subModuleCombo.SelectedIndex = sel;
            _subModuleCombo.Visibility = Visibility.Visible;
            _updatingFilters = false;
        }

        private List<ModuleSummary> BuildModuleSummaries()
        {
            var result = new List<ModuleSummary>();
            var grouped = _store.Records.GroupBy(r => r.Category);

            foreach (var g in grouped)
            {
                var list = g.ToList();
                if (list.Count == 0) continue;

                double totalSec = list.Sum(r => r.ActualDurationSeconds);
                int totalQ = list.Sum(r => r.TotalQuestions);
                int sumC = 0, sumT = 0;
                foreach (var r in list)
                {
                    if (r.CorrectQuestions.HasValue && r.TotalQuestions > 0)
                    {
                        sumC += r.CorrectQuestions.Value;
                        sumT += r.TotalQuestions;
                    }
                }

                var subGroups = list.GroupBy(r => r.EffectiveSubModule ?? "未分类").ToList();
                var subStats = new List<SubModuleStat>();
                foreach (var sg in subGroups)
                {
                    if (sg.Key == "未分类" && subGroups.Count == 1) continue;
                    var sList = sg.ToList();
                    double sSec = sList.Sum(r => r.ActualDurationSeconds);
                    int sQ = sList.Sum(r => r.TotalQuestions);
                    int sC = 0, sT = 0;
                    foreach (var r in sList)
                    {
                        if (r.CorrectQuestions.HasValue && r.TotalQuestions > 0)
                        {
                            sC += r.CorrectQuestions.Value;
                            sT += r.TotalQuestions;
                        }
                    }
                    subStats.Add(new SubModuleStat
                    {
                        Name = sg.Key,
                        Count = sList.Count,
                        TotalMinutes = sSec / 60.0,
                        CorrectCount = sC,
                        AnsweredTotalCount = sT,
                        AvgAccuracy = sT > 0 ? (double?)((double)sC / sT) : null,
                        AvgPerQuestion = sQ > 0 ? (double?)(sSec / sQ) : null
                    });
                }

                subStats.Sort(delegate(SubModuleStat a, SubModuleStat b)
                {
                    if (a.AnsweredTotalCount != b.AnsweredTotalCount)
                        return b.AnsweredTotalCount.CompareTo(a.AnsweredTotalCount);
                    return b.TotalMinutes.CompareTo(a.TotalMinutes);
                });

                result.Add(new ModuleSummary
                {
                    Category = g.Key,
                    Count = list.Count,
                    TotalMinutes = totalSec / 60.0,
                    CorrectCount = sumC,
                    AnsweredTotalCount = sumT,
                    AvgAccuracy = sumT > 0 ? (double?)((double)sumC / sumT) : null,
                    AvgPerQuestion = totalQ > 0 ? (double?)(totalSec / totalQ) : null,
                    SubModules = subStats
                });
            }

            result.Sort(delegate(ModuleSummary a, ModuleSummary b) { return b.TotalMinutes.CompareTo(a.TotalMinutes); });
            return result;
        }

        private void RebuildAccuracyBoard()
        {
            _accuracyBoardList.Children.Clear();
            var summaries = BuildModuleSummaries();

            if (summaries.Count == 0)
            {
                _accuracyBoardList.Children.Add(new TextBlock
                {
                    Text = "完成练习并填入答对题数后，这里会自动统计各大模块与子模块正确率",
                    FontSize = 12,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 26, 0, 26)
                });
                return;
            }

            for (int i = 0; i < summaries.Count; i++)
            {
                var item = summaries[i];
                bool hasSubs = item.SubModules.Count > 0;
                bool isCollapsed = _collapsedCategories.Contains(item.Category);

                var groupStack = new StackPanel();

                // Parent Big Module Row
                var parentRow = new Grid { Margin = new Thickness(12, 10, 12, 10) };
                parentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                parentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                parentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                parentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var leftBtnContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                leftBtnContent.Children.Add(new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = ThemeManager.Brush(item.Category.GetColor()),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                });
                leftBtnContent.Children.Add(new TextBlock
                {
                    Text = item.Category.ToDisplayName(),
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                    VerticalAlignment = VerticalAlignment.Center
                });
                leftBtnContent.Children.Add(new TextBlock
                {
                    Text = string.Format("×{0}", item.Count),
                    FontSize = 11,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(6, 0, 0, 0)
                });
                if (hasSubs)
                {
                    var chev = Icons.Stroked(isCollapsed ? Icons.ChevronRight : Icons.ChevronDown, 10, ThemeManager.Brush(ThemeManager.TextTertiary), 2.0);
                    chev.Margin = new Thickness(7, 1, 0, 0);
                    leftBtnContent.Children.Add(chev);
                }

                var toggleBtn = new FlatButton(leftBtnContent, 6, Brushes.Transparent, hasSubs ? ThemeManager.Brush(ThemeManager.HoverSurface) : Brushes.Transparent)
                {
                    Padding = new Thickness(4, 2, 6, 2),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                if (!hasSubs) toggleBtn.Cursor = System.Windows.Input.Cursors.Arrow;
                ModuleCategory capturedCat = item.Category;
                toggleBtn.Clicked += delegate
                {
                    if (!hasSubs) return;
                    if (_collapsedCategories.Contains(capturedCat))
                        _collapsedCategories.Remove(capturedCat);
                    else
                        _collapsedCategories.Add(capturedCat);
                    RebuildAccuracyBoard();
                };
                Grid.SetColumn(toggleBtn, 0);
                parentRow.Children.Add(toggleBtn);

                if (item.AvgPerQuestion.HasValue)
                {
                    var avgTb = new TextBlock
                    {
                        Text = TimeFormatterUtil.FormatPerQuestion(item.AvgPerQuestion.Value),
                        FontSize = 11.5,
                        Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                        Width = 78,
                        TextAlignment = TextAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(8, 0, 0, 0)
                    };
                    Typography.SetNumeralAlignment(avgTb, FontNumeralAlignment.Tabular);
                    Grid.SetColumn(avgTb, 1);
                    parentRow.Children.Add(avgTb);
                }

                var minTb = new TextBlock
                {
                    Text = string.Format("{0}分", (int)Math.Round(item.TotalMinutes)),
                    FontSize = 11.5,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                    Width = 48,
                    TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 10, 0)
                };
                Typography.SetNumeralAlignment(minTb, FontNumeralAlignment.Tabular);
                Grid.SetColumn(minTb, 2);
                parentRow.Children.Add(minTb);

                var accCell = MakeAccuracyBarCell(item.AvgAccuracy, item.CorrectCount, item.AnsweredTotalCount, true);
                Grid.SetColumn(accCell, 3);
                parentRow.Children.Add(accCell);

                groupStack.Children.Add(parentRow);

                // Child Sub-Modules
                if (hasSubs && !isCollapsed)
                {
                    var div = UiFactory.CreateDivider(false);
                    div.Margin = new Thickness(12, 0, 12, 0);
                    groupStack.Children.Add(div);

                    for (int sIdx = 0; sIdx < item.SubModules.Count; sIdx++)
                    {
                        var sub = item.SubModules[sIdx];
                        var subRow = new Grid { Margin = new Thickness(12, 7.5, 12, 7.5) };
                        subRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        subRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        subRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        subRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                        var subLeft = new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(16, 0, 0, 0)
                        };
                        subLeft.Children.Add(new Border
                        {
                            Width = 2,
                            Height = 14,
                            Background = ThemeManager.Brush(item.Category.GetColor(), 0.35),
                            Margin = new Thickness(0, 0, 7, 0)
                        });
                        subLeft.Children.Add(new TextBlock
                        {
                            Text = sub.Name,
                            FontSize = 12.5,
                            FontWeight = FontWeights.Medium,
                            Foreground = ThemeManager.Brush(ThemeManager.TextPrimary, 0.88),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        subLeft.Children.Add(new TextBlock
                        {
                            Text = string.Format("×{0}", sub.Count),
                            FontSize = 10.5,
                            Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(6, 0, 0, 0)
                        });
                        Grid.SetColumn(subLeft, 0);
                        subRow.Children.Add(subLeft);

                        if (sub.AvgPerQuestion.HasValue)
                        {
                            var sAvg = new TextBlock
                            {
                                Text = TimeFormatterUtil.FormatPerQuestion(sub.AvgPerQuestion.Value),
                                FontSize = 11,
                                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                                Width = 78,
                                TextAlignment = TextAlignment.Right,
                                VerticalAlignment = VerticalAlignment.Center,
                                Margin = new Thickness(8, 0, 0, 0)
                            };
                            Typography.SetNumeralAlignment(sAvg, FontNumeralAlignment.Tabular);
                            Grid.SetColumn(sAvg, 1);
                            subRow.Children.Add(sAvg);
                        }

                        var sMin = new TextBlock
                        {
                            Text = string.Format("{0}分", (int)Math.Round(sub.TotalMinutes)),
                            FontSize = 11,
                            Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                            Width = 48,
                            TextAlignment = TextAlignment.Right,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(8, 0, 10, 0)
                        };
                        Typography.SetNumeralAlignment(sMin, FontNumeralAlignment.Tabular);
                        Grid.SetColumn(sMin, 2);
                        subRow.Children.Add(sMin);

                        var sAcc = MakeAccuracyBarCell(sub.AvgAccuracy, sub.CorrectCount, sub.AnsweredTotalCount, false);
                        Grid.SetColumn(sAcc, 3);
                        subRow.Children.Add(sAcc);

                        groupStack.Children.Add(subRow);

                        if (sIdx < item.SubModules.Count - 1)
                        {
                            var sDiv = UiFactory.CreateDivider(false);
                            sDiv.Margin = new Thickness(36, 0, 12, 0);
                            sDiv.Opacity = 0.5;
                            groupStack.Children.Add(sDiv);
                        }
                    }
                }

                _accuracyBoardList.Children.Add(new Border
                {
                    Child = groupStack,
                    CornerRadius = new CornerRadius(10),
                    Background = ThemeManager.Brush(ThemeManager.CardBg, 0.72),
                    Margin = new Thickness(0, 0, 0, 8)
                });
            }
        }

        private List<StudyRecord> GetFilteredRecords()
        {
            string q = (_searchText ?? "").Trim().ToLowerInvariant();
            return _store.Records.Where(delegate(StudyRecord rec)
            {
                if (_modeFilter.HasValue && rec.Mode != _modeFilter.Value) return false;
                if (_categoryFilter.HasValue && rec.Category != _categoryFilter.Value) return false;
                if (!string.IsNullOrEmpty(_subModuleFilter) && rec.EffectiveSubModule != _subModuleFilter) return false;
                if (!string.IsNullOrEmpty(q))
                {
                    bool matchSub = rec.EffectiveSubModule != null && rec.EffectiveSubModule.ToLowerInvariant().Contains(q);
                    if (!(rec.Title ?? "").ToLowerInvariant().Contains(q)
                        && !(rec.Note ?? "").ToLowerInvariant().Contains(q)
                        && !rec.Category.ToDisplayName().ToLowerInvariant().Contains(q)
                        && !matchSub)
                        return false;
                }
                return true;
            }).ToList();
        }

        private void RebuildRecordsList()
        {
            var filtered = GetFilteredRecords();
            _recordsHeaderTitle.Text = string.Format("历史记录（{0}）", filtered.Count);
            _recordsListPanel.Children.Clear();

            if (filtered.Count == 0)
            {
                _recordsListPanel.Children.Add(new TextBlock
                {
                    Text = _store.Records.Count == 0 ? "暂无做题记录，开始第一次计时吧" : "没有符合筛选条件的记录",
                    FontSize = 12.5,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 44, 0, 44)
                });
                return;
            }

            for (int i = 0; i < filtered.Count; i++)
            {
                var rec = filtered[i];
                _recordsListPanel.Children.Add(BuildRecordRow(rec));
                if (i < filtered.Count - 1)
                {
                    var d = UiFactory.CreateDivider(false);
                    d.Margin = new Thickness(18, 0, 0, 0);
                    _recordsListPanel.Children.Add(d);
                }
            }
        }

        private UIElement BuildRecordRow(StudyRecord record)
        {
            bool isExpanded = _expandedRecordIds.Contains(record.Id);
            var rootStack = new StackPanel { Margin = new Thickness(14, 11, 14, 11) };

            var mainRow = new Grid();
            mainRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // dot
            mainRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // title + meta
            mainRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // accuracy
            mainRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // duration
            mainRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // buttons

            var dot = new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = ThemeManager.Brush(record.Category.GetColor()),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(dot, 0);
            mainRow.Children.Add(dot);

            // Title & Meta
            var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var titleLine = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleLine.Children.Add(new TextBlock
            {
                Text = record.Title,
                FontSize = 13.5,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });

            if (record.EffectiveSubModule != null)
            {
                titleLine.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(6, 1.5, 6, 1.5),
                    Margin = new Thickness(6, 0, 0, 0),
                    Background = ThemeManager.Brush(record.Category.GetColor(), 0.12),
                    Child = new TextBlock
                    {
                        Text = record.EffectiveSubModule,
                        FontSize = 10.5,
                        FontWeight = FontWeights.Medium,
                        Foreground = ThemeManager.Brush(record.Category.GetColor())
                    }
                });
            }

            if (record.IsOvertime)
            {
                titleLine.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(5, 1, 5, 1),
                    Margin = new Thickness(6, 0, 0, 0),
                    Background = ThemeManager.Brush(ThemeManager.AccentRed, 0.12),
                    Child = new TextBlock
                    {
                        Text = "超时",
                        FontSize = 10,
                        FontWeight = FontWeights.Medium,
                        Foreground = ThemeManager.Brush(ThemeManager.AccentRed)
                    }
                });
            }
            infoStack.Children.Add(titleLine);

            var metaParts = new List<string>
            {
                record.Date.ToString("MM-dd HH:mm"),
                record.Category.ShortName()
            };
            if (record.TotalQuestions > 0) metaParts.Add(string.Format("{0}题", record.TotalQuestions));
            if (record.AverageSecondsPerQuestion.HasValue) metaParts.Add(TimeFormatterUtil.FormatPerQuestion(record.AverageSecondsPerQuestion.Value));

            infoStack.Children.Add(new TextBlock
            {
                Text = string.Join("  ·  ", metaParts.ToArray()),
                FontSize = 11,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                Margin = new Thickness(0, 2, 0, 0)
            });

            Grid.SetColumn(infoStack, 1);
            mainRow.Children.Add(infoStack);

            // Accuracy
            if (record.Accuracy.HasValue && record.CorrectQuestions.HasValue)
            {
                double acc = record.Accuracy.Value;
                var accStack = new StackPanel
                {
                    MinWidth = 48,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 8, 0)
                };
                var accPct = new TextBlock
                {
                    Text = string.Format(CultureInfo.InvariantCulture, "{0:0}%", acc * 100.0),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Brush(AccuracyColor(acc)),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                Typography.SetNumeralAlignment(accPct, FontNumeralAlignment.Tabular);
                accStack.Children.Add(accPct);

                var accFrac = new TextBlock
                {
                    Text = string.Format("{0}/{1}", record.CorrectQuestions.Value, record.TotalQuestions),
                    FontSize = 10,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                Typography.SetNumeralAlignment(accFrac, FontNumeralAlignment.Tabular);
                accStack.Children.Add(accFrac);

                Grid.SetColumn(accStack, 2);
                mainRow.Children.Add(accStack);
            }

            // Duration
            var durText = new TextBlock
            {
                Text = TimeFormatterUtil.FormatClock(record.ActualDurationSeconds, record.ActualDurationSeconds >= 3600),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                MinWidth = 58,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 10, 0)
            };
            Typography.SetNumeralAlignment(durText, FontNumeralAlignment.Tabular);
            Grid.SetColumn(durText, 3);
            mainRow.Children.Add(durText);

            // Action Buttons (Expand, Edit, Delete)
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            if (record.Splits.Count > 0 || !string.IsNullOrEmpty(record.Note))
            {
                var expBtn = new FlatButton(
                    Icons.Stroked(isExpanded ? Icons.ChevronUp : Icons.ChevronDown, 10, ThemeManager.Brush(ThemeManager.TextSecondary), 2.0),
                    6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
                {
                    Width = 24,
                    Height = 24,
                    ToolTip = isExpanded ? "收起详情" : "展开详情"
                };
                expBtn.Clicked += delegate
                {
                    if (_expandedRecordIds.Contains(record.Id))
                        _expandedRecordIds.Remove(record.Id);
                    else
                        _expandedRecordIds.Add(record.Id);
                    RebuildRecordsList();
                };
                actions.Children.Add(expBtn);
            }

            var editBtn = new FlatButton(
                Icons.Stroked(Icons.Pencil, 12, ThemeManager.Brush(ThemeManager.TextSecondary), 1.6),
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.HoverSurface))
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(2, 0, 0, 0),
                ToolTip = "编辑记录（修改子模块、题数、答对数、时长或备注）"
            };
            editBtn.Clicked += delegate
            {
                var dlg = new EditRecordDialog(_ownerWindow, record, delegate(StudyRecord updated)
                {
                    _store.UpdateRecord(updated);
                });
                dlg.ShowDialog();
            };
            actions.Children.Add(editBtn);

            var delBtn = new FlatButton(
                Icons.Stroked(Icons.Trash, 12, ThemeManager.Brush(ThemeManager.TextTertiary), 1.6),
                6, Brushes.Transparent, ThemeManager.Brush(ThemeManager.AccentRed, 0.12))
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(2, 0, 0, 0),
                ToolTip = "删除"
            };
            delBtn.Clicked += delegate { _store.DeleteRecord(record); };
            actions.Children.Add(delBtn);

            Grid.SetColumn(actions, 4);
            mainRow.Children.Add(actions);

            rootStack.Children.Add(mainRow);

            // Expanded Details (Note + Splits Wrap Grid)
            if (isExpanded)
            {
                var detailStack = new StackPanel { Margin = new Thickness(19, 8, 0, 2) };

                if (!string.IsNullOrEmpty(record.Note))
                {
                    detailStack.Children.Add(new TextBlock
                    {
                        Text = record.Note,
                        FontSize = 12,
                        Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, record.Splits.Count > 0 ? 8 : 0)
                    });
                }

                if (record.Splits.Count > 0)
                {
                    var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
                    for (int s = 0; s < record.Splits.Count; s++)
                    {
                        var sp = record.Splits[s];
                        var spGrid = new Grid { MinWidth = 178 };
                        spGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        spGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        spGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                        var spName = new TextBlock
                        {
                            Text = sp.Label,
                            FontSize = 11.5,
                            Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            Margin = new Thickness(0, 0, 8, 0)
                        };
                        Grid.SetColumn(spName, 0);
                        spGrid.Children.Add(spName);

                        var spDur = new TextBlock
                        {
                            Text = TimeFormatterUtil.FormatClock(sp.ActualSeconds),
                            FontSize = 11.5,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                        };
                        Typography.SetNumeralAlignment(spDur, FontNumeralAlignment.Tabular);
                        Grid.SetColumn(spDur, 1);
                        spGrid.Children.Add(spDur);

                        if (sp.DeltaSeconds.HasValue)
                        {
                            double d = sp.DeltaSeconds.Value;
                            var spDel = new TextBlock
                            {
                                Text = TimeFormatterUtil.FormatDelta(d),
                                FontSize = 10,
                                Foreground = ThemeManager.Brush(d > 30 ? ThemeManager.AccentRed : ThemeManager.AccentGreen),
                                Margin = new Thickness(5, 1, 0, 0)
                            };
                            Grid.SetColumn(spDel, 2);
                            spGrid.Children.Add(spDel);
                        }

                        wrap.Children.Add(new Border
                        {
                            Child = spGrid,
                            Padding = new Thickness(8, 4, 8, 4),
                            Margin = new Thickness(0, 0, 6, 6),
                            CornerRadius = new CornerRadius(6),
                            Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong)
                        });
                    }
                    detailStack.Children.Add(wrap);
                }

                rootStack.Children.Add(detailStack);
            }

            return rootStack;
        }

        private static UIElement MakeAccuracyBarCell(double? accuracy, int correct, int total, bool isBold)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            if (accuracy.HasValue)
            {
                double acc = Math.Max(0.0, Math.Min(1.0, accuracy.Value));
                Color col = AccuracyColor(acc);

                var frac = new TextBlock
                {
                    Text = string.Format("{0}/{1}", correct, total),
                    FontSize = 11,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                    Width = 48,
                    TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                Typography.SetNumeralAlignment(frac, FontNumeralAlignment.Tabular);
                row.Children.Add(frac);

                var barTrack = new Grid { Width = 74, Height = 5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                barTrack.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(2.5),
                    Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong)
                });
                barTrack.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(2.5),
                    Background = ThemeManager.Brush(col),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Width = 74.0 * acc
                });
                row.Children.Add(barTrack);

                var pct = new TextBlock
                {
                    Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", acc * 100.0),
                    FontSize = isBold ? 13 : 12,
                    FontWeight = isBold ? FontWeights.Bold : FontWeights.SemiBold,
                    Foreground = ThemeManager.Brush(col),
                    Width = 48,
                    TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(pct, FontNumeralAlignment.Tabular);
                row.Children.Add(pct);
            }
            else
            {
                row.Children.Add(new TextBlock
                {
                    Text = "--",
                    FontSize = 12,
                    Foreground = ThemeManager.Brush(ThemeManager.TextTertiary),
                    Width = 186,
                    TextAlignment = TextAlignment.Right
                });
            }

            return row;
        }

        private static Color AccuracyColor(double acc)
        {
            if (acc >= 0.75) return ThemeManager.AccentGreen;
            if (acc >= 0.60) return ThemeManager.AccentOrange;
            return ThemeManager.AccentRed;
        }

        private static StackPanel MakeStatCell(string label, out TextBlock valueTb)
        {
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            valueTb = new TextBlock
            {
                Text = "--",
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Typography.SetNumeralAlignment(valueTb, FontNumeralAlignment.Tabular);
            stack.Children.Add(valueTb);

            stack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            });
            return stack;
        }

        private static StackPanel MakeLegendDot(Color color, string text)
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            s.Children.Add(new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = ThemeManager.Brush(color),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0)
            });
            s.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 10.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextTertiary)
            });
            return s;
        }
    }
}
