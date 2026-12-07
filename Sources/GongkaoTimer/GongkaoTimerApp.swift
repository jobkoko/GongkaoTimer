import AppKit
import SwiftUI

@main
final class GongkaoTimerMain {
    static func main() {
        let app = NSApplication.shared
        let delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.regular)
        app.run()
    }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var engine: TimerEngine!
    private var store: PersistenceManager!
    private var coordinator: WindowCoordinator!

    func applicationDidFinishLaunching(_ notification: Notification) {
        store = PersistenceManager()
        engine = TimerEngine()
        if let firstExam = store.presets.first(where: { $0.mode == .examPaper }) {
            engine.applyPreset(firstExam)
        }
        coordinator = WindowCoordinator(engine: engine, store: store)
        setupMainMenu()
        coordinator.showMainWindow()
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        if !flag {
            if engine.isFloatingMiniMode {
                coordinator.exitFloatingMiniMode()
            } else {
                coordinator.showMainWindow()
            }
        }
        return true
    }

    private func setupMainMenu() {
        let mainMenu = NSMenu()

        // App Menu
        let appMenuItem = NSMenuItem()
        mainMenu.addItem(appMenuItem)
        let appMenu = NSMenu()
        appMenuItem.submenu = appMenu

        appMenu.addItem(withTitle: "关于公考计时器", action: #selector(NSApplication.orderFrontStandardAboutPanel(_:)), keyEquivalent: "")
        appMenu.addItem(NSMenuItem.separator())
        appMenu.addItem(withTitle: "隐藏公考计时器", action: #selector(NSApplication.hide(_:)), keyEquivalent: "h")
        appMenu.addItem(NSMenuItem.separator())
        appMenu.addItem(withTitle: "退出公考计时器", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")

        // Edit Menu (enables Copy/Paste/Select All in text fields!)
        let editMenuItem = NSMenuItem()
        mainMenu.addItem(editMenuItem)
        let editMenu = NSMenu(title: "编辑")
        editMenuItem.submenu = editMenu
        editMenu.addItem(withTitle: "撤销", action: Selector(("undo:")), keyEquivalent: "z")
        editMenu.addItem(withTitle: "重做", action: Selector(("redo:")), keyEquivalent: "Z")
        editMenu.addItem(NSMenuItem.separator())
        editMenu.addItem(withTitle: "剪切", action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        editMenu.addItem(withTitle: "拷贝", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        editMenu.addItem(withTitle: "粘贴", action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        editMenu.addItem(withTitle: "全选", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")

        // Window Menu
        let windowMenuItem = NSMenuItem()
        mainMenu.addItem(windowMenuItem)
        let windowMenu = NSMenu(title: "窗口")
        windowMenuItem.submenu = windowMenu
        windowMenu.addItem(withTitle: "最小化", action: #selector(NSWindow.performMiniaturize(_:)), keyEquivalent: "m")
        let toggleMiniItem = NSMenuItem(title: "切换迷你悬浮窗", action: #selector(toggleMiniWindow), keyEquivalent: "m")
        toggleMiniItem.keyEquivalentModifierMask = [.command, .shift]
        windowMenu.addItem(toggleMiniItem)

        NSApp.mainMenu = mainMenu
    }

    @objc private func toggleMiniWindow() {
        if engine.isFloatingMiniMode {
            coordinator.exitFloatingMiniMode()
        } else {
            coordinator.enterFloatingMiniMode()
        }
    }
}
