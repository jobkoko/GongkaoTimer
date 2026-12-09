using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace GongkaoTimer.Services
{
    public static class ThemeManager
    {
        public static bool IsDark { get; private set; }

        public static readonly FontFamily UiFont = new FontFamily("Microsoft YaHei UI, Segoe UI, PingFang SC");
        public static readonly FontFamily ClockFont = new FontFamily("Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI");

        // Core Colors (Apple/Win11 minimalist aesthetic)
        public static Color WindowBg { get { return IsDark ? Color.FromRgb(28, 28, 30) : Color.FromRgb(251, 251, 252); } }
        public static Color SidebarBg { get { return IsDark ? Color.FromRgb(35, 35, 38) : Color.FromRgb(244, 245, 247); } }
        public static Color CardBg { get { return IsDark ? Color.FromRgb(42, 42, 46) : Color.FromRgb(255, 255, 255); } }
        public static Color SubtleSurface { get { return IsDark ? Color.FromArgb(14, 255, 255, 255) : Color.FromArgb(10, 0, 0, 0); } }
        public static Color SubtleSurfaceStrong { get { return IsDark ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(18, 0, 0, 0); } }
        public static Color HoverSurface { get { return IsDark ? Color.FromArgb(18, 255, 255, 255) : Color.FromArgb(12, 0, 0, 0); } }
        public static Color SelectedSurface { get { return IsDark ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(20, 0, 0, 0); } }
        public static Color DividerColor { get { return IsDark ? Color.FromArgb(32, 255, 255, 255) : Color.FromArgb(24, 0, 0, 0); } }
        public static Color BorderSubtle { get { return IsDark ? Color.FromArgb(36, 255, 255, 255) : Color.FromArgb(22, 0, 0, 0); } }
        public static Color ControlBg { get { return IsDark ? Color.FromRgb(46, 46, 50) : Color.FromRgb(255, 255, 255); } }
        public static Color HudBg { get { return IsDark ? Color.FromArgb(236, 36, 36, 40) : Color.FromArgb(242, 250, 250, 252); } }
        public static Color BadgeBg { get { return IsDark ? Color.FromArgb(238, 42, 42, 46) : Color.FromArgb(244, 255, 255, 255); } }

        public static Color TextPrimary { get { return IsDark ? Color.FromRgb(245, 245, 247) : Color.FromRgb(26, 28, 32); } }
        public static Color TextSecondary { get { return IsDark ? Color.FromRgb(166, 168, 174) : Color.FromRgb(108, 114, 124); } }
        public static Color TextTertiary { get { return IsDark ? Color.FromRgb(120, 122, 128) : Color.FromRgb(152, 158, 168); } }

        public static Color AccentBlue { get { return Color.FromRgb(18, 114, 245); } }
        public static Color AccentOrange { get { return Color.FromRgb(242, 138, 22); } }
        public static Color AccentGreen { get { return Color.FromRgb(28, 166, 86); } }
        public static Color AccentGreenDark { get { return IsDark ? Color.FromRgb(78, 214, 128) : Color.FromRgb(26, 143, 66); } }
        public static Color AccentRed { get { return Color.FromRgb(232, 66, 66); } }

        public static SolidColorBrush Brush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush Brush(Color c, double opacity)
        {
            var c2 = Color.FromArgb((byte)Math.Max(0, Math.Min(255, (int)(opacity * 255.0))), c.R, c.G, c.B);
            var b = new SolidColorBrush(c2);
            b.Freeze();
            return b;
        }

        public static void DetectSystemTheme()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            IsDark = ((int)val) == 0;
                            return;
                        }
                    }
                }
            }
            catch { }
            IsDark = false;
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        public static void ApplyWin11WindowEffects(Window window)
        {
            try
            {
                var helper = new WindowInteropHelper(window);
                if (helper.Handle == IntPtr.Zero) return;

                int darkVal = IsDark ? 1 : 0;
                DwmSetWindowAttribute(helper.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkVal, sizeof(int));

                int roundVal = DWMWCP_ROUND;
                DwmSetWindowAttribute(helper.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref roundVal, sizeof(int));
            }
            catch { }
        }
    }
}
