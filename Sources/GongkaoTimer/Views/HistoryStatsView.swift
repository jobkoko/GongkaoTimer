import SwiftUI
import Charts

struct HistoryStatsView: View {
    @EnvironmentObject var store: PersistenceManager

    @State private var modeFilter: PracticeMode? = nil
    @State private var categoryFilter: ModuleCategory? = nil
    @State private var subModuleFilter: String? = nil
    @State private var searchText: String = ""
    @State private var expandedRecordIDs: Set<UUID> = []
    @State private var collapsedCategoryStats: Set<ModuleCategory> = []
    @State private var editingRecord: StudyRecord? = nil
    @State private var exportSuccessToast: Bool = false

    private var filteredRecords: [StudyRecord] {
        store.records.filter { rec in
            if let modeFilter, rec.mode != modeFilter { return false }
            if let categoryFilter, rec.category != categoryFilter { return false }
            if let subModuleFilter, rec.effectiveSubModule != subModuleFilter { return false }
            if !searchText.trimmingCharacters(in: .whitespaces).isEmpty {
                let q = searchText.lowercased()
                let matchSub = rec.effectiveSubModule?.lowercased().contains(q) ?? false
                if !rec.title.lowercased().contains(q)
                    && !rec.note.lowercased().contains(q)
                    && !rec.category.rawValue.lowercased().contains(q)
                    && !matchSub {
                    return false
                }
            }
            return true
        }
    }

    private var availableSubModuleFilters: [String] {
        guard let cat = categoryFilter else { return [] }
        let existing = Set(store.records.filter { $0.category == cat }.compactMap(\.effectiveSubModule))
        var list = cat.subModules.filter { existing.contains($0) }
        for item in existing where !list.contains(item) {
            list.append(item)
        }
        return list
    }

    private var todayTotalSeconds: TimeInterval {
        let cal = Calendar.current
        return store.records
            .filter { cal.isDateInToday($0.date) }
            .map(\.actualDurationSeconds)
            .reduce(0, +)
    }

    private var totalSecondsAllTime: TimeInterval {
        store.records.map(\.actualDurationSeconds).reduce(0, +)
    }

    private var averageAccuracy: Double? {
        let valid = store.records.compactMap { rec -> (Int, Int)? in
            guard let correct = rec.correctQuestions, rec.totalQuestions > 0 else { return nil }
            return (correct, rec.totalQuestions)
        }
        let sumCorrect = valid.map(\.0).reduce(0, +)
        let sumTotal = valid.map(\.1).reduce(0, +)
        guard sumTotal > 0 else { return nil }
        return Double(sumCorrect) / Double(sumTotal)
    }

    private struct DayPoint: Identifiable {
        let id = UUID()
        let dayLabel: String
        let minutes: Double
    }

    private var last7DaysData: [DayPoint] {
        let cal = Calendar.current
        let fmt = DateFormatter()
        fmt.dateFormat = "M/d"
        let today = cal.startOfDay(for: Date())
        return (0..<7).reversed().map { offset in
            let day = cal.date(byAdding: .day, value: -offset, to: today)!
            let totalSec = store.records
                .filter { cal.isDate($0.date, inSameDayAs: day) }
                .map(\.actualDurationSeconds)
                .reduce(0, +)
            return DayPoint(dayLabel: fmt.string(from: day), minutes: totalSec / 60.0)
        }
    }

    // MARK: - Hierarchical Module & Sub-Module Stats

    private struct SubModuleStat: Identifiable {
        let id: String
        let name: String
        let count: Int
        let totalMinutes: Double
        let correctCount: Int
        let answeredTotalCount: Int
        let avgAccuracy: Double?
        let avgPerQuestion: TimeInterval?
    }

    private struct ModuleSummary: Identifiable {
        let id: ModuleCategory
        let count: Int
        let totalMinutes: Double
        let correctCount: Int
        let answeredTotalCount: Int
        let avgAccuracy: Double?
        let avgPerQuestion: TimeInterval?
        let subModules: [SubModuleStat]
    }

    private var moduleSummaries: [ModuleSummary] {
        let grouped = Dictionary(grouping: store.records, by: \.category)
        return grouped.compactMap { cat, list -> ModuleSummary? in
            guard !list.isEmpty else { return nil }
            let totalSec = list.map(\.actualDurationSeconds).reduce(0, +)
            let totalQ = list.map(\.totalQuestions).reduce(0, +)
            let accPairs = list.compactMap { r -> (Int, Int)? in
                guard let c = r.correctQuestions, r.totalQuestions > 0 else { return nil }
                return (c, r.totalQuestions)
            }
            let sumC = accPairs.map(\.0).reduce(0, +)
            let sumT = accPairs.map(\.1).reduce(0, +)

            // Group child sub-modules
            let subGrouped = Dictionary(grouping: list) { rec -> String in
                rec.effectiveSubModule ?? "未分类"
            }
            let subStats: [SubModuleStat] = subGrouped.compactMap { subName, subList in
                guard subName != "未分类" || subGrouped.count > 1 else { return nil }
                let subSec = subList.map(\.actualDurationSeconds).reduce(0, +)
                let subQ = subList.map(\.totalQuestions).reduce(0, +)
                let subAccPairs = subList.compactMap { r -> (Int, Int)? in
                    guard let c = r.correctQuestions, r.totalQuestions > 0 else { return nil }
                    return (c, r.totalQuestions)
                }
                let sC = subAccPairs.map(\.0).reduce(0, +)
                let sT = subAccPairs.map(\.1).reduce(0, +)
                return SubModuleStat(
                    id: "\(cat.rawValue)-\(subName)",
                    name: subName,
                    count: subList.count,
                    totalMinutes: subSec / 60.0,
                    correctCount: sC,
                    answeredTotalCount: sT,
                    avgAccuracy: sT > 0 ? Double(sC) / Double(sT) : nil,
                    avgPerQuestion: subQ > 0 ? subSec / Double(subQ) : nil
                )
            }
            .sorted { lhs, rhs in
                // Sort by lowest accuracy first if both have accuracy? Better: by practice volume descending for stability
                if lhs.answeredTotalCount != rhs.answeredTotalCount {
                    return lhs.answeredTotalCount > rhs.answeredTotalCount
                }
                return lhs.totalMinutes > rhs.totalMinutes
            }

            return ModuleSummary(
                id: cat,
                count: list.count,
                totalMinutes: totalSec / 60.0,
                correctCount: sumC,
                answeredTotalCount: sumT,
                avgAccuracy: sumT > 0 ? Double(sumC) / Double(sumT) : nil,
                avgPerQuestion: totalQ > 0 ? totalSec / Double(totalQ) : nil,
                subModules: subStats
            )
        }
        .sorted { $0.totalMinutes > $1.totalMinutes }
    }

    var body: some View {
        ScrollView {
            VStack(spacing: 20) {
                // Single Flat KPI Strip
                summaryStrip

                // Hierarchical Module & Sub-Module Accuracy Board
                moduleAccuracyBoard

                // 7-Day Trend Chart
                weeklyChartCard

                // Records List
                recordsSection
            }
            .padding(24)
            .frame(maxWidth: 1040)
            .frame(maxWidth: .infinity)
        }
        .overlay(alignment: .bottomTrailing) {
            if exportSuccessToast {
                HStack(spacing: 6) {
                    Image(systemName: "checkmark.circle.fill").foregroundStyle(.green)
                    Text("已导出 CSV").font(.system(size: 12.5, weight: .medium))
                }
                .padding(.horizontal, 14)
                .padding(.vertical, 8)
                .background(
                    Capsule()
                        .fill(Color(nsColor: .controlBackgroundColor))
                        .shadow(color: .black.opacity(0.14), radius: 8, y: 4)
                )
                .padding(20)
                .transition(.move(edge: .bottom).combined(with: .opacity))
            }
        }
        .sheet(item: $editingRecord) { record in
            EditRecordSheet(record: record) { updated in
                store.updateRecord(updated)
            }
        }
    }

    // MARK: - Clean Summary Strip

    private var summaryStrip: some View {
        HStack(spacing: 0) {
            statCell(label: "今日刷题", value: todayTotalSeconds > 0 ? TimeFormatterUtil.formatHumanDuration(todayTotalSeconds) : "0 分钟")
            Divider().frame(height: 30)
            statCell(label: "累计时长", value: totalSecondsAllTime > 0 ? TimeFormatterUtil.formatHumanDuration(totalSecondsAllTime) : "0 分钟")
            Divider().frame(height: 30)
            statCell(label: "累计练习", value: "\(store.records.count) 次")
            Divider().frame(height: 30)
            statCell(label: "综合正确率", value: averageAccuracy.map { String(format: "%.1f%%", $0 * 100) } ?? "--")
        }
        .padding(.vertical, 14)
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Color.primary.opacity(0.035))
        )
    }

    private func statCell(label: String, value: String) -> some View {
        VStack(spacing: 4) {
            Text(value)
                .font(.system(size: 19, weight: .semibold).monospacedDigit())
            Text(label)
                .font(.system(size: 11.5))
                .foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity)
    }

    // MARK: - Hierarchical Module & Sub-Module Accuracy Board

    private var moduleAccuracyBoard: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack {
                Text("大模块与子模块正确率")
                    .font(.system(size: 13.5, weight: .semibold))
                Spacer()
                HStack(spacing: 12) {
                    legendDot(color: .green, text: "≥75%")
                    legendDot(color: .orange, text: "60%-74%")
                    legendDot(color: .red, text: "<60%")
                }
            }

            if moduleSummaries.isEmpty {
                Text("完成练习并填入答对题数后，这里会自动统计各大模块与子模块正确率")
                    .font(.system(size: 12))
                    .foregroundStyle(.tertiary)
                    .frame(maxWidth: .infinity)
                    .padding(.vertical, 28)
            } else {
                VStack(spacing: 8) {
                    ForEach(moduleSummaries) { item in
                        moduleAccuracyGroup(item)
                    }
                }
            }
        }
        .padding(16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Color.primary.opacity(0.03))
        )
    }

    private func legendDot(color: Color, text: String) -> some View {
        HStack(spacing: 4) {
            Circle().fill(color).frame(width: 6, height: 6)
            Text(text).font(.system(size: 10.5)).foregroundStyle(.tertiary)
        }
    }

    private func moduleAccuracyGroup(_ item: ModuleSummary) -> some View {
        let isCollapsed = collapsedCategoryStats.contains(item.id)
        let hasSubs = !item.subModules.isEmpty

        return VStack(spacing: 0) {
            // Parent Big Module Row
            HStack(spacing: 10) {
                Button {
                    guard hasSubs else { return }
                    withAnimation(.easeInOut(duration: 0.16)) {
                        if isCollapsed {
                            collapsedCategoryStats.remove(item.id)
                        } else {
                            collapsedCategoryStats.insert(item.id)
                        }
                    }
                } label: {
                    HStack(spacing: 8) {
                        Circle()
                            .fill(item.id.color)
                            .frame(width: 8, height: 8)
                        Text(item.id.rawValue)
                            .font(.system(size: 13.5, weight: .semibold))
                            .foregroundStyle(.primary)
                        Text("×\(item.count)")
                            .font(.system(size: 11))
                            .foregroundStyle(.secondary)
                        if hasSubs {
                            Image(systemName: isCollapsed ? "chevron.right" : "chevron.down")
                                .font(.system(size: 9.5, weight: .semibold))
                                .foregroundStyle(.tertiary)
                        }
                    }
                    .contentShape(Rectangle())
                }
                .buttonStyle(.plain)

                Spacer()

                if let avgQ = item.avgPerQuestion {
                    Text(TimeFormatterUtil.formatPerQuestion(avgQ))
                        .font(.system(size: 11.5).monospacedDigit())
                        .foregroundStyle(.secondary)
                        .frame(width: 78, alignment: .trailing)
                }

                Text("\(Int(item.totalMinutes.rounded()))分")
                    .font(.system(size: 11.5).monospacedDigit())
                    .foregroundStyle(.secondary)
                    .frame(width: 48, alignment: .trailing)

                accuracyBarCell(
                    accuracy: item.avgAccuracy,
                    correct: item.correctCount,
                    total: item.answeredTotalCount,
                    isBold: true
                )
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 10)

            // Child Sub-Module Rows
            if hasSubs && !isCollapsed {
                Divider().opacity(0.4).padding(.horizontal, 12)
                VStack(spacing: 0) {
                    ForEach(Array(item.subModules.enumerated()), id: \.element.id) { idx, sub in
                        HStack(spacing: 10) {
                            HStack(spacing: 7) {
                                Rectangle()
                                    .fill(item.id.color.opacity(0.35))
                                    .frame(width: 2, height: 14)
                                Text(sub.name)
                                    .font(.system(size: 12.5, weight: .medium))
                                    .foregroundStyle(.primary.opacity(0.88))
                                Text("×\(sub.count)")
                                    .font(.system(size: 10.5))
                                    .foregroundStyle(.tertiary)
                            }
                            .padding(.leading, 16)

                            Spacer()

                            if let avgQ = sub.avgPerQuestion {
                                Text(TimeFormatterUtil.formatPerQuestion(avgQ))
                                    .font(.system(size: 11).monospacedDigit())
                                    .foregroundStyle(.tertiary)
                                    .frame(width: 78, alignment: .trailing)
                            }

                            Text("\(Int(sub.totalMinutes.rounded()))分")
                                .font(.system(size: 11).monospacedDigit())
                                .foregroundStyle(.tertiary)
                                .frame(width: 48, alignment: .trailing)

                            accuracyBarCell(
                                accuracy: sub.avgAccuracy,
                                correct: sub.correctCount,
                                total: sub.answeredTotalCount,
                                isBold: false
                            )
                        }
                        .padding(.horizontal, 12)
                        .padding(.vertical, 7.5)

                        if idx < item.subModules.count - 1 {
                            Divider().opacity(0.25).padding(.leading, 36)
                        }
                    }
                }
                .padding(.bottom, 4)
            }
        }
        .background(
            RoundedRectangle(cornerRadius: 10, style: .continuous)
                .fill(Color(nsColor: .windowBackgroundColor).opacity(0.65))
        )
    }

    private func accuracyBarCell(accuracy: Double?, correct: Int, total: Int, isBold: Bool) -> some View {
        HStack(spacing: 8) {
            if let acc = accuracy {
                let color = accuracyColor(acc)
                Text("\(correct)/\(total)")
                    .font(.system(size: 11).monospacedDigit())
                    .foregroundStyle(.tertiary)
                    .frame(width: 46, alignment: .trailing)

                GeometryReader { geo in
                    ZStack(alignment: .leading) {
                        Capsule()
                            .fill(Color.primary.opacity(0.07))
                            .frame(height: 5)
                        Capsule()
                            .fill(color)
                            .frame(width: geo.size.width * min(1.0, max(0.0, acc)), height: 5)
                    }
                    .frame(maxHeight: .infinity)
                }
                .frame(width: 74, height: 14)

                Text(String(format: "%.1f%%", acc * 100))
                    .font(.system(size: isBold ? 13 : 12, weight: isBold ? .bold : .semibold).monospacedDigit())
                    .foregroundStyle(color)
                    .frame(width: 48, alignment: .trailing)
            } else {
                Text("--")
                    .font(.system(size: 12))
                    .foregroundStyle(.tertiary)
                    .frame(width: 184, alignment: .trailing)
            }
        }
    }

    private func accuracyColor(_ acc: Double) -> Color {
        if acc >= 0.75 { return .green }
        if acc >= 0.60 { return .orange }
        return .red
    }

    // MARK: - Weekly Chart

    private var weeklyChartCard: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text("近 7 天刷题时长（分钟）")
                .font(.system(size: 12.5, weight: .semibold))
                .foregroundStyle(.secondary)

            Chart(last7DaysData) { point in
                BarMark(
                    x: .value("日期", point.dayLabel),
                    y: .value("分钟", point.minutes)
                )
                .foregroundStyle(Color.accentColor.opacity(0.85))
                .cornerRadius(4)
            }
            .chartYAxis {
                AxisMarks(position: .leading)
            }
            .frame(height: 128)
        }
        .padding(16)
        .frame(maxWidth: .infinity)
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Color.primary.opacity(0.03))
        )
    }

    // MARK: - Records Section

    private var recordsSection: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(spacing: 8) {
                Text("历史记录（\(filteredRecords.count)）")
                    .font(.system(size: 13.5, weight: .semibold))

                Spacer()

                Picker("模式", selection: $modeFilter) {
                    Text("全部模式").tag(PracticeMode?.none)
                    ForEach(PracticeMode.allCases) { m in
                        Text(m.rawValue).tag(PracticeMode?.some(m))
                    }
                }
                .labelsHidden()
                .frame(width: 96)

                Picker("大模块", selection: $categoryFilter) {
                    Text("全部大模块").tag(ModuleCategory?.none)
                    ForEach(ModuleCategory.allCases) { cat in
                        Text(cat.rawValue).tag(ModuleCategory?.some(cat))
                    }
                }
                .labelsHidden()
                .frame(width: 108)
                .onChange(of: categoryFilter) { _, _ in
                    subModuleFilter = nil
                }

                if !availableSubModuleFilters.isEmpty {
                    Picker("子模块", selection: $subModuleFilter) {
                        Text("全部子模块").tag(String?.none)
                        ForEach(availableSubModuleFilters, id: \.self) { sub in
                            Text(sub).tag(String?.some(sub))
                        }
                    }
                    .labelsHidden()
                    .frame(width: 108)
                }

                TextField("搜索…", text: $searchText)
                    .textFieldStyle(.roundedBorder)
                    .frame(width: 132)

                Button {
                    if store.exportRecordsToCSV() {
                        withAnimation { exportSuccessToast = true }
                        DispatchQueue.main.asyncAfter(deadline: .now() + 2.2) {
                            withAnimation { exportSuccessToast = false }
                        }
                    }
                } label: {
                    Text("导出 CSV")
                        .font(.system(size: 12))
                }
                .disabled(store.records.isEmpty)
            }

            if filteredRecords.isEmpty {
                Text(store.records.isEmpty ? "暂无做题记录，开始第一次计时吧" : "没有符合筛选条件的记录")
                    .font(.system(size: 12.5))
                    .foregroundStyle(.tertiary)
                    .frame(maxWidth: .infinity)
                    .padding(.vertical, 44)
            } else {
                VStack(spacing: 0) {
                    ForEach(Array(filteredRecords.enumerated()), id: \.element.id) { index, record in
                        recordRow(record)
                        if index < filteredRecords.count - 1 {
                            Divider().opacity(0.5).padding(.leading, 18)
                        }
                    }
                }
                .background(
                    RoundedRectangle(cornerRadius: 12, style: .continuous)
                        .fill(Color.primary.opacity(0.025))
                )
            }
        }
    }

    private func recordRow(_ record: StudyRecord) -> some View {
        let isExpanded = expandedRecordIDs.contains(record.id)
        let dateFmt = DateFormatter()
        dateFmt.dateFormat = "MM-dd HH:mm"

        return VStack(alignment: .leading, spacing: 8) {
            HStack(spacing: 12) {
                Circle()
                    .fill(record.category.color)
                    .frame(width: 7, height: 7)

                VStack(alignment: .leading, spacing: 2) {
                    HStack(spacing: 6) {
                        Text(record.title)
                            .font(.system(size: 13.5, weight: .medium))

                        if let sub = record.effectiveSubModule {
                            Text(sub)
                                .font(.system(size: 10.5, weight: .medium))
                                .foregroundStyle(record.category.color)
                                .padding(.horizontal, 6)
                                .padding(.vertical, 1.5)
                                .background(Capsule().fill(record.category.color.opacity(0.12)))
                        }

                        if record.isOvertime {
                            Text("超时")
                                .font(.system(size: 10, weight: .medium))
                                .foregroundStyle(.red)
                                .padding(.horizontal, 5)
                                .padding(.vertical, 1)
                                .background(Capsule().fill(Color.red.opacity(0.12)))
                        }
                    }

                    HStack(spacing: 8) {
                        Text(dateFmt.string(from: record.date))
                        Text("·")
                        Text(record.category.shortName)
                        if record.totalQuestions > 0 {
                            Text("·")
                            Text("\(record.totalQuestions)题")
                        }
                        if let avgQ = record.averageSecondsPerQuestion {
                            Text("·")
                            Text(TimeFormatterUtil.formatPerQuestion(avgQ))
                        }
                    }
                    .font(.system(size: 11))
                    .foregroundStyle(.secondary)
                }

                Spacer()

                if let acc = record.accuracy, let correct = record.correctQuestions {
                    VStack(alignment: .trailing, spacing: 1) {
                        Text(String(format: "%.0f%%", acc * 100))
                            .font(.system(size: 13, weight: .semibold).monospacedDigit())
                            .foregroundStyle(accuracyColor(acc))
                        Text("\(correct)/\(record.totalQuestions)")
                            .font(.system(size: 10).monospacedDigit())
                            .foregroundStyle(.tertiary)
                    }
                    .frame(minWidth: 46, alignment: .trailing)
                }

                Text(TimeFormatterUtil.formatClock(record.actualDurationSeconds, alwaysShowHours: record.actualDurationSeconds >= 3600))
                    .font(.system(size: 13.5, weight: .semibold).monospacedDigit())
                    .frame(minWidth: 56, alignment: .trailing)

                if !record.splits.isEmpty || !record.note.isEmpty {
                    Button {
                        withAnimation(.easeInOut(duration: 0.15)) {
                            if isExpanded {
                                expandedRecordIDs.remove(record.id)
                            } else {
                                expandedRecordIDs.insert(record.id)
                            }
                        }
                    } label: {
                        Image(systemName: isExpanded ? "chevron.up" : "chevron.down")
                            .font(.system(size: 10, weight: .semibold))
                            .foregroundStyle(.secondary)
                            .frame(width: 22, height: 22)
                            .contentShape(Rectangle())
                    }
                    .buttonStyle(.plain)
                    .help(isExpanded ? "收起详情" : "展开详情")
                }

                Button {
                    editingRecord = record
                } label: {
                    Image(systemName: "pencil")
                        .font(.system(size: 11.5))
                        .foregroundStyle(.secondary)
                        .frame(width: 22, height: 22)
                        .contentShape(Rectangle())
                }
                .buttonStyle(.plain)
                .help("编辑记录（修改子模块、题数、答对数、时长或备注）")

                Button {
                    store.deleteRecord(record)
                } label: {
                    Image(systemName: "trash")
                        .font(.system(size: 11))
                        .foregroundStyle(.tertiary)
                        .frame(width: 22, height: 22)
                        .contentShape(Rectangle())
                }
                .buttonStyle(.plain)
                .help("删除")
            }

            if isExpanded {
                VStack(alignment: .leading, spacing: 8) {
                    if !record.note.isEmpty {
                        Text(record.note)
                            .font(.system(size: 12))
                            .foregroundStyle(.secondary)
                    }
                    if !record.splits.isEmpty {
                        LazyVGrid(columns: [GridItem(.adaptive(minimum: 185), spacing: 6)], spacing: 6) {
                            ForEach(record.splits) { split in
                                HStack {
                                    Text(split.label)
                                        .font(.system(size: 11.5))
                                        .foregroundStyle(.secondary)
                                        .lineLimit(1)
                                    Spacer()
                                    Text(TimeFormatterUtil.formatClock(split.actualSeconds))
                                        .font(.system(size: 11.5, weight: .semibold).monospacedDigit())
                                    if let delta = split.deltaSeconds {
                                        Text(TimeFormatterUtil.formatDelta(delta))
                                            .font(.system(size: 10))
                                            .foregroundStyle(delta > 30 ? .red : .green)
                                    }
                                }
                                .padding(.horizontal, 8)
                                .padding(.vertical, 4)
                                .background(RoundedRectangle(cornerRadius: 6).fill(Color.primary.opacity(0.04)))
                            }
                        }
                    }
                }
                .padding(.leading, 19)
                .padding(.top, 2)
            }
        }
        .padding(.horizontal, 14)
        .padding(.vertical, 11)
    }
}
