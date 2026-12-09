using System;
using System.Drawing;
using System.Windows.Forms;
using LiteReader.App;

namespace LiteReader.Ui
{
    /// <summary>加密 PDF 的密码输入框。</summary>
    internal sealed class PasswordDialog : Form
    {
        private readonly TextBox _box;
        private Font _baseFont;

        public string Password
        {
            get { return _box.Text; }
        }

        public PasswordDialog(string fileName)
        {
            Text = UiStrings.S(UiString.PasswordTitle);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(DpiUtil.Px(380), DpiUtil.Px(132));
            _baseFont = UiFont.Create(9f, FontStyle.Regular);
            Font = _baseFont;

            Label label = new Label();
            label.Text = UiStrings.F(UiString.PasswordPrompt, fileName == null ? "" : fileName);
            label.AutoSize = false;
            label.Bounds = new Rectangle(DpiUtil.Px(12), DpiUtil.Px(10), DpiUtil.Px(356), DpiUtil.Px(44));
            label.AutoEllipsis = true;

            _box = new TextBox();
            _box.PasswordChar = '●';
            _box.Bounds = new Rectangle(DpiUtil.Px(12), DpiUtil.Px(58), DpiUtil.Px(356), DpiUtil.Px(24));

            Button ok = new Button();
            ok.Text = UiStrings.S(UiString.Ok);
            ok.DialogResult = DialogResult.OK;
            ok.Bounds = new Rectangle(DpiUtil.Px(212), DpiUtil.Px(94), DpiUtil.Px(75), DpiUtil.Px(28));

            Button cancel = new Button();
            cancel.Text = UiStrings.S(UiString.Cancel);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Bounds = new Rectangle(DpiUtil.Px(295), DpiUtil.Px(94), DpiUtil.Px(75), DpiUtil.Px(28));

            Controls.Add(label);
            Controls.Add(_box);
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _baseFont != null)
            {
                _baseFont.Dispose();
                _baseFont = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _box.Focus();
        }
    }
}
