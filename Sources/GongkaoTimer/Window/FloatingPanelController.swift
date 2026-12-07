import AppKit
import SwiftUI

final class DraggableFloatingPanel: NSPanel {
    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { false }
}

final class MainTimerWindow: NSWindow {
    var onZoomRequested: (() -> Void)?

    override func zoom(_ sender: Any?) {
        if let onZoomRequested {
            onZoomRequested()
        } else {
            super.zoom(sender)
        }
    }
}

/// Transparent AppKit view placed behind the top bar:
/// - Single drag moves the window smoothly
/// - Double-click toggles filling the screen / restoring previous size
struct TitlebarInteractionView: NSViewRepresentable {
    let onDoubleClick: () -> Void

    func makeNSView(context: Context) -> TitlebarDragNSView {
        let view = TitlebarDragNSView()
        view.onDoubleClick = onDoubleClick
        return view
    }

    func updateNSView(_ nsView: TitlebarDragNSView, context: Context) {
        nsView.onDoubleClick = onDoubleClick
    }
}

final class TitlebarDragNSView: NSView {
    var onDoubleClick: (() -> Void)?

    override var mouseDownCanMoveWindow: Bool { true }

    override func mouseDown(with event: NSEvent) {
        if event.clickCount == 2 {
            onDoubleClick?()
        } else {
            window?.performDrag(with: event)
        }
    }
}

@MainActor
final class WindowCoordinator: NSObject, NSWindowDelegate {
    let engine: TimerEngine
    let store: PersistenceManager

    private var mainWindow: NSWindow?
    private var floatingPanel: DraggableFloatingPanel?
    private var savedFloatingOrigin: NSPoint?
    private var savedNormalFrame: NSRect?
    private var lastZoomToggleDate: Date = .distantPast
    private var keyMonitor: Any?

    init(engine: TimerEngine, store: PersistenceManager) {
        self.engine = engine
        self.store = store
        super.init()
        installKeyboardMonitor()
    }

    private func installKeyboardMonitor() {
        keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self else { return event }
            if let responder = NSApp.keyWindow?.firstResponder, responder is NSTextView {
                return event
            }
            if let keyWin = NSApp.keyWindow, !keyWin.sheets.isEmpty {
                return event
            }
            if self.engine.pendingDraft != nil {
                return event
            }
            let modifiers = event.modifierFlags.intersection(.deviceIndependentFlagsMask)
            guard modifiers.isEmpty else { return event }

            switch event.keyCode {
            case 49: // Space
                if self.engine.activeTab == .timer {
                    Task { @MainActor in self.engine.startOrToggle() }
                    return nil
                }
                return event
            case 36, 76: // Return / Enter
                if self.engine.activeTab == .timer && self.engine.runState != .idle {
                    Task { @MainActor in self.engine.recordSplitOrNextSegment() }
                    return nil
                }
                return event
            default:
                return event
            }
        }
    }

    func showMainWindow() {
        if let mainWindow {
            mainWindow.makeKeyAndOrderFront(nil)
            NSApp.activate(ignoringOtherApps: true)
            return
        }

        let rootView = MainWindowView(
            onEnterFloatingMode: { [weak self] in
                self?.enterFloatingMiniMode()
            },
            onToggleMainPin: { [weak self] pinned in
                self?.setMainWindowPinned(pinned)
            },
            onToggleFillScreen: { [weak self] in
                self?.toggleFillScreen()
            }
        )
        .environmentObject(engine)
        .environmentObject(store)

        let hosting = NSHostingController(rootView: rootView)
        let window = MainTimerWindow(
            contentRect: NSRect(x: 0, y: 0, width: 880, height: 600),
            styleMask: [.titled, .closable, .miniaturizable, .resizable, .fullSizeContentView],
            backing: .buffered,
            defer: false
        )
        window.onZoomRequested = { [weak self] in
            self?.toggleFillScreen()
        }
        window.title = "公考计时器"
        window.titleVisibility = .hidden
        window.titlebarAppearsTransparent = true
        window.minSize = NSSize(width: 640, height: 480)
        window.contentViewController = hosting
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.center()
        window.makeKeyAndOrderFront(nil)

        self.mainWindow = window
        self.savedNormalFrame = window.frame
        NSApp.activate(ignoringOtherApps: true)
    }

    func toggleFillScreen() {
        let now = Date()
        guard now.timeIntervalSince(lastZoomToggleDate) > 0.25 else { return }
        lastZoomToggleDate = now

        guard let window = mainWindow, let screen = window.screen ?? NSScreen.main else { return }
        let visible = screen.visibleFrame

        // Consider "filled" if within 16pt of screen's visible frame on all edges
        let isFilled =
            abs(window.frame.width - visible.width) < 16 &&
            abs(window.frame.height - visible.height) < 16 &&
            abs(window.frame.minX - visible.minX) < 16 &&
            abs(window.frame.minY - visible.minY) < 16

        if isFilled {
            let target = savedNormalFrame ?? NSRect(
                x: visible.midX - 440,
                y: visible.midY - 300,
                width: 880,
                height: 600
            )
            window.setFrame(target, display: true, animate: true)
        } else {
            savedNormalFrame = window.frame
            window.setFrame(visible, display: true, animate: true)
        }
    }

    func setMainWindowPinned(_ pinned: Bool) {
        mainWindow?.level = pinned ? .floating : .normal
    }

    func enterFloatingMiniMode() {
        engine.isFloatingMiniMode = true
        mainWindow?.orderOut(nil)

        if floatingPanel == nil {
            let miniView = FloatingMiniView(
                onReturnToMain: { [weak self] in
                    self?.exitFloatingMiniMode()
                },
                onFinishAndReturn: { [weak self] in
                    guard let self else { return }
                    self.exitFloatingMiniMode()
                    self.engine.finishAndPrepareSave()
                }
            )
            .environmentObject(engine)

            let hosting = NSHostingController(rootView: miniView)
            hosting.view.wantsLayer = true
            hosting.view.layer?.backgroundColor = NSColor.clear.cgColor

            let panel = DraggableFloatingPanel(
                contentRect: NSRect(x: 0, y: 0, width: 268, height: 96),
                styleMask: [.borderless, .nonactivatingPanel],
                backing: .buffered,
                defer: false
            )
            panel.isOpaque = false
            panel.backgroundColor = .clear
            panel.hasShadow = true
            panel.level = .floating
            panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
            panel.isMovableByWindowBackground = true
            panel.hidesOnDeactivate = false
            panel.contentViewController = hosting
            panel.isReleasedWhenClosed = false

            if let origin = savedFloatingOrigin {
                panel.setFrameOrigin(origin)
            } else if let screen = NSScreen.main {
                let visible = screen.visibleFrame
                let x = visible.maxX - 292
                let y = visible.maxY - 116
                panel.setFrameOrigin(NSPoint(x: x, y: y))
            }

            self.floatingPanel = panel
        }

        floatingPanel?.orderFrontRegardless()
    }

    func exitFloatingMiniMode() {
        engine.isFloatingMiniMode = false
        if let panel = floatingPanel {
            savedFloatingOrigin = panel.frame.origin
            panel.orderOut(nil)
        }
        showMainWindow()
    }

    // MARK: - NSWindowDelegate

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        if sender === mainWindow {
            NSApp.terminate(nil)
        }
        return true
    }
}
