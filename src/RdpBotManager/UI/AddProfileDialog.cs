using RdpBotManager.Core;

namespace RdpBotManager.UI;

/// <summary>Dialog for creating a new profile and local Windows account.</summary>
public sealed class AddProfileDialog : Form
{
    private readonly TextBox _username = new();
    private readonly TextBox _display = new();
    private readonly TextBox _password = new();
    private readonly CheckBox _showPassword = new();
    private readonly Button _ok;

    public string Username => _username.Text.Trim();
    public string DisplayName => string.IsNullOrWhiteSpace(_display.Text) ? Username : _display.Text.Trim();
    public string Password => _password.Text;

    public AddProfileDialog(string suggestedUsername)
    {
        Text = "New profile";
        ClientSize = new Size(478, 402);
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
            Text = "New profile",
            Font = Theme.H1,
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var subtitle = new Label
        {
            Text = "A local Windows account will be created and added\nto the \"Remote Desktop Users\" group.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(438, 34),
            Location = new Point(22, 50)
        };

        var userLabel = MakeLabel("Username", 96);
        _username.SetBounds(20, 116, 300, 26);
        _username.Text = suggestedUsername;
        _username.BackColor = Theme.SurfaceAlt;
        _username.ForeColor = Theme.Text;
        _username.BorderStyle = BorderStyle.FixedSingle;
        _username.Font = Theme.Body;

        var userHint = new Label
        {
            Text = "e.g. RobloxBot_1",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(330, 120)
        };

        var displayLabel = MakeLabel("Display name (optional)", 152);
        _display.SetBounds(20, 172, 438, 26);
        _display.BackColor = Theme.SurfaceAlt;
        _display.ForeColor = Theme.Text;
        _display.BorderStyle = BorderStyle.FixedSingle;
        _display.Font = Theme.Body;

        var passwordLabel = MakeLabel("Password", 208);
        _password.SetBounds(20, 228, 300, 26);
        _password.UseSystemPasswordChar = true;
        _password.BackColor = Theme.SurfaceAlt;
        _password.ForeColor = Theme.Text;
        _password.BorderStyle = BorderStyle.FixedSingle;
        _password.Font = Theme.Body;

        var generate = Theme.Button("Generate", width: 126, height: 26);
        generate.SetBounds(330, 227, 126, 28);
        generate.Click += (_, _) => _password.Text = UserManager.GeneratePassword();

        _showPassword.SetBounds(20, 262, 200, 22);
        _showPassword.Text = "Show password";
        _showPassword.ForeColor = Theme.Muted;
        _showPassword.Font = Theme.Small;
        _showPassword.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPassword.Checked;

        var note = new Label
        {
            Text = "The password is stored in config.json encrypted with DPAPI\nand is tied to the current Windows account.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(438, 34),
            Location = new Point(22, 292)
        };

        _ok = Theme.Button("Create", primary: true, width: 140, height: 36);
        _ok.SetBounds(190, 348, 140, 36);
        _ok.Click += (_, _) => Confirm();

        var cancel = Theme.Button("Cancel", width: 110, height: 36);
        cancel.SetBounds(342, 348, 110, 36);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = _ok;
        CancelButton = cancel;

        Controls.AddRange(new Control[]
        {
            title, subtitle, userLabel, _username, userHint, displayLabel, _display,
            passwordLabel, _password, generate, _showPassword, note, _ok, cancel
        });
    }

    private static Label MakeLabel(string text, int top) => new()
    {
        Text = text,
        Font = Theme.Small,
        ForeColor = Theme.Muted,
        AutoSize = true,
        Location = new Point(22, top)
    };

    private void Confirm()
    {
        if (!UserManager.ValidateUsername(Username, out var error))
        {
            MessageBox.Show(this, error, "Invalid username", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _username.Focus();
            return;
        }

        if (Password.Length < 8)
        {
            MessageBox.Show(this, "The password must be at least 8 characters long.", "Weak password",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _password.Focus();
            return;
        }

        DialogResult = DialogResult.OK;
    }
}
