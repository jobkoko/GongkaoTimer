using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using GongkaoTimer.Controls;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Views
{
    public class EditRecordDialog : Window
    {
        private readonly StudyRecord _record;
        private readonly Action<StudyRecord> _onSave;

        private readonly TextBox _titleBox;
        private readonly ComboBox _categoryBox;
        private readonly ComboBox _subModuleBox;
        private readonly TextBox _totalBox;
        private readonly TextBox _correctBox;
        private readonly TextBox _minutesBox;
        private readonly TextBox _secondsBox;
        private readonly TextBox _noteBox;

        private readonly TextBlock _previewAcc;
        private readonly TextBlock _previewPerQ;
        private readonly TextBlock _previewDur;

        private List<string> _availableSubs = new List<string>();
        private bool _updatingSubs;

        public EditRecordDialog(Window owner, StudyRecord record, Action<StudyRecord> onSave)
        {
            Owner = owner;
            _record = record;
            _onSave = onSave;

            Title = "编辑练习记录";
            Width = 470;
            Height = 500;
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
            var hLeft = new StackPanel();
            hLeft.Children.Add(new TextBlock
            {
                Text = "编辑练习记录",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
            });
            hLeft.Children.Add(new TextBlock
            {
                Text = record.Date.ToString("yyyy-MM-dd HH:mm"),
                FontSize = 11.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                Margin = new Thickness(0, 2, 0, 0)
            });
            header.Children.Add(hLeft);

            var modePill = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong),
                Padding = new Thickness(9, 3, 9, 3),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = record.Mode.ToDisplayName(),
                    FontSize = 11,
                    FontWeight = FontWeights.Medium,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary)
                }
            };
            header.Children.Add(modePill);
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var div1 = UiFactory.CreateDivider(false);
            Grid.SetRow(div1, 1);
            root.Children.Add(div1);

            // Body
            var body = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };

            // Live Preview Strip
            var previewGrid = new Grid();
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var p1 = MakePreviewMetric("正确率", out _previewAcc);
            Grid.SetColumn(p1, 0);
            previewGrid.Children.Add(p1);

            var pd1 = UiFactory.CreateDivider(true); pd1.Height = 26;
            Grid.SetColumn(pd1, 1); previewGrid.Children.Add(pd1);

            var p2 = MakePreviewMetric("单题均时", out _previewPerQ);
            Grid.SetColumn(p2, 2);
            previewGrid.Children.Add(p2);

            var pd2 = UiFactory.CreateDivider(true); pd2.Height = 26;
            Grid.SetColumn(pd2, 3); previewGrid.Children.Add(pd2);

            var p3 = MakePreviewMetric("实际耗时", out _previewDur);
            Grid.SetColumn(p3, 4);
            previewGrid.Children.Add(p3);

            body.Children.Add(new Border
            {
                Child = previewGrid,
                Padding = new Thickness(0, 10, 0, 10),
                Margin = new Thickness(0, 0, 0, 14),
                CornerRadius = new CornerRadius(10),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
            });

            // Title
            var titleCol = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            titleCol.Children.Add(MakeLabel("练习名称"));
            _titleBox = UiFactory.CreateStyledTextBox(record.Title, "输入练习名称", false);
            titleCol.Children.Add(UiFactory.WrapWithPlaceholder(_titleBox, "输入练习名称"));
            body.Children.Add(titleCol);

            // Category & SubModule
            var catRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            catRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            catRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            catRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var catCol = new StackPanel();
            catCol.Children.Add(MakeLabel("大模块"));
            _categoryBox = UiFactory.CreateStyledComboBox(0);
            int catIdx = 0;
            for (int i = 0; i < ModelExtensions.AllCategories.Length; i++)
            {
                _categoryBox.Items.Add(ModelExtensions.AllCategories[i].ToDisplayName());
                if (ModelExtensions.AllCategories[i] == record.Category) catIdx = i;
            }
            _categoryBox.SelectedIndex = catIdx;
            _categoryBox.SelectionChanged += delegate
            {
                if (_updatingSubs) return;
                RefreshSubModules(null);
            };
            catCol.Children.Add(_categoryBox);
            Grid.SetColumn(catCol, 0);
            catRow.Children.Add(catCol);

            var subCol = new StackPanel();
            subCol.Children.Add(MakeLabel("子模块"));
            _subModuleBox = UiFactory.CreateStyledComboBox(0);
            subCol.Children.Add(_subModuleBox);
            Grid.SetColumn(subCol, 2);
            catRow.Children.Add(subCol);

            body.Children.Add(catRow);
            RefreshSubModules(record.EffectiveSubModule ?? record.Category.DefaultSubModule());

            // Total & Correct Questions
            var qRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var totCol = new StackPanel();
            totCol.Children.Add(MakeLabel("总题数"));
            _totalBox = UiFactory.CreateStyledTextBox(record.TotalQuestions > 0 ? record.TotalQuestions.ToString(CultureInfo.InvariantCulture) : "", "例如：20", false);
            _totalBox.TextChanged += delegate { UpdatePreview(); };
            totCol.Children.Add(UiFactory.WrapWithPlaceholder(_totalBox, "例如：20"));
            Grid.SetColumn(totCol, 0);
            qRow.Children.Add(totCol);

            var corCol = new StackPanel();
            corCol.Children.Add(MakeLabel("答对题数（留空则不计正确率）"));
            _correctBox = UiFactory.CreateStyledTextBox(record.CorrectQuestions.HasValue ? record.CorrectQuestions.Value.ToString(CultureInfo.InvariantCulture) : "", "例如：16", false);
            _correctBox.TextChanged += delegate { UpdatePreview(); };
            corCol.Children.Add(UiFactory.WrapWithPlaceholder(_correctBox, "例如：16"));
            Grid.SetColumn(corCol, 2);
            qRow.Children.Add(corCol);
            body.Children.Add(qRow);

            // Actual Duration (min / sec)
            int totalSec = (int)Math.Round(record.ActualDurationSeconds);
            var durCol = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            durCol.Children.Add(MakeLabel("实际耗时"));
            var durRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _minutesBox = UiFactory.CreateStyledTextBox((totalSec / 60).ToString(CultureInfo.InvariantCulture), "0", false);
            _minutesBox.Width = 72;
            _minutesBox.TextChanged += delegate { UpdatePreview(); };
            durRow.Children.Add(_minutesBox);

            durRow.Children.Add(new TextBlock
            {
                Text = "分",
                FontSize = 12.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 10, 0)
            });

            _secondsBox = UiFactory.CreateStyledTextBox((totalSec % 60).ToString(CultureInfo.InvariantCulture), "0", false);
            _secondsBox.Width = 64;
            _secondsBox.TextChanged += delegate { UpdatePreview(); };
            durRow.Children.Add(_secondsBox);

            durRow.Children.Add(new TextBlock
            {
                Text = "秒",
                FontSize = 12.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            });
            durCol.Children.Add(durRow);
            body.Children.Add(durCol);

            // Note
            var noteCol = new StackPanel();
            noteCol.Children.Add(MakeLabel("复盘备注"));
            _noteBox = UiFactory.CreateStyledTextBox(record.Note, "记录错题原因、时间分配问题或改进点…", true);
            _noteBox.Height = 62;
            noteCol.Children.Add(UiFactory.WrapWithPlaceholder(_noteBox, "记录错题原因、时间分配问题或改进点…"));
            body.Children.Add(noteCol);

            var scroll = new ScrollViewer
            {
                Content = body,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            Grid.SetRow(scroll, 2);
            root.Children.Add(scroll);

            var div2 = UiFactory.CreateDivider(false);
            Grid.SetRow(div2, 3);
            root.Children.Add(div2);

            // Footer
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
                new TextBlock { Text = "保存修改", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White },
                8, ThemeManager.Brush(ThemeManager.AccentBlue), ThemeManager.Brush(ThemeManager.AccentBlue, 0.88))
            {
                Padding = new Thickness(18, 7, 18, 7),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            saveBtn.Clicked += SaveChanges;
            footer.Children.Add(saveBtn);

            Grid.SetRow(footer, 4);
            root.Children.Add(footer);

            Content = root;
            UpdatePreview();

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
                    SaveChanges();
                    e.Handled = true;
                }
            };
        }

        private ModuleCategory SelectedCategory
        {
            get
            {
                int idx = _categoryBox.SelectedIndex;
                return (idx >= 0 && idx < ModelExtensions.AllCategories.Length)
                    ? ModelExtensions.AllCategories[idx]
                    : _record.Category;
            }
        }

        private void RefreshSubModules(string preferred)
        {
            _updatingSubs = true;
            var cat = SelectedCategory;
            string current = preferred ?? (_subModuleBox.SelectedItem as string) ?? "";

            _availableSubs = cat.SubModules();
            if (!string.IsNullOrEmpty(current) && !_availableSubs.Contains(current) && preferred != null)
            {
                _availableSubs.Add(current);
            }

            _subModuleBox.Items.Clear();
            int selIdx = 0;
            for (int i = 0; i < _availableSubs.Count; i++)
            {
                _subModuleBox.Items.Add(_availableSubs[i]);
                if (_availableSubs[i] == current) selIdx = i;
            }
            _subModuleBox.SelectedIndex = selIdx;
            _updatingSubs = false;
        }

        private int ParsedTotal
        {
            get
            {
                int v;
                return int.TryParse((_totalBox.Text ?? "").Trim(), out v) ? Math.Max(0, v) : 0;
            }
        }

        private int? ParsedCorrect
        {
            get
            {
                string t = (_correctBox.Text ?? "").Trim();
                int v;
                if (string.IsNullOrEmpty(t) || !int.TryParse(t, out v)) return null;
                int tot = ParsedTotal;
                return tot > 0 ? Math.Max(0, Math.Min(tot, v)) : Math.Max(0, v);
            }
        }

        private double ParsedDurationSeconds
        {
            get
            {
                int m, s;
                if (!int.TryParse((_minutesBox.Text ?? "").Trim(), out m)) m = 0;
                if (!int.TryParse((_secondsBox.Text ?? "").Trim(), out s)) s = 0;
                m = Math.Max(0, m);
                s = Math.Max(0, Math.Min(59, s));
                return Math.Max(1.0, m * 60.0 + s);
            }
        }

        private void UpdatePreview()
        {
            int tot = ParsedTotal;
            int? cor = ParsedCorrect;
            double dur = ParsedDurationSeconds;

            if (cor.HasValue && tot > 0)
            {
                _previewAcc.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", ((double)cor.Value / tot) * 100.0);
                _previewAcc.Foreground = ThemeManager.Brush(ThemeManager.AccentGreen);
            }
            else
            {
                _previewAcc.Text = "--";
                _previewAcc.Foreground = ThemeManager.Brush(ThemeManager.TextPrimary);
            }

            _previewPerQ.Text = tot > 0 ? TimeFormatterUtil.FormatPerQuestion(dur / tot) : "--";
            _previewDur.Text = TimeFormatterUtil.FormatClock(dur, dur >= 3600);
        }

        private void SaveChanges()
        {
            var updated = _record.Clone();
            string trimmedTitle = (_titleBox.Text ?? "").Trim();
            updated.Title = string.IsNullOrEmpty(trimmedTitle) ? _record.Title : trimmedTitle;
            updated.Category = SelectedCategory;
            updated.SubModule = _subModuleBox.SelectedItem as string;
            updated.TotalQuestions = ParsedTotal;
            updated.CorrectQuestions = ParsedCorrect;
            updated.ActualDurationSeconds = ParsedDurationSeconds;
            updated.Note = (_noteBox.Text ?? "").Trim();

            if (_onSave != null) _onSave(updated);
            DialogResult = true;
            Close();
        }

        private static StackPanel MakePreviewMetric(string label, out TextBlock valTb)
        {
            var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            valTb = new TextBlock
            {
                Text = "--",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Typography.SetNumeralAlignment(valTb, FontNumeralAlignment.Tabular);
            s.Children.Add(valTb);
            s.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10.5,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            });
            return s;
        }

        private static TextBlock MakeLabel(string text)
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
