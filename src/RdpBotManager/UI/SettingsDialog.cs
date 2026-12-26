using System.Diagnostics;
using System.Drawing;
using RdpBotManager.Core;
using RdpBotManager.Models;

namespace RdpBotManager.UI;

/// <summary>
/// Resolution, drive redirection and RDP client behavior settings.
/// Options are grouped into macOS-style rounded cards with compact controls;
/// clicking a row label toggles its switch.
/// </summary>
public sealed class SettingsDialog : ModernDialog
{
    private readonly StepperField _width;
    private readonly StepperField _height;
    private readonly StepperField _drive;
    private readonly StepperField _port;
    private readonly ToggleSwitch _redirect = new();
    private readonly ToggleSwitch _suppress = new();
    private readonly ToggleSwitch _elevated = new();
    private readonly ToggleSwitch _lowResource = new();
    private readonly AppSettings _current;

    public AppSettings Result { get; private set; }

    public SettingsDialog(AppSettings current) : base("Settings")
    {
        _current = current;
        Result = current.Clone();

        ClientSize = Ui.Size(520, 600);
        var c = Content;

        var letters = Enumerable.Range('A', 26).Select(i => ((char)i).ToString()).ToList();
        var driveIndex = string.IsNullOrEmpty(current.DriveLetter)
            ? 'D' - 'A'
            : char.ToUpperInvariant(current.DriveLetter[0]) - 'A';

        _width = new StepperField("Resolution Width", 640, 7680, current.Width);
        _height = new StepperField("Resolution Height", 480, 4320, current.Height);
        _drive = new StepperField("Drive Letter", letters, Math.Clamp(driveIndex, 0, 25));
        _port = new StepperField("RDP Port", 1, 65535, current.Port);

        // ---- RDP window ----
        c.Controls.Add(Section("RDP Window", 12));
        var windowCard = Card(30, 92);
        c.Controls.Add(windowCard);

        AddRowLabel(windowCard, "Resolution", 0, 240);
        _width.TabIndex = 0;
        _width.Location = Ui.Point(282, 7);
        windowCard.Controls.Add(_width);

        windowCard.Controls.Add(new Label
        {
            Text = "×",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = Ui.Rect(366, 7, 24, 32),
            BackColor = Color.Transparent
        });

        _height.TabIndex = 1;
        _height.Location = Ui.Point(390, 7);
        windowCard.Controls.Add(_height);
        AddSeparator(windowCard, 45);

        AddRowLabel(windowCard, "RDP Port", 1, 350);
        _port.TabIndex = 4;
        _port.Location = Ui.Point(390, 53);
        windowCard.Controls.Add(_port);

        // ---- Redirection & network ----
        c.Controls.Add(Section("Redirection & Network", 132));
        var networkCard = Card(150, 92);
        c.Controls.Add(networkCard);

        AddRowLabel(networkCard, "Drive", 0, 350);
        _drive.TabIndex = 2;
        _drive.Location = Ui.Point(390, 7);
        networkCard.Controls.Add(_drive);
        AddSeparator(networkCard, 45);

        AddToggleRow(networkCard, "Redirect the selected drive (\\tsclient\\<letter>)",
            _redirect, 1, current.RedirectDrive, 3);

        // ---- RDP client ----
        c.Controls.Add(Section("RDP Client", 252));
        var clientCard = Card(270, 92);
        c.Controls.Add(clientCard);

        AddToggleRow(clientCard, "Keep rendering while minimized (SuppressWhenMinimized = 2)",
            _suppress, 0, current.SuppressWhenMinimized, 5);
        AddSeparator(clientCard, 45);
        AddToggleRow(clientCard, "Run mstsc as administrator (not recommended)",
            _elevated, 1, current.LaunchMstscElevated, 6);

        // ---- Performance ----
        c.Controls.Add(Section("Performance", 372));
        var performanceCard = Card(390, 46);
        c.Controls.Add(performanceCard);
        AddToggleRow(performanceCard, "Performance mode (no audio, clipboard, or visual effects)",
            _lowResource, 0, current.LowResourceMode, 7);

        c.Controls.Add(new Label
        {
            Text = "Keeps resolution and 32-bit color. Natro Macro needs 1920×1080.\nAudio, clipboard, font smoothing, themes and effects are off.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            Bounds = Ui.Rect(22, 444, 476, 34),
            BackColor = Color.Transparent
        });

        c.Controls.Add(new Label
        {
            Text = "Program folder: " + AppPaths.Root,
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Bounds = Ui.Rect(22, 484, 476, 16),
            BackColor = Color.Transparent
        });

        var openFolder = Theme.Button("Open Folder", width: 116, height: 32);
        openFolder.Location = Ui.Point(20, 512);
        openFolder.TabIndex = 8;
        openFolder.AccessibleName = "Open Program Folder";
        openFolder.Click += (_, _) => OpenFolder();
        c.Controls.Add(openFolder);

        var cancel = Theme.Button("Cancel", width: 84, height: 32);
        cancel.Location = Ui.Point(324, 512);
        cancel.TabIndex = 9;
        cancel.DialogResult = DialogResult.Cancel;

        var ok = Theme.Button("Save", primary: true, width: 88, height: 32);
        ok.Location = Ui.Point(416, 512);
        ok.TabIndex = 10;
        ok.Click += (_, _) => Confirm();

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
        Location = Ui.Point(22, top),
        BackColor = Color.Transparent
    };

    private static RoundedPanel Card(int top, int height) => new()
    {
        Location = Ui.Point(16, top),
        Size = Ui.Size(488, height),
        Radius = 12,
        BorderThickness = 1,
        BorderColor = Theme.Border,
        ShadowDepth = 0,
        BackColor = Theme.Surface
    };

    private static Label AddRowLabel(Control card, string text, int row, int width)
    {
        var label = new Label
        {
            Text = text,
            Font = Theme.Body,
            ForeColor = Theme.Text,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = Ui.Rect(14, row * 46 + 10, width, 26),
            BackColor = Color.Transparent
        };
        card.Controls.Add(label);
        return label;
    }

    private static void AddToggleRow(RoundedPanel card, string text, ToggleSwitch toggle, int row, bool value, int tabIndex)
    {
        var label = AddRowLabel(card, text, row, 406);
        label.Cursor = Cursors.Hand;
        label.Click += (_, _) =>
        {
            if (toggle.Enabled) toggle.Checked = !toggle.Checked;
        };

        toggle.SetChecked(value, animate: false);
        toggle.TabIndex = tabIndex;
        toggle.Location = Ui.Point(430, row * 46 + 8);
        toggle.AccessibleName = text;
        card.Controls.Add(toggle);
    }

    private static void AddSeparator(RoundedPanel card, int y)
    {
        card.Controls.Add(new Panel
        {
            BackColor = Theme.Separator,
            Location = Ui.Point(14, y),
            Size = Ui.Size(460, 1)
        });
    }

    private void Confirm()
    {
        if (_drive.SelectedItem is not string letter)
        {
            Motion.Shake(_drive);
            MessageBox.Show(this, "Select a drive letter.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _drive.Focus();
            return;
        }

        Result = new AppSettings
        {
            Width = _width.Value,
            Height = _height.Value,
            DriveLetter = letter,
            RedirectDrive = _redirect.Checked,
            Port = _port.Value,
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
