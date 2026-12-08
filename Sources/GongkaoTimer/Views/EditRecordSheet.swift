import SwiftUI

struct EditRecordSheet: View {
    @Environment(\.dismiss) var dismiss

    let record: StudyRecord
    let onSave: (StudyRecord) -> Void

    @State private var title: String
    @State private var category: ModuleCategory
    @State private var subModule: String
    @State private var totalQuestionsText: String
    @State private var correctQuestionsText: String
    @State private var durationMinutesText: String
    @State private var durationSecondsText: String
    @State private var note: String

    init(record: StudyRecord, onSave: @escaping (StudyRecord) -> Void) {
        self.record = record
        self.onSave = onSave
        _title = State(initialValue: record.title)
        _category = State(initialValue: record.category)
        _subModule = State(initialValue: record.effectiveSubModule ?? record.category.defaultSubModule)
        _totalQuestionsText = State(initialValue: record.totalQuestions > 0 ? "\(record.totalQuestions)" : "")
        _correctQuestionsText = State(initialValue: record.correctQuestions.map(String.init) ?? "")
        let totalSec = Int(record.actualDurationSeconds.rounded())
        _durationMinutesText = State(initialValue: "\(totalSec / 60)")
        _durationSecondsText = State(initialValue: "\(totalSec % 60)")
        _note = State(initialValue: record.note)
    }

    private var availableSubModules: [String] {
        var list = category.subModules
        if !subModule.isEmpty && !list.contains(subModule) {
            list.append(subModule)
        }
        return list
    }

    private var parsedTotal: Int {
        max(0, Int(totalQuestionsText.trimmingCharacters(in: .whitespaces)) ?? 0)
    }

    private var parsedCorrect: Int? {
        let trimmed = correctQuestionsText.trimmingCharacters(in: .whitespaces)
        guard !trimmed.isEmpty, let val = Int(trimmed) else { return nil }
        if parsedTotal > 0 {
            return max(0, min(parsedTotal, val))
        }
        return max(0, val)
    }

    private var parsedDurationSeconds: TimeInterval {
        let m = max(0, Int(durationMinutesText.trimmingCharacters(in: .whitespaces)) ?? 0)
        let s = max(0, min(59, Int(durationSecondsText.trimmingCharacters(in: .whitespaces)) ?? 0))
        return max(1, TimeInterval(m * 60 + s))
    }

    private var accuracyText: String {
        guard let c = parsedCorrect, parsedTotal > 0 else { return "--" }
        return String(format: "%.1f%%", (Double(c) / Double(parsedTotal)) * 100)
    }

    private var perQuestionText: String {
        guard parsedTotal > 0 else { return "--" }
        return TimeFormatterUtil.formatPerQuestion(parsedDurationSeconds / Double(parsedTotal))
    }

    var body: some View {
        VStack(spacing: 0) {
            // Header
            HStack {
                VStack(alignment: .leading, spacing: 2) {
                    Text("编辑练习记录")
                        .font(.system(size: 16, weight: .bold))
                    Text(formattedDate)
                        .font(.system(size: 11.5))
                        .foregroundStyle(.secondary)
                }
                Spacer()
                Text(record.mode.rawValue)
                    .font(.system(size: 11, weight: .medium))
                    .foregroundStyle(.secondary)
                    .padding(.horizontal, 9)
                    .padding(.vertical, 3)
                    .background(Capsule().fill(Color.primary.opacity(0.06)))
            }
            .padding(18)

            Divider().opacity(0.6)

            ScrollView {
                VStack(alignment: .leading, spacing: 14) {
                    // Live Preview Strip
                    HStack(spacing: 0) {
                        previewMetric(label: "正确率", value: accuracyText, highlight: parsedCorrect != nil && parsedTotal > 0)
                        Divider().frame(height: 26)
                        previewMetric(label: "单题均时", value: perQuestionText, highlight: false)
                        Divider().frame(height: 26)
                        previewMetric(
                            label: "实际耗时",
                            value: TimeFormatterUtil.formatClock(parsedDurationSeconds, alwaysShowHours: parsedDurationSeconds >= 3600),
                            highlight: false
                        )
                    }
                    .padding(.vertical, 10)
                    .background(
                        RoundedRectangle(cornerRadius: 10, style: .continuous)
                            .fill(Color.primary.opacity(0.035))
                    )

                    // Name, Category & Sub-Module
                    VStack(alignment: .leading, spacing: 5) {
                        Text("练习名称")
                            .font(.system(size: 12, weight: .medium))
                            .foregroundStyle(.secondary)
                        TextField("输入练习名称", text: $title)
                            .textFieldStyle(.roundedBorder)
                    }

                    HStack(spacing: 12) {
                        VStack(alignment: .leading, spacing: 5) {
                            Text("大模块")
                                .font(.system(size: 12, weight: .medium))
                                .foregroundStyle(.secondary)
                            Picker("", selection: $category) {
                                ForEach(ModuleCategory.allCases) { cat in
                                    Text(cat.rawValue).tag(cat)
                                }
                            }
                            .labelsHidden()
                            .frame(maxWidth: .infinity)
                            .onChange(of: category) { _, newCat in
                                if !newCat.subModules.contains(subModule) {
                                    subModule = newCat.defaultSubModule
                                }
                            }
                        }

                        VStack(alignment: .leading, spacing: 5) {
                            Text("子模块")
                                .font(.system(size: 12, weight: .medium))
                                .foregroundStyle(.secondary)
                            Picker("", selection: $subModule) {
                                ForEach(availableSubModules, id: \.self) { sub in
                                    Text(sub).tag(sub)
                                }
                            }
                            .labelsHidden()
                            .frame(maxWidth: .infinity)
                        }
                    }

                    // Question Count & Correct Count
                    HStack(spacing: 12) {
                        VStack(alignment: .leading, spacing: 5) {
                            Text("总题数")
                                .font(.system(size: 12, weight: .medium))
                                .foregroundStyle(.secondary)
                            TextField("例如：20", text: $totalQuestionsText)
                                .textFieldStyle(.roundedBorder)
                        }

                        VStack(alignment: .leading, spacing: 5) {
                            Text("答对题数（留空则不计正确率）")
                                .font(.system(size: 12, weight: .medium))
                                .foregroundStyle(.secondary)
                            TextField("例如：16", text: $correctQuestionsText)
                                .textFieldStyle(.roundedBorder)
                        }
                    }

                    // Actual Duration
                    VStack(alignment: .leading, spacing: 5) {
                        Text("实际耗时")
                            .font(.system(size: 12, weight: .medium))
                            .foregroundStyle(.secondary)
                        HStack(spacing: 8) {
                            TextField("0", text: $durationMinutesText)
                                .textFieldStyle(.roundedBorder)
                                .frame(width: 72)
                            Text("分")
                                .font(.system(size: 12.5))
                                .foregroundStyle(.secondary)
                            TextField("0", text: $durationSecondsText)
                                .textFieldStyle(.roundedBorder)
                                .frame(width: 64)
                            Text("秒")
                                .font(.system(size: 12.5))
                                .foregroundStyle(.secondary)
                            Spacer()
                        }
                    }

                    // Note
                    VStack(alignment: .leading, spacing: 5) {
                        Text("复盘备注")
                            .font(.system(size: 12, weight: .medium))
                            .foregroundStyle(.secondary)
                        TextField("记录错题原因、时间分配问题或改进点…", text: $note, axis: .vertical)
                            .lineLimit(2...4)
                            .textFieldStyle(.roundedBorder)
                    }
                }
                .padding(18)
            }

            Divider().opacity(0.6)

            HStack {
                Button("取消") { dismiss() }
                Spacer()
                Button("保存修改") {
                    saveChanges()
                }
                .buttonStyle(.borderedProminent)
                .keyboardShortcut(.return, modifiers: [.command])
            }
            .padding(16)
        }
        .frame(width: 460, height: 470)
    }

    private var formattedDate: String {
        let fmt = DateFormatter()
        fmt.dateFormat = "yyyy-MM-dd HH:mm"
        return fmt.string(from: record.date)
    }

    private func previewMetric(label: String, value: String, highlight: Bool) -> some View {
        VStack(spacing: 2) {
            Text(value)
                .font(.system(size: 15, weight: .semibold).monospacedDigit())
                .foregroundStyle(highlight ? .green : .primary)
            Text(label)
                .font(.system(size: 10.5))
                .foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity)
    }

    private func saveChanges() {
        var updated = record
        let trimmedTitle = title.trimmingCharacters(in: .whitespacesAndNewlines)
        updated.title = trimmedTitle.isEmpty ? record.title : trimmedTitle
        updated.category = category
        updated.subModule = subModule
        updated.totalQuestions = parsedTotal
        updated.correctQuestions = parsedCorrect
        updated.actualDurationSeconds = parsedDurationSeconds
        updated.note = note.trimmingCharacters(in: .whitespacesAndNewlines)
        onSave(updated)
        dismiss()
    }
}
