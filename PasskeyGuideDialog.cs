using System;
using System.Drawing;
using System.Windows.Forms;

namespace MsStoreAccountSwitcher
{
    public class PasskeyGuideDialog : Form
    {
        private ThemePalette _theme;
        private float _dpiScale = 1.0F;
        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        public PasskeyGuideDialog()
        {
            _theme = ThemeManager.Current;

            using (var g = CreateGraphics())
            {
                _dpiScale = g.DpiX / 96.0F;
            }

            Text = Strings.T("无密码账号 + 本机 PIN 快速登录指引", "Passwordless + Windows Hello PIN Setup Guide");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = _theme.BgSurface;
            ForeColor = _theme.TextPrimary;
            Font = new Font(Strings.IsEnglish ? "Segoe UI" : "Microsoft YaHei UI", 9.5F, FontStyle.Regular);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var root = new TableLayoutPanel();
            root.AutoSize = true;
            root.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.BackColor = _theme.BgSurface;
            root.Padding = new Padding(S(22), S(18), S(22), S(18));

            var lblTitle = new Label();
            lblTitle.Text = Strings.T(
                "如何让两个无密码微软账号彻底告别频繁掏手机？",
                "Switch passwordless Microsoft accounts without constant phone approvals");
            lblTitle.Font = new Font(Strings.IsEnglish ? "Segoe UI" : "Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblTitle.ForeColor = _theme.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.UseMnemonic = false;
            lblTitle.Margin = new Padding(0, 0, 0, S(12));
            root.Controls.Add(lblTitle, 0, 0);

            var lblStep1 = new Label();
            lblStep1.Text = Strings.T(
                "第一步：让 Windows 长期保存两个账号的凭证（平时切换零验证）\n" +
                "1. 点击下方【打开系统账户设置】进入「电子邮件和账户」。\n" +
                "2. 找到「其他应用使用的账户」→ 点击「添加 Microsoft 账户」。\n" +
                "3. 把你的两个微软账号都添加并保持已登录状态（不要点删除）。\n" +
                "这样本机 TokenBroker 会自动帮微软商店静默续期，平时切号不用碰手机。",
                "Step 1: Keep both accounts signed into Windows (zero prompts when switching)\n" +
                "1. Click [Open Windows Email & Accounts Settings] below.\n" +
                "2. Under 'Accounts used by other apps', click 'Add a Microsoft account'.\n" +
                "3. Sign into all your Store accounts once and keep them listed there.\n" +
                "Windows TokenBroker will silently renew Store tickets in the background.");
            lblStep1.AutoSize = true;
            lblStep1.UseMnemonic = false;
            lblStep1.MaximumSize = new Size(S(540), 0);
            lblStep1.ForeColor = _theme.TextMuted;
            lblStep1.Margin = new Padding(0, 0, 0, S(8));
            root.Controls.Add(lblStep1, 0, 1);

            var btnAccounts = new Button();
            btnAccounts.Text = Strings.T("打开系统「电子邮件和账户」设置", "Open Windows Email & Accounts Settings");
            btnAccounts.AutoSize = true;
            btnAccounts.UseMnemonic = false;
            btnAccounts.Padding = new Padding(S(12), S(6), S(12), S(6));
            btnAccounts.FlatStyle = FlatStyle.Flat;
            btnAccounts.BackColor = _theme.AccentBlue;
            btnAccounts.ForeColor = Color.White;
            btnAccounts.FlatAppearance.BorderSize = 0;
            btnAccounts.Cursor = Cursors.Hand;
            btnAccounts.Margin = new Padding(0, 0, 0, S(16));
            btnAccounts.Click += delegate { StoreEngine.OpenWindowsEmailAccountsSettings(); };
            root.Controls.Add(btnAccounts, 0, 2);

            var lblStep2 = new Label();
            lblStep2.Text = Strings.T(
                "第二步：给两个账号绑定本机 Windows Hello 通行密钥（过期时只输 PIN）\n" +
                "1. 点击下方【打开微软账号安全页】，分别登录你的两个微软账号。\n" +
                "2. 进入「安全」→「管理登录方式」→「添加新的登录或验证方式」。\n" +
                "3. 选择「面部、指纹、PIN 或安全密钥」→ 绑定这台电脑的 Windows Hello。\n" +
                "以后即便登录凭证彻底过期，直接输本机 4 位 PIN 即可 1 秒完成验证！",
                "Step 2: Bind a Windows Hello Passkey for each account (use PIN instead of phone)\n" +
                "1. Click [Open Microsoft Account Security] below and sign into each account.\n" +
                "2. Go to Security -> Manage how I sign in -> Add a new way to sign in or verify.\n" +
                "3. Choose 'Face, fingerprint, PIN, or security key' to bind Windows Hello on this PC.\n" +
                "Even if a token expires, you can re-verify in 1 second with your local Windows PIN.");
            lblStep2.AutoSize = true;
            lblStep2.UseMnemonic = false;
            lblStep2.MaximumSize = new Size(S(540), 0);
            lblStep2.ForeColor = _theme.TextMuted;
            lblStep2.Margin = new Padding(0, 0, 0, S(10));
            root.Controls.Add(lblStep2, 0, 3);

            var bottomRow = new TableLayoutPanel();
            bottomRow.Dock = DockStyle.Fill;
            bottomRow.AutoSize = true;
            bottomRow.ColumnCount = 2;
            bottomRow.BackColor = Color.Transparent;
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var btnSecurity = new Button();
            btnSecurity.Text = Strings.T("打开微软账号安全页 (绑定 PIN / Passkey)", "Open Microsoft Account Security (Bind PIN / Passkey)");
            btnSecurity.AutoSize = true;
            btnSecurity.UseMnemonic = false;
            btnSecurity.Padding = new Padding(S(12), S(6), S(12), S(6));
            btnSecurity.FlatStyle = FlatStyle.Flat;
            btnSecurity.BackColor = _theme.SoftAccentBg;
            btnSecurity.ForeColor = _theme.SoftAccentText;
            btnSecurity.FlatAppearance.BorderColor = _theme.SoftAccentBorder;
            btnSecurity.Cursor = Cursors.Hand;
            btnSecurity.Click += delegate { StoreEngine.OpenMicrosoftSecurityPage(); };
            bottomRow.Controls.Add(btnSecurity, 0, 0);

            var btnClose = new Button();
            btnClose.Text = Strings.T("我知道了", "Got It");
            btnClose.DialogResult = DialogResult.OK;
            btnClose.AutoSize = true;
            btnClose.UseMnemonic = false;
            btnClose.Padding = new Padding(S(14), S(6), S(14), S(6));
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.BackColor = _theme.BgSecondaryBtn;
            btnClose.ForeColor = _theme.TextPrimary;
            btnClose.FlatAppearance.BorderColor = _theme.BorderSubtle;
            bottomRow.Controls.Add(btnClose, 1, 0);

            root.Controls.Add(bottomRow, 0, 4);
            Controls.Add(root);

            AcceptButton = btnClose;
            CancelButton = btnClose;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_theme != null)
            {
                ThemeManager.ApplyTitleBarTheme(Handle, _theme.IsDark);
            }
        }
    }
}
