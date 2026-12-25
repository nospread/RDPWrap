using System.Diagnostics;
using System.Drawing;
using RdpBotManager.Core;
using RdpBotManager.Models;

namespace RdpBotManager.UI;

/// <summary>
/// Resolution, drive redirection and RDP client behavior settings.
/// Checkboxes are now iOS-style toggles; options are grouped into sections (Hick's law).
/// </summary>
public sealed class SettingsDialog : ModernDialog
{
    private readonly NumericUpDown _width = new();
    private readonly NumericUpDown _height = new();
    private readonly ComboBox _drive = new();
    private readonly ToggleSwitch _redirect = new();
    private readonly NumericUpDown _port = new();
    private readonly ToggleSwitch _suppress = new();
    private readonly ToggleSwitch _elevated = new();
    private readonly ToggleSwitch _lowResource = new();
    private readonly AppSettings _current;

    public AppSettings Result { get; private set; }

    public SettingsDialog(AppSettings current) : base("Settings")
    {
        _current = current;
        Result = current.Clone();

        ClientSize = new Size(520, 640);
        var c = Content;

        // ---- RDP window ----
        c.Controls.Add(Section("RDP WINDOW", 6));
        c.Controls.Add(MakeLabel("Resolution", 26));
        ConfigureNumeric(_width, 640, 7680, current.Width);
        c.Controls.Add(new FieldHost(_width, 110, 28) { Location = new Point(20, 44) });
        c.Controls.Add(new Label { Text = "×", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(138, 50), BackColor = Color.Transparent });
        ConfigureNumeric(_height, 480, 4320, current.Height);
        c.Controls.Add(new FieldHost(_height, 110, 28) { Location = new Point(158, 44) });

        // ---- Redirection & network ----
        c.Controls.Add(Section("REDIRECTION & NETWORK", 84));
        c.Controls.Add(MakeLabel("Drive", 104));
        _drive.DropDownStyle = ComboBoxStyle.DropDownList;
        _drive.FlatStyle = FlatStyle.Flat;
        _drive.BackColor = Theme.SurfaceAlt;
        _drive.ForeColor = Theme.Text;
        foreach (var letter in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            _drive.Items.Add(letter.ToString());
        _drive.SelectedItem = string.IsNullOrEmpty(current.DriveLetter) ? "D" : current.DriveLetter[..1].ToUpperInvariant();
        c.Controls.Add(new FieldHost(_drive, 90, 28) { Location = new Point(20, 122) });

        AddToggleRow(c, "Redirect the selected drive (\\tsclient\\<letter>)", _redirect, 156, current.RedirectDrive);
        c.Controls.Add(MakeLabel("RDP port", 190));
        ConfigureNumeric(_port, 1, 65535, current.Port);
        c.Controls.Add(new FieldHost(_port, 110, 28) { Location = new Point(20, 208) });

        // ---- RDP client ----
        c.Controls.Add(Section("RDP CLIENT", 240));
        AddToggleRow(c, "Keep rendering while minimized (SuppressWhenMinimized = 2)", _suppress, 262, current.SuppressWhenMinimized);
        AddToggleRow(c, "Run mstsc as administrator (not recommended)", _elevated, 294, current.LaunchMstscElevated);

        // ---- Performance ----
        c.Controls.Add(Section("PERFORMANCE", 328));
        AddToggleRow(c, "Performance mode: no audio, clipboard, or visual effects", _lowResource, 350, current.LowResourceMode);

        c.Controls.Add(new Label
        {
            Text = "Performance mode keeps your resolution and 32-bit color.\nNatro Macro requires 1920x1080. Audio, clipboard, font smoothing,\nthemes, and visual effects are disabled.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            Size = new Size(476, 48),
            Location = new Point(22, 384)
        });

        c.Controls.Add(new Label
        {
            Text = "Program folder: " + AppPaths.Root,
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            Size = new Size(340, 20),
            Location = new Point(22, 446),
            AutoEllipsis = true
        });
        var openFolder = Theme.Button("Open", width: 100, height: 28);
        openFolder.SetBounds(398, 440, 100, 28);
        openFolder.Click += (_, _) => OpenFolder();
        c.Controls.Add(openFolder);

        var ok = Theme.Button("Save", primary: true, width: 140, height: 36);
        ok.SetBounds(242, 540, 140, 36);
        ok.Click += (_, _) => Confirm();
        var cancel = Theme.Button("Cancel", width: 110, height: 36);
        cancel.SetBounds(388, 540, 110, 36);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = ok;
        CancelButton = cancel;
        c.Controls.Add(ok);
        c.Controls.Add(cancel);
    }

    private static Label Section(string text, int top) => new()
    {
        Text = text,
        Font = Theme.SmallBold,
        ForeColor = Theme.Muted,
        AutoSize = true,
        UseMnemonic = false,
        Location = new Point(22, top),
        BackColor = Color.Transparent
    };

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

    private static void AddToggleRow(Control host, string text, ToggleSwitch toggle, int top, bool value)
    {
        var label = new Label
        {
            Text = text,
            Font = Theme.Small,
            ForeColor = Theme.Text,
            AutoSize = false,
            UseMnemonic = false,
            Size = new Size(420, 20),
            AutoEllipsis = true,
            Location = new Point(22, top + 4),
            BackColor = Color.Transparent
        };
        toggle.SetChecked(value, animate: false);
        toggle.Location = new Point(452, top);
        host.Controls.Add(label);
        host.Controls.Add(toggle);
    }

    private static void ConfigureNumeric(NumericUpDown control, int min, int max, int value)
    {
        control.Minimum = min;
        control.Maximum = max;
        control.Value = Math.Clamp(value, min, max);
    }

    private void Confirm()
    {
        if (_drive.SelectedItem is not string letter)
        {
            if (_drive.Parent is Control host) Motion.Shake(host);
            MessageBox.Show(this, "Select a drive letter.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Result = new AppSettings
        {
            Width = (int)_width.Value,
            Height = (int)_height.Value,
            DriveLetter = letter,
            RedirectDrive = _redirect.Checked,
            Port = (int)_port.Value,
            SuppressWhenMinimized = _suppress.Checked,
            LaunchMstscElevated = _elevated.Checked,
            LowResourceMode = _lowResource.Checked,
            RefreshSeconds = _current.RefreshSeconds
        };

        DialogResult = DialogResult.OK;
    }

    private static void OpenFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{AppPaths.Root}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Could not open the folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
