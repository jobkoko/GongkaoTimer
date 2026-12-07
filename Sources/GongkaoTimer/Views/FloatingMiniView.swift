import SwiftUI

struct FloatingMiniView: View {
    @EnvironmentObject var engine: TimerEngine
    let onReturnToMain: () -> Void
    let onFinishAndReturn: () -> Void

    @State private var isTranslucent: Bool = false

    private var clockColor: Color {
        if engine.isStopwatchMode { return .primary }
        switch engine.urgencyLevel {
        case .normal: return .primary
        case .warning: return .orange
        case .critical, .overtime: return .red
        }
    }

    var body: some View {
        VStack(spacing: 7) {
            HStack(spacing: 6) {
                Circle()
                    .fill(engine.runState == .running ? (engine.isOvertime ? .red : .green) : (engine.runState == .paused ? .orange : .secondary))
                    .frame(width: 6, height: 6)

                Text(miniSubtitle)
                    .font(.system(size: 11, weight: .medium))
                    .lineLimit(1)
                    .foregroundStyle(.secondary)

                Spacer()

                Button {
                    isTranslucent.toggle()
                } label: {
                    Image(systemName: isTranslucent ? "circle.lefthalf.filled" : "circle.fill")
                        .font(.system(size: 9))
                        .foregroundStyle(.secondary)
                }
                .buttonStyle(.plain)
                .help(isTranslucent ? "恢复不透明" : "切换半透明")

                Button {
                    onReturnToMain()
                } label: {
                    Image(systemName: "pip.exit")
                        .font(.system(size: 11))
                        .foregroundStyle(.secondary)
                }
                .buttonStyle(.plain)
                .help("展开回主窗口")
            }

            HStack(alignment: .center, spacing: 8) {
                VStack(alignment: .leading, spacing: 1) {
                    Text(engine.isStopwatchMode
                         ? TimeFormatterUtil.formatStopwatch(engine.elapsedSeconds)
                         : TimeFormatterUtil.formatClock(
                            engine.isOvertime ? engine.elapsedSeconds : engine.displaySeconds,
                            alwaysShowHours: engine.targetMinutes >= 60 || engine.elapsedSeconds >= 3600
                         ))
                    .font(.system(size: engine.isStopwatchMode ? 26 : 28, weight: .semibold, design: .rounded).monospacedDigit())
                    .foregroundStyle(clockColor)

                    if engine.isOvertime {
                        Text("超时 +\(TimeFormatterUtil.formatClock(engine.elapsedSeconds - engine.targetSeconds))")
                            .font(.system(size: 10, weight: .medium).monospacedDigit())
                            .foregroundStyle(.red)
                    } else if let seg = engine.currentSegment, engine.selectedMode == .examPaper {
                        Text("\(seg.name) · \(TimeFormatterUtil.formatClock(engine.currentSegmentElapsed))")
                            .font(.system(size: 10).monospacedDigit())
                            .foregroundStyle(.secondary)
                            .lineLimit(1)
                    } else if engine.isStopwatchMode && !engine.splits.isEmpty {
                        Text("已计次 \(engine.splits.count) · 单圈 \(TimeFormatterUtil.formatStopwatch(engine.currentSegmentElapsed))")
                            .font(.system(size: 10).monospacedDigit())
                            .foregroundStyle(.secondary)
                            .lineLimit(1)
                    }
                }

                Spacer(minLength: 4)

                HStack(spacing: 5) {
                    Button {
                        engine.startOrToggle()
                    } label: {
                        Image(systemName: engine.runState == .running ? "pause.fill" : "play.fill")
                            .font(.system(size: 11, weight: .bold))
                            .frame(width: 26, height: 26)
                            .background(Circle().fill(engine.runState == .running ? Color.orange : Color.accentColor))
                            .foregroundStyle(.white)
                    }
                    .buttonStyle(.plain)

                    if engine.runState != .idle {
                        Button {
                            engine.recordSplitOrNextSegment()
                        } label: {
                            Image(systemName: engine.selectedMode == .examPaper ? "forward.end.fill" : "flag.fill")
                                .font(.system(size: 10))
                                .frame(width: 24, height: 24)
                                .background(Circle().fill(Color.primary.opacity(0.08)))
                        }
                        .buttonStyle(.plain)
                        .help(engine.selectedMode == .examPaper ? "下一模块" : "计次")

                        Button {
                            onFinishAndReturn()
                        } label: {
                            Image(systemName: "checkmark")
                                .font(.system(size: 10, weight: .bold))
                                .frame(width: 24, height: 24)
                                .background(Circle().fill(Color.green.opacity(0.18)))
                                .foregroundStyle(Color(red: 0.12, green: 0.58, blue: 0.28))
                        }
                        .buttonStyle(.plain)
                        .help("交卷保存")
                    }
                }
            }

            if engine.direction == .countdown {
                GeometryReader { geo in
                    ZStack(alignment: .leading) {
                        Capsule()
                            .fill(Color.primary.opacity(0.09))
                            .frame(height: 3)
                        Capsule()
                            .fill(engine.urgencyLevel == .normal ? engine.activePreset.category.color : (engine.urgencyLevel == .warning ? .orange : .red))
                            .frame(width: geo.size.width * engine.progress, height: 3)
                            .animation(.linear(duration: 0.2), value: engine.progress)
                    }
                }
                .frame(height: 3)
            }
        }
        .padding(.horizontal, 13)
        .padding(.vertical, 10)
        .frame(width: 268)
        .background(
            VisualEffectBlur(material: .hudWindow, blendingMode: .behindWindow)
                .clipShape(RoundedRectangle(cornerRadius: 13, style: .continuous))
                .overlay(
                    RoundedRectangle(cornerRadius: 13, style: .continuous)
                        .strokeBorder(Color.primary.opacity(0.12), lineWidth: 1)
                )
        )
        .overlay {
            if let event = engine.celebrationEvent {
                CelebrationOverlayView(event: event, isCompact: true)
                    .id(event.id)
                    .clipShape(RoundedRectangle(cornerRadius: 13, style: .continuous))
            }
        }
        .opacity(isTranslucent ? 0.72 : 1.0)
    }

    private var miniSubtitle: String {
        let title = engine.sessionDisplayTitle
        if title.count > 14 {
            return String(title.prefix(13)) + "…"
        }
        return title
    }
}

struct VisualEffectBlur: NSViewRepresentable {
    var material: NSVisualEffectView.Material
    var blendingMode: NSVisualEffectView.BlendingMode

    func makeNSView(context: Context) -> NSVisualEffectView {
        let view = NSVisualEffectView()
        view.material = material
        view.blendingMode = blendingMode
        view.state = .active
        return view
    }

    func updateNSView(_ nsView: NSVisualEffectView, context: Context) {
        nsView.material = material
        nsView.blendingMode = blendingMode
    }
}
