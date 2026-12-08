import Foundation
import AppKit
import Combine

enum MainTab: String, CaseIterable, Identifiable {
    case timer = "计时"
    case history = "记录"

    var id: String { rawValue }
}

enum TimerRunState: Equatable {
    case idle
    case running
    case paused
}

struct PendingSessionDraft: Identifiable {
    let id = UUID()
    var title: String
    var mode: PracticeMode
    var category: ModuleCategory
    var subModule: String?
    var direction: TimerCountDirection
    var targetDurationSeconds: TimeInterval
    var actualDurationSeconds: TimeInterval
    var totalQuestions: Int
    var splits: [SplitRecord]
}

@MainActor
final class TimerEngine: ObservableObject {
    // Active Configuration
    @Published var selectedMode: PracticeMode = .examPaper
    @Published var activePreset: PracticePreset = PracticePreset.builtInPresets[0]
    @Published var direction: TimerCountDirection = .countdown
    @Published var targetMinutes: Int = 120
    @Published var targetQuestions: Int = 135
    @Published var selectedSubModule: String = "综合"
    @Published var customSessionTitle: String = ""

    // Settings
    @Published var soundEnabled: Bool = true
    @Published var allowOvertimeTracking: Bool = true
    @Published var remindAt15Min: Bool = true
    @Published var remindAt5Min: Bool = true
    @Published var alwaysOnTopMainWindow: Bool = false

    // Live Timer State
    @Published var runState: TimerRunState = .idle
    @Published var elapsedSeconds: TimeInterval = 0
    @Published var splits: [SplitRecord] = []
    @Published var currentSegmentIndex: Int = 0
    @Published var activeBannerAlert: String? = nil
    @Published var pendingDraft: PendingSessionDraft? = nil
    @Published var celebrationEvent: CelebrationEvent? = nil

    // Floating Window & Navigation State
    @Published var isFloatingMiniMode: Bool = false
    @Published var activeTab: MainTab = .timer

    // Internal high-accuracy timestamp tracking
    private var accumulatedElapsed: TimeInterval = 0
    private var lastResumeDate: Date? = nil
    private var lastSplitElapsed: TimeInterval = 0
    private var timerCancellable: AnyCancellable?
    private var bannerDismissWorkItem: DispatchWorkItem?
    private var celebrationDismissWorkItem: DispatchWorkItem?

    // One-shot alert flags per session
    private var fired15MinAlert = false
    private var fired5MinAlert = false
    private var firedFinishAlert = false
    private var firedSegmentIndexAlert: Set<Int> = []

    // MARK: - Computed Properties

    var targetSeconds: TimeInterval {
        TimeInterval(max(1, targetMinutes) * 60)
    }

    var remainingSeconds: TimeInterval {
        targetSeconds - elapsedSeconds
    }

    var isOvertime: Bool {
        direction == .countdown && elapsedSeconds > targetSeconds
    }

    var displaySeconds: TimeInterval {
        switch direction {
        case .countdown:
            return remainingSeconds
        case .stopwatch:
            return elapsedSeconds
        }
    }

    var progress: Double {
        guard direction == .countdown, targetSeconds > 0 else { return 0 }
        return min(1.0, max(0.0, elapsedSeconds / targetSeconds))
    }

    var currentSegmentElapsed: TimeInterval {
        max(0, elapsedSeconds - lastSplitElapsed)
    }

    var activeSegments: [ExamSegment] {
        selectedMode == .examPaper ? activePreset.segments : []
    }

    var currentSegment: ExamSegment? {
        guard !activeSegments.isEmpty, currentSegmentIndex < activeSegments.count else { return nil }
        return activeSegments[currentSegmentIndex]
    }

    var sessionDisplayTitle: String {
        let trimmed = customSessionTitle.trimmingCharacters(in: .whitespacesAndNewlines)
        if !trimmed.isEmpty { return trimmed }
        if selectedMode == .moduleDrill {
            return selectedSubModule == "综合" || selectedSubModule == "综合套练"
                ? activePreset.name
                : "\(activePreset.name) · \(selectedSubModule)"
        }
        return activePreset.name
    }

    var isStopwatchMode: Bool {
        direction == .stopwatch
    }

    var fastestSplitID: UUID? {
        guard isStopwatchMode, splits.count >= 2 else { return nil }
        return splits.min(by: { $0.actualSeconds < $1.actualSeconds })?.id
    }

    var slowestSplitID: UUID? {
        guard isStopwatchMode, splits.count >= 2 else { return nil }
        return splits.max(by: { $0.actualSeconds < $1.actualSeconds })?.id
    }

    var urgencyLevel: UrgencyLevel {
        guard direction == .countdown else { return .normal }
        if isOvertime { return .overtime }
        if remainingSeconds <= 5 * 60 && targetMinutes > 5 { return .critical }
        if remainingSeconds <= 15 * 60 && targetMinutes > 15 { return .warning }
        return .normal
    }

    enum UrgencyLevel {
        case normal, warning, critical, overtime
    }

    // MARK: - Preset Selection

    func applyPreset(_ preset: PracticePreset) {
        guard runState == .idle else { return }
        selectedMode = preset.mode
        activePreset = preset
        direction = preset.mode == .moduleDrill ? .stopwatch : preset.defaultDirection
        targetMinutes = preset.durationMinutes
        targetQuestions = preset.questionCount
        selectedSubModule = preset.category.defaultSubModule
        customSessionTitle = ""
        resetInternalState()
    }

    func switchMode(_ mode: PracticeMode, presets: [PracticePreset]) {
        guard runState == .idle else { return }
        selectedMode = mode
        if let first = presets.first(where: { $0.mode == mode }) {
            applyPreset(first)
        }
    }

    // MARK: - Controls

    func startOrToggle() {
        switch runState {
        case .idle:
            start()
        case .running:
            pause()
        case .paused:
            resume()
        }
    }

    func start() {
        resetInternalState()
        lastResumeDate = Date()
        runState = .running
        startTickLoop()
        playSound("Tink")
    }

    func pause() {
        guard runState == .running else { return }
        syncElapsed()
        accumulatedElapsed = elapsedSeconds
        lastResumeDate = nil
        runState = .paused
        stopTickLoop()
        let subtitle = elapsedSeconds >= 1
            ? "已专注 \(TimeFormatterUtil.formatHumanDuration(elapsedSeconds))，稍作休息继续加油"
            : "保持节奏，继续加油"
        triggerCelebration(headline: "你真棒！", subtitle: subtitle)
    }

    func resume() {
        guard runState == .paused else { return }
        lastResumeDate = Date()
        runState = .running
        startTickLoop()
    }

    func reset(celebrate: Bool = false) {
        let shouldCelebrate = celebrate && (runState != .idle || elapsedSeconds > 0)
        let focusedDuration = elapsedSeconds
        stopTickLoop()
        runState = .idle
        resetInternalState()
        if shouldCelebrate {
            let subtitle = focusedDuration >= 1
                ? "本次专注 \(TimeFormatterUtil.formatHumanDuration(focusedDuration))，每一刻积累都算数"
                : "准备就绪，继续冲刺"
            triggerCelebration(headline: "你真棒！", subtitle: subtitle)
        }
    }

    func recordSplitOrNextSegment() {
        guard runState == .running || runState == .paused else { return }
        syncElapsed()
        let splitDuration = max(0, elapsedSeconds - lastSplitElapsed)

        if selectedMode == .examPaper && !activeSegments.isEmpty {
            let idx = currentSegmentIndex
            let segName = idx < activeSegments.count ? activeSegments[idx].name : "附加阶段 \(idx + 1)"
            let planned = idx < activeSegments.count ? activeSegments[idx].plannedSeconds : nil
            let split = SplitRecord(
                label: segName,
                actualSeconds: splitDuration,
                plannedSeconds: planned,
                cumulativeSeconds: elapsedSeconds
            )
            splits.append(split)
            lastSplitElapsed = elapsedSeconds

            if currentSegmentIndex + 1 < activeSegments.count {
                currentSegmentIndex += 1
                showBanner("已记录「\(segName)」（\(TimeFormatterUtil.formatHumanDuration(splitDuration))），进入：\(activeSegments[currentSegmentIndex].name)")
            } else {
                showBanner("已完成全部预设模块，可随时点击「交卷结束」保存复盘")
            }
        } else {
            let number = splits.count + 1
            let split = SplitRecord(
                label: "第 \(number) 次",
                actualSeconds: splitDuration,
                plannedSeconds: nil,
                cumulativeSeconds: elapsedSeconds
            )
            splits.append(split)
            lastSplitElapsed = elapsedSeconds
        }

        playSound("Pop")
    }

    func finishAndPrepareSave() {
        if runState == .running {
            syncElapsed()
        }
        stopTickLoop()

        // Automatically capture trailing segment if splits were used or in examPaper mode with segments
        var finalSplits = splits
        let remainingSegmentElapsed = max(0, elapsedSeconds - lastSplitElapsed)
        if remainingSegmentElapsed >= 1 {
            if selectedMode == .examPaper && !activeSegments.isEmpty && currentSegmentIndex < activeSegments.count {
                let seg = activeSegments[currentSegmentIndex]
                if !finalSplits.contains(where: { $0.label == seg.name }) {
                    finalSplits.append(
                        SplitRecord(
                            label: seg.name,
                            actualSeconds: remainingSegmentElapsed,
                            plannedSeconds: seg.plannedSeconds,
                            cumulativeSeconds: elapsedSeconds
                        )
                    )
                }
            } else if !finalSplits.isEmpty {
                let number = finalSplits.count + 1
                finalSplits.append(
                    SplitRecord(
                        label: "第 \(number) 次",
                        actualSeconds: remainingSegmentElapsed,
                        plannedSeconds: nil,
                        cumulativeSeconds: elapsedSeconds
                    )
                )
            }
        }

        let effectiveQuestions: Int
        if selectedMode == .moduleDrill && targetQuestions == 0 && !finalSplits.isEmpty {
            effectiveQuestions = finalSplits.count
        } else {
            effectiveQuestions = targetQuestions
        }

        pendingDraft = PendingSessionDraft(
            title: sessionDisplayTitle,
            mode: selectedMode,
            category: activePreset.category,
            subModule: selectedMode == .moduleDrill ? selectedSubModule : nil,
            direction: direction,
            targetDurationSeconds: direction == .countdown ? targetSeconds : 0,
            actualDurationSeconds: max(1, elapsedSeconds),
            totalQuestions: effectiveQuestions,
            splits: finalSplits
        )

        runState = .paused
        accumulatedElapsed = elapsedSeconds
        lastResumeDate = nil
        triggerCelebration(
            headline: "你真棒！",
            subtitle: "完成 \(TimeFormatterUtil.formatHumanDuration(max(1, elapsedSeconds))) 专注练习，离上岸更近一步"
        )
    }

    func completeSessionAfterSaveOrDiscard(didSave: Bool = false) {
        let focused = pendingDraft?.actualDurationSeconds ?? elapsedSeconds
        pendingDraft = nil
        reset(celebrate: false)
        if didSave {
            triggerCelebration(
                headline: "你真棒！",
                subtitle: "已记录 \(TimeFormatterUtil.formatHumanDuration(focused)) 练习成果，继续保持"
            )
        }
    }

    /// Silent visual celebration (confetti fireworks + encouraging badge, no sound)
    func triggerCelebration(headline: String = "你真棒！", subtitle: String = "") {
        let event = CelebrationEvent(headline: headline, subtitle: subtitle)
        celebrationEvent = event
        celebrationDismissWorkItem?.cancel()
        let item = DispatchWorkItem { [weak self] in
            if self?.celebrationEvent?.id == event.id {
                self?.celebrationEvent = nil
            }
        }
        celebrationDismissWorkItem = item
        DispatchQueue.main.asyncAfter(deadline: .now() + 3.0, execute: item)
    }

    // MARK: - Internal Tick & Alerts

    private func resetInternalState() {
        accumulatedElapsed = 0
        elapsedSeconds = 0
        lastResumeDate = nil
        lastSplitElapsed = 0
        splits = []
        currentSegmentIndex = 0
        activeBannerAlert = nil
        fired15MinAlert = false
        fired5MinAlert = false
        firedFinishAlert = false
        firedSegmentIndexAlert = []
    }

    private func startTickLoop() {
        stopTickLoop()
        let interval: TimeInterval = isStopwatchMode ? 0.03 : 0.2
        timerCancellable = Timer.publish(every: interval, on: .main, in: .common)
            .autoconnect()
            .sink { [weak self] _ in
                self?.tick()
            }
    }

    private func stopTickLoop() {
        timerCancellable?.cancel()
        timerCancellable = nil
    }

    private func syncElapsed() {
        guard let resumeDate = lastResumeDate else { return }
        elapsedSeconds = accumulatedElapsed + Date().timeIntervalSince(resumeDate)
    }

    private func tick() {
        guard runState == .running else { return }
        syncElapsed()
        evaluateAlerts()
    }

    private func evaluateAlerts() {
        // Segment pacing reminder in Exam Paper mode
        if selectedMode == .examPaper, let seg = currentSegment {
            if currentSegmentElapsed >= seg.plannedSeconds && !firedSegmentIndexAlert.contains(currentSegmentIndex) {
                firedSegmentIndexAlert.insert(currentSegmentIndex)
                showBanner("「\(seg.name)」已达到建议时长（\(seg.plannedMinutes)分钟），建议把握节奏")
                playSound("Ping")
            }
        }

        guard direction == .countdown else { return }

        // 15 minutes remaining alert (only if total duration > 20m)
        if remindAt15Min && targetMinutes > 20 && !fired15MinAlert && remainingSeconds <= 15 * 60 && remainingSeconds > 14 * 60 {
            fired15MinAlert = true
            showBanner("距离考试结束还剩 15 分钟，请注意预留涂卡时间")
            playSound("Submarine")
        }

        // 5 minutes remaining alert (only if total duration > 8m)
        if remindAt5Min && targetMinutes > 8 && !fired5MinAlert && remainingSeconds <= 5 * 60 && remainingSeconds > 4 * 60 {
            fired5MinAlert = true
            showBanner("距离结束还剩最后 5 分钟！")
            playSound("Glass")
        }

        // Time's up alert
        if !firedFinishAlert && remainingSeconds <= 0 {
            firedFinishAlert = true
            playSound("Hero")
            if allowOvertimeTracking {
                showBanner("预设时间已到！继续超时计时，可随时点击「交卷结束」")
            } else {
                elapsedSeconds = targetSeconds
                accumulatedElapsed = targetSeconds
                lastResumeDate = nil
                stopTickLoop()
                runState = .paused
                showBanner("倒计时结束！请点击「交卷结束」保存复盘")
            }
        }
    }

    func showBanner(_ message: String) {
        activeBannerAlert = message
        bannerDismissWorkItem?.cancel()
        let item = DispatchWorkItem { [weak self] in
            self?.activeBannerAlert = nil
        }
        bannerDismissWorkItem = item
        DispatchQueue.main.asyncAfter(deadline: .now() + 6.5, execute: item)
    }

    func playSound(_ name: String) {
        guard soundEnabled else { return }
        if let sound = NSSound(named: NSSound.Name(name)) {
            sound.play()
        } else {
            NSSound.beep()
        }
    }
}
