import SwiftUI

struct FinishSessionSheet: View {
    @EnvironmentObject var engine: TimerEngine
    @EnvironmentObject var store: PersistenceManager
    @Environment(\.dismiss) var dismiss

    let draft: PendingSessionDraft

    @State private var title: String
    @State private var subModule: String
    @State private var totalQuestionsText: String
    @State private var correctQuestionsText: String = ""
    @State private var note: String = ""

    init(draft: PendingSessionDraft) {
        self.draft = draft
        _title = State(initialValue: draft.title)
        _subModule = State(initialValue: draft.subModule ?? draft.category.defaultSubModule)
        _totalQuestionsText = State(initialValue: draft.totalQuestions > 0 ? "\(draft.totalQuestions)" : "")
    }

    private var parsedTotal: Int {
        Int(totalQuestionsText.trimmingCharacters(in: .whitespaces)) ?? 0
    }

    private var parsedCorrect: Int? {
        let trimmed = correctQuestionsText.trimmingCharacters(in: .whitespaces)
        guard !trimmed.isEmpty, let val = Int(trimmed) else { return nil }
        return max(0, min(parsedTotal > 0 ? parsedTotal : val, val))
    }

    private var accuracyText: String? {
        guard let correct = parsedCorrect, parsedTotal > 0 else { return nil }
        return String(format: "%.1f%%", (Double(correct) / Double(parsedTotal)) * 100)
    }

    var body: some View {
        VStack(spacing: 0) {
            // Header
            HStack {
                VStack(alignment: .leading, spacing: 3) {
                    Text("交卷复盘 · 保存计时记录")
                        .font(.system(size: 17, weight: .bold))
                    Text("\(draft.mode.rawValue) · \(draft.category.rawValue)")
                        .font(.system(size: 12))
                        .foregroundStyle(.secondary)
                }
                Spacer()
                Image(systemName: "checkmark.seal.fill")
                    .font(.system(size: 26))
                    .foregroundStyle(.green)
            }
            .padding(20)

            Divider()

            ScrollView {
                VStack(alignment: .leading, spacing: 16) {
                    // Summary Cards
                    HStack(spacing: 12) {
                        summaryTile(
                            label: "实际总耗时",
                            value: TimeFormatterUtil.formatClock(draft.actualDurationSeconds, alwaysShowHours: draft.actualDurationSeconds >= 3600),
                            accent: .accentColor
                        )
                        if draft.targetDurationSeconds > 0 {
                            let diff = draft.actualDurationSeconds - draft.targetDurationSeconds
                            summaryTile(
                                label: diff > 0 ? "超出限时" : "提前完成",
                                value: TimeFormatterUtil.formatHumanDuration(abs(diff)),
                                accent: diff > 0 ? .red : .green
                            )
                        }
                        if parsedTotal > 0 {
                            summaryTile(
                                label: "单题平均用时",
                                value: TimeFormatterUtil.formatPerQuestion(draft.actualDurationSeconds / Double(parsedTotal)),
                                accent: .primary
                            )
                        }
                    }

                    // Input Fields
                    VStack(alignment: .leading, spacing: 12) {
                        HStack(spacing: 12) {
                            VStack(alignment: .leading, spacing: 5) {
                                Text("本次练习名称")
                                    .font(.system(size: 12, weight: .medium))
                                    .foregroundStyle(.secondary)
                                TextField("例如：2025国考地市级真题 / 粉笔资料专项", text: $title)
                                    .textFieldStyle(.roundedBorder)
                            }

                            if draft.mode == .moduleDrill {
                                VStack(alignment: .leading, spacing: 5) {
                                    Text("子模块")
                                        .font(.system(size: 12, weight: .medium))
                                        .foregroundStyle(.secondary)
                                    Picker("", selection: $subModule) {
                                        ForEach(draft.category.subModules, id: \.self) { sub in
                                            Text(sub).tag(sub)
                                        }
                                    }
                                    .labelsHidden()
                                    .frame(width: 126)
                                }
                            }
                        }

                        HStack(spacing: 14) {
                            VStack(alignment: .leading, spacing: 5) {
                                Text("总题数")
                                    .font(.system(size: 12, weight: .medium))
                                    .foregroundStyle(.secondary)
                                TextField("选填", text: $totalQuestionsText)
                                    .textFieldStyle(.roundedBorder)
                            }

                            VStack(alignment: .leading, spacing: 5) {
                                Text("答对题数（对答案后可填）")
                                    .font(.system(size: 12, weight: .medium))
                                    .foregroundStyle(.secondary)
                                TextField("选填", text: $correctQuestionsText)
                                    .textFieldStyle(.roundedBorder)
                            }

                            if let acc = accuracyText {
                                VStack(alignment: .leading, spacing: 5) {
                                    Text("正确率")
                                        .font(.system(size: 12, weight: .medium))
                                        .foregroundStyle(.secondary)
                                    Text(acc)
                                        .font(.system(size: 16, weight: .bold).monospacedDigit())
                                        .foregroundStyle(.green)
                                        .padding(.top, 3)
                                }
                                .frame(minWidth: 72, alignment: .leading)
                            }
                        }

                        VStack(alignment: .leading, spacing: 5) {
                            Text("复盘备注")
                                .font(.system(size: 12, weight: .medium))
                                .foregroundStyle(.secondary)
                            TextField("记录错题原因、时间分配问题或下次改进点…", text: $note, axis: .vertical)
                                .lineLimit(2...4)
                                .textFieldStyle(.roundedBorder)
                        }
                    }

                    // Splits Preview
                    if !draft.splits.isEmpty {
                        VStack(alignment: .leading, spacing: 8) {
                            Text("本次分段 / 打点明细（共 \(draft.splits.count) 项）")
                                .font(.system(size: 12, weight: .semibold))
                                .foregroundStyle(.secondary)

                            VStack(spacing: 6) {
                                ForEach(draft.splits) { split in
                                    HStack {
                                        Text(split.label)
                                            .font(.system(size: 12, weight: .medium))
                                        Spacer()
                                        Text(TimeFormatterUtil.formatClock(split.actualSeconds))
                                            .font(.system(size: 12, weight: .semibold).monospacedDigit())
                                        if let delta = split.deltaSeconds {
                                            Text(TimeFormatterUtil.formatDelta(delta))
                                                .font(.system(size: 11))
                                                .foregroundStyle(delta > 30 ? .red : .green)
                                                .frame(width: 72, alignment: .trailing)
                                        }
                                    }
                                    .padding(.horizontal, 10)
                                    .padding(.vertical, 6)
                                    .background(
                                        RoundedRectangle(cornerRadius: 7)
                                            .fill(Color(nsColor: .controlBackgroundColor))
                                    )
                                }
                            }
                        }
                    }
                }
                .padding(20)
            }

            Divider()

            // Actions
            HStack {
                Button(role: .destructive) {
                    engine.completeSessionAfterSaveOrDiscard()
                    dismiss()
                } label: {
                    Text("放弃不保存")
                }

                Spacer()

                Button("返回继续计时") {
                    engine.pendingDraft = nil
                    dismiss()
                }

                Button {
                    saveRecord()
                } label: {
                    Text("保存到历史记录")
                        .fontWeight(.semibold)
                }
                .buttonStyle(.borderedProminent)
                .keyboardShortcut(.return, modifiers: [.command])
            }
            .padding(16)
        }
        .frame(width: 520, height: 500)
    }

    private func summaryTile(label: String, value: String, accent: Color) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(label)
                .font(.system(size: 11))
                .foregroundStyle(.secondary)
            Text(value)
                .font(.system(size: 17, weight: .bold).monospacedDigit())
                .foregroundStyle(accent)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(12)
        .background(
            RoundedRectangle(cornerRadius: 10, style: .continuous)
                .fill(Color(nsColor: .controlBackgroundColor))
        )
    }

    private func saveRecord() {
        let finalTitle = title.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty ? draft.title : title.trimmingCharacters(in: .whitespacesAndNewlines)
        let record = StudyRecord(
            date: Date(),
            title: finalTitle,
            mode: draft.mode,
            category: draft.category,
            subModule: draft.mode == .moduleDrill ? subModule : nil,
            direction: draft.direction,
            targetDurationSeconds: draft.targetDurationSeconds,
            actualDurationSeconds: draft.actualDurationSeconds,
            totalQuestions: parsedTotal,
            correctQuestions: parsedCorrect,
            splits: draft.splits,
            note: note.trimmingCharacters(in: .whitespacesAndNewlines)
        )
        store.addRecord(record)
        engine.completeSessionAfterSaveOrDiscard(didSave: true)
        dismiss()
    }
}
