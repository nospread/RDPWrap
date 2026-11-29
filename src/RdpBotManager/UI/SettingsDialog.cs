using System.Diagnostics;
using RdpBotManager.Core;
using RdpBotManager.Models;

namespace RdpBotManager.UI;

/// <summary>Resolution, drive redirection, and RDP client behavior settings.</summary>
public sealed class SettingsDialog : Form
{
    private readonly NumericUpDown _width = new();
    private readonly NumericUpDown _height = new();
    private readonly ComboBox _drive = new();
    private readonly CheckBox _redirect = new();
    private readonly NumericUpDown _port = new();
    private readonly CheckBox _suppress = new();
    private readonly CheckBox _elevated = new();
    private readonly CheckBox _lowResource = new();
    private readonly AppSettings _current;

    public AppSettings Result { get; private set; }

    public SettingsDialog(AppSettings current)
    {
        _current = current;
        Result = current.Clone();

        Text = "Settings";
        ClientSize = new Size(500, 514);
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
            Text = "Settings",
            Font = Theme.H1,
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var resolutionLabel = MakeLabel("RDP window resolution", 66);
        ConfigureNumeric(_width, 640, 7680, current.Width);
        _width.SetBounds(20, 86, 110, 26);
        var x = new Label
        {
            Text = "×",
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(138, 90)
        };
        ConfigureNumeric(_height, 480, 4320, current.Height);
        _height.SetBounds(158, 86, 110, 26);

        var driveLabel = MakeLabel("Drive to redirect into RDP", 128);
        _drive.SetBounds(20, 148, 90, 26);
        _drive.DropDownStyle = ComboBoxStyle.DropDownList;
        _drive.FlatStyle = FlatStyle.Flat;
        _drive.BackColor = Theme.SurfaceAlt;
        _drive.ForeColor = Theme.Text;
        foreach (var letter in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            _drive.Items.Add(letter.ToString());
        _drive.SelectedItem = (string.IsNullOrEmpty(current.DriveLetter) ? "D" : current.DriveLetter[..1].ToUpperInvariant());

        _redirect.SetBounds(20, 182, 440, 22);
        _redirect.Text = "Redirect the selected drive (appears as \\\\tsclient\\<letter>)";
        _redirect.ForeColor = Theme.Text;
        _redirect.Font = Theme.Small;
        _redirect.Checked = current.RedirectDrive;

        var portLabel = MakeLabel("RDP port", 216);
        ConfigureNumeric(_port, 1, 65535, current.Port);
        _port.SetBounds(20, 236, 110, 26);

        _suppress.SetBounds(20, 278, 460, 22);
        _suppress.Text = "Keep rendering while minimized (SuppressWhenMinimized = 2)";
        _suppress.ForeColor = Theme.Text;
        _suppress.Font = Theme.Small;
        _suppress.Checked = current.SuppressWhenMinimized;

        _elevated.SetBounds(20, 306, 460, 22);
        _elevated.Text = "Run mstsc as administrator (not recommended)";
        _elevated.ForeColor = Theme.Text;
        _elevated.Font = Theme.Small;
        _elevated.Checked = current.LaunchMstscElevated;

        _lowResource.SetBounds(20, 334, 460, 22);
        _lowResource.Text = "Performance mode: no audio, clipboard, or visual effects";
        _lowResource.ForeColor = Theme.Text;
        _lowResource.Font = Theme.Small;
        _lowResource.Checked = current.LowResourceMode;

        var pathLabel = new Label
        {
            Text = "Program folder: " + AppPaths.Root,
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(330, 20),
            Location = new Point(22, 378),
            AutoEllipsis = true
        };

        var openFolder = Theme.Button("Open", width: 100, height: 28);
        openFolder.SetBounds(362, 372, 100, 28);
        openFolder.Click += (_, _) => OpenFolder();

        var note = new Label
        {
            Text = "Performance mode keeps your resolution and 32-bit color.\nNatro Macro requires 1920x1080. Audio, clipboard, font smoothing,\nthemes, and visual effects are disabled.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(440, 48),
            Location = new Point(22, 408)
        };

        var ok = Theme.Button("Save", primary: true, width: 140, height: 36);
        ok.SetBounds(190, 460, 140, 36);
        ok.Click += (_, _) => Confirm();

        var cancel = Theme.Button("Cancel", width: 110, height: 36);
        cancel.SetBounds(342, 460, 110, 36);
        cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = ok;
        CancelButton = cancel;

        Controls.AddRange(new Control[]
        {
            title, resolutionLabel, _width, x, _height, driveLabel, _drive, _redirect,
            portLabel, _port, _suppress, _elevated, _lowResource, pathLabel, openFolder, note, ok, cancel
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

    private static void ConfigureNumeric(NumericUpDown control, int min, int max, int value)
    {
        control.Minimum = min;
        control.Maximum = max;
        control.Value = Math.Clamp(value, min, max);
        control.BackColor = Theme.SurfaceAlt;
        control.ForeColor = Theme.Text;
        control.BorderStyle = BorderStyle.FixedSingle;
        control.Font = Theme.Body;
    }

    private void Confirm()
    {
        if (_drive.SelectedItem is not string letter)
        {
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
