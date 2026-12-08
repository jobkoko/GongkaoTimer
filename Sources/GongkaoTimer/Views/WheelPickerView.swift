import SwiftUI
import AppKit

/// Captures trackpad & mouse scroll-wheel gestures reliably on macOS
/// and emits crisp discrete step impulses (+1 / -1) with subtle haptic alignment ticks.
private struct ScrollWheelCaptureOverlay: NSViewRepresentable {
    let onStep: (Int) -> Void

    func makeNSView(context: Context) -> ScrollWheelNSView {
        let view = ScrollWheelNSView()
        view.onStep = onStep
        return view
    }

    func updateNSView(_ nsView: ScrollWheelNSView, context: Context) {
        nsView.onStep = onStep
    }
}

private final class ScrollWheelNSView: NSView {
    var onStep: ((Int) -> Void)?
    private var accumulatedDelta: CGFloat = 0
    private var lastEventTime: TimeInterval = 0

    override func hitTest(_ point: NSPoint) -> NSView? {
        // Allow clicks to pass through to SwiftUI buttons beneath while still receiving scrollWheel
        return nil
    }

    override func scrollWheel(with event: NSEvent) {
        handleScroll(event)
    }

    private var monitor: Any?

    override func viewDidMoveToWindow() {
        super.viewDidMoveToWindow()
        removeMonitor()
        guard window != nil else { return }
        monitor = NSEvent.addLocalMonitorForEvents(matching: .scrollWheel) { [weak self] event in
            guard let self, let win = self.window, event.window === win else { return event }
            let location = self.convert(event.locationInWindow, from: nil)
            if self.bounds.contains(location) {
                self.handleScroll(event)
                return nil
            }
            return event
        }
    }

    override func viewWillMove(toWindow newWindow: NSWindow?) {
        if newWindow == nil { removeMonitor() }
        super.viewWillMove(toWindow: newWindow)
    }

    deinit {
        removeMonitor()
    }

    private func removeMonitor() {
        if let monitor {
            NSEvent.removeMonitor(monitor)
            self.monitor = nil
        }
    }

    private func handleScroll(_ event: NSEvent) {
        // Ignore trailing momentum coasting so the wheel doesn't overshoot wildly
        if event.momentumPhase != [] { return }

        let now = event.timestamp
        if now - lastEventTime > 0.28 {
            accumulatedDelta = 0
        }
        lastEventTime = now

        if event.hasPreciseScrollingDeltas {
            // Trackpad two-finger scroll
            accumulatedDelta += event.scrollingDeltaY
            let threshold: CGFloat = 24
            while accumulatedDelta <= -threshold {
                accumulatedDelta += threshold
                emitStep(+1)
            }
            while accumulatedDelta >= threshold {
                accumulatedDelta -= threshold
                emitStep(-1)
            }
        } else {
            // Traditional mouse wheel notch
            if event.scrollingDeltaY < 0 {
                emitStep(+1)
            } else if event.scrollingDeltaY > 0 {
                emitStep(-1)
            }
        }
    }

    private func emitStep(_ delta: Int) {
        NSHapticFeedbackManager.defaultPerformer.perform(.alignment, performanceTime: .now)
        onStep?(delta)
    }
}

/// A minimalist, Apple-style 3-row scrollable drum wheel column for macOS.
struct WheelColumnPicker<Item: Hashable>: View {
    let items: [Item]
    @Binding var selection: Item
    let label: (Item) -> String
    var width: CGFloat = 140
    var accentColor: Color = .primary

    private let rowHeight: CGFloat = 32

    private var selectedIndex: Int {
        items.firstIndex(of: selection) ?? 0
    }

    var body: some View {
        ZStack {
            // Center highlight pill
            RoundedRectangle(cornerRadius: 8, style: .continuous)
                .fill(Color.primary.opacity(0.06))
                .frame(height: rowHeight)

            VStack(spacing: 0) {
                wheelRow(offset: -1)
                wheelRow(offset: 0)
                wheelRow(offset: +1)
            }
            .animation(.spring(response: 0.24, dampingFraction: 0.84), value: selectedIndex)

            // Scroll wheel capture overlay
            ScrollWheelCaptureOverlay { delta in
                stepSelection(by: delta)
            }
        }
        .frame(width: width, height: rowHeight * 3)
        .clipped()
    }

    @ViewBuilder
    private func wheelRow(offset: Int) -> some View {
        let targetIdx = selectedIndex + offset
        if targetIdx >= 0 && targetIdx < items.count {
            let item = items[targetIdx]
            let isCenter = (offset == 0)

            Button {
                if !isCenter {
                    NSHapticFeedbackManager.defaultPerformer.perform(.alignment, performanceTime: .now)
                    withAnimation(.spring(response: 0.24, dampingFraction: 0.84)) {
                        selection = item
                    }
                }
            } label: {
                Text(label(item))
                    .font(.system(size: isCenter ? 14 : 12.5, weight: isCenter ? .semibold : .regular).monospacedDigit())
                    .foregroundStyle(isCenter ? accentColor : Color.secondary.opacity(0.55))
                    .scaleEffect(isCenter ? 1.0 : 0.90)
                    .lineLimit(1)
                    .frame(maxWidth: .infinity)
                    .frame(height: rowHeight)
                    .contentShape(Rectangle())
            }
            .buttonStyle(.plain)
        } else {
            Color.clear
                .frame(maxWidth: .infinity)
                .frame(height: rowHeight)
        }
    }

    private func stepSelection(by delta: Int) {
        guard !items.isEmpty else { return }
        let next = max(0, min(items.count - 1, selectedIndex + delta))
        guard next != selectedIndex else { return }
        withAnimation(.spring(response: 0.22, dampingFraction: 0.86)) {
            selection = items[next]
        }
    }
}

/// Combined two-column wheel selector for Module Drill:
/// Left = Sub-module (e.g. 选词填空 / 片段阅读), Right = Question count (e.g. 20 题 / 30 题)
struct ModuleDrillWheelSelector: View {
    let category: ModuleCategory
    @Binding var selectedSubModule: String
    @Binding var questionCount: Int

    private var subModules: [String] {
        category.subModules
    }

    private var questionOptions: [Int] {
        var opts = category.recommendedQuestionCounts
        if questionCount > 0 && !opts.contains(questionCount) {
            opts.append(questionCount)
            opts.sort()
        }
        return opts
    }

    var body: some View {
        HStack(spacing: 12) {
            VStack(spacing: 4) {
                Text("子模块")
                    .font(.system(size: 10.5, weight: .medium))
                    .foregroundStyle(.tertiary)
                WheelColumnPicker(
                    items: subModules,
                    selection: $selectedSubModule,
                    label: { $0 },
                    width: 146,
                    accentColor: .primary
                )
            }

            Divider()
                .frame(height: 68)
                .opacity(0.45)

            VStack(spacing: 4) {
                Text("题数")
                    .font(.system(size: 10.5, weight: .medium))
                    .foregroundStyle(.tertiary)
                WheelColumnPicker(
                    items: questionOptions,
                    selection: Binding(
                        get: { questionOptions.contains(questionCount) ? questionCount : (questionOptions.first ?? 20) },
                        set: { questionCount = $0 }
                    ),
                    label: { "\($0) 题" },
                    width: 96,
                    accentColor: category.color
                )
            }
        }
        .padding(.horizontal, 16)
        .padding(.vertical, 10)
        .background(
            RoundedRectangle(cornerRadius: 14, style: .continuous)
                .fill(Color.primary.opacity(0.03))
                .overlay(
                    RoundedRectangle(cornerRadius: 14, style: .continuous)
                        .strokeBorder(Color.primary.opacity(0.06), lineWidth: 1)
                )
        )
    }
}
