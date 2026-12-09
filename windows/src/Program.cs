using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using GongkaoTimer.Models;
using GongkaoTimer.Services;
using GongkaoTimer.Views;

namespace GongkaoTimer
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            ThemeManager.DetectSystemTheme();

            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;

            // Load persisted records & presets
            var store = new PersistenceManager();
            var engine = new TimerEngine();

            var firstExam = store.Presets.FirstOrDefault(p => p.Mode == PracticeMode.ExamPaper);
            if (firstExam != null)
            {
                engine.ApplyPreset(firstExam);
            }

            var mainWindow = new MainWindow(engine, store);
            app.MainWindow = mainWindow;
            app.Run(mainWindow);
        }
    }
}
