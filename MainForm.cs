using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MsStoreAccountSwitcher
{
    public class MainForm : Form
    {
        private AppConfig _config;
        private LiveStoreState _liveState;
        private ThemePalette _theme;
        private float _dpiScale = 1.0F;
        private bool _themeSubscribed;

        private TableLayoutPanel _headerPanel;
        private Label _lblHeaderBadge;
        private Label _lblCurrentAccount;
        private Label _lblCurrentDetail;
        private Button _btnLang;
        private Button _btnRefresh;
        private Button _btnOpenStore;

        private FlowLayoutPanel _cardsPanel;

        private TableLayoutPanel _footerPanel;
        private Button _btnCapture;
        private CheckBox _chkOpenStoreAfter;
        private CheckBox _chkRestartXboxAfter;
        private Button _btnRollback;
        private Button _btnPasskeyGuide;
        private Label _lblStatus;
        private Label _lblVersion;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;

        public MainForm()
        {
            _config = StoreEngine.LoadConfig();
            Strings.SetLanguage(_config.Language);
            _theme = ThemeManager.Current;

            using (var g = CreateGraphics())
            {
                _dpiScale = g.DpiX / 96.0F;
            }

            Text = Strings.AppTitle;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _theme.BgWindow;
            Font = new Font(GetUiFontFamily(), 9.5F, FontStyle.Regular);
            Size = new Size(S(780), S(615));
            MinimumSize = new Size(S(680), S(515));
            Icon = LoadAppIcon();

            InitializeUi();
            InitializeTray();
            ApplyThemeToChrome();
            ApplyLanguageStrings();
            RefreshAll(false);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!_themeSubscribed)
            {
                SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
                _themeSubscribed = true;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_theme != null)
            {
                ThemeManager.ApplyTitleBarTheme(Handle, _theme.IsDark);
            }
        }

        private void OnSystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General ||
                e.Category == UserPreferenceCategory.Color ||
                e.Category == UserPreferenceCategory.VisualStyle)
            {
                if (IsHandleCreated && !IsDisposed)
                {
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            var next = ThemeManager.Current;
                            if (next.IsDark != _theme.IsDark)
                            {
                                _theme = next;
                                ThemeManager.ApplyTitleBarTheme(Handle, _theme.IsDark);
                                ApplyThemeToChrome();
                                RefreshAll(false);
                            }
                        });
                    }
                    catch { }
                }
            }
        }

        private string GetUiFontFamily()
        {
            return Strings.IsEnglish ? "Segoe UI" : "Microsoft YaHei UI";
        }

        private static string GetAppVersionDisplay()
        {
            try
            {
                var ver = Assembly.GetExecutingAssembly().GetName().Version;
                if (ver != null)
                {
                    return string.Format("v{0}.{1}.{2}", ver.Major, ver.Minor, ver.Build);
                }
            }
            catch { }
            return "v1.0.0";
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        private void InitializeUi()
        {
            // --- Header: Responsive 2-column TableLayoutPanel ---
            _headerPanel = new TableLayoutPanel();
            _headerPanel.Dock = DockStyle.Top;
            _headerPanel.AutoSize = true;
            _headerPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _headerPanel.ColumnCount = 2;
            _headerPanel.RowCount = 1;
            _headerPanel.Padding = new Padding(S(18), S(14), S(18), S(12));
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _headerPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(_theme.BorderSubtle))
                {
                    e.Graphics.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
                }
            };

            var headerLeft = new TableLayoutPanel();
            headerLeft.Dock = DockStyle.Fill;
            headerLeft.AutoSize = true;
            headerLeft.ColumnCount = 1;
            headerLeft.RowCount = 3;
            headerLeft.Margin = new Padding(0);
            headerLeft.BackColor = Color.Transparent;

            _lblHeaderBadge = new Label();
            _lblHeaderBadge.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
            _lblHeaderBadge.AutoSize = true;
            _lblHeaderBadge.UseMnemonic = false;
            _lblHeaderBadge.Margin = new Padding(0, 0, 0, S(3));
            headerLeft.Controls.Add(_lblHeaderBadge, 0, 0);

            _lblCurrentAccount = new Label();
            _lblCurrentAccount.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            _lblCurrentAccount.AutoSize = true;
            _lblCurrentAccount.UseMnemonic = false;
            _lblCurrentAccount.Margin = new Padding(0, 0, 0, S(4));
            headerLeft.Controls.Add(_lblCurrentAccount, 0, 1);

            _lblCurrentDetail = new Label();
            _lblCurrentDetail.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            _lblCurrentDetail.AutoSize = true;
            _lblCurrentDetail.UseMnemonic = false;
            _lblCurrentDetail.Margin = new Padding(0);
            headerLeft.Controls.Add(_lblCurrentDetail, 0, 2);

            _headerPanel.Controls.Add(headerLeft, 0, 0);

            var headerRight = new FlowLayoutPanel();
            headerRight.AutoSize = true;
            headerRight.WrapContents = false;
            headerRight.Anchor = AnchorStyles.Right;
            headerRight.BackColor = Color.Transparent;
            headerRight.Margin = new Padding(S(12), S(10), 0, 0);

            _btnOpenStore = CreateSecondaryButton("");
            _btnOpenStore.Margin = new Padding(0, 0, S(8), 0);
            _btnOpenStore.Click += delegate
            {
                try
                {
                    StoreEngine.OpenMicrosoftStore();
                    SetStatus(Strings.T(
                        "已打开 Microsoft Store，可在右上角头像核对或切换账号。",
                        "Opened Microsoft Store. Check or sign into your account from the top-right avatar."));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        this,
                        Strings.T("打开商店失败: ", "Failed to open Microsoft Store: ") + ex.Message,
                        Strings.T("提示", "Notice"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            };
            headerRight.Controls.Add(_btnOpenStore);

            _btnRefresh = CreateSecondaryButton("");
            _btnRefresh.Margin = new Padding(0, 0, S(8), 0);
            _btnRefresh.Click += delegate { RefreshAll(true); };
            headerRight.Controls.Add(_btnRefresh);

            _btnLang = CreateSecondaryButton("");
            _btnLang.MinimumSize = new Size(S(56), S(34));
            _btnLang.Margin = new Padding(0);
            _btnLang.Click += OnToggleLanguageClick;
            headerRight.Controls.Add(_btnLang);

            _headerPanel.Controls.Add(headerRight, 1, 0);

            // --- Footer: Responsive TableLayoutPanel ---
            _footerPanel = new TableLayoutPanel();
            _footerPanel.Dock = DockStyle.Bottom;
            _footerPanel.AutoSize = true;
            _footerPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _footerPanel.ColumnCount = 1;
            _footerPanel.RowCount = 4;
            _footerPanel.Padding = new Padding(S(18), S(12), S(18), S(10));
            _footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _footerPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(_theme.BorderSubtle))
                {
                    e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
                }
            };

            var actionRow = new TableLayoutPanel();
            actionRow.Dock = DockStyle.Fill;
            actionRow.AutoSize = true;
            actionRow.ColumnCount = 2;
            actionRow.RowCount = 1;
            actionRow.Margin = new Padding(0, 0, 0, S(10));
            actionRow.BackColor = Color.Transparent;
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var leftActions = new FlowLayoutPanel();
            leftActions.AutoSize = true;
            leftActions.WrapContents = false;
            leftActions.Margin = new Padding(0);
            leftActions.BackColor = Color.Transparent;

            _btnCapture = CreatePrimaryButton("");
            _btnCapture.Margin = new Padding(0, 0, S(10), 0);
            _btnCapture.Click += OnCaptureClick;
            leftActions.Controls.Add(_btnCapture);

            _btnPasskeyGuide = CreateSecondaryButton("");
            _btnPasskeyGuide.Margin = new Padding(0);
            _btnPasskeyGuide.Click += delegate
            {
                using (var dlg = new PasskeyGuideDialog())
                {
                    dlg.ShowDialog(this);
                }
            };
            leftActions.Controls.Add(_btnPasskeyGuide);

            actionRow.Controls.Add(leftActions, 0, 0);

            _btnRollback = CreateSecondaryButton("");
            _btnRollback.Anchor = AnchorStyles.Right;
            _btnRollback.Margin = new Padding(S(10), 0, 0, 0);
            _btnRollback.Click += OnRollbackClick;
            actionRow.Controls.Add(_btnRollback, 1, 0);

            _footerPanel.Controls.Add(actionRow, 0, 0);

            _chkRestartXboxAfter = new CheckBox();
            _chkRestartXboxAfter.AutoSize = true;
            _chkRestartXboxAfter.UseMnemonic = false;
            _chkRestartXboxAfter.Checked = _config.RestartXboxAfterSwitch;
            _chkRestartXboxAfter.Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Regular);
            _chkRestartXboxAfter.Margin = new Padding(0, 0, 0, S(4));
            _chkRestartXboxAfter.CheckedChanged += delegate
            {
                _config.RestartXboxAfterSwitch = _chkRestartXboxAfter.Checked;
                StoreEngine.SaveConfig(_config);
            };
            _footerPanel.Controls.Add(_chkRestartXboxAfter, 0, 1);

            _chkOpenStoreAfter = new CheckBox();
            _chkOpenStoreAfter.AutoSize = true;
            _chkOpenStoreAfter.UseMnemonic = false;
            _chkOpenStoreAfter.Checked = _config.OpenStoreAfterSwitch;
            _chkOpenStoreAfter.Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Regular);
            _chkOpenStoreAfter.Margin = new Padding(0, 0, 0, S(6));
            _chkOpenStoreAfter.CheckedChanged += delegate
            {
                _config.OpenStoreAfterSwitch = _chkOpenStoreAfter.Checked;
                StoreEngine.SaveConfig(_config);
            };
            _footerPanel.Controls.Add(_chkOpenStoreAfter, 0, 2);

            var statusRow = new TableLayoutPanel();
            statusRow.Dock = DockStyle.Fill;
            statusRow.AutoSize = true;
            statusRow.ColumnCount = 2;
            statusRow.RowCount = 1;
            statusRow.Margin = new Padding(0);
            statusRow.BackColor = Color.Transparent;
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _lblStatus = new Label();
            _lblStatus.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            _lblStatus.AutoSize = true;
            _lblStatus.UseMnemonic = false;
            _lblStatus.Margin = new Padding(0);
            statusRow.Controls.Add(_lblStatus, 0, 0);

            _lblVersion = new Label();
            _lblVersion.Text = GetAppVersionDisplay();
            _lblVersion.Font = new Font("Microsoft YaHei UI", 8.2F, FontStyle.Regular);
            _lblVersion.AutoSize = true;
            _lblVersion.Anchor = AnchorStyles.Right;
            _lblVersion.Margin = new Padding(S(10), 0, 0, 0);
            statusRow.Controls.Add(_lblVersion, 1, 0);

            _footerPanel.Controls.Add(statusRow, 0, 3);

            // --- Center: Scrollable Account Cards ---
            _cardsPanel = new FlowLayoutPanel();
            _cardsPanel.Dock = DockStyle.Fill;
            _cardsPanel.FlowDirection = FlowDirection.TopDown;
            _cardsPanel.WrapContents = false;
            _cardsPanel.AutoScroll = true;
            _cardsPanel.Padding = new Padding(S(16), S(14), S(16), S(14));
            _cardsPanel.SizeChanged += delegate { ResizeCards(); };

            Controls.Add(_cardsPanel);
            Controls.Add(_headerPanel);
            Controls.Add(_footerPanel);
        }

        private void ApplyThemeToChrome()
        {
            BackColor = _theme.BgWindow;
            _headerPanel.BackColor = _theme.BgSurface;
            _footerPanel.BackColor = _theme.BgSurface;
            _cardsPanel.BackColor = _theme.BgWindow;

            _lblHeaderBadge.ForeColor = _theme.AccentBlue;
            _lblCurrentAccount.ForeColor = _theme.TextPrimary;
            _lblCurrentDetail.ForeColor = _theme.TextMuted;

            StylePrimaryButton(_btnCapture);
            StyleSecondaryButton(_btnOpenStore);
            StyleSecondaryButton(_btnRefresh);
            StyleSecondaryButton(_btnLang);
            StyleSecondaryButton(_btnPasskeyGuide);
            StyleSecondaryButton(_btnRollback);

            _chkRestartXboxAfter.ForeColor = _theme.TextPrimary;
            _chkOpenStoreAfter.ForeColor = _theme.TextPrimary;
            _lblStatus.ForeColor = _theme.TextMuted;
            _lblVersion.ForeColor = _theme.TextMuted;

            _headerPanel.Invalidate();
            _footerPanel.Invalidate();
        }

        private void ApplyLanguageStrings()
        {
            Text = Strings.AppTitle;
            if (_trayIcon != null)
            {
                _trayIcon.Text = Strings.T("微软商店账号快切工具", "MS Store Account Switcher");
            }

            _lblHeaderBadge.Text = Strings.T("当前微软商店登录账号", "ACTIVE MICROSOFT STORE ACCOUNT");
            _btnOpenStore.Text = Strings.T("打开商店核对", "Open Store");
            _btnRefresh.Text = Strings.T("刷新状态", "Refresh");
            _btnLang.Text = Strings.IsEnglish ? "中文" : "EN";

            _btnCapture.Text = Strings.T("+ 保存当前商店账号为快照", "+ Save Current Store Account");
            _btnPasskeyGuide.Text = Strings.T("无密码 / PIN 设置指引", "Passwordless / PIN Guide");
            _btnRollback.Text = Strings.T("回退上次状态", "Rollback Last");

            _chkRestartXboxAfter.Text = Strings.T(
                "切换后自动重启 Xbox App（不用开商店，大号直接在 Xbox 下载/玩新号游戏）",
                "Restart Xbox App after switching (refresh game library & install rights immediately)");
            _chkOpenStoreAfter.Text = Strings.T(
                "切换后自动打开微软商店核对（不勾选则完全后台静默秒切）",
                "Open Microsoft Store after switching to verify (leave unchecked for silent background switch)");

            SetStatus(Strings.T(
                "就绪 — 点击右上角关闭即彻底退出，最小化可缩到任务栏。",
                "Ready — Click Close to exit completely, or Minimize to keep in taskbar."));
        }

        private void OnToggleLanguageClick(object sender, EventArgs e)
        {
            string nextLang = Strings.IsEnglish ? "zh" : "en";
            Strings.SetLanguage(nextLang);
            _config.Language = nextLang;
            StoreEngine.SaveConfig(_config);

            ApplyLanguageStrings();
            RefreshAll(false);
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = Icon;
            _trayIcon.Text = Strings.T("微软商店账号快切工具", "MS Store Account Switcher");
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RebuildTrayMenu()
        {
            _trayMenu.Items.Clear();

            var header = new ToolStripMenuItem(Strings.T("点击账号立即静默切换", "Click an account to switch silently"));
            header.Enabled = false;
            _trayMenu.Items.Add(header);
            _trayMenu.Items.Add(new ToolStripSeparator());

            if (_config.Profiles.Count == 0)
            {
                var empty = new ToolStripMenuItem(Strings.T("（尚未保存账号快照）", "(No saved accounts yet)"));
                empty.Enabled = false;
                _trayMenu.Items.Add(empty);
            }
            else
            {
                string activeId = _liveState != null ? _liveState.EffectiveWebAccountId : string.Empty;
                foreach (var p in _config.Profiles)
                {
                    StoreProfile captured = p;
                    bool isCurrent = !string.IsNullOrEmpty(activeId) &&
                                     string.Equals(activeId, p.WebAccountId, StringComparison.OrdinalIgnoreCase);
                    string text = isCurrent
                        ? "● " + p.Label + Strings.T("（当前）", " (Active)")
                        : "    " + p.Label;
                    var item = new ToolStripMenuItem(text);
                    item.Click += delegate { PerformSwitch(captured, true); };
                    _trayMenu.Items.Add(item);
                }
            }

            _trayMenu.Items.Add(new ToolStripSeparator());

            var openXbox = new ToolStripMenuItem(Strings.T("打开 Xbox App", "Open Xbox App"));
            openXbox.Click += delegate { StoreEngine.OpenXboxApp(); };
            _trayMenu.Items.Add(openXbox);

            var openStore = new ToolStripMenuItem(Strings.T("打开 Microsoft Store", "Open Microsoft Store"));
            openStore.Click += delegate { StoreEngine.OpenMicrosoftStore(); };
            _trayMenu.Items.Add(openStore);

            var showMain = new ToolStripMenuItem(Strings.T("显示主窗口", "Show Window"));
            showMain.Click += delegate { RestoreFromTray(); };
            _trayMenu.Items.Add(showMain);

            var exitItem = new ToolStripMenuItem(Strings.T("退出程序", "Exit"));
            exitItem.Click += delegate { Close(); };
            _trayMenu.Items.Add(exitItem);
        }

        public void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            RefreshAll(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_themeSubscribed)
                {
                    SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
                    _themeSubscribed = false;
                }
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
            }
            base.Dispose(disposing);
        }

        private void RefreshAll(bool showToast)
        {
            _config = StoreEngine.LoadConfig();
            if (!string.IsNullOrEmpty(_config.Language))
            {
                Strings.SetLanguage(_config.Language);
            }
            _liveState = StoreEngine.ReadLiveState();

            string activeId = _liveState.EffectiveWebAccountId;
            StoreProfile matched = FindProfileByWebAccountId(activeId);

            if (string.IsNullOrEmpty(activeId))
            {
                _lblCurrentAccount.Text = Strings.T("未检测到已登录的商店账号", "No signed-in Store account detected");
                _lblCurrentAccount.ForeColor = _theme.IsDark ? Color.FromArgb(245, 170, 90) : Color.FromArgb(180, 80, 20);
            }
            else
            {
                string title = matched != null
                    ? matched.Label
                    : (!string.IsNullOrEmpty(_liveState.DisplayName) ? _liveState.DisplayName : activeId);
                if (matched != null && !string.IsNullOrEmpty(_liveState.DisplayName) &&
                    !string.Equals(matched.Label, _liveState.DisplayName, StringComparison.OrdinalIgnoreCase))
                {
                    title = string.Format("{0}  ({1})", matched.Label, _liveState.DisplayName);
                }
                _lblCurrentAccount.Text = title;
                _lblCurrentAccount.ForeColor = _theme.TextPrimary;
            }

            var detailParts = new List<string>();
            if (!string.IsNullOrEmpty(activeId))
            {
                detailParts.Add("ID: " + activeId);
            }
            if (!string.IsNullOrEmpty(_liveState.StoreRegionCache))
            {
                detailParts.Add(Strings.T("缓存区: ", "Cached Region: ") + _liveState.StoreRegionCache);
            }
            if (_liveState.CurrentWindowsGeoId > 0)
            {
                detailParts.Add(Strings.T("系统地区: ", "Windows Region: ") +
                    StoreEngine.FormatGeoDisplay(_liveState.CurrentWindowsGeoId, _liveState.CurrentWindowsGeoCode));
            }
            if (StoreEngine.IsStoreRunning())
            {
                detailParts.Add(Strings.T("商店运行中", "Store Running"));
            }
            _lblCurrentDetail.Text = string.Join("  |  ", detailParts.ToArray());

            _btnRollback.Enabled = StoreEngine.HasLastBackup();
            RebuildCards();
            RebuildTrayMenu();

            if (showToast)
            {
                SetStatus(Strings.T(
                    "已刷新当前微软商店状态（" + DateTime.Now.ToString("HH:mm:ss") + "）。",
                    "Refreshed current Microsoft Store state (" + DateTime.Now.ToString("HH:mm:ss") + ")."));
            }
        }

        private StoreProfile FindProfileByWebAccountId(string webAccountId)
        {
            if (string.IsNullOrEmpty(webAccountId)) return null;
            foreach (var p in _config.Profiles)
            {
                if (string.Equals(p.WebAccountId, webAccountId, StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }
            }
            return null;
        }

        private void RebuildCards()
        {
            _cardsPanel.SuspendLayout();
            _cardsPanel.Controls.Clear();

            string activeId = _liveState != null ? _liveState.EffectiveWebAccountId : string.Empty;
            int cardWidth = GetCardWidth();

            if (_config.Profiles.Count == 0)
            {
                _cardsPanel.Controls.Add(CreateOnboardingCard(
                    cardWidth,
                    Strings.T(
                        "还没有保存任何账号快照（首次配置仅需 1 分钟）",
                        "No saved account snapshots yet (1-minute one-time setup)"),
                    Strings.T(
                        "1. 点击下方【+ 保存当前商店账号为快照】，先存下当前商店正在用的第 1 个账号。\n" +
                        "2. 打开微软商店 → 点右上角头像 → 点 Sign out（注销）→ 再点 Sign in 登录第 2 个账号。\n" +
                        "3. 回到本软件再点一次【+ 保存当前商店账号为快照】。\n" +
                        "4. 以后无需打开微软商店，在本软件点一下即可 1 秒静默切换！",
                        "1. Click [+ Save Current Store Account] below to capture your first signed-in account.\n" +
                        "2. Open Microsoft Store -> click your top-right avatar -> Sign out -> Sign in with your second account.\n" +
                        "3. Return here and click [+ Save Current Store Account] again.\n" +
                        "4. From then on, click Silent Switch to swap Store accounts in 1 second without opening Store!")));
            }
            else
            {
                foreach (var p in _config.Profiles)
                {
                    bool isActive = !string.IsNullOrEmpty(activeId) &&
                                    string.Equals(activeId, p.WebAccountId, StringComparison.OrdinalIgnoreCase);
                    _cardsPanel.Controls.Add(CreateAccountCard(p, isActive, cardWidth));
                }

                if (_config.Profiles.Count == 1)
                {
                    _cardsPanel.Controls.Add(CreateOnboardingCard(
                        cardWidth,
                        Strings.T(
                            "已保存 1 个账号，按以下 3 步添加第 2 个账号",
                            "1 account saved — follow 3 quick steps to add your 2nd account"),
                        Strings.T(
                            "1. 在微软商店右上角头像菜单里点一下 Sign out（注销）——放心，刚才保存的快照已安全存进本软件，不会丢。\n" +
                            "2. 再点商店右上角头像 → Sign in（登录）→ 选择并登录你的另一个账号。\n" +
                            "3. 登录成功后，回到本软件点下方【+ 保存当前商店账号为快照】，以后就能一键秒切！",
                            "1. In Microsoft Store, click your top-right avatar -> Sign out (your saved snapshot is safe here).\n" +
                            "2. Click the avatar again -> Sign in -> sign into your second Microsoft account.\n" +
                            "3. Come back and click [+ Save Current Store Account] below to enable 1-click switching!")));
                }
            }

            _cardsPanel.ResumeLayout(true);
        }

        private int GetCardWidth()
        {
            int w = _cardsPanel.ClientSize.Width - _cardsPanel.Padding.Horizontal - S(8);
            if (_cardsPanel.VerticalScroll.Visible) w -= SystemInformation.VerticalScrollBarWidth;
            return Math.Max(S(560), w);
        }

        private void ResizeCards()
        {
            int w = GetCardWidth();
            foreach (Control c in _cardsPanel.Controls)
            {
                c.MinimumSize = new Size(w, 0);
                c.MaximumSize = new Size(w, 0);
                c.Width = w;
            }
        }

        private Panel CreateOnboardingCard(int width, string title, string body)
        {
            var panel = new TableLayoutPanel();
            panel.MinimumSize = new Size(width, 0);
            panel.MaximumSize = new Size(width, 0);
            panel.Width = width;
            panel.AutoSize = true;
            panel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            panel.ColumnCount = 1;
            panel.RowCount = 2;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            panel.BackColor = _theme.BgOnboarding;
            panel.Padding = new Padding(S(16), S(12), S(16), S(12));
            panel.Margin = new Padding(0, S(4), 0, S(10));
            panel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(_theme.BorderOnboarding))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };

            var lblT = new Label();
            lblT.Text = title;
            lblT.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            lblT.ForeColor = _theme.TitleOnboarding;
            lblT.AutoSize = true;
            lblT.UseMnemonic = false;
            lblT.Margin = new Padding(0, 0, 0, S(6));
            panel.Controls.Add(lblT, 0, 0);

            var lblB = new Label();
            lblB.Text = body;
            lblB.Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Regular);
            lblB.ForeColor = _theme.BodyOnboarding;
            lblB.AutoSize = true;
            lblB.UseMnemonic = false;
            lblB.MaximumSize = new Size(width - S(36), 0);
            lblB.Margin = new Padding(0);
            panel.Controls.Add(lblB, 0, 1);

            return panel;
        }

        private Panel CreateAccountCard(StoreProfile profile, bool isActive, int width)
        {
            StoreProfile p = profile;
            var card = new TableLayoutPanel();
            card.MinimumSize = new Size(width, 0);
            card.MaximumSize = new Size(width, 0);
            card.Width = width;
            card.AutoSize = true;
            card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            card.ColumnCount = 2;
            card.RowCount = 2;
            card.BackColor = _theme.BgSurface;
            card.Padding = new Padding(S(18), S(12), S(14), S(10));
            card.Margin = new Padding(0, 0, 0, S(10));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                Color borderCol = isActive ? _theme.AccentGreen : _theme.BorderSubtle;
                using (var pen = new Pen(borderCol, isActive ? 1.5F : 1F))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
                if (isActive)
                {
                    using (var brush = new SolidBrush(_theme.AccentGreen))
                    {
                        e.Graphics.FillRectangle(brush, 0, 0, S(5), card.Height);
                    }
                }
            };

            // Row 0, Col 0: Name + Active badge
            var titleFlow = new FlowLayoutPanel();
            titleFlow.AutoSize = true;
            titleFlow.WrapContents = false;
            titleFlow.BackColor = Color.Transparent;
            titleFlow.Margin = new Padding(0, 0, 0, S(4));

            var lblName = new Label();
            lblName.Text = p.Label;
            lblName.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblName.ForeColor = _theme.TextPrimary;
            lblName.AutoSize = true;
            lblName.UseMnemonic = false;
            lblName.Margin = new Padding(0, 0, S(8), 0);
            titleFlow.Controls.Add(lblName);

            if (isActive)
            {
                var badge = new Label();
                badge.Text = Strings.T(" 当前使用中 ", " ACTIVE ");
                badge.Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);
                badge.ForeColor = Color.White;
                badge.BackColor = _theme.AccentGreen;
                badge.AutoSize = true;
                badge.UseMnemonic = false;
                badge.Padding = new Padding(S(3), S(1), S(3), S(1));
                badge.Margin = new Padding(0, S(3), 0, 0);
                titleFlow.Controls.Add(badge);
            }
            card.Controls.Add(titleFlow, 0, 0);

            // Row 0, Col 1: Primary Switch Button
            Button btnSwitch;
            if (isActive)
            {
                btnSwitch = CreateSecondaryButton(Strings.T("重新应用", "Re-apply"));
                btnSwitch.ForeColor = _theme.AccentGreen;
            }
            else
            {
                btnSwitch = CreatePrimaryButton(Strings.T("一键静默切换", "Silent Switch"));
            }
            btnSwitch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSwitch.Margin = new Padding(S(10), 0, 0, S(4));
            btnSwitch.Click += delegate { PerformSwitch(p, false); };
            card.Controls.Add(btnSwitch, 1, 0);

            // Row 1, Col 0: Metadata details
            var metaPanel = new TableLayoutPanel();
            metaPanel.AutoSize = true;
            metaPanel.ColumnCount = 1;
            metaPanel.RowCount = 2;
            metaPanel.BackColor = Color.Transparent;
            metaPanel.Margin = new Padding(0);

            string sub1 = string.Format(
                Strings.T("微软昵称: {0}  |  ID: {1}", "Microsoft Name: {0}  |  ID: {1}"),
                string.IsNullOrEmpty(p.StoreDisplayName) ? Strings.T("未记录", "Unknown") : p.StoreDisplayName,
                p.WebAccountId);
            var lblMeta1 = new Label();
            lblMeta1.Text = sub1;
            lblMeta1.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            lblMeta1.ForeColor = _theme.TextMuted;
            lblMeta1.AutoSize = true;
            lblMeta1.UseMnemonic = false;
            lblMeta1.Margin = new Padding(0, 0, 0, S(2));
            metaPanel.Controls.Add(lblMeta1, 0, 0);

            string regionInfo = p.BindGeoId > 0
                ? Strings.T("联动地区: ", "Bound Region: ") + StoreEngine.FormatGeoDisplay(p.BindGeoId, p.BindGeoCode)
                : (string.IsNullOrEmpty(p.StoreRegionCache)
                    ? Strings.T("地区: 保持系统当前设置", "Region: Keep Windows default")
                    : Strings.T("缓存区域: ", "Cached Region: ") + p.StoreRegionCache + Strings.T("（不改系统地区）", " (Keep Windows region)"));
            string sub2 = string.Format(
                Strings.T("{0}  |  快照: {1}", "{0}  |  Saved: {1}"),
                regionInfo,
                p.SavedAt ?? "-");
            var lblMeta2 = new Label();
            lblMeta2.Text = sub2;
            lblMeta2.Font = new Font("Microsoft YaHei UI", 8.3F, FontStyle.Regular);
            lblMeta2.ForeColor = _theme.TextMuted;
            lblMeta2.AutoSize = true;
            lblMeta2.UseMnemonic = false;
            lblMeta2.Margin = new Padding(0);
            metaPanel.Controls.Add(lblMeta2, 0, 1);

            card.Controls.Add(metaPanel, 0, 1);

            // Row 1, Col 1: Small action links
            var linksFlow = new FlowLayoutPanel();
            linksFlow.AutoSize = true;
            linksFlow.WrapContents = false;
            linksFlow.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            linksFlow.BackColor = Color.Transparent;
            linksFlow.Margin = new Padding(S(8), S(8), 0, 0);

            if (isActive)
            {
                var btnUpdate = CreateTinyLinkButton(Strings.T("更新快照", "Refresh Snapshot"), _theme.AccentBlue);
                btnUpdate.Margin = new Padding(0, 0, S(6), 0);
                btnUpdate.Click += delegate { OnUpdateProfileSnapshot(p); };
                linksFlow.Controls.Add(btnUpdate);
            }

            var btnEdit = CreateTinyLinkButton(Strings.T("编辑名称/地区", "Edit"), _theme.TextMuted);
            btnEdit.Margin = new Padding(0, 0, S(6), 0);
            btnEdit.Click += delegate { OnEditProfile(p); };
            linksFlow.Controls.Add(btnEdit);

            var btnDelete = CreateTinyLinkButton(Strings.T("删除", "Delete"), _theme.DangerRed);
            btnDelete.Margin = new Padding(0);
            btnDelete.Click += delegate { OnDeleteProfile(p); };
            linksFlow.Controls.Add(btnDelete);

            card.Controls.Add(linksFlow, 1, 1);

            return card;
        }

        private void OnCaptureClick(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                _liveState = StoreEngine.ReadLiveState();
                Cursor = Cursors.Default;

                if (string.IsNullOrEmpty(_liveState.EffectiveWebAccountId))
                {
                    MessageBox.Show(
                        this,
                        Strings.T(
                            "未检测到当前微软商店已登录账号。\n请先打开 Microsoft Store 登录你想保存的账号，再点击保存快照。",
                            "No signed-in Microsoft Store account detected.\nPlease sign in inside Microsoft Store first, then try again."),
                        Strings.T("尚未登录", "Not Signed In"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                StoreProfile existing = FindProfileByWebAccountId(_liveState.EffectiveWebAccountId);
                string defaultLabel = existing != null
                    ? existing.Label
                    : (!string.IsNullOrEmpty(_liveState.DisplayName)
                        ? _liveState.DisplayName
                        : Strings.T("微软账号 ", "Microsoft Account ") + (_config.Profiles.Count + 1));
                int defaultGeo = existing != null ? existing.BindGeoId : 0;

                string summary = string.Format(
                    Strings.T(
                        "检测到当前商店账号：{0}\nWebAccountId：{1}  |  缓存区域：{2}",
                        "Detected Store Account: {0}\nWebAccountId: {1}  |  Cached Region: {2}"),
                    string.IsNullOrEmpty(_liveState.DisplayName) ? Strings.T("（未读取到昵称）", "(Unknown)") : _liveState.DisplayName,
                    _liveState.EffectiveWebAccountId,
                    string.IsNullOrEmpty(_liveState.StoreRegionCache) ? Strings.T("未知", "Unknown") : _liveState.StoreRegionCache);

                string dialogTitle = existing != null
                    ? Strings.T("更新已有账号快照", "Update Existing Snapshot")
                    : Strings.T("保存当前商店账号快照", "Save Current Store Account");

                using (var dlg = new ProfileEditDialog(dialogTitle, defaultLabel, summary, defaultGeo))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;

                    Cursor = Cursors.WaitCursor;
                    SetStatus(Strings.T("正在关闭商店并保存账号快照...", "Closing Store and capturing account snapshot..."));
                    Application.DoEvents();

                    StoreProfile saved = StoreEngine.CaptureCurrentProfile(
                        _config,
                        dlg.ProfileLabel,
                        dlg.SelectedGeoId,
                        dlg.SelectedGeoCode,
                        existing);

                    RefreshAll(false);
                    SetStatus(Strings.T(
                        "已保存快照：" + saved.Label + "（ID: " + saved.WebAccountId + "）。",
                        "Saved snapshot: " + saved.Label + " (ID: " + saved.WebAccountId + ")."));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    Strings.T("保存快照失败：\n", "Failed to save snapshot:\n") + ex.Message,
                    Strings.T("错误", "Error"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void OnUpdateProfileSnapshot(StoreProfile profile)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                SetStatus(Strings.T("正在刷新 " + profile.Label + " 的快照...", "Refreshing snapshot for " + profile.Label + "..."));
                Application.DoEvents();

                StoreEngine.CaptureCurrentProfile(_config, profile.Label, profile.BindGeoId, profile.BindGeoCode, profile);
                RefreshAll(false);
                SetStatus(Strings.T("已更新快照：" + profile.Label + "。", "Updated snapshot: " + profile.Label + "."));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    Strings.T("更新快照失败：\n", "Failed to update snapshot:\n") + ex.Message,
                    Strings.T("错误", "Error"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void OnEditProfile(StoreProfile profile)
        {
            string summary = string.Format(
                Strings.T("微软昵称：{0}\nWebAccountId：{1}", "Microsoft Name: {0}\nWebAccountId: {1}"),
                string.IsNullOrEmpty(profile.StoreDisplayName) ? Strings.T("未知", "Unknown") : profile.StoreDisplayName,
                profile.WebAccountId);

            using (var dlg = new ProfileEditDialog(Strings.T("编辑账号信息", "Edit Account Profile"), profile.Label, summary, profile.BindGeoId))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (!string.IsNullOrWhiteSpace(dlg.ProfileLabel))
                {
                    profile.Label = dlg.ProfileLabel;
                }
                profile.BindGeoId = dlg.SelectedGeoId;
                profile.BindGeoCode = dlg.SelectedGeoCode;
                StoreEngine.SaveConfig(_config);
                RefreshAll(false);
                SetStatus(Strings.T("已更新账号配置：", "Updated account profile: ") + profile.Label);
            }
        }

        private void OnDeleteProfile(StoreProfile profile)
        {
            var res = MessageBox.Show(
                this,
                string.Format(
                    Strings.T(
                        "确定删除已保存的快照「{0}」吗？\n（仅删除本软件备份，不会影响微软账号本身）",
                        "Delete saved snapshot \"{0}\"?\n(Only removes the local snapshot; your Microsoft account is unaffected.)"),
                    profile.Label),
                Strings.T("确认删除", "Confirm Delete"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (res == DialogResult.Yes)
            {
                StoreEngine.DeleteProfile(_config, profile);
                RefreshAll(false);
                SetStatus(Strings.T("已删除快照：", "Deleted snapshot: ") + profile.Label);
            }
        }

        private void PerformSwitch(StoreProfile profile, bool fromTray)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                SetStatus(Strings.T("正在静默切换到 " + profile.Label + "...", "Silently switching to " + profile.Label + "..."));
                Application.DoEvents();

                StoreEngine.SwitchToProfile(_config, profile, _config.OpenStoreAfterSwitch, _config.RestartXboxAfterSwitch);
                RefreshAll(false);

                string msg;
                if (Strings.IsEnglish)
                {
                    var extras = new List<string>();
                    if (_config.RestartXboxAfterSwitch) extras.Add("restarted Xbox App");
                    if (_config.OpenStoreAfterSwitch) extras.Add("opened Microsoft Store");
                    msg = extras.Count > 0
                        ? string.Format("Switched to \"{0}\" and {1}.", profile.Label, string.Join(" & ", extras.ToArray()))
                        : string.Format("Silently switched to \"{0}\" (without opening Store).", profile.Label);
                }
                else
                {
                    string extra = "";
                    if (_config.RestartXboxAfterSwitch) extra += "并已重启 Xbox App 刷新游戏库";
                    if (_config.OpenStoreAfterSwitch) extra += (extra.Length > 0 ? "、" : "并已") + "打开微软商店";
                    msg = extra.Length > 0
                        ? string.Format("已静默切换到「{0}」，{1}。", profile.Label, extra)
                        : string.Format("已静默切换到「{0}」（未打开微软商店）。", profile.Label);
                }

                SetStatus(msg);

                if (fromTray || !Visible || WindowState == FormWindowState.Minimized)
                {
                    _trayIcon.ShowBalloonTip(2000, Strings.AppTitle, msg, ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    Strings.T("切换账号失败：\n", "Failed to switch account:\n") + ex.Message,
                    Strings.T("切换失败", "Switch Failed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void OnRollbackClick(object sender, EventArgs e)
        {
            var res = MessageBox.Show(
                this,
                Strings.T(
                    "确定恢复到上一次切换前的微软商店状态吗？",
                    "Restore Microsoft Store to the state right before the last switch?"),
                Strings.T("确认回退", "Confirm Rollback"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            try
            {
                Cursor = Cursors.WaitCursor;
                StoreEngine.RestoreLastBackup();
                RefreshAll(false);
                SetStatus(Strings.T("已恢复到上一次切换前的状态。", "Restored to previous state before last switch."));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    Strings.T("回退失败：\n", "Rollback failed:\n") + ex.Message,
                    Strings.T("错误", "Error"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void SetStatus(string text)
        {
            _lblStatus.Text = text;
        }

        private Button CreatePrimaryButton(string text)
        {
            var btn = new Button();
            btn.Text = text;
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btn.UseMnemonic = false;
            btn.Padding = new Padding(S(10), S(5), S(10), S(5));
            btn.MinimumSize = new Size(S(96), S(34));
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            StylePrimaryButton(btn);
            return btn;
        }

        private void StylePrimaryButton(Button btn)
        {
            btn.BackColor = _theme.AccentBlue;
            btn.ForeColor = Color.White;
            btn.FlatAppearance.BorderSize = 0;
        }

        private Button CreateSecondaryButton(string text)
        {
            var btn = new Button();
            btn.Text = text;
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btn.UseMnemonic = false;
            btn.Padding = new Padding(S(8), S(5), S(8), S(5));
            btn.MinimumSize = new Size(S(72), S(34));
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Regular);
            StyleSecondaryButton(btn);
            return btn;
        }

        private void StyleSecondaryButton(Button btn)
        {
            btn.BackColor = _theme.BgSecondaryBtn;
            btn.ForeColor = _theme.TextPrimary;
            btn.FlatAppearance.BorderColor = _theme.BorderSubtle;
            btn.FlatAppearance.MouseOverBackColor = _theme.HoverTint;
        }

        private Button CreateTinyLinkButton(string text, Color foreColor)
        {
            var btn = new Button();
            btn.Text = text;
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btn.UseMnemonic = false;
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = Color.Transparent;
            btn.ForeColor = foreColor;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = _theme.HoverTint;
            btn.Cursor = Cursors.Hand;
            btn.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            btn.Padding = new Padding(S(3), S(1), S(3), S(1));
            return btn;
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null) return extracted;
            }
            catch { }
            return SystemIcons.Application;
        }
    }
}
