import Foundation
import AppKit
import UniformTypeIdentifiers

@MainActor
final class PersistenceManager: ObservableObject {
    @Published var records: [StudyRecord] = []
    @Published var presets: [PracticePreset] = []

    private let appSupportDir: URL
    private let recordsURL: URL
    private let presetsURL: URL

    init() {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first!
        self.appSupportDir = base.appendingPathComponent("GongkaoTimer", isDirectory: true)
        self.recordsURL = appSupportDir.appendingPathComponent("records.json")
        self.presetsURL = appSupportDir.appendingPathComponent("presets.json")

        ensureDirectory()
        loadAll()
    }

    private func ensureDirectory() {
        try? FileManager.default.createDirectory(at: appSupportDir, withIntermediateDirectories: true)
    }

    func loadAll() {
        // Load Records (and backfill subModule for legacy moduleDrill records)
        if let data = try? Data(contentsOf: recordsURL),
           var decoded = try? JSONDecoder.iso8601.decode([StudyRecord].self, from: data) {
            var migratedRecords = false
            for idx in decoded.indices {
                if decoded[idx].mode == .moduleDrill && decoded[idx].effectiveSubModule == nil {
                    decoded[idx].subModule = decoded[idx].category.inferSubModule(from: decoded[idx].title)
                    migratedRecords = true
                }
            }
            self.records = decoded.sorted { $0.date > $1.date }
            if migratedRecords {
                saveRecords()
            }
        } else {
            self.records = []
        }

        // Load Presets (and ensure moduleDrill presets default to stopwatch)
        if let data = try? Data(contentsOf: presetsURL),
           var decoded = try? JSONDecoder.iso8601.decode([PracticePreset].self, from: data),
           !decoded.isEmpty {
            var migrated = false
            for idx in decoded.indices where decoded[idx].mode == .moduleDrill {
                if decoded[idx].defaultDirection != .stopwatch {
                    decoded[idx].defaultDirection = .stopwatch
                    migrated = true
                }
                if decoded[idx].isBuiltIn,
                   let fresh = PracticePreset.builtInPresets.first(where: { $0.id == decoded[idx].id }) {
                    if decoded[idx].name != fresh.name || decoded[idx].subtitle != fresh.subtitle {
                        decoded[idx].name = fresh.name
                        decoded[idx].subtitle = fresh.subtitle
                        migrated = true
                    }
                }
            }
            self.presets = decoded
            if migrated {
                savePresets()
            }
        } else {
            self.presets = PracticePreset.builtInPresets
            savePresets()
        }
    }

    func addRecord(_ record: StudyRecord) {
        records.insert(record, at: 0)
        saveRecords()
    }

    func deleteRecord(_ record: StudyRecord) {
        records.removeAll { $0.id == record.id }
        saveRecords()
    }

    func updateRecord(_ record: StudyRecord) {
        if let idx = records.firstIndex(where: { $0.id == record.id }) {
            records[idx] = record
            saveRecords()
        }
    }

    func savePreset(_ preset: PracticePreset) {
        if let idx = presets.firstIndex(where: { $0.id == preset.id }) {
            presets[idx] = preset
        } else {
            presets.append(preset)
        }
        savePresets()
    }

    func deletePreset(_ preset: PracticePreset) {
        presets.removeAll { $0.id == preset.id }
        savePresets()
    }

    func resetBuiltInPresets() {
        let customPresets = presets.filter { !$0.isBuiltIn }
        presets = PracticePreset.builtInPresets + customPresets
        savePresets()
    }

    private func saveRecords() {
        ensureDirectory()
        if let data = try? JSONEncoder.iso8601Pretty.encode(records) {
            try? data.write(to: recordsURL, options: .atomic)
        }
    }

    private func savePresets() {
        ensureDirectory()
        if let data = try? JSONEncoder.iso8601Pretty.encode(presets) {
            try? data.write(to: presetsURL, options: .atomic)
        }
    }

    // MARK: - CSV Export

    func exportRecordsToCSV() -> Bool {
        let panel = NSSavePanel()
        panel.title = "导出公考做题计时记录"
        panel.allowedContentTypes = [.commaSeparatedText]
        let formatter = DateFormatter()
        formatter.dateFormat = "yyyyMMdd_HHmm"
        panel.nameFieldStringValue = "公考做题记录_\(formatter.string(from: Date())).csv"
        panel.canCreateDirectories = true

        guard panel.runModal() == .OK, let url = panel.url else {
            return false
        }

        let dateFmt = DateFormatter()
        dateFmt.dateFormat = "yyyy-MM-dd HH:mm"

        var lines: [String] = []
        lines.append("日期,模式,大模块,子模块,练习名称,计时方式,目标时长(分钟),实际耗时(分钟),是否超时,总题数,答对题数,正确率(%),单题均时(秒),分段明细,备注")

        for r in records {
            let dateStr = dateFmt.string(from: r.date)
            let targetMin = String(format: "%.1f", r.targetDurationSeconds / 60.0)
            let actualMin = String(format: "%.1f", r.actualDurationSeconds / 60.0)
            let overtime = r.isOvertime ? "是(+\(TimeFormatterUtil.formatHumanDuration(r.overtimeSeconds)))" : "否"
            let correctStr = r.correctQuestions.map(String.init) ?? ""
            let accStr = r.accuracy.map { String(format: "%.1f", $0 * 100) } ?? ""
            let avgStr = r.averageSecondsPerQuestion.map { String(format: "%.1f", $0) } ?? ""
            let splitStr = r.splits.map { "\($0.label):\(TimeFormatterUtil.formatClock($0.actualSeconds))" }.joined(separator: " | ")

            let row = [
                dateStr,
                r.mode.rawValue,
                r.category.rawValue,
                r.effectiveSubModule ?? "",
                r.title,
                r.direction.rawValue,
                targetMin,
                actualMin,
                overtime,
                "\(r.totalQuestions)",
                correctStr,
                accStr,
                avgStr,
                splitStr,
                r.note
            ].map(csvEscape).joined(separator: ",")
            lines.append(row)
        }

        // UTF-8 BOM for seamless Excel compatibility in Chinese
        let csvContent = "\u{FEFF}" + lines.joined(separator: "\n")
        do {
            try csvContent.write(to: url, atomically: true, encoding: .utf8)
            return true
        } catch {
            return false
        }
    }

    private func csvEscape(_ text: String) -> String {
        let escaped = text.replacingOccurrences(of: "\"", with: "\"\"")
        if escaped.contains(",") || escaped.contains("\n") || escaped.contains("\"") {
            return "\"\(escaped)\""
        }
        return escaped
    }
}

private extension JSONEncoder {
    static var iso8601Pretty: JSONEncoder {
        let enc = JSONEncoder()
        enc.dateEncodingStrategy = .iso8601
        enc.outputFormatting = [.prettyPrinted, .sortedKeys]
        return enc
    }
}

private extension JSONDecoder {
    static var iso8601: JSONDecoder {
        let dec = JSONDecoder()
        dec.dateDecodingStrategy = .iso8601
        return dec
    }
}
