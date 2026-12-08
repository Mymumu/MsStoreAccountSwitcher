using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace MsStoreAccountSwitcher
{
    static class Program
    {
        private const string MutexName = "Local\\MsStoreAccountSwitcher_SingleInstance_Mutex";

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [STAThread]
        static int Main(string[] args)
        {
            var preConfig = StoreEngine.LoadConfig();
            Strings.SetLanguage(preConfig.Language);

            // Optional CLI silent switch mode:
            // MsStoreAccountSwitcher.exe --switch "LabelOrWebAccountId" [--open-store] [--restart-xbox]
            if (args != null && args.Length >= 2 &&
                string.Equals(args[0], "--switch", StringComparison.OrdinalIgnoreCase))
            {
                return RunCliSwitch(args);
            }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    IntPtr hwnd = FindWindow(null, Strings.AppTitleZh);
                    if (hwnd == IntPtr.Zero)
                    {
                        hwnd = FindWindow(null, Strings.AppTitleEn);
                    }
                    if (hwnd != IntPtr.Zero)
                    {
                        ShowWindow(hwnd, 9 /* SW_RESTORE */);
                        SetForegroundWindow(hwnd);
                    }
                    else
                    {
                        MessageBox.Show(
                            Strings.T(
                                "程序已在运行中，请查看任务栏或右下角系统托盘图标。",
                                "The application is already running. Check your taskbar or system tray."),
                            Strings.AppTitle,
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
                return 0;
            }
        }

        private static int RunCliSwitch(string[] args)
        {
            string query = args[1];
            bool openStore = false;
            bool restartXbox = false;
            for (int i = 2; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--open-store", StringComparison.OrdinalIgnoreCase))
                {
                    openStore = true;
                }
                else if (string.Equals(args[i], "--restart-xbox", StringComparison.OrdinalIgnoreCase))
                {
                    restartXbox = true;
                }
            }

            try
            {
                var config = StoreEngine.LoadConfig();
                StoreProfile target = null;
                foreach (var p in config.Profiles)
                {
                    if (string.Equals(p.Label, query, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(p.WebAccountId, query, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(p.ProfileId, query, StringComparison.OrdinalIgnoreCase))
                    {
                        target = p;
                        break;
                    }
                }

                if (target == null)
                {
                    MessageBox.Show(
                        Strings.T(
                            "找不到名为 \"" + query + "\" 的已保存账号快照。",
                            "Saved account snapshot \"" + query + "\" was not found."),
                        Strings.AppTitle,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return 2;
                }

                StoreEngine.SwitchToProfile(config, target, openStore, restartXbox);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    Strings.T("静默切换失败: ", "Silent switch failed: ") + ex.Message,
                    Strings.AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
