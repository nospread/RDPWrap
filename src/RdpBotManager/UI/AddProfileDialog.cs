using System.Drawing;
using RdpBotManager.Core;

namespace RdpBotManager.UI;

/// <summary>Dialog for creating a new profile and local Windows account.</summary>
public sealed class AddProfileDialog : ModernDialog
{
    private readonly TextBox _username = new();
    private readonly TextBox _display = new();
    private readonly TextBox _password = new();
    private readonly ToggleSwitch _showPassword = new();
    private readonly RoundedButton _ok;

    public string Username => _username.Text.Trim();
    public string DisplayName => string.IsNullOrWhiteSpace(_display.Text) ? Username : _display.Text.Trim();
    public string Password => _password.Text;

    public AddProfileDialog(string suggestedUsername) : base("New Profile")
    {
        ClientSize = Ui.Size(480, 416);
        var c = Content;

        c.Controls.Add(new Label
        {
            Text = "Creates a local Windows account and adds it\nto the Remote Desktop Users group.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            UseMnemonic = false,
            MaximumSize = Ui.Size(440, 0),
            Location = Ui.Point(22, 12)
        });

        c.Controls.Add(Caption("Username", 52));
        _username.Text = suggestedUsername;
        _username.AccessibleName = "Username";
        c.Controls.Add(new FieldHost(_username, 270, 32) { Location = Ui.Point(20, 70) });
        c.Controls.Add(new Label
        {
            Text = "e.g. RobloxBot_1",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            UseMnemonic = false,
            Location = Ui.Point(302, 78),
            BackColor = Color.Transparent
        });

        c.Controls.Add(Caption("Display Name (Optional)", 110));
        _display.AccessibleName = "Display Name";
        c.Controls.Add(new FieldHost(_display, 440, 32) { Location = Ui.Point(20, 128) });

        c.Controls.Add(Caption("Password", 168));
        _password.UseSystemPasswordChar = true;
        _password.AccessibleName = "Password";
        c.Controls.Add(new FieldHost(_password, 300, 32) { Location = Ui.Point(20, 186) });

        var generate = Theme.Button("Generate", width: 128, height: 32);
        generate.Location = Ui.Point(332, 186);
        generate.Click += (_, _) => _password.Text = UserManager.GeneratePassword();
        c.Controls.Add(generate);

        var showLabel = new Label
        {
            Text = "Show Password",
            Font = Theme.Body,
            ForeColor = Theme.Text,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Size = Ui.Size(300, 32),
            Location = Ui.Point(22, 227),
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        showLabel.Click += (_, _) => _showPassword.Checked = !_showPassword.Checked;
        _showPassword.SetChecked(false, animate: false);
        _showPassword.Location = Ui.Point(416, 228);
        _showPassword.AccessibleName = "Show Password";
        _showPassword.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPassword.Checked;
        c.Controls.Add(showLabel);
        c.Controls.Add(_showPassword);

        c.Controls.Add(new Label
        {
            Text = "The password is stored in config.json encrypted with DPAPI\nand is tied to the current Windows account.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            UseMnemonic = false,
            MaximumSize = Ui.Size(440, 0),
            Location = Ui.Point(22, 270)
        });

        _ok = Theme.Button("Create", primary: true, width: 88, height: 32);
        _ok.Location = Ui.Point(376, 326);
        _ok.Click += (_, _) => Confirm();

        var cancel = Theme.Button("Cancel", width: 84, height: 32);
        cancel.Location = Ui.Point(284, 326);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = _ok;
        CancelButton = cancel;
        c.Controls.Add(_ok);
        c.Controls.Add(cancel);
    }

    private static Label Caption(string text, int top) => new()
    {
        Text = text,
        Font = Theme.Small,
        ForeColor = Theme.Muted,
        AutoSize = true,
        UseMnemonic = false,
        Location = Ui.Point(22, top),
        BackColor = Color.Transparent
    };

    private void Confirm()
    {
        if (!UserManager.ValidateUsername(Username, out var error))
        {
            Fail(error, _username);
            return;
        }

        if (Password.Length < 8)
        {
            Fail("The password must be at least 8 characters long.", _password);
            return;
        }

        DialogResult = DialogResult.OK;
    }

    private void Fail(string message, Control target)
    {
        MessageBox.Show(this, message, "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (target.Parent is Control host) Motion.Shake(host);
        (target.Parent as FieldHost)?.Inner.Focus();
    }
}
