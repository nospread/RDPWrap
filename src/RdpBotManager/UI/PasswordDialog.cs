namespace RdpBotManager.UI;

/// <summary>Password prompt used when DPAPI cannot decrypt the saved password (another machine/user).</summary>
public sealed class PasswordDialog : ModernDialog
{
    private readonly TextBox _password = new();

    public string Password => _password.Text;

    public PasswordDialog(string username) : base($"Password for {username}")
    {
        ClientSize = new Size(480, 280);
        var c = Content;

        c.Controls.Add(new Label
        {
            Text = "The saved password cannot be decrypted on this machine.\nEnter the Windows account password.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            Size = new Size(436, 34),
            Location = new Point(22, 12)
        });

        _password.UseSystemPasswordChar = true;
        c.Controls.Add(new FieldHost(_password, 436, 28) { Location = new Point(20, 56) });

        var ok = Theme.Button("Start", primary: true, width: 140, height: 36);
        ok.SetBounds(202, 180, 140, 36);
        ok.Click += (_, _) =>
        {
            if (_password.Text.Length == 0)
            {
                if (_password.Parent is Control host) Motion.Shake(host);
                MessageBox.Show(this, "Enter a password.", "Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _password.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
        };

        var cancel = Theme.Button("Cancel", width: 110, height: 36);
        cancel.SetBounds(348, 180, 110, 36);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = ok;
        CancelButton = cancel;
        c.Controls.Add(ok);
        c.Controls.Add(cancel);
    }
}
