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

    public AddProfileDialog(string suggestedUsername) : base("New profile")
    {
        ClientSize = new Size(520, 470);
        var c = Content;

        c.Controls.Add(new Label
        {
            Text = "A local Windows account will be created and added\nto the \"Remote Desktop Users\" group.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            Size = new Size(476, 34),
            Location = new Point(22, 10)
        });

        c.Controls.Add(MakeLabel("Username", 62));
        _username.Text = suggestedUsername;
        c.Controls.Add(new FieldHost(_username, 300, 28) { Location = new Point(20, 80) });
        c.Controls.Add(new Label
        {
            Text = "e.g. RobloxBot_1",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            UseMnemonic = false,
            Location = new Point(330, 86),
            BackColor = Color.Transparent
        });

        c.Controls.Add(MakeLabel("Display name (optional)", 120));
        c.Controls.Add(new FieldHost(_display, 476, 28) { Location = new Point(20, 138) });

        c.Controls.Add(MakeLabel("Password", 176));
        _password.UseSystemPasswordChar = true;
        c.Controls.Add(new FieldHost(_password, 300, 28) { Location = new Point(20, 194) });

        var generate = Theme.Button("Generate", width: 126, height: 28);
        generate.SetBounds(330, 193, 126, 28);
        generate.Click += (_, _) => _password.Text = UserManager.GeneratePassword();
        c.Controls.Add(generate);

        var showLabel = new Label
        {
            Text = "Show password",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            UseMnemonic = false,
            Location = new Point(22, 242),
            BackColor = Color.Transparent
        };
        _showPassword.SetChecked(false, animate: false);
        _showPassword.Location = new Point(452, 238);
        _showPassword.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPassword.Checked;
        c.Controls.Add(showLabel);
        c.Controls.Add(_showPassword);

        c.Controls.Add(new Label
        {
            Text = "The password is stored in config.json encrypted with DPAPI\nand is tied to the current Windows account.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            Size = new Size(476, 34),
            Location = new Point(22, 276)
        });

        _ok = Theme.Button("Create", primary: true, width: 140, height: 36);
        _ok.SetBounds(242, 372, 140, 36);
        _ok.Click += (_, _) => Confirm();

        var cancel = Theme.Button("Cancel", width: 110, height: 36);
        cancel.SetBounds(388, 372, 110, 36);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = _ok;
        CancelButton = cancel;
        c.Controls.Add(_ok);
        c.Controls.Add(cancel);
    }

    private static Label MakeLabel(string text, int top) => new()
    {
        Text = text,
        Font = Theme.Small,
        ForeColor = Theme.Text,
        AutoSize = true,
        UseMnemonic = false,
        Location = new Point(22, top),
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
        MessageBox.Show(this, message, "Invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (target.Parent is Control host) Motion.Shake(host);
        (target.Parent as FieldHost)?.Inner.Focus();
    }
}
