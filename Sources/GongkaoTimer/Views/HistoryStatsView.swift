import SwiftUI
import Charts

struct HistoryStatsView: View {
    @EnvironmentObject var store: PersistenceManager

    @State private var modeFilter: PracticeMode? = nil
    @State private var categoryFilter: ModuleCategory? = nil
    @State private var searchText: String = ""
    @State private var expandedRecordIDs: Set<UUID> = []
    @State private var exportSuccessToast: Bool = false

    private var filteredRecords: [StudyRecord] {
        store.records.filter { rec in
            if let modeFilter, rec.mode != modeFilter { return false }
            if let categoryFilter, rec.category != categoryFilter { return false }
            if !searchText.trimmingCharacters(in: .whitespaces).isEmpty {
                let q = searchText.lowercased()
                if !rec.title.lowercased().contains(q)
                    && !rec.note.lowercased().contains(q)
                    && !rec.category.rawValue.lowercased().contains(q) {
                    return false
                }
            }
            return true
        }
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

    private struct ModuleSummary: Identifiable {
        let id: ModuleCategory
        let count: Int
        let totalMinutes: Double
        let avgAccuracy: Double?
        let avgPerQuestion: TimeInterval?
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
            return ModuleSummary(
                id: cat,
                count: list.count,
                totalMinutes: totalSec / 60.0,
                avgAccuracy: sumT > 0 ? Double(sumC) / Double(sumT) : nil,
                avgPerQuestion: totalQ > 0 ? totalSec / Double(totalQ) : nil
            )
        }
        .sorted { $0.totalMinutes > $1.totalMinutes }
    }

    var body: some View {
        ScrollView {
            VStack(spacing: 22) {
                // Single Flat KPI Strip
                summaryStrip

                // Charts Row
                HStack(alignment: .top, spacing: 16) {
                    weeklyChartCard
                    moduleBreakdownCard
                }

                // Records List
                recordsSection
            }
            .padding(24)
            .frame(maxWidth: 1080)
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

    // MARK: - Weekly Chart

    private var weeklyChartCard: some View {
        VStack(alignment: .leading, spacing: 12) {
            Text("近 7 天时长（分钟）")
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
            .frame(height: 150)
        }
        .padding(16)
        .frame(maxWidth: .infinity)
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Color.primary.opacity(0.03))
        )
    }

    // MARK: - Module Breakdown

    private var moduleBreakdownCard: some View {
        VStack(alignment: .leading, spacing: 12) {
            Text("分模块统计")
                .font(.system(size: 12.5, weight: .semibold))
                .foregroundStyle(.secondary)

            if moduleSummaries.isEmpty {
                VStack {
                    Spacer()
                    Text("暂无数据")
                        .font(.system(size: 12))
                        .foregroundStyle(.tertiary)
                    Spacer()
                }
                .frame(maxWidth: .infinity, minHeight: 150)
            } else {
                ScrollView {
                    VStack(spacing: 6) {
                        ForEach(moduleSummaries) { item in
                            HStack(spacing: 8) {
                                Circle()
                                    .fill(item.id.color)
                                    .frame(width: 6, height: 6)
                                Text(item.id.rawValue)
                                    .font(.system(size: 12.5))
                                Text("×\(item.count)")
                                    .font(.system(size: 11))
                                    .foregroundStyle(.tertiary)
                                Spacer()
                                if let avgQ = item.avgPerQuestion {
                                    Text(TimeFormatterUtil.formatPerQuestion(avgQ))
                                        .font(.system(size: 11).monospacedDigit())
                                        .foregroundStyle(.secondary)
                                }
                                if let acc = item.avgAccuracy {
                                    Text(String(format: "%.0f%%", acc * 100))
                                        .font(.system(size: 11, weight: .semibold).monospacedDigit())
                                        .foregroundStyle(.green)
                                        .frame(width: 36, alignment: .trailing)
                                }
                                Text("\(Int(item.totalMinutes.rounded()))分")
                                    .font(.system(size: 12, weight: .medium).monospacedDigit())
                                    .frame(width: 40, alignment: .trailing)
                            }
                            .padding(.vertical, 4)
                        }
                    }
                }
                .frame(height: 150)
            }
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
                .frame(width: 100)

                Picker("分类", selection: $categoryFilter) {
                    Text("全部分类").tag(ModuleCategory?.none)
                    ForEach(ModuleCategory.allCases) { cat in
                        Text(cat.rawValue).tag(ModuleCategory?.some(cat))
                    }
                }
                .labelsHidden()
                .frame(width: 108)

                TextField("搜索…", text: $searchText)
                    .textFieldStyle(.roundedBorder)
                    .frame(width: 140)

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

                if let acc = record.accuracy {
                    Text(String(format: "%.0f%%", acc * 100))
                        .font(.system(size: 13, weight: .semibold).monospacedDigit())
                        .foregroundStyle(acc >= 0.75 ? .green : (acc >= 0.6 ? .orange : .red))
                        .frame(width: 44, alignment: .trailing)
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
                    }
                    .buttonStyle(.plain)
                }

                Button {
                    store.deleteRecord(record)
                } label: {
                    Image(systemName: "trash")
                        .font(.system(size: 11))
                        .foregroundStyle(.tertiary)
                        .frame(width: 22, height: 22)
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
