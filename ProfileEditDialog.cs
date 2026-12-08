using System;
using System.Drawing;
using System.Windows.Forms;

namespace MsStoreAccountSwitcher
{
    public class ProfileEditDialog : Form
    {
        private TextBox _txtLabel;
        private ComboBox _cmbRegion;
        private ThemePalette _theme;
        private float _dpiScale = 1.0F;

        public string ProfileLabel { get; private set; }
        public int SelectedGeoId { get; private set; }
        public string SelectedGeoCode { get; private set; }

        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        public ProfileEditDialog(string title, string initialLabel, string accountSummary, int initialGeoId)
        {
            _theme = ThemeManager.Current;

            using (var g = CreateGraphics())
            {
                _dpiScale = g.DpiX / 96.0F;
            }

            Text = title;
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
            root.RowCount = 6;
            root.BackColor = _theme.BgSurface;
            root.Padding = new Padding(S(20), S(16), S(20), S(16));

            var lblInfo = new Label();
            lblInfo.Text = accountSummary;
            lblInfo.AutoSize = true;
            lblInfo.UseMnemonic = false;
            lblInfo.MaximumSize = new Size(S(460), 0);
            lblInfo.ForeColor = _theme.TextMuted;
            lblInfo.Margin = new Padding(0, 0, 0, S(12));
            root.Controls.Add(lblInfo, 0, 0);

            var lblName = new Label();
            lblName.Text = Strings.T(
                "自定义名称（便于一眼区分，如：大号 / 阿根廷小号）：",
                "Custom Label (e.g., Main Account / Alt Store Account):");
            lblName.AutoSize = true;
            lblName.UseMnemonic = false;
            lblName.ForeColor = _theme.TextPrimary;
            lblName.Margin = new Padding(0, 0, 0, S(4));
            root.Controls.Add(lblName, 0, 1);

            _txtLabel = new TextBox();
            _txtLabel.Text = initialLabel ?? string.Empty;
            _txtLabel.Width = S(460);
            _txtLabel.BackColor = _theme.BgInput;
            _txtLabel.ForeColor = _theme.TextPrimary;
            _txtLabel.Margin = new Padding(0, 0, 0, S(12));
            root.Controls.Add(_txtLabel, 0, 2);

            var lblGeo = new Label();
            lblGeo.Text = Strings.T(
                "切换时联动修改 Windows 商店地区（可选）：",
                "Also switch Windows Store region when activating (optional):");
            lblGeo.AutoSize = true;
            lblGeo.UseMnemonic = false;
            lblGeo.ForeColor = _theme.TextPrimary;
            lblGeo.Margin = new Padding(0, 0, 0, S(4));
            root.Controls.Add(lblGeo, 0, 3);

            _cmbRegion = new ComboBox();
            _cmbRegion.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbRegion.Width = S(460);
            _cmbRegion.BackColor = _theme.BgInput;
            _cmbRegion.ForeColor = _theme.TextPrimary;
            _cmbRegion.Margin = new Padding(0, 0, 0, S(16));
            int selectedIdx = 0;
            for (int i = 0; i < StoreEngine.CommonRegions.Length; i++)
            {
                _cmbRegion.Items.Add(StoreEngine.CommonRegions[i]);
                if (StoreEngine.CommonRegions[i].GeoId == initialGeoId)
                {
                    selectedIdx = i;
                }
            }
            _cmbRegion.SelectedIndex = selectedIdx;
            root.Controls.Add(_cmbRegion, 0, 4);

            var btnFlow = new FlowLayoutPanel();
            btnFlow.AutoSize = true;
            btnFlow.FlowDirection = FlowDirection.RightToLeft;
            btnFlow.Dock = DockStyle.Fill;
            btnFlow.BackColor = Color.Transparent;
            btnFlow.Margin = new Padding(0);

            var btnCancel = new Button();
            btnCancel.Text = Strings.T("取消", "Cancel");
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.AutoSize = true;
            btnCancel.UseMnemonic = false;
            btnCancel.Padding = new Padding(S(14), S(5), S(14), S(5));
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.BackColor = _theme.BgSecondaryBtn;
            btnCancel.ForeColor = _theme.TextPrimary;
            btnCancel.FlatAppearance.BorderColor = _theme.BorderSubtle;
            btnFlow.Controls.Add(btnCancel);

            var btnOk = new Button();
            btnOk.Text = Strings.T("保存", "Save");
            btnOk.DialogResult = DialogResult.OK;
            btnOk.AutoSize = true;
            btnOk.UseMnemonic = false;
            btnOk.Padding = new Padding(S(14), S(5), S(14), S(5));
            btnOk.Margin = new Padding(0, 0, S(8), 0);
            btnOk.FlatStyle = FlatStyle.Flat;
            btnOk.BackColor = _theme.AccentBlue;
            btnOk.ForeColor = Color.White;
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.Click += OnOkClick;
            btnFlow.Controls.Add(btnOk);

            root.Controls.Add(btnFlow, 0, 5);
            Controls.Add(root);

            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_theme != null)
            {
                ThemeManager.ApplyTitleBarTheme(Handle, _theme.IsDark);
            }
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            ProfileLabel = _txtLabel.Text.Trim();
            var geo = _cmbRegion.SelectedItem as GeoOption;
            if (geo != null)
            {
                SelectedGeoId = geo.GeoId;
                SelectedGeoCode = geo.Code;
            }
            else
            {
                SelectedGeoId = 0;
                SelectedGeoCode = string.Empty;
            }
        }
    }
}
