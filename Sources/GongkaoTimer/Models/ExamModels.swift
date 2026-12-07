import Foundation
import SwiftUI

// MARK: - Core Enums

enum PracticeMode: String, Codable, CaseIterable, Identifiable {
    case examPaper = "套卷模式"
    case moduleDrill = "模块刷题"

    var id: String { rawValue }

    var icon: String {
        switch self {
        case .examPaper: return "doc.text.fill"
        case .moduleDrill: return "square.grid.2x2.fill"
        }
    }
}

enum TimerCountDirection: String, Codable, CaseIterable, Identifiable {
    case countdown = "倒计时"
    case stopwatch = "正计时"

    var id: String { rawValue }
}

enum ModuleCategory: String, Codable, CaseIterable, Identifiable {
    case xingcePaper = "行测套卷"
    case shenlunPaper = "申论套卷"
    case yanyu = "言语理解"
    case panduan = "判断推理"
    case ziliao = "资料分析"
    case shuliang = "数量关系"
    case changshi = "常识/政治"
    case shenlunDrill = "申论专项"
    case custom = "自定义"

    var id: String { rawValue }

    var color: Color {
        switch self {
        case .xingcePaper: return Color(red: 0.16, green: 0.45, blue: 0.88)
        case .shenlunPaper: return Color(red: 0.56, green: 0.30, blue: 0.78)
        case .yanyu: return Color(red: 0.15, green: 0.62, blue: 0.55)
        case .panduan: return Color(red: 0.25, green: 0.48, blue: 0.86)
        case .ziliao: return Color(red: 0.88, green: 0.46, blue: 0.16)
        case .shuliang: return Color(red: 0.82, green: 0.26, blue: 0.36)
        case .changshi: return Color(red: 0.45, green: 0.56, blue: 0.22)
        case .shenlunDrill: return Color(red: 0.62, green: 0.38, blue: 0.76)
        case .custom: return Color.secondary
        }
    }

    var shortName: String {
        switch self {
        case .xingcePaper: return "行测套卷"
        case .shenlunPaper: return "申论套卷"
        case .yanyu: return "言语"
        case .panduan: return "判断"
        case .ziliao: return "资料"
        case .shuliang: return "数量"
        case .changshi: return "常识"
        case .shenlunDrill: return "申论"
        case .custom: return "自定义"
        }
    }
}

// MARK: - Exam Segment (套卷分段节奏)

struct ExamSegment: Identifiable, Codable, Hashable {
    var id: UUID = UUID()
    var name: String
    var plannedMinutes: Int
    var questionCount: Int

    var plannedSeconds: TimeInterval {
        TimeInterval(plannedMinutes * 60)
    }
}

// MARK: - Practice Preset (套卷或模块预设)

struct PracticePreset: Identifiable, Codable, Hashable {
    var id: UUID = UUID()
    var name: String
    var subtitle: String
    var mode: PracticeMode
    var category: ModuleCategory
    var durationMinutes: Int
    var questionCount: Int
    var defaultDirection: TimerCountDirection = .countdown
    var segments: [ExamSegment] = []
    var isBuiltIn: Bool = false

    var durationSeconds: TimeInterval {
        TimeInterval(durationMinutes * 60)
    }

    var targetSecondsPerQuestion: TimeInterval? {
        guard questionCount > 0, durationMinutes > 0 else { return nil }
        return durationSeconds / Double(questionCount)
    }

    // MARK: Built-in Civil Service Exam Presets

    static let builtInPresets: [PracticePreset] = [
        // 套卷模式
        PracticePreset(
            id: UUID(uuidString: "11111111-1111-1111-1111-111111111101")!,
            name: "行测 · 国考标准套卷",
            subtitle: "120 分钟 · 135 题 · 含六段节奏建议",
            mode: .examPaper,
            category: .xingcePaper,
            durationMinutes: 120,
            questionCount: 135,
            defaultDirection: .countdown,
            segments: [
                ExamSegment(name: "政治理论与常识", plannedMinutes: 12, questionCount: 35),
                ExamSegment(name: "言语理解与表达", plannedMinutes: 28, questionCount: 30),
                ExamSegment(name: "判断推理", plannedMinutes: 35, questionCount: 35),
                ExamSegment(name: "资料分析", plannedMinutes: 25, questionCount: 20),
                ExamSegment(name: "数量关系", plannedMinutes: 15, questionCount: 15),
                ExamSegment(name: "涂卡与复核", plannedMinutes: 5, questionCount: 0)
            ],
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "11111111-1111-1111-1111-111111111102")!,
            name: "行测 · 省考联考套卷",
            subtitle: "120 分钟 · 120 题 · 含五段节奏建议",
            mode: .examPaper,
            category: .xingcePaper,
            durationMinutes: 120,
            questionCount: 120,
            defaultDirection: .countdown,
            segments: [
                ExamSegment(name: "常识判断", plannedMinutes: 10, questionCount: 20),
                ExamSegment(name: "言语理解", plannedMinutes: 32, questionCount: 35),
                ExamSegment(name: "判断推理", plannedMinutes: 35, questionCount: 35),
                ExamSegment(name: "资料分析", plannedMinutes: 25, questionCount: 20),
                ExamSegment(name: "数量关系与涂卡", plannedMinutes: 18, questionCount: 10)
            ],
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "11111111-1111-1111-1111-111111111103")!,
            name: "行测 · 90分钟紧凑卷",
            subtitle: "90 分钟 · 100 题 · 广东/江苏/模考冲刺",
            mode: .examPaper,
            category: .xingcePaper,
            durationMinutes: 90,
            questionCount: 100,
            defaultDirection: .countdown,
            segments: [
                ExamSegment(name: "常识判断", plannedMinutes: 8, questionCount: 15),
                ExamSegment(name: "言语理解", plannedMinutes: 22, questionCount: 25),
                ExamSegment(name: "判断推理", plannedMinutes: 27, questionCount: 30),
                ExamSegment(name: "资料分析", plannedMinutes: 20, questionCount: 20),
                ExamSegment(name: "数量与检查", plannedMinutes: 13, questionCount: 10)
            ],
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "11111111-1111-1111-1111-111111111104")!,
            name: "申论 · 国考套卷",
            subtitle: "180 分钟 · 5 题 · 阅读+小题+大作文",
            mode: .examPaper,
            category: .shenlunPaper,
            durationMinutes: 180,
            questionCount: 5,
            defaultDirection: .countdown,
            segments: [
                ExamSegment(name: "审题与精读材料", plannedMinutes: 25, questionCount: 0),
                ExamSegment(name: "前三道小题作答", plannedMinutes: 65, questionCount: 3),
                ExamSegment(name: "公文/应用文写作", plannedMinutes: 30, questionCount: 1),
                ExamSegment(name: "大作文立意与写作", plannedMinutes: 55, questionCount: 1),
                ExamSegment(name: "通读检查字迹", plannedMinutes: 5, questionCount: 0)
            ],
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "11111111-1111-1111-1111-111111111105")!,
            name: "申论 · 省考套卷",
            subtitle: "150 分钟 · 4 题 · 省考标准时长",
            mode: .examPaper,
            category: .shenlunPaper,
            durationMinutes: 150,
            questionCount: 4,
            defaultDirection: .countdown,
            segments: [
                ExamSegment(name: "审题与阅读材料", plannedMinutes: 20, questionCount: 0),
                ExamSegment(name: "小题与公文作答", plannedMinutes: 70, questionCount: 3),
                ExamSegment(name: "大作文写作", plannedMinutes: 55, questionCount: 1),
                ExamSegment(name: "检查核对", plannedMinutes: 5, questionCount: 0)
            ],
            isBuiltIn: true
        ),

        // 模块刷题模式（秒表计时）
        PracticePreset(
            id: UUID(uuidString: "22222222-2222-2222-2222-222222222201")!,
            name: "言语理解",
            subtitle: "秒表计时 · 建议 20 题",
            mode: .moduleDrill,
            category: .yanyu,
            durationMinutes: 18,
            questionCount: 20,
            defaultDirection: .stopwatch,
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "22222222-2222-2222-2222-222222222202")!,
            name: "判断推理",
            subtitle: "秒表计时 · 建议 20 题",
            mode: .moduleDrill,
            category: .panduan,
            durationMinutes: 18,
            questionCount: 20,
            defaultDirection: .stopwatch,
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "22222222-2222-2222-2222-222222222203")!,
            name: "资料分析",
            subtitle: "秒表计时 · 建议 20 题（4篇）",
            mode: .moduleDrill,
            category: .ziliao,
            durationMinutes: 25,
            questionCount: 20,
            defaultDirection: .stopwatch,
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "22222222-2222-2222-2222-222222222204")!,
            name: "数量关系",
            subtitle: "秒表计时 · 建议 10 题",
            mode: .moduleDrill,
            category: .shuliang,
            durationMinutes: 15,
            questionCount: 10,
            defaultDirection: .stopwatch,
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "22222222-2222-2222-2222-222222222205")!,
            name: "常识 / 政治理论",
            subtitle: "秒表计时 · 建议 20 题",
            mode: .moduleDrill,
            category: .changshi,
            durationMinutes: 10,
            questionCount: 20,
            defaultDirection: .stopwatch,
            isBuiltIn: true
        ),
        PracticePreset(
            id: UUID(uuidString: "22222222-2222-2222-2222-222222222206")!,
            name: "申论专项",
            subtitle: "秒表计时 · 小题或公文精练",
            mode: .moduleDrill,
            category: .shenlunDrill,
            durationMinutes: 35,
            questionCount: 1,
            defaultDirection: .stopwatch,
            isBuiltIn: true
        )
    ]
}

// MARK: - Split / Lap Record (分段/单题打点)

struct SplitRecord: Identifiable, Codable, Hashable {
    var id: UUID = UUID()
    var label: String
    var actualSeconds: TimeInterval
    var plannedSeconds: TimeInterval?
    var cumulativeSeconds: TimeInterval

    var deltaSeconds: TimeInterval? {
        guard let planned = plannedSeconds else { return nil }
        return actualSeconds - planned
    }
}

// MARK: - Study Record (历史记录)

struct StudyRecord: Identifiable, Codable, Hashable {
    var id: UUID = UUID()
    var date: Date
    var title: String
    var mode: PracticeMode
    var category: ModuleCategory
    var direction: TimerCountDirection
    var targetDurationSeconds: TimeInterval
    var actualDurationSeconds: TimeInterval
    var totalQuestions: Int
    var correctQuestions: Int?
    var splits: [SplitRecord]
    var note: String

    var accuracy: Double? {
        guard let correct = correctQuestions, totalQuestions > 0 else { return nil }
        return Double(correct) / Double(totalQuestions)
    }

    var averageSecondsPerQuestion: TimeInterval? {
        guard totalQuestions > 0 else { return nil }
        return actualDurationSeconds / Double(totalQuestions)
    }

    var isOvertime: Bool {
        direction == .countdown && targetDurationSeconds > 0 && actualDurationSeconds > targetDurationSeconds
    }

    var overtimeSeconds: TimeInterval {
        max(0, actualDurationSeconds - targetDurationSeconds)
    }
}

// MARK: - Time Formatting Utilities

enum TimeFormatterUtil {
    static func formatClock(_ seconds: TimeInterval, alwaysShowHours: Bool = false) -> String {
        let isNegative = seconds < 0
        let absSec = Int(abs(seconds).rounded(.down))
        let h = absSec / 3600
        let m = (absSec % 3600) / 60
        let s = absSec % 60
        let sign = isNegative ? "-" : ""
        if h > 0 || alwaysShowHours {
            return String(format: "%@%02d:%02d:%02d", sign, h, m, s)
        } else {
            return String(format: "%@%02d:%02d", sign, m, s)
        }
    }

    static func formatStopwatch(_ seconds: TimeInterval) -> String {
        let clamped = max(0, seconds)
        let totalCentis = Int((clamped * 100).rounded(.down))
        let h = totalCentis / 360000
        let m = (totalCentis % 360000) / 6000
        let s = (totalCentis % 6000) / 100
        let c = totalCentis % 100
        if h > 0 {
            return String(format: "%02d:%02d:%02d.%02d", h, m, s, c)
        }
        return String(format: "%02d:%02d.%02d", m, s, c)
    }

    static func formatHumanDuration(_ seconds: TimeInterval) -> String {
        let total = Int(seconds.rounded())
        let h = total / 3600
        let m = (total % 3600) / 60
        let s = total % 60
        if h > 0 {
            return "\(h)小时\(m)分"
        } else if m > 0 {
            return s > 0 ? "\(m)分\(s)秒" : "\(m)分钟"
        } else {
            return "\(s)秒"
        }
    }

    static func formatPerQuestion(_ seconds: TimeInterval) -> String {
        let total = Int(seconds.rounded())
        if total >= 60 {
            let m = total / 60
            let s = total % 60
            return s > 0 ? "\(m)分\(s)秒/题" : "\(m)分/题"
        }
        return "\(total)秒/题"
    }

    static func formatDelta(_ seconds: TimeInterval) -> String {
        let rounded = Int(seconds.rounded())
        if rounded == 0 { return "刚好达标" }
        let absVal = abs(rounded)
        let m = absVal / 60
        let s = absVal % 60
        let text = m > 0 ? (s > 0 ? "\(m)分\(s)秒" : "\(m)分") : "\(s)秒"
        return rounded > 0 ? "慢 \(text)" : "快 \(text)"
    }
}
