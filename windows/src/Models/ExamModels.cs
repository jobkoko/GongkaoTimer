using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media;

namespace GongkaoTimer.Models
{
    public enum PracticeMode
    {
        ExamPaper,
        ModuleDrill
    }

    public enum TimerCountDirection
    {
        Countdown,
        Stopwatch
    }

    public enum ModuleCategory
    {
        XingcePaper,
        ShenlunPaper,
        Yanyu,
        Panduan,
        Ziliao,
        Shuliang,
        Changshi,
        ShenlunDrill,
        Custom
    }

    public enum MainTab
    {
        Timer,
        History
    }

    public enum TimerRunState
    {
        Idle,
        Running,
        Paused
    }

    public enum UrgencyLevel
    {
        Normal,
        Warning,
        Critical,
        Overtime
    }

    public static class ModelExtensions
    {
        public static readonly PracticeMode[] AllPracticeModes = new[]
        {
            PracticeMode.ExamPaper,
            PracticeMode.ModuleDrill
        };

        public static readonly TimerCountDirection[] AllDirections = new[]
        {
            TimerCountDirection.Countdown,
            TimerCountDirection.Stopwatch
        };

        public static readonly ModuleCategory[] AllCategories = new[]
        {
            ModuleCategory.XingcePaper,
            ModuleCategory.ShenlunPaper,
            ModuleCategory.Yanyu,
            ModuleCategory.Panduan,
            ModuleCategory.Ziliao,
            ModuleCategory.Shuliang,
            ModuleCategory.Changshi,
            ModuleCategory.ShenlunDrill,
            ModuleCategory.Custom
        };

        public static string ToDisplayName(this PracticeMode mode)
        {
            return mode == PracticeMode.ExamPaper ? "套卷模式" : "模块刷题";
        }

        public static PracticeMode ParsePracticeMode(string raw)
        {
            if (raw == "模块刷题" || string.Equals(raw, "moduleDrill", StringComparison.OrdinalIgnoreCase))
                return PracticeMode.ModuleDrill;
            return PracticeMode.ExamPaper;
        }

        public static string ToDisplayName(this TimerCountDirection dir)
        {
            return dir == TimerCountDirection.Countdown ? "倒计时" : "正计时";
        }

        public static TimerCountDirection ParseDirection(string raw)
        {
            if (raw == "正计时" || string.Equals(raw, "stopwatch", StringComparison.OrdinalIgnoreCase))
                return TimerCountDirection.Stopwatch;
            return TimerCountDirection.Countdown;
        }

        public static string ToDisplayName(this ModuleCategory cat)
        {
            switch (cat)
            {
                case ModuleCategory.XingcePaper: return "行测套卷";
                case ModuleCategory.ShenlunPaper: return "申论套卷";
                case ModuleCategory.Yanyu: return "言语理解";
                case ModuleCategory.Panduan: return "判断推理";
                case ModuleCategory.Ziliao: return "资料分析";
                case ModuleCategory.Shuliang: return "数量关系";
                case ModuleCategory.Changshi: return "常识/政治";
                case ModuleCategory.ShenlunDrill: return "申论专项";
                default: return "自定义";
            }
        }

        public static ModuleCategory ParseCategory(string raw)
        {
            switch (raw)
            {
                case "行测套卷": return ModuleCategory.XingcePaper;
                case "申论套卷": return ModuleCategory.ShenlunPaper;
                case "言语理解": return ModuleCategory.Yanyu;
                case "判断推理": return ModuleCategory.Panduan;
                case "资料分析": return ModuleCategory.Ziliao;
                case "数量关系": return ModuleCategory.Shuliang;
                case "常识/政治": return ModuleCategory.Changshi;
                case "申论专项": return ModuleCategory.ShenlunDrill;
                default: return ModuleCategory.Custom;
            }
        }

        public static string ShortName(this ModuleCategory cat)
        {
            switch (cat)
            {
                case ModuleCategory.XingcePaper: return "行测套卷";
                case ModuleCategory.ShenlunPaper: return "申论套卷";
                case ModuleCategory.Yanyu: return "言语";
                case ModuleCategory.Panduan: return "判断";
                case ModuleCategory.Ziliao: return "资料";
                case ModuleCategory.Shuliang: return "数量";
                case ModuleCategory.Changshi: return "常识";
                case ModuleCategory.ShenlunDrill: return "申论";
                default: return "自定义";
            }
        }

        public static Color GetColor(this ModuleCategory cat)
        {
            switch (cat)
            {
                case ModuleCategory.XingcePaper: return Color.FromRgb(41, 115, 224);
                case ModuleCategory.ShenlunPaper: return Color.FromRgb(143, 77, 199);
                case ModuleCategory.Yanyu: return Color.FromRgb(38, 158, 140);
                case ModuleCategory.Panduan: return Color.FromRgb(64, 122, 219);
                case ModuleCategory.Ziliao: return Color.FromRgb(224, 117, 41);
                case ModuleCategory.Shuliang: return Color.FromRgb(209, 66, 92);
                case ModuleCategory.Changshi: return Color.FromRgb(115, 143, 56);
                case ModuleCategory.ShenlunDrill: return Color.FromRgb(158, 97, 194);
                default: return Color.FromRgb(130, 134, 142);
            }
        }

        public static List<string> SubModules(this ModuleCategory cat)
        {
            switch (cat)
            {
                case ModuleCategory.Yanyu:
                    return new List<string> { "综合", "选词填空", "片段阅读", "语句表达", "篇章阅读" };
                case ModuleCategory.Panduan:
                    return new List<string> { "综合", "图形推理", "定义判断", "类比推理", "逻辑判断" };
                case ModuleCategory.Ziliao:
                    return new List<string> { "综合套练", "基期与现期", "增长率", "增长量", "比重问题", "平均数与倍数" };
                case ModuleCategory.Shuliang:
                    return new List<string> { "综合", "工程与行程", "经济利润", "排列组合与概率", "几何问题", "容斥与最值", "和差倍比" };
                case ModuleCategory.Changshi:
                    return new List<string> { "综合", "政治理论", "法律常识", "时政热点", "历史人文", "科技地理", "经济管理" };
                case ModuleCategory.ShenlunDrill:
                    return new List<string> { "综合", "归纳概括", "综合分析", "提出对策", "应用文写作", "大作文" };
                case ModuleCategory.XingcePaper:
                    return new List<string> { "国考真题", "省考真题", "模拟套卷" };
                case ModuleCategory.ShenlunPaper:
                    return new List<string> { "国考真题", "省考真题", "模拟套卷" };
                default:
                    return new List<string> { "综合" };
            }
        }

        public static string DefaultSubModule(this ModuleCategory cat)
        {
            var list = cat.SubModules();
            return list.Count > 0 ? list[0] : "综合";
        }

        public static List<int> RecommendedQuestionCounts(this ModuleCategory cat)
        {
            switch (cat)
            {
                case ModuleCategory.ShenlunDrill:
                    return new List<int> { 1, 2, 3, 4, 5 };
                case ModuleCategory.Shuliang:
                    return new List<int> { 5, 10, 15, 20, 25, 30 };
                default:
                    return new List<int> { 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 60 };
            }
        }

        public static string InferSubModule(this ModuleCategory cat, string title)
        {
            string t = (title ?? "").ToLowerInvariant();
            switch (cat)
            {
                case ModuleCategory.Yanyu:
                    if (t.Contains("选词") || t.Contains("逻辑填空") || t.Contains("填空")) return "选词填空";
                    if (t.Contains("片段") || t.Contains("主旨") || t.Contains("意图") || t.Contains("细节")) return "片段阅读";
                    if (t.Contains("语句") || t.Contains("排序") || t.Contains("接语")) return "语句表达";
                    if (t.Contains("篇章")) return "篇章阅读";
                    return "综合";
                case ModuleCategory.Panduan:
                    if (t.Contains("图推") || t.Contains("图形")) return "图形推理";
                    if (t.Contains("定义")) return "定义判断";
                    if (t.Contains("类比")) return "类比推理";
                    if (t.Contains("逻辑") || t.Contains("削弱") || t.Contains("加强") || t.Contains("翻译")) return "逻辑判断";
                    return "综合";
                case ModuleCategory.Ziliao:
                    if (t.Contains("基期") || t.Contains("现期")) return "基期与现期";
                    if (t.Contains("增长率") || t.Contains("增速")) return "增长率";
                    if (t.Contains("增长量")) return "增长量";
                    if (t.Contains("比重")) return "比重问题";
                    if (t.Contains("平均") || t.Contains("倍数")) return "平均数与倍数";
                    return "综合套练";
                case ModuleCategory.Shuliang:
                    if (t.Contains("工程") || t.Contains("行程")) return "工程与行程";
                    if (t.Contains("经济") || t.Contains("利润")) return "经济利润";
                    if (t.Contains("排列") || t.Contains("组合") || t.Contains("概率")) return "排列组合与概率";
                    if (t.Contains("几何")) return "几何问题";
                    if (t.Contains("容斥") || t.Contains("最值")) return "容斥与最值";
                    if (t.Contains("和差") || t.Contains("倍比")) return "和差倍比";
                    return "综合";
                case ModuleCategory.Changshi:
                    if (t.Contains("政治") || t.Contains("马原") || t.Contains("毛中特")) return "政治理论";
                    if (t.Contains("法律") || t.Contains("法")) return "法律常识";
                    if (t.Contains("时政")) return "时政热点";
                    if (t.Contains("历史") || t.Contains("人文") || t.Contains("文史")) return "历史人文";
                    if (t.Contains("科技") || t.Contains("地理")) return "科技地理";
                    if (t.Contains("经济") || t.Contains("管理")) return "经济管理";
                    return "综合";
                case ModuleCategory.ShenlunDrill:
                    if (t.Contains("概括")) return "归纳概括";
                    if (t.Contains("分析")) return "综合分析";
                    if (t.Contains("对策")) return "提出对策";
                    if (t.Contains("应用文") || t.Contains("公文")) return "应用文写作";
                    if (t.Contains("大作文") || t.Contains("作文")) return "大作文";
                    return "综合";
                default:
                    return cat.DefaultSubModule();
            }
        }
    }

    public class ExamSegment
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int PlannedMinutes { get; set; }
        public int QuestionCount { get; set; }

        public ExamSegment()
        {
            Id = Guid.NewGuid().ToString().ToUpperInvariant();
            Name = "";
        }

        public ExamSegment(string name, int plannedMinutes, int questionCount)
        {
            Id = Guid.NewGuid().ToString().ToUpperInvariant();
            Name = name;
            PlannedMinutes = plannedMinutes;
            QuestionCount = questionCount;
        }

        public double PlannedSeconds
        {
            get { return PlannedMinutes * 60.0; }
        }

        public ExamSegment Clone()
        {
            return new ExamSegment
            {
                Id = this.Id,
                Name = this.Name,
                PlannedMinutes = this.PlannedMinutes,
                QuestionCount = this.QuestionCount
            };
        }
    }

    public class PracticePreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public PracticeMode Mode { get; set; }
        public ModuleCategory Category { get; set; }
        public int DurationMinutes { get; set; }
        public int QuestionCount { get; set; }
        public TimerCountDirection DefaultDirection { get; set; }
        public List<ExamSegment> Segments { get; set; }
        public bool IsBuiltIn { get; set; }

        public PracticePreset()
        {
            Id = Guid.NewGuid().ToString().ToUpperInvariant();
            Name = "";
            Subtitle = "";
            DefaultDirection = TimerCountDirection.Countdown;
            Segments = new List<ExamSegment>();
        }

        public double DurationSeconds
        {
            get { return DurationMinutes * 60.0; }
        }

        public PracticePreset Clone()
        {
            return new PracticePreset
            {
                Id = this.Id,
                Name = this.Name,
                Subtitle = this.Subtitle,
                Mode = this.Mode,
                Category = this.Category,
                DurationMinutes = this.DurationMinutes,
                QuestionCount = this.QuestionCount,
                DefaultDirection = this.DefaultDirection,
                Segments = this.Segments.Select(s => s.Clone()).ToList(),
                IsBuiltIn = this.IsBuiltIn
            };
        }

        public static List<PracticePreset> CreateBuiltInPresets()
        {
            return new List<PracticePreset>
            {
                // 套卷模式
                new PracticePreset
                {
                    Id = "11111111-1111-1111-1111-111111111101",
                    Name = "行测 · 国考标准套卷",
                    Subtitle = "120 分钟 · 135 题 · 含六段节奏建议",
                    Mode = PracticeMode.ExamPaper,
                    Category = ModuleCategory.XingcePaper,
                    DurationMinutes = 120,
                    QuestionCount = 135,
                    DefaultDirection = TimerCountDirection.Countdown,
                    Segments = new List<ExamSegment>
                    {
                        new ExamSegment("政治理论与常识", 12, 35),
                        new ExamSegment("言语理解与表达", 28, 30),
                        new ExamSegment("判断推理", 35, 35),
                        new ExamSegment("资料分析", 25, 20),
                        new ExamSegment("数量关系", 15, 15),
                        new ExamSegment("涂卡与复核", 5, 0)
                    },
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "11111111-1111-1111-1111-111111111102",
                    Name = "行测 · 省考联考套卷",
                    Subtitle = "120 分钟 · 120 题 · 含五段节奏建议",
                    Mode = PracticeMode.ExamPaper,
                    Category = ModuleCategory.XingcePaper,
                    DurationMinutes = 120,
                    QuestionCount = 120,
                    DefaultDirection = TimerCountDirection.Countdown,
                    Segments = new List<ExamSegment>
                    {
                        new ExamSegment("常识判断", 10, 20),
                        new ExamSegment("言语理解", 32, 35),
                        new ExamSegment("判断推理", 35, 35),
                        new ExamSegment("资料分析", 25, 20),
                        new ExamSegment("数量关系与涂卡", 18, 10)
                    },
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "11111111-1111-1111-1111-111111111103",
                    Name = "行测 · 90分钟紧凑卷",
                    Subtitle = "90 分钟 · 100 题 · 广东/江苏/模考冲刺",
                    Mode = PracticeMode.ExamPaper,
                    Category = ModuleCategory.XingcePaper,
                    DurationMinutes = 90,
                    QuestionCount = 100,
                    DefaultDirection = TimerCountDirection.Countdown,
                    Segments = new List<ExamSegment>
                    {
                        new ExamSegment("常识判断", 8, 15),
                        new ExamSegment("言语理解", 22, 25),
                        new ExamSegment("判断推理", 27, 30),
                        new ExamSegment("资料分析", 20, 20),
                        new ExamSegment("数量与检查", 13, 10)
                    },
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "11111111-1111-1111-1111-111111111104",
                    Name = "申论 · 国考套卷",
                    Subtitle = "180 分钟 · 5 题 · 阅读+小题+大作文",
                    Mode = PracticeMode.ExamPaper,
                    Category = ModuleCategory.ShenlunPaper,
                    DurationMinutes = 180,
                    QuestionCount = 5,
                    DefaultDirection = TimerCountDirection.Countdown,
                    Segments = new List<ExamSegment>
                    {
                        new ExamSegment("审题与精读材料", 25, 0),
                        new ExamSegment("前三道小题作答", 65, 3),
                        new ExamSegment("公文/应用文写作", 30, 1),
                        new ExamSegment("大作文立意与写作", 55, 1),
                        new ExamSegment("通读检查字迹", 5, 0)
                    },
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "11111111-1111-1111-1111-111111111105",
                    Name = "申论 · 省考套卷",
                    Subtitle = "150 分钟 · 4 题 · 省考标准时长",
                    Mode = PracticeMode.ExamPaper,
                    Category = ModuleCategory.ShenlunPaper,
                    DurationMinutes = 150,
                    QuestionCount = 4,
                    DefaultDirection = TimerCountDirection.Countdown,
                    Segments = new List<ExamSegment>
                    {
                        new ExamSegment("审题与阅读材料", 20, 0),
                        new ExamSegment("小题与公文作答", 70, 3),
                        new ExamSegment("大作文写作", 55, 1),
                        new ExamSegment("检查核对", 5, 0)
                    },
                    IsBuiltIn = true
                },

                // 模块刷题模式（秒表计时）
                new PracticePreset
                {
                    Id = "22222222-2222-2222-2222-222222222201",
                    Name = "言语理解",
                    Subtitle = "秒表计时 · 建议 20 题",
                    Mode = PracticeMode.ModuleDrill,
                    Category = ModuleCategory.Yanyu,
                    DurationMinutes = 18,
                    QuestionCount = 20,
                    DefaultDirection = TimerCountDirection.Stopwatch,
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "22222222-2222-2222-2222-222222222202",
                    Name = "判断推理",
                    Subtitle = "秒表计时 · 建议 20 题",
                    Mode = PracticeMode.ModuleDrill,
                    Category = ModuleCategory.Panduan,
                    DurationMinutes = 18,
                    QuestionCount = 20,
                    DefaultDirection = TimerCountDirection.Stopwatch,
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "22222222-2222-2222-2222-222222222203",
                    Name = "资料分析",
                    Subtitle = "秒表计时 · 建议 20 题（4篇）",
                    Mode = PracticeMode.ModuleDrill,
                    Category = ModuleCategory.Ziliao,
                    DurationMinutes = 25,
                    QuestionCount = 20,
                    DefaultDirection = TimerCountDirection.Stopwatch,
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "22222222-2222-2222-2222-222222222204",
                    Name = "数量关系",
                    Subtitle = "秒表计时 · 建议 10 题",
                    Mode = PracticeMode.ModuleDrill,
                    Category = ModuleCategory.Shuliang,
                    DurationMinutes = 15,
                    QuestionCount = 10,
                    DefaultDirection = TimerCountDirection.Stopwatch,
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "22222222-2222-2222-2222-222222222205",
                    Name = "常识 / 政治理论",
                    Subtitle = "秒表计时 · 建议 20 题",
                    Mode = PracticeMode.ModuleDrill,
                    Category = ModuleCategory.Changshi,
                    DurationMinutes = 10,
                    QuestionCount = 20,
                    DefaultDirection = TimerCountDirection.Stopwatch,
                    IsBuiltIn = true
                },
                new PracticePreset
                {
                    Id = "22222222-2222-2222-2222-222222222206",
                    Name = "申论专项",
                    Subtitle = "秒表计时 · 小题或公文精练",
                    Mode = PracticeMode.ModuleDrill,
                    Category = ModuleCategory.ShenlunDrill,
                    DurationMinutes = 35,
                    QuestionCount = 1,
                    DefaultDirection = TimerCountDirection.Stopwatch,
                    IsBuiltIn = true
                }
            };
        }
    }

    public class SplitRecord
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public double ActualSeconds { get; set; }
        public double? PlannedSeconds { get; set; }
        public double CumulativeSeconds { get; set; }

        public SplitRecord()
        {
            Id = Guid.NewGuid().ToString().ToUpperInvariant();
            Label = "";
        }

        public double? DeltaSeconds
        {
            get
            {
                if (!PlannedSeconds.HasValue) return null;
                return ActualSeconds - PlannedSeconds.Value;
            }
        }
    }

    public class StudyRecord
    {
        public string Id { get; set; }
        public DateTime Date { get; set; }
        public string Title { get; set; }
        public PracticeMode Mode { get; set; }
        public ModuleCategory Category { get; set; }
        public string SubModule { get; set; }
        public TimerCountDirection Direction { get; set; }
        public double TargetDurationSeconds { get; set; }
        public double ActualDurationSeconds { get; set; }
        public int TotalQuestions { get; set; }
        public int? CorrectQuestions { get; set; }
        public List<SplitRecord> Splits { get; set; }
        public string Note { get; set; }

        public StudyRecord()
        {
            Id = Guid.NewGuid().ToString().ToUpperInvariant();
            Date = DateTime.Now;
            Title = "";
            Splits = new List<SplitRecord>();
            Note = "";
        }

        public string EffectiveSubModule
        {
            get
            {
                if (string.IsNullOrWhiteSpace(SubModule)) return null;
                return SubModule.Trim();
            }
        }

        public double? Accuracy
        {
            get
            {
                if (!CorrectQuestions.HasValue || TotalQuestions <= 0) return null;
                return (double)CorrectQuestions.Value / (double)TotalQuestions;
            }
        }

        public double? AverageSecondsPerQuestion
        {
            get
            {
                if (TotalQuestions <= 0) return null;
                return ActualDurationSeconds / (double)TotalQuestions;
            }
        }

        public bool IsOvertime
        {
            get
            {
                return Direction == TimerCountDirection.Countdown
                    && TargetDurationSeconds > 0
                    && ActualDurationSeconds > TargetDurationSeconds;
            }
        }

        public double OvertimeSeconds
        {
            get { return Math.Max(0.0, ActualDurationSeconds - TargetDurationSeconds); }
        }

        public StudyRecord Clone()
        {
            return new StudyRecord
            {
                Id = this.Id,
                Date = this.Date,
                Title = this.Title,
                Mode = this.Mode,
                Category = this.Category,
                SubModule = this.SubModule,
                Direction = this.Direction,
                TargetDurationSeconds = this.TargetDurationSeconds,
                ActualDurationSeconds = this.ActualDurationSeconds,
                TotalQuestions = this.TotalQuestions,
                CorrectQuestions = this.CorrectQuestions,
                Splits = this.Splits.Select(s => new SplitRecord
                {
                    Id = s.Id,
                    Label = s.Label,
                    ActualSeconds = s.ActualSeconds,
                    PlannedSeconds = s.PlannedSeconds,
                    CumulativeSeconds = s.CumulativeSeconds
                }).ToList(),
                Note = this.Note
            };
        }
    }

    public class PendingSessionDraft
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public PracticeMode Mode { get; set; }
        public ModuleCategory Category { get; set; }
        public string SubModule { get; set; }
        public TimerCountDirection Direction { get; set; }
        public double TargetDurationSeconds { get; set; }
        public double ActualDurationSeconds { get; set; }
        public int TotalQuestions { get; set; }
        public List<SplitRecord> Splits { get; set; }

        public PendingSessionDraft()
        {
            Id = Guid.NewGuid().ToString().ToUpperInvariant();
            Title = "";
            Splits = new List<SplitRecord>();
        }
    }

    public class CelebrationEvent
    {
        public string Id { get; private set; }
        public DateTime StartedAtUtc { get; private set; }
        public string Headline { get; private set; }
        public string Subtitle { get; private set; }

        public CelebrationEvent(string headline, string subtitle)
        {
            Id = Guid.NewGuid().ToString();
            StartedAtUtc = DateTime.UtcNow;
            Headline = headline;
            Subtitle = subtitle;
        }
    }

    public static class TimeFormatterUtil
    {
        public static string FormatClock(double seconds, bool alwaysShowHours)
        {
            bool isNegative = seconds < 0;
            int absSec = (int)Math.Floor(Math.Abs(seconds));
            int h = absSec / 3600;
            int m = (absSec % 3600) / 60;
            int s = absSec % 60;
            string sign = isNegative ? "-" : "";
            if (h > 0 || alwaysShowHours)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}{1:00}:{2:00}:{3:00}", sign, h, m, s);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0}{1:00}:{2:00}", sign, m, s);
        }

        public static string FormatClock(double seconds)
        {
            return FormatClock(seconds, false);
        }

        public static string FormatStopwatch(double seconds)
        {
            double clamped = Math.Max(0.0, seconds);
            int totalCentis = (int)Math.Floor(clamped * 100.0);
            int h = totalCentis / 360000;
            int m = (totalCentis % 360000) / 6000;
            int s = (totalCentis % 6000) / 100;
            int c = totalCentis % 100;
            if (h > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}.{3:00}", h, m, s, c);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}.{2:00}", m, s, c);
        }

        public static string FormatHumanDuration(double seconds)
        {
            int total = (int)Math.Round(seconds);
            int h = total / 3600;
            int m = (total % 3600) / 60;
            int s = total % 60;
            if (h > 0)
            {
                return string.Format("{0}小时{1}分", h, m);
            }
            if (m > 0)
            {
                return s > 0 ? string.Format("{0}分{1}秒", m, s) : string.Format("{0}分钟", m);
            }
            return string.Format("{0}秒", s);
        }

        public static string FormatPerQuestion(double seconds)
        {
            int total = (int)Math.Round(seconds);
            if (total >= 60)
            {
                int m = total / 60;
                int s = total % 60;
                return s > 0 ? string.Format("{0}分{1}秒/题", m, s) : string.Format("{0}分/题", m);
            }
            return string.Format("{0}秒/题", total);
        }

        public static string FormatDelta(double seconds)
        {
            int rounded = (int)Math.Round(seconds);
            if (rounded == 0) return "刚好达标";
            int absVal = Math.Abs(rounded);
            int m = absVal / 60;
            int s = absVal % 60;
            string text = m > 0
                ? (s > 0 ? string.Format("{0}分{1}秒", m, s) : string.Format("{0}分", m))
                : string.Format("{0}秒", s);
            return rounded > 0 ? "慢 " + text : "快 " + text;
        }
    }
}
