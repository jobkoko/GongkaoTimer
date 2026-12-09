using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GongkaoTimer.Controls;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Views
{
    public class PresetEditorDialog : Window
    {
        private readonly PracticeMode _mode;
        private readonly PracticePreset _existing;
        private readonly PersistenceManager _store;
        private readonly Action<PracticePreset> _onSave;

        private readonly TextBox _nameBox;
        private readonly TextBox _subtitleBox;
        private readonly ComboBox _categoryBox;
        private readonly NumericStepper _durationStepper;
        private readonly NumericStepper _questionStepper;
        private readonly SegmentedSwitch _directionSwitch;

        private readonly List<ExamSegment> _segments;
        private readonly StackPanel _segmentsListPanel;
        private readonly TextBlock _segSumText;

        private int _durationMinutes;
        private int _questionCount;
        private TimerCountDirection _defaultDirection;

        public PresetEditorDialog(Window owner, PracticeMode initialMode, PracticePreset existingPreset, PersistenceManager store, Action<PracticePreset> onSave)
        {
            Owner = owner;
            _existing = existingPreset;
            _store = store;
            _onSave = onSave;
            _mode = existingPreset != null ? existingPreset.Mode : initialMode;

            string initName;
            string initSub;
            ModuleCategory initCat;

            if (existingPreset != null)
            {
                initName = existingPreset.Name;
                initSub = existingPreset.Subtitle;
                initCat = existingPreset.Category;
                _durationMinutes = existingPreset.DurationMinutes;
                _questionCount = existingPreset.QuestionCount;
                _defaultDirection = existingPreset.DefaultDirection;
                _segments = existingPreset.Segments.Select(s => s.Clone()).ToList();
            }
            else
            {
                initName = _mode == PracticeMode.ExamPaper ? "自定义套卷" : "自定义专项";
                initSub = "";
                initCat = _mode == PracticeMode.ExamPaper ? ModuleCategory.XingcePaper : ModuleCategory.Custom;
                _durationMinutes = _mode == PracticeMode.ExamPaper ? 120 : 20;
                _questionCount = _mode == PracticeMode.ExamPaper ? 120 : 20;
                _defaultDirection = _mode == PracticeMode.ModuleDrill ? TimerCountDirection.Stopwatch : TimerCountDirection.Countdown;
                _segments = _mode == PracticeMode.ExamPaper
                    ? new List<ExamSegment>
                    {
                        new ExamSegment("言语理解", 30, 30),
                        new ExamSegment("判断推理", 35, 35),
                        new ExamSegment("资料分析", 25, 20),
                        new ExamSegment("数量与常识", 25, 35),
                        new ExamSegment("涂卡检查", 5, 0)
                    }
                    : new List<ExamSegment>();
            }

            Title = existingPreset == null ? "新建练习预设" : "编辑练习预设";
            Width = 540;
            Height = _mode == PracticeMode.ExamPaper ? 560 : 370;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = ThemeManager.Brush(ThemeManager.WindowBg);
            FontFamily = ThemeManager.UiFont;

            SourceInitialized += delegate { ThemeManager.ApplyWin11WindowEffects(this); };

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header
            var header = new Grid { Margin = new Thickness(18, 16, 18, 14) };
            header.Children.Add(new TextBlock
            {
                Text = existingPreset == null ? "新建练习预设" : "编辑练习预设",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });

            if (existingPreset != null && !existingPreset.IsBuiltIn)
            {
                var delRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var trashIcon = Icons.Stroked(Icons.Trash, 12, ThemeManager.Brush(ThemeManager.AccentRed), 1.6);
                trashIcon.Margin = new Thickness(0, 0, 5, 0);
                delRow.Children.Add(trashIcon);
                delRow.Children.Add(new TextBlock
                {
                    Text = "删除预设",
                    FontSize = 12,
                    Foreground = ThemeManager.Brush(ThemeManager.AccentRed)
                });
                var delBtn = new FlatButton(delRow, 7, ThemeManager.Brush(ThemeManager.AccentRed, 0.10), ThemeManager.Brush(ThemeManager.AccentRed, 0.18))
                {
                    Padding = new Thickness(10, 5, 10, 5),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                delBtn.Clicked += delegate
                {
                    _store.DeletePreset(_existing);
                    DialogResult = false;
                    Close();
                };
                header.Children.Add(delBtn);
            }
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var div1 = UiFactory.CreateDivider(false);
            Grid.SetRow(div1, 1);
            root.Children.Add(div1);

            // Body ScrollViewer
            var bodyStack = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };

            // Row 1: Name + Category
            var row1 = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });

            var nameCol = new StackPanel();
            nameCol.Children.Add(MakeFieldLabel("预设名称"));
            _nameBox = UiFactory.CreateStyledTextBox(initName, "如：浙江省考行测A卷", false);
            nameCol.Children.Add(UiFactory.WrapWithPlaceholder(_nameBox, "如：浙江省考行测A卷"));
            Grid.SetColumn(nameCol, 0);
            row1.Children.Add(nameCol);

            var catCol = new StackPanel();
            catCol.Children.Add(MakeFieldLabel("分类标签"));
            _categoryBox = UiFactory.CreateStyledComboBox(140);
            int initCatIdx = 0;
            for (int i = 0; i < ModelExtensions.AllCategories.Length; i++)
            {
                _categoryBox.Items.Add(ModelExtensions.AllCategories[i].ToDisplayName());
                if (ModelExtensions.AllCategories[i] == initCat) initCatIdx = i;
            }
            _categoryBox.SelectedIndex = initCatIdx;
            catCol.Children.Add(_categoryBox);
            Grid.SetColumn(catCol, 2);
            row1.Children.Add(catCol);

            bodyStack.Children.Add(row1);

            // Row 2: Subtitle
            var subCol = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            subCol.Children.Add(MakeFieldLabel("简要说明（可选）"));
            _subtitleBox = UiFactory.CreateStyledTextBox(initSub, "如：120分钟 · 130题 · 侧重资料与判断", false);
            subCol.Children.Add(UiFactory.WrapWithPlaceholder(_subtitleBox, "如：120分钟 · 130题 · 侧重资料与判断"));
            bodyStack.Children.Add(subCol);

            // Row 3: Duration + Questions + Direction
            var row3 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };

            if (_mode == PracticeMode.ExamPaper)
            {
                var durCol = new StackPanel { Margin = new Thickness(0, 0, 20, 0) };
                durCol.Children.Add(MakeFieldLabel("默认时长（分钟）"));
                _durationStepper = new NumericStepper(_durationMinutes, 1, 300, 1, " 分钟");
                _durationStepper.ValueChanged += delegate(int val)
                {
                    _durationMinutes = val;
                    UpdateSegmentSumText();
                };
                durCol.Children.Add(_durationStepper);
                row3.Children.Add(durCol);
            }

            var qCol = new StackPanel { Margin = new Thickness(0, 0, 20, 0) };
            qCol.Children.Add(MakeFieldLabel("默认题量"));
            _questionStepper = new NumericStepper(_questionCount, 0, 200, 1, " 题");
            _questionStepper.ValueChanged += delegate(int val) { _questionCount = val; };
            qCol.Children.Add(_questionStepper);
            row3.Children.Add(qCol);

            var dirCol = new StackPanel();
            if (_mode == PracticeMode.ExamPaper)
            {
                dirCol.Children.Add(MakeFieldLabel("默认计时方式"));
                _directionSwitch = new SegmentedSwitch(new[] { "倒计时", "正计时" }, _defaultDirection == TimerCountDirection.Countdown ? 0 : 1)
                {
                    Width = 134
                };
                _directionSwitch.SelectionChanged += delegate(int idx)
                {
                    _defaultDirection = idx == 0 ? TimerCountDirection.Countdown : TimerCountDirection.Stopwatch;
                };
                dirCol.Children.Add(_directionSwitch);
            }
            else
            {
                dirCol.Children.Add(MakeFieldLabel("计时方式"));
                dirCol.Children.Add(new TextBlock
                {
                    Text = "秒表正计时",
                    FontSize = 13,
                    FontWeight = FontWeights.Medium,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }
            row3.Children.Add(dirCol);
            bodyStack.Children.Add(row3);

            // Row 4: Segments (ExamPaper only)
            if (_mode == PracticeMode.ExamPaper)
            {
                var segDiv = UiFactory.CreateDivider(false);
                segDiv.Margin = new Thickness(0, 2, 0, 12);
                bodyStack.Children.Add(segDiv);

                var segHeader = new Grid { Margin = new Thickness(0, 0, 0, 10) };
                var leftHeader = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                leftHeader.Children.Add(new TextBlock
                {
                    Text = "套卷分段节奏配置",
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                });
                _segSumText = new TextBlock
                {
                    FontSize = 11.5,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                leftHeader.Children.Add(_segSumText);
                segHeader.Children.Add(leftHeader);

                var addRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var plusIcon = Icons.Stroked(Icons.Plus, 11, ThemeManager.Brush(ThemeManager.AccentBlue), 2.0);
                plusIcon.Margin = new Thickness(0, 0, 4, 0);
                addRow.Children.Add(plusIcon);
                addRow.Children.Add(new TextBlock
                {
                    Text = "添加分段",
                    FontSize = 12,
                    FontWeight = FontWeights.Medium,
                    Foreground = ThemeManager.Brush(ThemeManager.AccentBlue)
                });
                var addBtn = new FlatButton(addRow, 7, ThemeManager.Brush(ThemeManager.AccentBlue, 0.10), ThemeManager.Brush(ThemeManager.AccentBlue, 0.18))
                {
                    Padding = new Thickness(10, 4, 10, 4),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                addBtn.Clicked += delegate
                {
                    _segments.Add(new ExamSegment("新模块", 15, 15));
                    RebuildSegmentsList();
                };
                segHeader.Children.Add(addBtn);
                bodyStack.Children.Add(segHeader);

                _segmentsListPanel = new StackPanel();
                bodyStack.Children.Add(_segmentsListPanel);
                RebuildSegmentsList();
            }

            var scroll = new ScrollViewer
            {
                Content = bodyStack,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            Grid.SetRow(scroll, 2);
            root.Children.Add(scroll);

            var div2 = UiFactory.CreateDivider(false);
            Grid.SetRow(div2, 3);
            root.Children.Add(div2);

            // Footer Buttons
            var footer = new Grid { Margin = new Thickness(18, 12, 18, 14) };
            var cancelBtn = new FlatButton(
                new TextBlock { Text = "取消", FontSize = 12.5, Foreground = ThemeManager.Brush(ThemeManager.TextPrimary) },
                8, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Padding = new Thickness(16, 7, 16, 7),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            cancelBtn.Clicked += delegate { DialogResult = false; Close(); };
            footer.Children.Add(cancelBtn);

            var saveBtn = new FlatButton(
                new TextBlock { Text = "保存预设", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White },
                8, ThemeManager.Brush(ThemeManager.AccentBlue), ThemeManager.Brush(ThemeManager.AccentBlue, 0.88))
            {
                Padding = new Thickness(18, 7, 18, 7),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            saveBtn.Clicked += SaveAndClose;
            footer.Children.Add(saveBtn);

            Grid.SetRow(footer, 4);
            root.Children.Add(footer);

            Content = root;

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    DialogResult = false;
                    Close();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    SaveAndClose();
                    e.Handled = true;
                }
            };
        }

        private void RebuildSegmentsList()
        {
            if (_segmentsListPanel == null) return;
            _segmentsListPanel.Children.Clear();

            for (int i = 0; i < _segments.Count; i++)
            {
                ExamSegment seg = _segments[i];
                var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var nameTb = UiFactory.CreateStyledTextBox(seg.Name, "模块名", false);
                nameTb.TextChanged += delegate { seg.Name = nameTb.Text; };
                Grid.SetColumn(nameTb, 0);
                row.Children.Add(nameTb);

                var minStep = new NumericStepper(seg.PlannedMinutes, 1, 180, 1, "分");
                minStep.ValueChanged += delegate(int v) { seg.PlannedMinutes = v; UpdateSegmentSumText(); };
                Grid.SetColumn(minStep, 2);
                row.Children.Add(minStep);

                var qStep = new NumericStepper(seg.QuestionCount, 0, 100, 1, "题");
                qStep.ValueChanged += delegate(int v) { seg.QuestionCount = v; };
                Grid.SetColumn(qStep, 4);
                row.Children.Add(qStep);

                var rmBtn = new FlatButton(
                    Icons.Stroked(Icons.MinusCircle, 16, ThemeManager.Brush(ThemeManager.AccentRed, 0.82), 1.6),
                    12, Brushes.Transparent, ThemeManager.Brush(ThemeManager.AccentRed, 0.12))
                {
                    Width = 24,
                    Height = 24,
                    ToolTip = "删除该分段"
                };
                rmBtn.Clicked += delegate
                {
                    _segments.Remove(seg);
                    RebuildSegmentsList();
                };
                Grid.SetColumn(rmBtn, 6);
                row.Children.Add(rmBtn);

                _segmentsListPanel.Children.Add(row);
            }

            UpdateSegmentSumText();
        }

        private void UpdateSegmentSumText()
        {
            if (_segSumText == null) return;
            int segSum = _segments.Sum(s => s.PlannedMinutes);
            _segSumText.Text = string.Format("（分段合计 {0} 分钟）", segSum);
            _segSumText.Foreground = segSum == _durationMinutes
                ? ThemeManager.Brush(ThemeManager.TextSecondary)
                : ThemeManager.Brush(ThemeManager.AccentOrange);
        }

        private void SaveAndClose()
        {
            string trimmedName = (_nameBox.Text ?? "").Trim();
            string trimmedSub = (_subtitleBox.Text ?? "").Trim();
            string autoSub = string.IsNullOrEmpty(trimmedSub)
                ? string.Format("{0} 分钟 · {1} 题", _durationMinutes, _questionCount)
                : trimmedSub;

            int catIdx = _categoryBox.SelectedIndex;
            ModuleCategory cat = (catIdx >= 0 && catIdx < ModelExtensions.AllCategories.Length)
                ? ModelExtensions.AllCategories[catIdx]
                : ModuleCategory.Custom;

            var saved = new PracticePreset
            {
                Id = _existing != null ? _existing.Id : Guid.NewGuid().ToString().ToUpperInvariant(),
                Name = string.IsNullOrEmpty(trimmedName) ? "自定义练习" : trimmedName,
                Subtitle = autoSub,
                Mode = _mode,
                Category = cat,
                DurationMinutes = _durationMinutes,
                QuestionCount = _questionCount,
                DefaultDirection = _mode == PracticeMode.ModuleDrill ? TimerCountDirection.Stopwatch : _defaultDirection,
                Segments = _mode == PracticeMode.ExamPaper ? _segments : new List<ExamSegment>(),
                IsBuiltIn = _existing != null && _existing.IsBuiltIn
            };

            if (_onSave != null) _onSave(saved);
            DialogResult = true;
            Close();
        }

        private static TextBlock MakeFieldLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                Margin = new Thickness(0, 0, 0, 5)
            };
        }
    }
}
