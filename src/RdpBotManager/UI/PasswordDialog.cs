using System.Drawing;

namespace RdpBotManager.UI;

/// <summary>Password prompt used when DPAPI cannot decrypt the saved password (another machine/user).</summary>
public sealed class PasswordDialog : ModernDialog
{
    private readonly TextBox _password = new();

    public string Password => _password.Text;

    public PasswordDialog(string username) : base($"Password for {username}")
    {
        ClientSize = Ui.Size(440, 228);
        var c = Content;

        c.Controls.Add(new Label
        {
            Text = "The saved password cannot be decrypted on this machine.\nEnter the Windows account password.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            UseMnemonic = false,
            MaximumSize = Ui.Size(400, 0),
            Location = Ui.Point(22, 14)
        });

        _password.UseSystemPasswordChar = true;
        _password.AccessibleName = "Password";
        c.Controls.Add(new FieldHost(_password, 400, 32) { Location = Ui.Point(20, 56) });

        var ok = Theme.Button("Start", primary: true, width: 88, height: 32);
        ok.Location = Ui.Point(332, 136);
        ok.Click += (_, _) =>
        {
            if (_password.Text.Length == 0)
            {
                if (_password.Parent is Control host) Motion.Shake(host);
                MessageBox.Show(this, "Enter the account password.", "Password Required",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _password.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
        };

        var cancel = Theme.Button("Cancel", width: 84, height: 32);
        cancel.Location = Ui.Point(240, 136);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = ok;
        CancelButton = cancel;
        c.Controls.Add(ok);
        c.Controls.Add(cancel);
    }
}
