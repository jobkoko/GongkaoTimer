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
    public class FinishSessionDialog : Window
    {
        private readonly PendingSessionDraft _draft;
        private readonly TimerEngine _engine;
        private readonly PersistenceManager _store;

        private readonly TextBox _titleBox;
        private readonly ComboBox _subModuleBox;
        private readonly TextBox _totalBox;
        private readonly TextBox _correctBox;
        private readonly TextBox _noteBox;

        private readonly TextBlock _accuracyValueText;
        private readonly StackPanel _accuracyPanel;
        private readonly TextBlock _perQuestionTileValue;
        private readonly Border _perQuestionTile;

        private List<string> _subModules;

        public FinishSessionDialog(Window owner, PendingSessionDraft draft, TimerEngine engine, PersistenceManager store)
        {
            Owner = owner;
            _draft = draft;
            _engine = engine;
            _store = store;

            Title = "交卷复盘 · 保存计时记录";
            Width = 530;
            Height = 520;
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
            var header = new Grid { Margin = new Thickness(20, 18, 20, 16) };
            var headerLeft = new StackPanel();
            headerLeft.Children.Add(new TextBlock
            {
                Text = "交卷复盘 · 保存计时记录",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
            });
            headerLeft.Children.Add(new TextBlock
            {
                Text = string.Format("{0} · {1}", draft.Mode.ToDisplayName(), draft.Category.ToDisplayName()),
                FontSize = 12,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                Margin = new Thickness(0, 3, 0, 0)
            });
            header.Children.Add(headerLeft);

            var sealIcon = Icons.Stroked(Icons.CheckCircle, 26, ThemeManager.Brush(ThemeManager.AccentGreen), 2.0);
            sealIcon.HorizontalAlignment = HorizontalAlignment.Right;
            sealIcon.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(sealIcon);

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var div1 = UiFactory.CreateDivider(false);
            Grid.SetRow(div1, 1);
            root.Children.Add(div1);

            // Body
            var body = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

            // Summary Tiles
            var tilesGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            tilesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock dummy;
            var tile1 = CreateSummaryTile("实际总耗时",
                TimeFormatterUtil.FormatClock(draft.ActualDurationSeconds, draft.ActualDurationSeconds >= 3600),
                ThemeManager.AccentBlue, out dummy);
            Grid.SetColumn(tile1, 0);
            tilesGrid.Children.Add(tile1);

            int colIdx = 1;
            if (draft.TargetDurationSeconds > 0)
            {
                tilesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                tilesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                double diff = draft.ActualDurationSeconds - draft.TargetDurationSeconds;
                var tile2 = CreateSummaryTile(
                    diff > 0 ? "超出限时" : "提前完成",
                    TimeFormatterUtil.FormatHumanDuration(Math.Abs(diff)),
                    diff > 0 ? ThemeManager.AccentRed : ThemeManager.AccentGreen,
                    out dummy);
                Grid.SetColumn(tile2, colIdx + 1);
                tilesGrid.Children.Add(tile2);
                colIdx += 2;
            }

            tilesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            tilesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _perQuestionTile = CreateSummaryTile("单题平均用时", "--", ThemeManager.TextPrimary, out _perQuestionTileValue);
            Grid.SetColumn(_perQuestionTile, colIdx + 1);
            tilesGrid.Children.Add(_perQuestionTile);

            body.Children.Add(tilesGrid);

            // Title + SubModule Row
            var titleRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var titleCol = new StackPanel();
            titleCol.Children.Add(MakeLabel("本次练习名称"));
            _titleBox = UiFactory.CreateStyledTextBox(draft.Title, "例如：2025国考地市级真题 / 粉笔资料专项", false);
            titleCol.Children.Add(UiFactory.WrapWithPlaceholder(_titleBox, "例如：2025国考地市级真题 / 粉笔资料专项"));
            Grid.SetColumn(titleCol, 0);
            titleRow.Children.Add(titleCol);

            if (draft.Mode == PracticeMode.ModuleDrill)
            {
                titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
                titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });

                var subCol = new StackPanel();
                subCol.Children.Add(MakeLabel("子模块"));
                _subModuleBox = UiFactory.CreateStyledComboBox(130);
                _subModules = draft.Category.SubModules();
                string initSub = !string.IsNullOrEmpty(draft.SubModule) ? draft.SubModule : draft.Category.DefaultSubModule();
                if (!_subModules.Contains(initSub)) _subModules.Add(initSub);
                int selIdx = 0;
                for (int i = 0; i < _subModules.Count; i++)
                {
                    _subModuleBox.Items.Add(_subModules[i]);
                    if (_subModules[i] == initSub) selIdx = i;
                }
                _subModuleBox.SelectedIndex = selIdx;
                subCol.Children.Add(_subModuleBox);
                Grid.SetColumn(subCol, 2);
                titleRow.Children.Add(subCol);
            }
            body.Children.Add(titleRow);

            // Total Questions + Correct Questions + Accuracy Preview
            var qRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var totCol = new StackPanel();
            totCol.Children.Add(MakeLabel("总题数"));
            _totalBox = UiFactory.CreateStyledTextBox(draft.TotalQuestions > 0 ? draft.TotalQuestions.ToString(CultureInfo.InvariantCulture) : "", "选填", false);
            _totalBox.TextChanged += delegate { UpdateLiveMetrics(); };
            totCol.Children.Add(UiFactory.WrapWithPlaceholder(_totalBox, "选填"));
            Grid.SetColumn(totCol, 0);
            qRow.Children.Add(totCol);

            var corCol = new StackPanel();
            corCol.Children.Add(MakeLabel("答对题数（对答案后可填）"));
            _correctBox = UiFactory.CreateStyledTextBox("", "选填", false);
            _correctBox.TextChanged += delegate { UpdateLiveMetrics(); };
            corCol.Children.Add(UiFactory.WrapWithPlaceholder(_correctBox, "选填"));
            Grid.SetColumn(corCol, 2);
            qRow.Children.Add(corCol);

            _accuracyPanel = new StackPanel { MinWidth = 72, Visibility = Visibility.Collapsed };
            _accuracyPanel.Children.Add(MakeLabel("正确率"));
            _accuracyValueText = new TextBlock
            {
                Text = "",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Brush(ThemeManager.AccentGreen),
                Margin = new Thickness(0, 3, 0, 0)
            };
            Typography.SetNumeralAlignment(_accuracyValueText, FontNumeralAlignment.Tabular);
            _accuracyPanel.Children.Add(_accuracyValueText);
            Grid.SetColumn(_accuracyPanel, 4);
            qRow.Children.Add(_accuracyPanel);

            body.Children.Add(qRow);

            // Review Note
            var noteCol = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            noteCol.Children.Add(MakeLabel("复盘备注"));
            _noteBox = UiFactory.CreateStyledTextBox("", "记录错题原因、时间分配问题或下次改进点…", true);
            _noteBox.Height = 64;
            noteCol.Children.Add(UiFactory.WrapWithPlaceholder(_noteBox, "记录错题原因、时间分配问题或下次改进点…"));
            body.Children.Add(noteCol);

            // Splits Preview
            if (draft.Splits.Count > 0)
            {
                body.Children.Add(new TextBlock
                {
                    Text = string.Format("本次分段 / 打点明细（共 {0} 项）", draft.Splits.Count),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                    Margin = new Thickness(0, 2, 0, 8)
                });

                for (int i = 0; i < draft.Splits.Count; i++)
                {
                    var sp = draft.Splits[i];
                    var spRow = new Grid();
                    spRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    spRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    spRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var lbl = new TextBlock
                    {
                        Text = sp.Label,
                        FontSize = 12,
                        FontWeight = FontWeights.Medium,
                        Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                    };
                    Grid.SetColumn(lbl, 0);
                    spRow.Children.Add(lbl);

                    var dur = new TextBlock
                    {
                        Text = TimeFormatterUtil.FormatClock(sp.ActualSeconds),
                        FontSize = 12,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                    };
                    Typography.SetNumeralAlignment(dur, FontNumeralAlignment.Tabular);
                    Grid.SetColumn(dur, 1);
                    spRow.Children.Add(dur);

                    if (sp.DeltaSeconds.HasValue)
                    {
                        double d = sp.DeltaSeconds.Value;
                        var deltaTxt = new TextBlock
                        {
                            Text = TimeFormatterUtil.FormatDelta(d),
                            FontSize = 11,
                            Foreground = ThemeManager.Brush(d > 30 ? ThemeManager.AccentRed : ThemeManager.AccentGreen),
                            Width = 72,
                            TextAlignment = TextAlignment.Right
                        };
                        Grid.SetColumn(deltaTxt, 2);
                        spRow.Children.Add(deltaTxt);
                    }

                    body.Children.Add(new Border
                    {
                        Child = spRow,
                        Padding = new Thickness(10, 6, 10, 6),
                        Margin = new Thickness(0, 0, 0, 5),
                        CornerRadius = new CornerRadius(7),
                        Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
                    });
                }
            }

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

            // Footer Actions
            var footer = new Grid { Margin = new Thickness(18, 12, 18, 14) };

            var discardBtn = new FlatButton(
                new TextBlock { Text = "放弃不保存", FontSize = 12.5, Foreground = ThemeManager.Brush(ThemeManager.AccentRed) },
                8, ThemeManager.Brush(ThemeManager.AccentRed, 0.08), ThemeManager.Brush(ThemeManager.AccentRed, 0.16))
            {
                Padding = new Thickness(14, 7, 14, 7),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            discardBtn.Clicked += delegate
            {
                _engine.CompleteSessionAfterSaveOrDiscard(false);
                DialogResult = false;
                Close();
            };
            footer.Children.Add(discardBtn);

            var rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            var resumeBtn = new FlatButton(
                new TextBlock { Text = "返回继续计时", FontSize = 12.5, Foreground = ThemeManager.Brush(ThemeManager.TextPrimary) },
                8, ThemeManager.Brush(ThemeManager.SubtleSurfaceStrong), ThemeManager.Brush(ThemeManager.SelectedSurface))
            {
                Padding = new Thickness(14, 7, 14, 7),
                Margin = new Thickness(0, 0, 8, 0)
            };
            resumeBtn.Clicked += delegate
            {
                _engine.CancelDraftAndReturn();
                DialogResult = false;
                Close();
            };
            rightBtns.Children.Add(resumeBtn);

            var saveBtn = new FlatButton(
                new TextBlock { Text = "保存到历史记录", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White },
                8, ThemeManager.Brush(ThemeManager.AccentBlue), ThemeManager.Brush(ThemeManager.AccentBlue, 0.88))
            {
                Padding = new Thickness(16, 7, 16, 7)
            };
            saveBtn.Clicked += SaveRecord;
            rightBtns.Children.Add(saveBtn);

            footer.Children.Add(rightBtns);
            Grid.SetRow(footer, 4);
            root.Children.Add(footer);

            Content = root;
            UpdateLiveMetrics();

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    _engine.CancelDraftAndReturn();
                    DialogResult = false;
                    Close();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    SaveRecord();
                    e.Handled = true;
                }
            };

            Closing += delegate
            {
                if (_engine.PendingDraft != null && DialogResult != true)
                {
                    _engine.CancelDraftAndReturn();
                }
            };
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
                string trimmed = (_correctBox.Text ?? "").Trim();
                int v;
                if (string.IsNullOrEmpty(trimmed) || !int.TryParse(trimmed, out v)) return null;
                int tot = ParsedTotal;
                return tot > 0 ? Math.Max(0, Math.Min(tot, v)) : Math.Max(0, v);
            }
        }

        private void UpdateLiveMetrics()
        {
            int tot = ParsedTotal;
            int? cor = ParsedCorrect;

            if (tot > 0)
            {
                _perQuestionTile.Visibility = Visibility.Visible;
                _perQuestionTileValue.Text = TimeFormatterUtil.FormatPerQuestion(_draft.ActualDurationSeconds / tot);
            }
            else
            {
                _perQuestionTile.Visibility = Visibility.Collapsed;
            }

            if (cor.HasValue && tot > 0)
            {
                _accuracyPanel.Visibility = Visibility.Visible;
                _accuracyValueText.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", ((double)cor.Value / tot) * 100.0);
            }
            else
            {
                _accuracyPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void SaveRecord()
        {
            string trimmedTitle = (_titleBox.Text ?? "").Trim();
            string finalTitle = string.IsNullOrEmpty(trimmedTitle) ? _draft.Title : trimmedTitle;

            string chosenSub = null;
            if (_draft.Mode == PracticeMode.ModuleDrill && _subModuleBox != null && _subModules != null)
            {
                int idx = _subModuleBox.SelectedIndex;
                chosenSub = (idx >= 0 && idx < _subModules.Count) ? _subModules[idx] : _draft.Category.DefaultSubModule();
            }

            var record = new StudyRecord
            {
                Date = DateTime.Now,
                Title = finalTitle,
                Mode = _draft.Mode,
                Category = _draft.Category,
                SubModule = chosenSub,
                Direction = _draft.Direction,
                TargetDurationSeconds = _draft.TargetDurationSeconds,
                ActualDurationSeconds = _draft.ActualDurationSeconds,
                TotalQuestions = ParsedTotal,
                CorrectQuestions = ParsedCorrect,
                Splits = _draft.Splits,
                Note = (_noteBox.Text ?? "").Trim()
            };

            _store.AddRecord(record);
            _engine.CompleteSessionAfterSaveOrDiscard(true);
            DialogResult = true;
            Close();
        }

        private static Border CreateSummaryTile(string label, string value, Color accent, out TextBlock valueTb)
        {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11,
                Foreground = ThemeManager.Brush(ThemeManager.TextSecondary)
            });
            valueTb = new TextBlock
            {
                Text = value,
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Brush(accent),
                Margin = new Thickness(0, 4, 0, 0)
            };
            Typography.SetNumeralAlignment(valueTb, FontNumeralAlignment.Tabular);
            stack.Children.Add(valueTb);

            return new Border
            {
                Child = stack,
                Padding = new Thickness(12, 10, 12, 10),
                CornerRadius = new CornerRadius(10),
                Background = ThemeManager.Brush(ThemeManager.SubtleSurface)
            };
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
