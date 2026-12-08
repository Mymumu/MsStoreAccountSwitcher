using System;
using System.Globalization;

namespace MsStoreAccountSwitcher
{
    public static class Strings
    {
        public static bool IsEnglish { get; private set; }

        static Strings()
        {
            string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            IsEnglish = !string.Equals(iso, "zh", StringComparison.OrdinalIgnoreCase);
        }

        public static void SetLanguage(string langCode)
        {
            if (string.Equals(langCode, "en", StringComparison.OrdinalIgnoreCase))
            {
                IsEnglish = true;
            }
            else if (string.Equals(langCode, "zh", StringComparison.OrdinalIgnoreCase))
            {
                IsEnglish = false;
            }
            else
            {
                string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                IsEnglish = !string.Equals(iso, "zh", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string CurrentCode
        {
            get { return IsEnglish ? "en" : "zh"; }
        }

        public static string T(string zh, string en)
        {
            return IsEnglish ? en : zh;
        }

        public static string AppTitleZh { get { return "微软商店账号快切工具"; } }
        public static string AppTitleEn { get { return "Microsoft Store Account Switcher"; } }
        public static string AppTitle { get { return T(AppTitleZh, AppTitleEn); } }
    }
}
