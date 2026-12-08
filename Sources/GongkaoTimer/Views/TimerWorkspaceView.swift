import SwiftUI

struct TimerWorkspaceView: View {
    @EnvironmentObject var engine: TimerEngine
    @EnvironmentObject var store: PersistenceManager
    @Binding var showSidebar: Bool

    @State private var editingPreset: PracticePreset? = nil
    @State private var showingNewPresetSheet: Bool = false
    @State private var showQuickConfigPopover: Bool = false

    private var filteredPresets: [PracticePreset] {
        store.presets.filter { $0.mode == engine.selectedMode }
    }

    var body: some View {
        HStack(spacing: 0) {
            if showSidebar {
                presetSidebar
                    .frame(width: 226)
                    .transition(.move(edge: .leading).combined(with: .opacity))
                Divider().opacity(0.6)
            }

            timerMainStage
                .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .sheet(isPresented: $showingNewPresetSheet) {
            PresetEditorSheet(initialMode: engine.selectedMode, existingPreset: nil) { newPreset in
                store.savePreset(newPreset)
                if engine.runState == .idle {
                    engine.applyPreset(newPreset)
                }
            }
        }
        .sheet(item: $editingPreset) { preset in
            PresetEditorSheet(initialMode: preset.mode, existingPreset: preset) { updated in
                store.savePreset(updated)
                if engine.runState == .idle && engine.activePreset.id == updated.id {
                    engine.applyPreset(updated)
                }
            }
        }
    }

    // MARK: - Minimal Left Sidebar

    private var presetSidebar: some View {
        VStack(spacing: 0) {
            Picker("模式", selection: Binding(
                get: { engine.selectedMode },
                set: { engine.switchMode($0, presets: store.presets) }
            )) {
                Text("套卷").tag(PracticeMode.examPaper)
                Text("模块").tag(PracticeMode.moduleDrill)
            }
            .pickerStyle(.segmented)
            .disabled(engine.runState != .idle)
            .padding(.horizontal, 12)
            .padding(.vertical, 12)

            ScrollView {
                LazyVStack(spacing: 2) {
                    ForEach(filteredPresets) { preset in
                        MinimalPresetRow(
                            preset: preset,
                            isSelected: engine.activePreset.id == preset.id,
                            isLocked: engine.runState != .idle,
                            onSelect: { engine.applyPreset(preset) },
                            onEdit: { editingPreset = preset }
                        )
                    }
                }
                .padding(.horizontal, 8)
                .padding(.bottom, 12)
            }

            Divider().opacity(0.5)

            Button {
                showingNewPresetSheet = true
            } label: {
                HStack(spacing: 5) {
                    Image(systemName: "plus")
                        .font(.system(size: 11, weight: .medium))
                    Text("新建\(engine.selectedMode == .examPaper ? "套卷" : "专项")")
                        .font(.system(size: 12))
                }
                .foregroundStyle(.secondary)
                .frame(maxWidth: .infinity)
                .padding(.vertical, 10)
                .contentShape(Rectangle())
            }
            .buttonStyle(.plain)
        }
        .background(Color(nsColor: .underPageBackgroundColor).opacity(0.45))
    }

    // MARK: - Minimal, Airy Main Timer Stage

    private var timerMainStage: some View {
        GeometryReader { geo in
            let isLargeCanvas = geo.size.width > 820 && geo.size.height > 620
            let clockFontSize: CGFloat = isLargeCanvas ? 108 : 82

            ZStack(alignment: .top) {
                VStack(spacing: 0) {
                    Spacer(minLength: 20)

                    // 1. Minimal Session Title + Sub-module/Count Selector
                    VStack(spacing: 10) {
                        HStack(spacing: 8) {
                            Circle()
                                .fill(engine.activePreset.category.color)
                                .frame(width: 7, height: 7)

                            TextField("", text: $engine.customSessionTitle, prompt: Text(engine.sessionDisplayTitle).foregroundColor(.primary))
                                .textFieldStyle(.plain)
                                .font(.system(size: 16, weight: .medium))
                                .multilineTextAlignment(.center)
                                .fixedSize(horizontal: true, vertical: false)
                        }

                        if engine.selectedMode == .moduleDrill && engine.runState == .idle {
                            // Scrollable two-column wheel selector for Sub-module & Question count
                            ModuleDrillWheelSelector(
                                category: engine.activePreset.category,
                                selectedSubModule: $engine.selectedSubModule,
                                questionCount: $engine.targetQuestions
                            )
                            .transition(.opacity.combined(with: .scale(scale: 0.96)))

                            Button {
                                showQuickConfigPopover.toggle()
                            } label: {
                                Text("自定义题数")
                                    .font(.system(size: 11))
                                    .foregroundStyle(.tertiary)
                            }
                            .buttonStyle(.plain)
                            .popover(isPresented: $showQuickConfigPopover, arrowEdge: .bottom) {
                                quickConfigPopover
                            }
                        } else {
                            // Compact Settings Pill (Exam Paper mode or while Timer is active)
                            Button {
                                if engine.runState == .idle {
                                    showQuickConfigPopover.toggle()
                                }
                            } label: {
                                HStack(spacing: 6) {
                                    Text(configSummaryText)
                                        .font(.system(size: 12).monospacedDigit())
                                    if engine.runState == .idle {
                                        Image(systemName: "chevron.down")
                                            .font(.system(size: 9, weight: .semibold))
                                    }
                                }
                                .foregroundStyle(.secondary)
                                .padding(.horizontal, 11)
                                .padding(.vertical, 4)
                                .background(
                                    Capsule()
                                        .fill(Color.primary.opacity(0.05))
                                )
                            }
                            .buttonStyle(.plain)
                            .popover(isPresented: $showQuickConfigPopover, arrowEdge: .bottom) {
                                quickConfigPopover
                            }
                        }
                    }
                    .animation(.easeInOut(duration: 0.2), value: engine.runState == .idle)

                    Spacer(minLength: 18)

                    // 2. Centerpiece Clock
                    VStack(spacing: 14) {
                        if engine.isOvertime {
                            Text("已超时 +\(TimeFormatterUtil.formatClock(engine.elapsedSeconds - engine.targetSeconds))")
                                .font(.system(size: 13, weight: .semibold).monospacedDigit())
                                .foregroundStyle(.red)
                                .padding(.horizontal, 10)
                                .padding(.vertical, 3)
                                .background(Capsule().fill(Color.red.opacity(0.12)))
                        } else if let seg = engine.currentSegment, engine.selectedMode == .examPaper, engine.runState != .idle {
                            Text("\(seg.name) · 本段已用 \(TimeFormatterUtil.formatClock(engine.currentSegmentElapsed)) / \(seg.plannedMinutes)分")
                                .font(.system(size: 12.5, weight: .medium).monospacedDigit())
                                .foregroundStyle(engine.currentSegmentElapsed > seg.plannedSeconds ? .red : .secondary)
                        }

                        Text(engine.isStopwatchMode
                             ? TimeFormatterUtil.formatStopwatch(engine.elapsedSeconds)
                             : TimeFormatterUtil.formatClock(
                                engine.isOvertime ? engine.elapsedSeconds : engine.displaySeconds,
                                alwaysShowHours: engine.targetMinutes >= 60 || engine.elapsedSeconds >= 3600
                             ))
                        .font(.system(size: clockFontSize, weight: .semibold, design: .rounded).monospacedDigit())
                        .foregroundStyle(clockColor)
                        .contentTransition(engine.isStopwatchMode ? .identity : .numericText())

                        if engine.isStopwatchMode && (engine.runState != .idle || !engine.splits.isEmpty) {
                            Text("当前单圈  \(TimeFormatterUtil.formatStopwatch(engine.currentSegmentElapsed))")
                                .font(.system(size: 13, weight: .medium, design: .rounded).monospacedDigit())
                                .foregroundStyle(.secondary)
                        }

                        // Sleek Progress Line
                        if engine.direction == .countdown {
                            VStack(spacing: 6) {
                                GeometryReader { barGeo in
                                    ZStack(alignment: .leading) {
                                        Capsule()
                                            .fill(Color.primary.opacity(0.08))
                                            .frame(height: 5)
                                        Capsule()
                                            .fill(progressColor)
                                            .frame(width: barGeo.size.width * engine.progress, height: 5)
                                            .animation(.linear(duration: 0.2), value: engine.progress)
                                    }
                                }
                                .frame(height: 5)

                                HStack {
                                    Text("已用 \(TimeFormatterUtil.formatClock(engine.elapsedSeconds))")
                                    Spacer()
                                    if engine.targetQuestions > 0 {
                                        Text("均时 \(TimeFormatterUtil.formatPerQuestion(engine.targetSeconds / Double(engine.targetQuestions)))")
                                    }
                                    Spacer()
                                    Text("\(Int((engine.progress * 100).rounded()))%")
                                }
                                .font(.system(size: 11).monospacedDigit())
                                .foregroundStyle(.tertiary)
                            }
                            .frame(maxWidth: 420)
                        }
                    }

                    Spacer(minLength: 22)

                    // 3. Minimal Controls Row
                    HStack(spacing: 10) {
                        Button {
                            engine.startOrToggle()
                        } label: {
                            HStack(spacing: 7) {
                                Image(systemName: engine.runState == .running ? "pause.fill" : "play.fill")
                                    .font(.system(size: 13, weight: .bold))
                                Text(primaryButtonTitle)
                                    .font(.system(size: 14, weight: .semibold))
                            }
                            .frame(minWidth: 118)
                            .padding(.vertical, 10)
                            .padding(.horizontal, 22)
                            .background(
                                Capsule()
                                    .fill(engine.runState == .running ? Color.orange : Color.accentColor)
                            )
                            .foregroundStyle(.white)
                        }
                        .buttonStyle(.plain)
                        .help("快捷键：Space")

                        if engine.runState != .idle {
                            Button {
                                engine.recordSplitOrNextSegment()
                            } label: {
                                HStack(spacing: 5) {
                                    Image(systemName: engine.selectedMode == .examPaper ? "forward.end.fill" : "flag.fill")
                                        .font(.system(size: 11))
                                    Text(engine.selectedMode == .examPaper ? "下一模块" : "计次")
                                        .font(.system(size: 13, weight: .medium))
                                }
                                .padding(.vertical, 10)
                                .padding(.horizontal, 16)
                                .background(Capsule().fill(Color.primary.opacity(0.07)))
                            }
                            .buttonStyle(.plain)
                            .help("快捷键：Enter")

                            Button {
                                engine.finishAndPrepareSave()
                            } label: {
                                Text("交卷")
                                    .font(.system(size: 13, weight: .semibold))
                                    .padding(.vertical, 10)
                                    .padding(.horizontal, 18)
                                    .background(Capsule().fill(Color.green.opacity(0.15)))
                                    .foregroundStyle(Color(red: 0.10, green: 0.56, blue: 0.26))
                            }
                            .buttonStyle(.plain)

                            Button {
                                engine.reset(celebrate: true)
                            } label: {
                                Image(systemName: "stop.fill")
                                    .font(.system(size: 11, weight: .medium))
                                    .frame(width: 36, height: 36)
                                    .background(Circle().fill(Color.primary.opacity(0.06)))
                                    .foregroundStyle(.secondary)
                            }
                            .buttonStyle(.plain)
                            .help("停止并重置")
                        }
                    }

                    Spacer(minLength: 24)

                    // 4. Clean Bottom Rhythm Strip (Exam Segments or Stopwatch Laps)
                    if engine.selectedMode == .examPaper && !engine.activeSegments.isEmpty {
                        compactSegmentsStrip
                            .padding(.horizontal, 28)
                            .padding(.bottom, 22)
                    } else if !engine.splits.isEmpty {
                        stopwatchLapsList(isLargeCanvas: isLargeCanvas)
                            .padding(.horizontal, 28)
                            .padding(.bottom, 22)
                    }
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity)

                // Floating Alert Pill (only when active)
                if let banner = engine.activeBannerAlert {
                    HStack(spacing: 8) {
                        Image(systemName: "bell.fill")
                            .font(.system(size: 11))
                            .foregroundStyle(.orange)
                        Text(banner)
                            .font(.system(size: 12, weight: .medium))
                        Button {
                            engine.activeBannerAlert = nil
                        } label: {
                            Image(systemName: "xmark")
                                .font(.system(size: 10, weight: .bold))
                                .foregroundStyle(.secondary)
                        }
                        .buttonStyle(.plain)
                    }
                    .padding(.horizontal, 14)
                    .padding(.vertical, 8)
                    .background(
                        Capsule()
                            .fill(Color(nsColor: .controlBackgroundColor))
                            .shadow(color: .black.opacity(0.12), radius: 10, y: 4)
                            .overlay(Capsule().strokeBorder(Color.orange.opacity(0.35), lineWidth: 1))
                    )
                    .padding(.top, 12)
                    .transition(.move(edge: .top).combined(with: .opacity))
                }
            }
        }
    }

    // MARK: - Quick Config Popover

    private var configSummaryText: String {
        if engine.selectedMode == .moduleDrill {
            let sub = engine.selectedSubModule
            return engine.targetQuestions > 0 ? "秒表 · \(sub) · \(engine.targetQuestions) 题" : "秒表 · \(sub)"
        }
        var parts: [String] = [engine.direction.rawValue]
        if engine.direction == .countdown {
            parts.append("\(engine.targetMinutes) 分钟")
        }
        if engine.targetQuestions > 0 {
            parts.append("\(engine.targetQuestions) 题")
        }
        return parts.joined(separator: " · ")
    }

    private var quickConfigPopover: some View {
        VStack(alignment: .leading, spacing: 14) {
            if engine.selectedMode == .examPaper {
                Picker("计时方式", selection: $engine.direction) {
                    ForEach(TimerCountDirection.allCases) { dir in
                        Text(dir.rawValue).tag(dir)
                    }
                }
                .pickerStyle(.segmented)

                if engine.direction == .countdown {
                    HStack {
                        Text("限时时长")
                            .font(.system(size: 12.5))
                            .foregroundStyle(.secondary)
                        Spacer()
                        Stepper(value: $engine.targetMinutes, in: 1...300, step: 5) {
                            Text("\(engine.targetMinutes) 分钟")
                                .font(.system(size: 13, weight: .semibold).monospacedDigit())
                        }
                    }
                }
            }

            HStack {
                Text("计划题量")
                    .font(.system(size: 12.5))
                    .foregroundStyle(.secondary)
                Spacer()
                Stepper(value: $engine.targetQuestions, in: 0...200, step: 1) {
                    Text("\(engine.targetQuestions) 题")
                        .font(.system(size: 13, weight: .semibold).monospacedDigit())
                }
            }

            if engine.selectedMode == .examPaper && engine.direction == .countdown {
                Divider()
                Toggle("超时后继续正计时", isOn: $engine.allowOvertimeTracking)
                    .font(.system(size: 12.5))
            }
        }
        .padding(16)
        .frame(width: 260)
    }

    // MARK: - Clean Segments Rhythm Strip

    private var compactSegmentsStrip: some View {
        ScrollView(.horizontal, showsIndicators: false) {
            HStack(spacing: 8) {
                ForEach(Array(engine.activeSegments.enumerated()), id: \.element.id) { idx, seg in
                    let recordedSplit = engine.splits.first(where: { $0.label == seg.name })
                    let isCurrent = engine.runState != .idle && idx == engine.currentSegmentIndex && recordedSplit == nil
                    let isDone = recordedSplit != nil

                    VStack(alignment: .leading, spacing: 4) {
                        HStack(spacing: 5) {
                            if isDone {
                                Image(systemName: "checkmark.circle.fill")
                                    .font(.system(size: 10))
                                    .foregroundStyle(.green)
                            } else if isCurrent {
                                Circle()
                                    .fill(Color.accentColor)
                                    .frame(width: 6, height: 6)
                            }
                            Text(seg.name)
                                .font(.system(size: 12, weight: isCurrent ? .semibold : .medium))
                                .foregroundStyle(isCurrent ? .primary : .secondary)
                                .lineLimit(1)
                        }

                        if let split = recordedSplit {
                            HStack(spacing: 5) {
                                Text(TimeFormatterUtil.formatClock(split.actualSeconds))
                                    .font(.system(size: 11, weight: .semibold).monospacedDigit())
                                if let delta = split.deltaSeconds {
                                    Text(TimeFormatterUtil.formatDelta(delta))
                                        .font(.system(size: 10))
                                        .foregroundStyle(delta > 30 ? .red : .green)
                                }
                            }
                        } else if isCurrent {
                            Text("\(TimeFormatterUtil.formatClock(engine.currentSegmentElapsed)) / \(seg.plannedMinutes)分")
                                .font(.system(size: 11, weight: .semibold).monospacedDigit())
                                .foregroundStyle(engine.currentSegmentElapsed > seg.plannedSeconds ? .red : .accentColor)
                        } else {
                            Text("计划 \(seg.plannedMinutes)分")
                                .font(.system(size: 11).monospacedDigit())
                                .foregroundStyle(.tertiary)
                        }
                    }
                    .padding(.horizontal, 12)
                    .padding(.vertical, 8)
                    .background(
                        RoundedRectangle(cornerRadius: 10, style: .continuous)
                            .fill(isCurrent ? Color.accentColor.opacity(0.09) : Color.primary.opacity(0.035))
                            .overlay(
                                RoundedRectangle(cornerRadius: 10, style: .continuous)
                                    .strokeBorder(isCurrent ? Color.accentColor.opacity(0.35) : Color.clear, lineWidth: 1)
                            )
                    )
                }
            }
            .padding(.vertical, 2)
        }
        .frame(maxWidth: 780)
    }

    // MARK: - Stopwatch Laps List (Module Drill)

    private func stopwatchLapsList(isLargeCanvas: Bool) -> some View {
        VStack(spacing: 0) {
            HStack {
                Text("计次")
                    .frame(width: 72, alignment: .leading)
                Spacer()
                Text("单圈用时")
                    .frame(width: 105, alignment: .trailing)
                Text("累计用时")
                    .frame(width: 105, alignment: .trailing)
            }
            .font(.system(size: 11, weight: .medium))
            .foregroundStyle(.tertiary)
            .padding(.horizontal, 14)
            .padding(.vertical, 6)

            Divider().opacity(0.5)

            ScrollView {
                LazyVStack(spacing: 0) {
                    ForEach(engine.splits.reversed()) { split in
                        let isFastest = split.id == engine.fastestSplitID
                        let isSlowest = split.id == engine.slowestSplitID

                        HStack {
                            HStack(spacing: 5) {
                                Text(split.label)
                                    .font(.system(size: 12, weight: .medium).monospacedDigit())
                                if isFastest {
                                    Text("最快")
                                        .font(.system(size: 10))
                                        .foregroundStyle(.green)
                                } else if isSlowest {
                                    Text("最慢")
                                        .font(.system(size: 10))
                                        .foregroundStyle(.red)
                                }
                            }
                            .frame(minWidth: 88, alignment: .leading)

                            Spacer()

                            Text(TimeFormatterUtil.formatStopwatch(split.actualSeconds))
                                .font(.system(size: 12.5, weight: .semibold, design: .rounded).monospacedDigit())
                                .foregroundStyle(isFastest ? .green : (isSlowest ? .red : .primary))
                                .frame(width: 105, alignment: .trailing)

                            Text(TimeFormatterUtil.formatStopwatch(split.cumulativeSeconds))
                                .font(.system(size: 12, design: .rounded).monospacedDigit())
                                .foregroundStyle(.secondary)
                                .frame(width: 105, alignment: .trailing)
                        }
                        .padding(.horizontal, 14)
                        .padding(.vertical, 7)

                        Divider().opacity(0.35).padding(.leading, 14)
                    }
                }
            }
        }
        .frame(maxWidth: 460)
        .frame(maxHeight: isLargeCanvas ? 240 : 168)
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Color.primary.opacity(0.03))
        )
    }

    // MARK: - Helpers

    private var clockColor: Color {
        switch engine.urgencyLevel {
        case .normal: return .primary
        case .warning: return .orange
        case .critical, .overtime: return .red
        }
    }

    private var progressColor: Color {
        switch engine.urgencyLevel {
        case .normal: return engine.activePreset.category.color
        case .warning: return .orange
        case .critical, .overtime: return .red
        }
    }

    private var primaryButtonTitle: String {
        switch engine.runState {
        case .idle: return "开始"
        case .running: return "暂停"
        case .paused: return "继续"
        }
    }

    private func splitColor(_ split: SplitRecord) -> Color {
        guard let planned = split.plannedSeconds, planned > 0 else { return .primary }
        return split.actualSeconds > planned * 1.2 ? .red : .primary
    }
}

// MARK: - Minimal Sidebar Preset Row

private struct MinimalPresetRow: View {
    let preset: PracticePreset
    let isSelected: Bool
    let isLocked: Bool
    let onSelect: () -> Void
    let onEdit: () -> Void

    @State private var isHovered = false

    var body: some View {
        Button {
            if !isLocked { onSelect() }
        } label: {
            HStack(spacing: 8) {
                Circle()
                    .fill(preset.category.color)
                    .frame(width: 6, height: 6)

                Text(preset.name)
                    .font(.system(size: 12.5, weight: isSelected ? .semibold : .regular))
                    .foregroundStyle(isSelected ? Color.primary : Color.primary.opacity(0.82))
                    .lineLimit(1)

                Spacer(minLength: 4)

                if isHovered && !isLocked {
                    Button {
                        onEdit()
                    } label: {
                        Image(systemName: "ellipsis")
                            .font(.system(size: 11, weight: .semibold))
                            .foregroundStyle(.secondary)
                            .frame(width: 22, height: 20)
                            .contentShape(Rectangle())
                    }
                    .buttonStyle(.plain)
                    .help("编辑预设")
                } else {
                    Text(preset.mode == .moduleDrill
                         ? (preset.questionCount > 0 ? "\(preset.questionCount)题" : "秒表")
                         : "\(preset.durationMinutes)分")
                        .font(.system(size: 11).monospacedDigit())
                        .foregroundStyle(.secondary)
                }
            }
            .padding(.horizontal, 10)
            .padding(.vertical, 8)
            .background(
                RoundedRectangle(cornerRadius: 8, style: .continuous)
                    .fill(isSelected ? Color.primary.opacity(0.08) : (isHovered ? Color.primary.opacity(0.04) : Color.clear))
            )
            .opacity(isLocked && !isSelected ? 0.45 : 1.0)
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .onHover { isHovered = $0 }
    }
}
