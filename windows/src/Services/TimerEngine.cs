using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;
using GongkaoTimer.Models;

namespace GongkaoTimer.Services
{
    public class TimerEngine
    {
        // Active Configuration
        public PracticeMode SelectedMode { get; set; }
        public PracticePreset ActivePreset { get; set; }
        public TimerCountDirection Direction { get; set; }
        public int TargetMinutes { get; set; }
        public int TargetQuestions { get; set; }
        public string SelectedSubModule { get; set; }
        public string CustomSessionTitle { get; set; }

        // Settings
        public bool SoundEnabled { get; set; }
        public bool AllowOvertimeTracking { get; set; }
        public bool RemindAt15Min { get; set; }
        public bool RemindAt5Min { get; set; }
        public bool AlwaysOnTopMainWindow { get; set; }

        // Live Timer State
        public TimerRunState RunState { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public List<SplitRecord> Splits { get; private set; }
        public int CurrentSegmentIndex { get; private set; }
        public string ActiveBannerAlert { get; private set; }
        public PendingSessionDraft PendingDraft { get; set; }
        public CelebrationEvent CurrentCelebration { get; private set; }

        // Floating Window & Navigation State
        public bool IsFloatingMiniMode { get; set; }
        public MainTab ActiveTab { get; set; }

        // Events
        public event Action TickUpdated;
        public event Action StateChanged;
        public event Action<CelebrationEvent> CelebrationTriggered;
        public event Action CelebrationCleared;
        public event Action<PendingSessionDraft> DraftReady;

        // High-precision Stopwatch tracking
        private double _accumulatedElapsed;
        private Stopwatch _runStopwatch;
        private double _lastSplitElapsed;
        private readonly DispatcherTimer _tickTimer;
        private readonly DispatcherTimer _bannerTimer;
        private readonly DispatcherTimer _celebrationTimer;

        // One-shot alert flags
        private bool _fired15MinAlert;
        private bool _fired5MinAlert;
        private bool _firedFinishAlert;
        private readonly HashSet<int> _firedSegmentIndexAlert = new HashSet<int>();

        public TimerEngine()
        {
            SelectedMode = PracticeMode.ExamPaper;
            ActivePreset = PracticePreset.CreateBuiltInPresets()[0];
            Direction = TimerCountDirection.Countdown;
            TargetMinutes = 120;
            TargetQuestions = 135;
            SelectedSubModule = "综合";
            CustomSessionTitle = "";

            SoundEnabled = true;
            AllowOvertimeTracking = true;
            RemindAt15Min = true;
            RemindAt5Min = true;
            AlwaysOnTopMainWindow = false;

            RunState = TimerRunState.Idle;
            Splits = new List<SplitRecord>();
            ActiveTab = MainTab.Timer;

            _tickTimer = new DispatcherTimer(DispatcherPriority.Render);
            _tickTimer.Tick += OnTick;

            _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6.5) };
            _bannerTimer.Tick += delegate
            {
                _bannerTimer.Stop();
                ActiveBannerAlert = null;
                NotifyStateChanged();
            };

            _celebrationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.0) };
            _celebrationTimer.Tick += delegate
            {
                _celebrationTimer.Stop();
                CurrentCelebration = null;
                if (CelebrationCleared != null) CelebrationCleared();
            };
        }

        // MARK: - Computed Properties

        public double TargetSeconds
        {
            get { return Math.Max(1, TargetMinutes) * 60.0; }
        }

        public double RemainingSeconds
        {
            get { return TargetSeconds - ElapsedSeconds; }
        }

        public bool IsOvertime
        {
            get { return Direction == TimerCountDirection.Countdown && ElapsedSeconds > TargetSeconds; }
        }

        public double DisplaySeconds
        {
            get
            {
                return Direction == TimerCountDirection.Countdown ? RemainingSeconds : ElapsedSeconds;
            }
        }

        public double Progress
        {
            get
            {
                if (Direction != TimerCountDirection.Countdown || TargetSeconds <= 0) return 0.0;
                return Math.Min(1.0, Math.Max(0.0, ElapsedSeconds / TargetSeconds));
            }
        }

        public double CurrentSegmentElapsed
        {
            get { return Math.Max(0.0, ElapsedSeconds - _lastSplitElapsed); }
        }

        public List<ExamSegment> ActiveSegments
        {
            get
            {
                return SelectedMode == PracticeMode.ExamPaper && ActivePreset != null
                    ? ActivePreset.Segments
                    : new List<ExamSegment>();
            }
        }

        public ExamSegment CurrentSegment
        {
            get
            {
                var segs = ActiveSegments;
                if (segs.Count == 0 || CurrentSegmentIndex >= segs.Count) return null;
                return segs[CurrentSegmentIndex];
            }
        }

        public string SessionDisplayTitle
        {
            get
            {
                string trimmed = (CustomSessionTitle ?? "").Trim();
                if (!string.IsNullOrEmpty(trimmed)) return trimmed;
                if (SelectedMode == PracticeMode.ModuleDrill)
                {
                    if (SelectedSubModule == "综合" || SelectedSubModule == "综合套练")
                        return ActivePreset.Name;
                    return string.Format("{0} · {1}", ActivePreset.Name, SelectedSubModule);
                }
                return ActivePreset.Name;
            }
        }

        public bool IsStopwatchMode
        {
            get { return Direction == TimerCountDirection.Stopwatch; }
        }

        public string FastestSplitId
        {
            get
            {
                if (!IsStopwatchMode || Splits.Count < 2) return null;
                SplitRecord best = Splits[0];
                for (int i = 1; i < Splits.Count; i++)
                {
                    if (Splits[i].ActualSeconds < best.ActualSeconds)
                        best = Splits[i];
                }
                return best.Id;
            }
        }

        public string SlowestSplitId
        {
            get
            {
                if (!IsStopwatchMode || Splits.Count < 2) return null;
                SplitRecord worst = Splits[0];
                for (int i = 1; i < Splits.Count; i++)
                {
                    if (Splits[i].ActualSeconds > worst.ActualSeconds)
                        worst = Splits[i];
                }
                return worst.Id;
            }
        }

        public UrgencyLevel Urgency
        {
            get
            {
                if (Direction != TimerCountDirection.Countdown) return UrgencyLevel.Normal;
                if (IsOvertime) return UrgencyLevel.Overtime;
                if (RemainingSeconds <= 5 * 60 && TargetMinutes > 5) return UrgencyLevel.Critical;
                if (RemainingSeconds <= 15 * 60 && TargetMinutes > 15) return UrgencyLevel.Warning;
                return UrgencyLevel.Normal;
            }
        }

        // MARK: - Preset Selection

        public void ApplyPreset(PracticePreset preset)
        {
            if (RunState != TimerRunState.Idle || preset == null) return;
            SelectedMode = preset.Mode;
            ActivePreset = preset;
            Direction = preset.Mode == PracticeMode.ModuleDrill ? TimerCountDirection.Stopwatch : preset.DefaultDirection;
            TargetMinutes = preset.DurationMinutes;
            TargetQuestions = preset.QuestionCount;
            SelectedSubModule = preset.Category.DefaultSubModule();
            CustomSessionTitle = "";
            ResetInternalState();
            NotifyStateChanged();
        }

        public void SwitchMode(PracticeMode mode, List<PracticePreset> presets)
        {
            if (RunState != TimerRunState.Idle) return;
            SelectedMode = mode;
            var first = presets.FirstOrDefault(p => p.Mode == mode);
            if (first != null)
            {
                ApplyPreset(first);
            }
            else
            {
                NotifyStateChanged();
            }
        }

        public void NotifyConfigChanged()
        {
            NotifyStateChanged();
        }

        // MARK: - Controls

        public void StartOrToggle()
        {
            if (RunState == TimerRunState.Idle) Start();
            else if (RunState == TimerRunState.Running) Pause();
            else if (RunState == TimerRunState.Paused) Resume();
        }

        public void Start()
        {
            ResetInternalState();
            _runStopwatch = Stopwatch.StartNew();
            RunState = TimerRunState.Running;
            StartTickLoop();
            PlaySound("Tink");
            NotifyStateChanged();
        }

        public void Pause()
        {
            if (RunState != TimerRunState.Running) return;
            SyncElapsed();
            _accumulatedElapsed = ElapsedSeconds;
            _runStopwatch = null;
            RunState = TimerRunState.Paused;
            StopTickLoop();

            string subtitle = ElapsedSeconds >= 1.0
                ? string.Format("已专注 {0}，稍作休息继续加油", TimeFormatterUtil.FormatHumanDuration(ElapsedSeconds))
                : "保持节奏，继续加油";
            TriggerCelebration("你真棒！", subtitle);
            NotifyStateChanged();
        }

        public void Resume()
        {
            if (RunState != TimerRunState.Paused) return;
            _runStopwatch = Stopwatch.StartNew();
            RunState = TimerRunState.Running;
            StartTickLoop();
            NotifyStateChanged();
        }

        public void Reset(bool celebrate)
        {
            bool shouldCelebrate = celebrate && (RunState != TimerRunState.Idle || ElapsedSeconds > 0);
            double focusedDuration = ElapsedSeconds;
            StopTickLoop();
            RunState = TimerRunState.Idle;
            ResetInternalState();
            NotifyStateChanged();

            if (shouldCelebrate)
            {
                string subtitle = focusedDuration >= 1.0
                    ? string.Format("本次专注 {0}，每一刻积累都算数", TimeFormatterUtil.FormatHumanDuration(focusedDuration))
                    : "准备就绪，继续冲刺";
                TriggerCelebration("你真棒！", subtitle);
            }
        }

        public void RecordSplitOrNextSegment()
        {
            if (RunState != TimerRunState.Running && RunState != TimerRunState.Paused) return;
            SyncElapsed();
            double splitDuration = Math.Max(0.0, ElapsedSeconds - _lastSplitElapsed);
            var segs = ActiveSegments;

            if (SelectedMode == PracticeMode.ExamPaper && segs.Count > 0)
            {
                int idx = CurrentSegmentIndex;
                string segName = idx < segs.Count ? segs[idx].Name : string.Format("附加阶段 {0}", idx + 1);
                double? planned = idx < segs.Count ? (double?)segs[idx].PlannedSeconds : null;

                Splits.Add(new SplitRecord
                {
                    Label = segName,
                    ActualSeconds = splitDuration,
                    PlannedSeconds = planned,
                    CumulativeSeconds = ElapsedSeconds
                });
                _lastSplitElapsed = ElapsedSeconds;

                if (CurrentSegmentIndex + 1 < segs.Count)
                {
                    CurrentSegmentIndex++;
                    ShowBanner(string.Format("已记录「{0}」（{1}），进入：{2}",
                        segName,
                        TimeFormatterUtil.FormatHumanDuration(splitDuration),
                        segs[CurrentSegmentIndex].Name));
                }
                else
                {
                    ShowBanner("已完成全部预设模块，可随时点击「交卷结束」保存复盘");
                }
            }
            else
            {
                int number = Splits.Count + 1;
                Splits.Add(new SplitRecord
                {
                    Label = string.Format("第 {0} 次", number),
                    ActualSeconds = splitDuration,
                    PlannedSeconds = null,
                    CumulativeSeconds = ElapsedSeconds
                });
                _lastSplitElapsed = ElapsedSeconds;
            }

            PlaySound("Pop");
            NotifyStateChanged();
        }

        public void FinishAndPrepareSave()
        {
            if (RunState == TimerRunState.Running)
            {
                SyncElapsed();
            }
            StopTickLoop();

            var finalSplits = new List<SplitRecord>(Splits);
            double remainingSegmentElapsed = Math.Max(0.0, ElapsedSeconds - _lastSplitElapsed);
            var segs = ActiveSegments;

            if (remainingSegmentElapsed >= 1.0)
            {
                if (SelectedMode == PracticeMode.ExamPaper && segs.Count > 0 && CurrentSegmentIndex < segs.Count)
                {
                    var seg = segs[CurrentSegmentIndex];
                    if (!finalSplits.Any(s => s.Label == seg.Name))
                    {
                        finalSplits.Add(new SplitRecord
                        {
                            Label = seg.Name,
                            ActualSeconds = remainingSegmentElapsed,
                            PlannedSeconds = seg.PlannedSeconds,
                            CumulativeSeconds = ElapsedSeconds
                        });
                    }
                }
                else if (finalSplits.Count > 0)
                {
                    int number = finalSplits.Count + 1;
                    finalSplits.Add(new SplitRecord
                    {
                        Label = string.Format("第 {0} 次", number),
                        ActualSeconds = remainingSegmentElapsed,
                        PlannedSeconds = null,
                        CumulativeSeconds = ElapsedSeconds
                    });
                }
            }

            int effectiveQuestions = (SelectedMode == PracticeMode.ModuleDrill && TargetQuestions == 0 && finalSplits.Count > 0)
                ? finalSplits.Count
                : TargetQuestions;

            var draft = new PendingSessionDraft
            {
                Title = SessionDisplayTitle,
                Mode = SelectedMode,
                Category = ActivePreset.Category,
                SubModule = SelectedMode == PracticeMode.ModuleDrill ? SelectedSubModule : null,
                Direction = Direction,
                TargetDurationSeconds = Direction == TimerCountDirection.Countdown ? TargetSeconds : 0.0,
                ActualDurationSeconds = Math.Max(1.0, ElapsedSeconds),
                TotalQuestions = effectiveQuestions,
                Splits = finalSplits
            };

            PendingDraft = draft;
            RunState = TimerRunState.Paused;
            _accumulatedElapsed = ElapsedSeconds;
            _runStopwatch = null;

            TriggerCelebration(
                "你真棒！",
                string.Format("完成 {0} 专注练习，离上岸更近一步", TimeFormatterUtil.FormatHumanDuration(Math.Max(1.0, ElapsedSeconds)))
            );

            NotifyStateChanged();
            if (DraftReady != null) DraftReady(draft);
        }

        public void CompleteSessionAfterSaveOrDiscard(bool didSave)
        {
            double focused = PendingDraft != null ? PendingDraft.ActualDurationSeconds : ElapsedSeconds;
            PendingDraft = null;
            Reset(false);
            if (didSave)
            {
                TriggerCelebration(
                    "你真棒！",
                    string.Format("已记录 {0} 练习成果，继续保持", TimeFormatterUtil.FormatHumanDuration(focused))
                );
            }
        }

        public void CancelDraftAndReturn()
        {
            PendingDraft = null;
            NotifyStateChanged();
        }

        public void DismissBanner()
        {
            _bannerTimer.Stop();
            ActiveBannerAlert = null;
            NotifyStateChanged();
        }

        public void TriggerCelebration(string headline, string subtitle)
        {
            var ev = new CelebrationEvent(headline, subtitle);
            CurrentCelebration = ev;
            _celebrationTimer.Stop();
            _celebrationTimer.Start();
            if (CelebrationTriggered != null) CelebrationTriggered(ev);
        }

        // MARK: - Internal Tick & Alerts

        private void ResetInternalState()
        {
            _accumulatedElapsed = 0.0;
            ElapsedSeconds = 0.0;
            _runStopwatch = null;
            _lastSplitElapsed = 0.0;
            Splits.Clear();
            CurrentSegmentIndex = 0;
            ActiveBannerAlert = null;
            _bannerTimer.Stop();
            _fired15MinAlert = false;
            _fired5MinAlert = false;
            _firedFinishAlert = false;
            _firedSegmentIndexAlert.Clear();
        }

        private void StartTickLoop()
        {
            StopTickLoop();
            _tickTimer.Interval = IsStopwatchMode ? TimeSpan.FromMilliseconds(28) : TimeSpan.FromMilliseconds(160);
            _tickTimer.Start();
        }

        private void StopTickLoop()
        {
            _tickTimer.Stop();
        }

        private void SyncElapsed()
        {
            if (_runStopwatch != null)
            {
                ElapsedSeconds = _accumulatedElapsed + _runStopwatch.Elapsed.TotalSeconds;
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (RunState != TimerRunState.Running) return;
            SyncElapsed();
            EvaluateAlerts();
            if (TickUpdated != null) TickUpdated();
        }

        private void EvaluateAlerts()
        {
            if (SelectedMode == PracticeMode.ExamPaper)
            {
                var seg = CurrentSegment;
                if (seg != null && CurrentSegmentElapsed >= seg.PlannedSeconds && !_firedSegmentIndexAlert.Contains(CurrentSegmentIndex))
                {
                    _firedSegmentIndexAlert.Add(CurrentSegmentIndex);
                    ShowBanner(string.Format("「{0}」已达到建议时长（{1}分钟），建议把握节奏", seg.Name, seg.PlannedMinutes));
                    PlaySound("Ping");
                }
            }

            if (Direction != TimerCountDirection.Countdown) return;

            if (RemindAt15Min && TargetMinutes > 20 && !_fired15MinAlert && RemainingSeconds <= 15 * 60 && RemainingSeconds > 14 * 60)
            {
                _fired15MinAlert = true;
                ShowBanner("距离考试结束还剩 15 分钟，请注意预留涂卡时间");
                PlaySound("Submarine");
            }

            if (RemindAt5Min && TargetMinutes > 8 && !_fired5MinAlert && RemainingSeconds <= 5 * 60 && RemainingSeconds > 4 * 60)
            {
                _fired5MinAlert = true;
                ShowBanner("距离结束还剩最后 5 分钟！");
                PlaySound("Glass");
            }

            if (!_firedFinishAlert && RemainingSeconds <= 0)
            {
                _firedFinishAlert = true;
                PlaySound("Hero");
                if (AllowOvertimeTracking)
                {
                    ShowBanner("预设时间已到！继续超时计时，可随时点击「交卷结束」");
                }
                else
                {
                    ElapsedSeconds = TargetSeconds;
                    _accumulatedElapsed = TargetSeconds;
                    _runStopwatch = null;
                    StopTickLoop();
                    RunState = TimerRunState.Paused;
                    ShowBanner("倒计时结束！请点击「交卷结束」保存复盘");
                    NotifyStateChanged();
                }
            }
        }

        public void ShowBanner(string message)
        {
            ActiveBannerAlert = message;
            _bannerTimer.Stop();
            _bannerTimer.Start();
            NotifyStateChanged();
        }

        public void PlaySound(string name)
        {
            if (!SoundEnabled) return;
            SoundService.Play(name);
        }

        private void NotifyStateChanged()
        {
            if (StateChanged != null) StateChanged();
        }
    }
}
