using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MsStoreAccountSwitcher
{
    public class ThemePalette
    {
        public bool IsDark { get; private set; }
        public Color BgWindow { get; private set; }
        public Color BgSurface { get; private set; }
        public Color BgSecondaryBtn { get; private set; }
        public Color BgOnboarding { get; private set; }
        public Color BorderOnboarding { get; private set; }
        public Color TitleOnboarding { get; private set; }
        public Color BodyOnboarding { get; private set; }
        public Color BgInput { get; private set; }
        public Color BorderSubtle { get; private set; }
        public Color AccentBlue { get; private set; }
        public Color AccentGreen { get; private set; }
        public Color DangerRed { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color HoverTint { get; private set; }
        public Color SoftAccentBg { get; private set; }
        public Color SoftAccentText { get; private set; }
        public Color SoftAccentBorder { get; private set; }

        public static readonly ThemePalette Light = new ThemePalette
        {
            IsDark = false,
            BgWindow = Color.FromArgb(245, 247, 250),
            BgSurface = Color.White,
            BgSecondaryBtn = Color.FromArgb(244, 246, 250),
            BgOnboarding = Color.FromArgb(238, 245, 253),
            BorderOnboarding = Color.FromArgb(190, 215, 242),
            TitleOnboarding = Color.FromArgb(0, 82, 155),
            BodyOnboarding = Color.FromArgb(45, 60, 80),
            BgInput = Color.White,
            BorderSubtle = Color.FromArgb(225, 230, 238),
            AccentBlue = Color.FromArgb(0, 103, 192),
            AccentGreen = Color.FromArgb(16, 124, 65),
            DangerRed = Color.FromArgb(190, 50, 50),
            TextPrimary = Color.FromArgb(26, 32, 44),
            TextMuted = Color.FromArgb(95, 108, 128),
            HoverTint = Color.FromArgb(240, 244, 248),
            SoftAccentBg = Color.FromArgb(240, 245, 252),
            SoftAccentText = Color.FromArgb(0, 90, 170),
            SoftAccentBorder = Color.FromArgb(180, 208, 238)
        };

        public static readonly ThemePalette Dark = new ThemePalette
        {
            IsDark = true,
            BgWindow = Color.FromArgb(24, 26, 31),
            BgSurface = Color.FromArgb(34, 37, 44),
            BgSecondaryBtn = Color.FromArgb(44, 48, 58),
            BgOnboarding = Color.FromArgb(27, 40, 56),
            BorderOnboarding = Color.FromArgb(49, 76, 108),
            TitleOnboarding = Color.FromArgb(124, 196, 250),
            BodyOnboarding = Color.FromArgb(205, 218, 234),
            BgInput = Color.FromArgb(40, 44, 53),
            BorderSubtle = Color.FromArgb(56, 61, 74),
            AccentBlue = Color.FromArgb(36, 142, 235),
            AccentGreen = Color.FromArgb(40, 176, 106),
            DangerRed = Color.FromArgb(242, 109, 109),
            TextPrimary = Color.FromArgb(240, 242, 245),
            TextMuted = Color.FromArgb(163, 170, 184),
            HoverTint = Color.FromArgb(52, 57, 70),
            SoftAccentBg = Color.FromArgb(32, 49, 70),
            SoftAccentText = Color.FromArgb(130, 198, 255),
            SoftAccentBorder = Color.FromArgb(55, 86, 124)
        };
    }

    public static class ThemeManager
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static bool IsSystemDarkMode()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            return ((int)val) == 0;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static ThemePalette Current
        {
            get { return IsSystemDarkMode() ? ThemePalette.Dark : ThemePalette.Light; }
        }

        public static void ApplyTitleBarTheme(IntPtr handle, bool isDark)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                int val = isDark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref val, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref val, sizeof(int));
                }
            }
            catch { }
        }
    }
}
