import SwiftUI

struct MainWindowView: View {
    @EnvironmentObject var engine: TimerEngine
    @EnvironmentObject var store: PersistenceManager
    let onEnterFloatingMode: () -> Void
    let onToggleMainPin: (Bool) -> Void
    let onToggleFillScreen: () -> Void

    @State private var showSidebar: Bool = true

    var body: some View {
        VStack(spacing: 0) {
            unifiedTopBar
            Divider().opacity(0.6)
            Group {
                switch engine.activeTab {
                case .timer:
                    TimerWorkspaceView(showSidebar: $showSidebar)
                case .history:
                    HistoryStatsView()
                }
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .ignoresSafeArea(.container, edges: .top)
        .background(Color(nsColor: .windowBackgroundColor))
        .overlay {
            if let event = engine.celebrationEvent {
                CelebrationOverlayView(event: event, isCompact: false)
                    .id(event.id)
            }
        }
        .sheet(item: $engine.pendingDraft) { draft in
            FinishSessionSheet(draft: draft)
                .environmentObject(engine)
                .environmentObject(store)
        }
    }

    private var unifiedTopBar: some View {
        ZStack {
            // Full-width drag & double-click fill/restore surface
            TitlebarInteractionView(onDoubleClick: onToggleFillScreen)

            HStack(spacing: 10) {
                // Space for macOS traffic lights + sidebar toggle
                HStack(spacing: 8) {
                    if engine.activeTab == .timer {
                        Button {
                            withAnimation(.easeInOut(duration: 0.18)) {
                                showSidebar.toggle()
                            }
                        } label: {
                            Image(systemName: "sidebar.left")
                                .font(.system(size: 13))
                                .foregroundStyle(showSidebar ? Color.primary : Color.secondary)
                                .frame(width: 26, height: 26)
                                .contentShape(Rectangle())
                        }
                        .buttonStyle(.plain)
                        .help(showSidebar ? "隐藏侧边栏（专注模式）" : "显示侧边栏")
                    }
                }
                .padding(.leading, 76)

                Spacer()

                // Minimal Center Tab Switch
                HStack(spacing: 2) {
                    ForEach(MainTab.allCases) { tab in
                        Button {
                            withAnimation(.easeInOut(duration: 0.15)) {
                                engine.activeTab = tab
                            }
                        } label: {
                            Text(tab.rawValue)
                                .font(.system(size: 12.5, weight: engine.activeTab == tab ? .semibold : .regular))
                                .padding(.horizontal, 16)
                                .padding(.vertical, 5)
                                .background(
                                    Capsule()
                                        .fill(engine.activeTab == tab ? Color.primary.opacity(0.09) : Color.clear)
                                )
                                .foregroundStyle(engine.activeTab == tab ? Color.primary : Color.secondary)
                        }
                        .buttonStyle(.plain)
                    }
                }

                Spacer()

                // Clean Right Controls
                HStack(spacing: 4) {
                    Button {
                        engine.soundEnabled.toggle()
                    } label: {
                        Image(systemName: engine.soundEnabled ? "speaker.wave.2" : "speaker.slash")
                            .font(.system(size: 12))
                            .frame(width: 26, height: 26)
                            .foregroundStyle(engine.soundEnabled ? Color.secondary : Color.secondary.opacity(0.45))
                            .contentShape(Rectangle())
                    }
                    .buttonStyle(.plain)
                    .help(engine.soundEnabled ? "关闭提示音" : "开启提示音")

                    Button {
                        engine.alwaysOnTopMainWindow.toggle()
                        onToggleMainPin(engine.alwaysOnTopMainWindow)
                    } label: {
                        Image(systemName: engine.alwaysOnTopMainWindow ? "pin.fill" : "pin")
                            .font(.system(size: 12))
                            .frame(width: 26, height: 26)
                            .foregroundStyle(engine.alwaysOnTopMainWindow ? Color.accentColor : Color.secondary)
                            .contentShape(Rectangle())
                    }
                    .buttonStyle(.plain)
                    .help(engine.alwaysOnTopMainWindow ? "取消窗口置顶" : "窗口置顶")

                    Button {
                        onEnterFloatingMode()
                    } label: {
                        HStack(spacing: 4) {
                            Image(systemName: "pip.enter")
                                .font(.system(size: 11, weight: .medium))
                            Text("悬浮窗")
                                .font(.system(size: 11.5, weight: .medium))
                        }
                        .padding(.horizontal, 9)
                        .padding(.vertical, 4.5)
                        .background(
                            Capsule()
                                .fill(Color.primary.opacity(0.08))
                        )
                        .foregroundStyle(.primary)
                    }
                    .buttonStyle(.plain)
                    .keyboardShortcut("m", modifiers: [.command, .shift])
                    .help("切换置顶迷你悬浮窗 (⌘⇧M)")
                }
                .padding(.trailing, 14)
            }
        }
        .frame(height: 44)
    }
}
