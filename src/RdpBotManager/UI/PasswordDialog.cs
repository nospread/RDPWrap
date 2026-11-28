namespace RdpBotManager.UI;

/// <summary>Password prompt used when DPAPI cannot decrypt the saved password (another machine/user).</summary>
public sealed class PasswordDialog : Form
{
    private readonly TextBox _password = new();

    public string Password => _password.Text;

    public PasswordDialog(string username)
    {
        Text = "Profile password";
        ClientSize = new Size(440, 214);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        AutoScaleMode = AutoScaleMode.Dpi;

        var title = new Label
        {
            Text = $"Password for {username}",
            Font = Theme.H2,
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 18)
        };

        var hint = new Label
        {
            Text = "The saved password cannot be decrypted on this machine.\nEnter the Windows account password.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(398, 34),
            Location = new Point(22, 48)
        };

        _password.SetBounds(20, 92, 398, 26);
        _password.UseSystemPasswordChar = true;
        _password.BackColor = Theme.SurfaceAlt;
        _password.ForeColor = Theme.Text;
        _password.BorderStyle = BorderStyle.FixedSingle;
        _password.Font = Theme.Body;

        var ok = Theme.Button("Start", primary: true, width: 140, height: 36);
        ok.SetBounds(150, 150, 140, 36);
        ok.Click += (_, _) =>
        {
            if (_password.Text.Length == 0)
            {
                MessageBox.Show(this, "Enter a password.", "Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        };

        var cancel = Theme.Button("Cancel", width: 110, height: 36);
        cancel.SetBounds(302, 150, 110, 36);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = ok;
        CancelButton = cancel;

        Controls.AddRange(new Control[] { title, hint, _password, ok, cancel });
    }
}
