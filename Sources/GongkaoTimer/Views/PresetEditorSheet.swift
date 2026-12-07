import SwiftUI

struct PresetEditorSheet: View {
    @Environment(\.dismiss) var dismiss
    @EnvironmentObject var store: PersistenceManager

    let initialMode: PracticeMode
    let existingPreset: PracticePreset?
    let onSave: (PracticePreset) -> Void

    @State private var name: String
    @State private var subtitle: String
    @State private var mode: PracticeMode
    @State private var category: ModuleCategory
    @State private var durationMinutes: Int
    @State private var questionCount: Int
    @State private var defaultDirection: TimerCountDirection
    @State private var segments: [ExamSegment]

    init(initialMode: PracticeMode, existingPreset: PracticePreset?, onSave: @escaping (PracticePreset) -> Void) {
        self.initialMode = initialMode
        self.existingPreset = existingPreset
        self.onSave = onSave

        if let p = existingPreset {
            _name = State(initialValue: p.name)
            _subtitle = State(initialValue: p.subtitle)
            _mode = State(initialValue: p.mode)
            _category = State(initialValue: p.category)
            _durationMinutes = State(initialValue: p.durationMinutes)
            _questionCount = State(initialValue: p.questionCount)
            _defaultDirection = State(initialValue: p.defaultDirection)
            _segments = State(initialValue: p.segments)
        } else {
            _name = State(initialValue: initialMode == .examPaper ? "自定义套卷" : "自定义专项")
            _subtitle = State(initialValue: "")
            _mode = State(initialValue: initialMode)
            _category = State(initialValue: initialMode == .examPaper ? .xingcePaper : .custom)
            _durationMinutes = State(initialValue: initialMode == .examPaper ? 120 : 20)
            _questionCount = State(initialValue: initialMode == .examPaper ? 120 : 20)
            _defaultDirection = State(initialValue: initialMode == .moduleDrill ? .stopwatch : .countdown)
            _segments = State(initialValue: initialMode == .examPaper ? [
                ExamSegment(name: "言语理解", plannedMinutes: 30, questionCount: 30),
                ExamSegment(name: "判断推理", plannedMinutes: 35, questionCount: 35),
                ExamSegment(name: "资料分析", plannedMinutes: 25, questionCount: 20),
                ExamSegment(name: "数量与常识", plannedMinutes: 25, questionCount: 35),
                ExamSegment(name: "涂卡检查", plannedMinutes: 5, questionCount: 0)
            ] : [])
        }
    }

    var body: some View {
        VStack(spacing: 0) {
            HStack {
                Text(existingPreset == nil ? "新建练习预设" : "编辑练习预设")
                    .font(.system(size: 16, weight: .bold))
                Spacer()
                if let p = existingPreset, !p.isBuiltIn {
                    Button(role: .destructive) {
                        store.deletePreset(p)
                        dismiss()
                    } label: {
                        Label("删除预设", systemImage: "trash")
                            .font(.system(size: 12))
                    }
                }
            }
            .padding(18)

            Divider()

            ScrollView {
                VStack(alignment: .leading, spacing: 14) {
                    HStack(spacing: 12) {
                        VStack(alignment: .leading, spacing: 5) {
                            Text("预设名称").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                            TextField("如：浙江省考行测A卷", text: $name)
                                .textFieldStyle(.roundedBorder)
                        }
                        VStack(alignment: .leading, spacing: 5) {
                            Text("分类标签").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                            Picker("", selection: $category) {
                                ForEach(ModuleCategory.allCases) { c in
                                    Text(c.rawValue).tag(c)
                                }
                            }
                            .labelsHidden()
                            .frame(width: 130)
                        }
                    }

                    VStack(alignment: .leading, spacing: 5) {
                        Text("简要说明（可选）").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                        TextField("如：120分钟 · 130题 · 侧重资料与判断", text: $subtitle)
                            .textFieldStyle(.roundedBorder)
                    }

                    HStack(spacing: 18) {
                        if mode == .examPaper {
                            VStack(alignment: .leading, spacing: 5) {
                                Text("默认时长（分钟）").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                                Stepper(value: $durationMinutes, in: 1...300, step: 1) {
                                    Text("\(durationMinutes) 分钟")
                                        .font(.system(size: 13, weight: .semibold).monospacedDigit())
                                }
                            }
                        }

                        VStack(alignment: .leading, spacing: 5) {
                            Text("默认题量").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                            Stepper(value: $questionCount, in: 0...200, step: 1) {
                                Text("\(questionCount) 题")
                                    .font(.system(size: 13, weight: .semibold).monospacedDigit())
                            }
                        }

                        if mode == .examPaper {
                            VStack(alignment: .leading, spacing: 5) {
                                Text("默认计时方式").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                                Picker("", selection: $defaultDirection) {
                                    ForEach(TimerCountDirection.allCases) { d in
                                        Text(d.rawValue).tag(d)
                                    }
                                }
                                .pickerStyle(.segmented)
                                .frame(width: 140)
                            }
                        } else {
                            VStack(alignment: .leading, spacing: 5) {
                                Text("计时方式").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                                Text("秒表正计时")
                                    .font(.system(size: 13, weight: .medium))
                                    .foregroundStyle(.secondary)
                                    .padding(.top, 3)
                            }
                        }
                    }

                    if mode == .examPaper {
                        Divider()
                        HStack {
                            Text("套卷分段节奏配置")
                                .font(.system(size: 13, weight: .semibold))
                            let segSum = segments.map(\.plannedMinutes).reduce(0, +)
                            Text("（分段合计 \(segSum) 分钟）")
                                .font(.system(size: 11))
                                .foregroundStyle(segSum == durationMinutes ? Color.secondary : Color.orange)
                            Spacer()
                            Button {
                                segments.append(ExamSegment(name: "新模块", plannedMinutes: 15, questionCount: 15))
                            } label: {
                                Label("添加分段", systemImage: "plus")
                                    .font(.system(size: 12))
                            }
                        }

                        VStack(spacing: 8) {
                            ForEach($segments) { $seg in
                                HStack(spacing: 8) {
                                    TextField("模块名", text: $seg.name)
                                        .textFieldStyle(.roundedBorder)
                                    Stepper("\(seg.plannedMinutes)分", value: $seg.plannedMinutes, in: 1...180)
                                        .frame(width: 110)
                                    Stepper("\(seg.questionCount)题", value: $seg.questionCount, in: 0...100)
                                        .frame(width: 110)
                                    Button {
                                        segments.removeAll { $0.id == seg.id }
                                    } label: {
                                        Image(systemName: "minus.circle.fill")
                                            .foregroundStyle(.red.opacity(0.8))
                                    }
                                    .buttonStyle(.plain)
                                }
                            }
                        }
                    }
                }
                .padding(18)
            }

            Divider()

            HStack {
                Button("取消") { dismiss() }
                Spacer()
                Button("保存预设") {
                    let trimmedName = name.trimmingCharacters(in: .whitespacesAndNewlines)
                    let autoSub = subtitle.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
                        ? "\(durationMinutes) 分钟 · \(questionCount) 题"
                        : subtitle.trimmingCharacters(in: .whitespacesAndNewlines)
                    let saved = PracticePreset(
                        id: existingPreset?.id ?? UUID(),
                        name: trimmedName.isEmpty ? "自定义练习" : trimmedName,
                        subtitle: autoSub,
                        mode: mode,
                        category: category,
                        durationMinutes: durationMinutes,
                        questionCount: questionCount,
                        defaultDirection: defaultDirection,
                        segments: mode == .examPaper ? segments : [],
                        isBuiltIn: existingPreset?.isBuiltIn ?? false
                    )
                    onSave(saved)
                    dismiss()
                }
                .buttonStyle(.borderedProminent)
            }
            .padding(16)
        }
        .frame(width: 520, height: mode == .examPaper ? 520 : 340)
    }
}
