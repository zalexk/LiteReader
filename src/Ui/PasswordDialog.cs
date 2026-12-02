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

        public string Password
        {
            get { return _box.Text; }
        }

        public PasswordDialog(string fileName)
        {
            float s = DpiUtil.Scale;
            Text = UiStrings.S(UiString.PasswordTitle);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size((int)(380 * s), (int)(132 * s));
            Font = UiFont.Create(9f, FontStyle.Regular);

            Label label = new Label();
            label.Text = UiStrings.F(UiString.PasswordPrompt, fileName == null ? "" : fileName);
            label.AutoSize = false;
            label.Bounds = new Rectangle((int)(12 * s), (int)(10 * s), (int)(356 * s), (int)(44 * s));
            label.AutoEllipsis = true;

            _box = new TextBox();
            _box.PasswordChar = '●';
            _box.Bounds = new Rectangle((int)(12 * s), (int)(58 * s), (int)(356 * s), (int)(24 * s));

            Button ok = new Button();
            ok.Text = UiStrings.S(UiString.Ok);
            ok.DialogResult = DialogResult.OK;
            ok.Bounds = new Rectangle((int)(212 * s), (int)(94 * s), (int)(75 * s), (int)(28 * s));

            Button cancel = new Button();
            cancel.Text = UiStrings.S(UiString.Cancel);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Bounds = new Rectangle((int)(295 * s), (int)(94 * s), (int)(75 * s), (int)(28 * s));

            Controls.Add(label);
            Controls.Add(_box);
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _box.Focus();
        }
    }
}
