using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace GongkaoTimer.Models
{
    // DTOs with exact same JSON keys as the macOS Codable models for cross-platform compatibility
    [DataContract]
    internal class ExamSegmentDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "plannedMinutes")] public int PlannedMinutes { get; set; }
        [DataMember(Name = "questionCount")] public int QuestionCount { get; set; }
    }

    [DataContract]
    internal class PracticePresetDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "subtitle")] public string Subtitle { get; set; }
        [DataMember(Name = "mode")] public string Mode { get; set; }
        [DataMember(Name = "category")] public string Category { get; set; }
        [DataMember(Name = "durationMinutes")] public int DurationMinutes { get; set; }
        [DataMember(Name = "questionCount")] public int QuestionCount { get; set; }
        [DataMember(Name = "defaultDirection")] public string DefaultDirection { get; set; }
        [DataMember(Name = "segments")] public List<ExamSegmentDto> Segments { get; set; }
        [DataMember(Name = "isBuiltIn")] public bool IsBuiltIn { get; set; }
    }

    [DataContract]
    internal class SplitRecordDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "label")] public string Label { get; set; }
        [DataMember(Name = "actualSeconds")] public double ActualSeconds { get; set; }
        [DataMember(Name = "plannedSeconds", EmitDefaultValue = false)] public double? PlannedSeconds { get; set; }
        [DataMember(Name = "cumulativeSeconds")] public double CumulativeSeconds { get; set; }
    }

    [DataContract]
    internal class StudyRecordDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "date")] public string Date { get; set; }
        [DataMember(Name = "title")] public string Title { get; set; }
        [DataMember(Name = "mode")] public string Mode { get; set; }
        [DataMember(Name = "category")] public string Category { get; set; }
        [DataMember(Name = "subModule", EmitDefaultValue = false)] public string SubModule { get; set; }
        [DataMember(Name = "direction")] public string Direction { get; set; }
        [DataMember(Name = "targetDurationSeconds")] public double TargetDurationSeconds { get; set; }
        [DataMember(Name = "actualDurationSeconds")] public double ActualDurationSeconds { get; set; }
        [DataMember(Name = "totalQuestions")] public int TotalQuestions { get; set; }
        [DataMember(Name = "correctQuestions", EmitDefaultValue = false)] public int? CorrectQuestions { get; set; }
        [DataMember(Name = "splits")] public List<SplitRecordDto> Splits { get; set; }
        [DataMember(Name = "note")] public string Note { get; set; }
    }

    public class PersistenceManager
    {
        public List<StudyRecord> Records { get; private set; }
        public List<PracticePreset> Presets { get; private set; }

        public event Action RecordsChanged;
        public event Action PresetsChanged;

        private readonly string _appSupportDir;
        private readonly string _recordsPath;
        private readonly string _presetsPath;

        public string DataDirectory { get { return _appSupportDir; } }

        public PersistenceManager()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _appSupportDir = Path.Combine(appData, "GongkaoTimer");
            _recordsPath = Path.Combine(_appSupportDir, "records.json");
            _presetsPath = Path.Combine(_appSupportDir, "presets.json");

            Records = new List<StudyRecord>();
            Presets = new List<PracticePreset>();

            EnsureDirectory();
            LoadAll();
        }

        private void EnsureDirectory()
        {
            try
            {
                if (!Directory.Exists(_appSupportDir))
                    Directory.CreateDirectory(_appSupportDir);
            }
            catch { }
        }

        public void LoadAll()
        {
            // Load Records
            List<StudyRecordDto> recordDtos = ReadJson<List<StudyRecordDto>>(_recordsPath);
            if (recordDtos != null)
            {
                bool migratedRecords = false;
                var list = new List<StudyRecord>();
                foreach (var dto in recordDtos)
                {
                    var rec = FromDto(dto);
                    if (rec.Mode == PracticeMode.ModuleDrill && rec.EffectiveSubModule == null)
                    {
                        rec.SubModule = rec.Category.InferSubModule(rec.Title);
                        migratedRecords = true;
                    }
                    list.Add(rec);
                }
                Records = list.OrderByDescending(r => r.Date).ToList();
                if (migratedRecords)
                {
                    SaveRecords();
                }
            }
            else
            {
                Records = new List<StudyRecord>();
            }

            // Load Presets
            List<PracticePresetDto> presetDtos = ReadJson<List<PracticePresetDto>>(_presetsPath);
            if (presetDtos != null && presetDtos.Count > 0)
            {
                bool migrated = false;
                var builtIns = PracticePreset.CreateBuiltInPresets();
                var list = presetDtos.Select(FromDto).ToList();
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Mode == PracticeMode.ModuleDrill)
                    {
                        if (list[i].DefaultDirection != TimerCountDirection.Stopwatch)
                        {
                            list[i].DefaultDirection = TimerCountDirection.Stopwatch;
                            migrated = true;
                        }
                        if (list[i].IsBuiltIn)
                        {
                            var fresh = builtIns.FirstOrDefault(b => string.Equals(b.Id, list[i].Id, StringComparison.OrdinalIgnoreCase));
                            if (fresh != null && (list[i].Name != fresh.Name || list[i].Subtitle != fresh.Subtitle))
                            {
                                list[i].Name = fresh.Name;
                                list[i].Subtitle = fresh.Subtitle;
                                migrated = true;
                            }
                        }
                    }
                }
                Presets = list;
                if (migrated)
                {
                    SavePresets();
                }
            }
            else
            {
                Presets = PracticePreset.CreateBuiltInPresets();
                SavePresets();
            }
        }

        public void AddRecord(StudyRecord record)
        {
            Records.Insert(0, record);
            SaveRecords();
            if (RecordsChanged != null) RecordsChanged();
        }

        public void DeleteRecord(StudyRecord record)
        {
            Records.RemoveAll(r => r.Id == record.Id);
            SaveRecords();
            if (RecordsChanged != null) RecordsChanged();
        }

        public void UpdateRecord(StudyRecord record)
        {
            int idx = Records.FindIndex(r => r.Id == record.Id);
            if (idx >= 0)
            {
                Records[idx] = record;
                SaveRecords();
                if (RecordsChanged != null) RecordsChanged();
            }
        }

        public void SavePreset(PracticePreset preset)
        {
            int idx = Presets.FindIndex(p => p.Id == preset.Id);
            if (idx >= 0)
                Presets[idx] = preset;
            else
                Presets.Add(preset);
            SavePresets();
            if (PresetsChanged != null) PresetsChanged();
        }

        public void DeletePreset(PracticePreset preset)
        {
            Presets.RemoveAll(p => p.Id == preset.Id);
            SavePresets();
            if (PresetsChanged != null) PresetsChanged();
        }

        public void ResetBuiltInPresets()
        {
            var customPresets = Presets.Where(p => !p.IsBuiltIn).ToList();
            Presets = PracticePreset.CreateBuiltInPresets();
            Presets.AddRange(customPresets);
            SavePresets();
            if (PresetsChanged != null) PresetsChanged();
        }

        private void SaveRecords()
        {
            EnsureDirectory();
            var dtos = Records.Select(ToDto).ToList();
            WriteJson(_recordsPath, dtos);
        }

        private void SavePresets()
        {
            EnsureDirectory();
            var dtos = Presets.Select(ToDto).ToList();
            WriteJson(_presetsPath, dtos);
        }

        public bool ExportRecordsToCSV()
        {
            var dlg = new SaveFileDialog
            {
                Title = "导出公考做题计时记录",
                Filter = "CSV 文件 (*.csv)|*.csv|所有文件 (*.*)|*.*",
                FileName = string.Format("公考做题记录_{0}.csv", DateTime.Now.ToString("yyyyMMdd_HHmm")),
                DefaultExt = ".csv",
                AddExtension = true
            };

            if (dlg.ShowDialog() != true || string.IsNullOrEmpty(dlg.FileName))
                return false;

            var lines = new List<string>();
            lines.Add("日期,模式,大模块,子模块,练习名称,计时方式,目标时长(分钟),实际耗时(分钟),是否超时,总题数,答对题数,正确率(%),单题均时(秒),分段明细,备注");

            foreach (var r in Records)
            {
                string dateStr = r.Date.ToString("yyyy-MM-dd HH:mm");
                string targetMin = string.Format(CultureInfo.InvariantCulture, "{0:0.0}", r.TargetDurationSeconds / 60.0);
                string actualMin = string.Format(CultureInfo.InvariantCulture, "{0:0.0}", r.ActualDurationSeconds / 60.0);
                string overtime = r.IsOvertime
                    ? string.Format("是(+{0})", TimeFormatterUtil.FormatHumanDuration(r.OvertimeSeconds))
                    : "否";
                string correctStr = r.CorrectQuestions.HasValue ? r.CorrectQuestions.Value.ToString(CultureInfo.InvariantCulture) : "";
                string accStr = r.Accuracy.HasValue ? string.Format(CultureInfo.InvariantCulture, "{0:0.0}", r.Accuracy.Value * 100.0) : "";
                string avgStr = r.AverageSecondsPerQuestion.HasValue ? string.Format(CultureInfo.InvariantCulture, "{0:0.0}", r.AverageSecondsPerQuestion.Value) : "";
                string splitStr = string.Join(" | ", r.Splits.Select(s => string.Format("{0}:{1}", s.Label, TimeFormatterUtil.FormatClock(s.ActualSeconds))).ToArray());

                string[] fields = new[]
                {
                    dateStr,
                    r.Mode.ToDisplayName(),
                    r.Category.ToDisplayName(),
                    r.EffectiveSubModule ?? "",
                    r.Title ?? "",
                    r.Direction.ToDisplayName(),
                    targetMin,
                    actualMin,
                    overtime,
                    r.TotalQuestions.ToString(CultureInfo.InvariantCulture),
                    correctStr,
                    accStr,
                    avgStr,
                    splitStr,
                    r.Note ?? ""
                };

                lines.Add(string.Join(",", fields.Select(CsvEscape).ToArray()));
            }

            try
            {
                // UTF-8 with BOM for Excel Chinese compatibility
                var utf8Bom = new UTF8Encoding(true);
                File.WriteAllText(dlg.FileName, string.Join("\r\n", lines.ToArray()), utf8Bom);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string CsvEscape(string text)
        {
            if (text == null) return "";
            string escaped = text.Replace("\"", "\"\"");
            if (escaped.Contains(",") || escaped.Contains("\n") || escaped.Contains("\r") || escaped.Contains("\""))
            {
                return "\"" + escaped + "\"";
            }
            return escaped;
        }

        private static T ReadJson<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length == 0) return null;
                using (var ms = new MemoryStream(bytes))
                {
                    var serializer = new DataContractJsonSerializer(typeof(T));
                    return serializer.ReadObject(ms) as T;
                }
            }
            catch
            {
                return null;
            }
        }

        private static void WriteJson<T>(string path, T obj)
        {
            try
            {
                string tmp = path + ".tmp";
                using (var ms = new MemoryStream())
                {
                    using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, true, true, "  "))
                    {
                        var serializer = new DataContractJsonSerializer(typeof(T));
                        serializer.WriteObject(writer, obj);
                        writer.Flush();
                    }
                    File.WriteAllBytes(tmp, ms.ToArray());
                }
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tmp, path);
            }
            catch { }
        }

        private static StudyRecordDto ToDto(StudyRecord r)
        {
            return new StudyRecordDto
            {
                Id = r.Id,
                Date = r.Date.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                Title = r.Title,
                Mode = r.Mode.ToDisplayName(),
                Category = r.Category.ToDisplayName(),
                SubModule = r.EffectiveSubModule,
                Direction = r.Direction.ToDisplayName(),
                TargetDurationSeconds = r.TargetDurationSeconds,
                ActualDurationSeconds = r.ActualDurationSeconds,
                TotalQuestions = r.TotalQuestions,
                CorrectQuestions = r.CorrectQuestions,
                Splits = r.Splits.Select(s => new SplitRecordDto
                {
                    Id = s.Id,
                    Label = s.Label,
                    ActualSeconds = s.ActualSeconds,
                    PlannedSeconds = s.PlannedSeconds,
                    CumulativeSeconds = s.CumulativeSeconds
                }).ToList(),
                Note = r.Note ?? ""
            };
        }

        private static StudyRecord FromDto(StudyRecordDto dto)
        {
            DateTime parsedDate;
            if (!DateTime.TryParse(dto.Date, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsedDate))
            {
                parsedDate = DateTime.Now;
            }
            else
            {
                parsedDate = parsedDate.ToLocalTime();
            }

            return new StudyRecord
            {
                Id = string.IsNullOrEmpty(dto.Id) ? Guid.NewGuid().ToString().ToUpperInvariant() : dto.Id,
                Date = parsedDate,
                Title = dto.Title ?? "",
                Mode = ModelExtensions.ParsePracticeMode(dto.Mode),
                Category = ModelExtensions.ParseCategory(dto.Category),
                SubModule = dto.SubModule,
                Direction = ModelExtensions.ParseDirection(dto.Direction),
                TargetDurationSeconds = dto.TargetDurationSeconds,
                ActualDurationSeconds = dto.ActualDurationSeconds,
                TotalQuestions = dto.TotalQuestions,
                CorrectQuestions = dto.CorrectQuestions,
                Splits = dto.Splits != null ? dto.Splits.Select(s => new SplitRecord
                {
                    Id = string.IsNullOrEmpty(s.Id) ? Guid.NewGuid().ToString().ToUpperInvariant() : s.Id,
                    Label = s.Label ?? "",
                    ActualSeconds = s.ActualSeconds,
                    PlannedSeconds = s.PlannedSeconds,
                    CumulativeSeconds = s.CumulativeSeconds
                }).ToList() : new List<SplitRecord>(),
                Note = dto.Note ?? ""
            };
        }

        private static PracticePresetDto ToDto(PracticePreset p)
        {
            return new PracticePresetDto
            {
                Id = p.Id,
                Name = p.Name,
                Subtitle = p.Subtitle,
                Mode = p.Mode.ToDisplayName(),
                Category = p.Category.ToDisplayName(),
                DurationMinutes = p.DurationMinutes,
                QuestionCount = p.QuestionCount,
                DefaultDirection = p.DefaultDirection.ToDisplayName(),
                Segments = p.Segments.Select(s => new ExamSegmentDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    PlannedMinutes = s.PlannedMinutes,
                    QuestionCount = s.QuestionCount
                }).ToList(),
                IsBuiltIn = p.IsBuiltIn
            };
        }

        private static PracticePreset FromDto(PracticePresetDto dto)
        {
            return new PracticePreset
            {
                Id = string.IsNullOrEmpty(dto.Id) ? Guid.NewGuid().ToString().ToUpperInvariant() : dto.Id,
                Name = dto.Name ?? "",
                Subtitle = dto.Subtitle ?? "",
                Mode = ModelExtensions.ParsePracticeMode(dto.Mode),
                Category = ModelExtensions.ParseCategory(dto.Category),
                DurationMinutes = dto.DurationMinutes > 0 ? dto.DurationMinutes : 20,
                QuestionCount = dto.QuestionCount,
                DefaultDirection = ModelExtensions.ParseDirection(dto.DefaultDirection),
                Segments = dto.Segments != null ? dto.Segments.Select(s => new ExamSegment
                {
                    Id = string.IsNullOrEmpty(s.Id) ? Guid.NewGuid().ToString().ToUpperInvariant() : s.Id,
                    Name = s.Name ?? "",
                    PlannedMinutes = s.PlannedMinutes > 0 ? s.PlannedMinutes : 10,
                    QuestionCount = s.QuestionCount
                }).ToList() : new List<ExamSegment>(),
                IsBuiltIn = dto.IsBuiltIn
            };
        }
    }
}
