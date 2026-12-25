using System.Diagnostics;
using System.Runtime.InteropServices;
using RdpBotManager.Core;
using RdpBotManager.Models;

namespace RdpBotManager.UI;

public sealed class MainForm : Form
{
    private readonly ConfigStore _store;
    private readonly FlowLayoutPanel _list = new();
    private readonly TableLayoutPanel _root = new();
    private readonly Label _summary = new();
    private readonly Label _statusTitle = new();
    private readonly Label _statusDetails = new();
    private readonly RoundedButton _fixButton;
    private readonly RoundedButton _addButton;
    private readonly RoundedButton _settingsButton;
    private readonly RoundedButton _folderButton;
    private readonly RoundedButton _iniButton;
    private readonly RoundedButton _logButton;
    private readonly TextBox _logBox = new();
    private readonly RoundedPanel _logPanel = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly List<ProfileRow> _rows = new();

    private CustomTitleBar? _bar;

    private MultiSessionInfo _multi = MultiSessionInfo.Unknown;
    private Label? _emptyLabel;
    private bool _busy;
    private bool _logVisible;

    public MainForm(ConfigStore store)
    {
        _store = store;

        Text = "RDP Bot Manager";
        ClientSize = new Size(980, 664);
        MinimumSize = new Size(880, 600);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None; // custom header instead of the standard Windows one
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;

        _fixButton = Theme.Button("Check", primary: true, width: 190, height: 38);
        _addButton = Theme.Button("+  Add profile", primary: true, width: 196, height: 36);
        _settingsButton = Theme.Button("Settings", width: 120, height: 36);
        _folderButton = Theme.Button("Folder", width: 96, height: 36);
        _iniButton = Theme.Button("Update INI", width: 128, height: 36);
        _logButton = Theme.Button("Log", width: 116, height: 36);

        BuildUi();
        WireEvents();

        _timer.Interval = Math.Max(1500, _store.Config.Settings.RefreshSeconds * 1000);
        _timer.Tick += (_, _) => RefreshSessionStates();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW — native soft shadow
            return cp;
        }
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!Motion.Reduced)
        {
            Opacity = 0;
            Motion.Tween(0, 1, Motion.Slow, Ease.Out, v => Opacity = v, () => Opacity = 1);
        }
        RebuildRows();
        await RefreshStatusAsync();
        _timer.Start();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRegion();
        _bar?.RefreshMaxState();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    // ======================= borderless window =======================

    private const int WM_NCHITTEST = 0x0084;
    private const int WM_GETMINMAXINFO = 0x0024;
    private const int HTCLIENT = 1;
    private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13,
        HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    [DllImport("user32.dll")]
    private static extern uint GetMessagePos();

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_NCHITTEST when WindowState != FormWindowState.Maximized:
            {
                var hit = HitTestEdges();
                if (hit != HTCLIENT) { m.Result = (IntPtr)hit; return; }
                base.WndProc(ref m);
                return;
            }
            case WM_GETMINMAXINFO:
            {
                base.WndProc(ref m);
                var wa = Screen.FromHandle(Handle).WorkingArea;
                var mmi = Marshal.PtrToStructure<MINMAXINFO>(m.LParam);
                mmi.ptMaxPosition.X = wa.X;
                mmi.ptMaxPosition.Y = wa.Y;
                mmi.ptMaxSize.X = wa.Width;
                mmi.ptMaxSize.Y = wa.Height;
                mmi.ptMaxTrackSize.X = wa.Width;
                mmi.ptMaxTrackSize.Y = wa.Height;
                Marshal.StructureToPtr(mmi, m.LParam, true);
                return;
            }
            default:
                base.WndProc(ref m);
                return;
        }
    }

    private int HitTestEdges()
    {
        var pos = GetMessagePos();
        var x = (short)(pos & 0xFFFF);
        var y = (short)((pos >> 16) & 0xFFFF);
        var r = Bounds;
        const int edge = 7;
        var left = x >= r.Left && x <= r.Left + edge;
        var right = x >= r.Right - edge && x <= r.Right;
        var top = y >= r.Top && y <= r.Top + edge;
        var bottom = y >= r.Bottom - edge && y <= r.Bottom;
        if (top && left) return HTTOPLEFT;
        if (top && right) return HTTOPRIGHT;
        if (bottom && left) return HTBOTTOMLEFT;
        if (bottom && right) return HTBOTTOMRIGHT;
        if (left) return HTLEFT;
        if (right) return HTRIGHT;
        if (top) return HTTOP;
        if (bottom) return HTBOTTOM;
        return HTCLIENT;
    }

    private void UpdateRegion()
    {
        if (WindowState == FormWindowState.Maximized)
            Region = new Region(new Rectangle(0, 0, Width, Height));
        else
            Region = Theme.RoundedRegion(new Rectangle(0, 0, Width, Height), Theme.WindowRadius);
    }

    // ======================= UI =======================

    private void BuildUi()
    {
        _root.Dock = DockStyle.Fill;
        _root.ColumnCount = 1;
        _root.RowCount = 5;
        _root.BackColor = Theme.Bg;
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));   // custom header
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));   // status card
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // profile list
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));    // log
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));   // footer

        // ---------- Custom title bar (replaces the standard Windows caption) ----------
        _bar = new CustomTitleBar(this, "RDP Bot Manager") { Dock = DockStyle.Fill, Margin = Padding.Empty };

        var summaryPill = new RoundedPanel
        {
            Radius = 12,
            BorderThickness = 1,
            BorderColor = Theme.Border,
            ShadowDepth = 0,
            BackColor = Theme.Surface,
            Width = 200,
            Height = 26
        };
        _summary.Dock = DockStyle.Fill;
        _summary.TextAlign = ContentAlignment.MiddleCenter;
        _summary.AutoEllipsis = true;
        _summary.Font = Theme.Small;
        _summary.ForeColor = Theme.Muted;
        _summary.Text = "Profiles: 0";
        summaryPill.Controls.Add(_summary);
        _bar.SetRightContent(summaryPill);

        // ---------- Multi-session status card ----------
        var statusHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            Margin = Padding.Empty,
            Padding = new Padding(16, 4, 16, 12)
        };

        var statusCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = 14,
            BorderThickness = 1,
            BorderColor = Theme.Border,
            ShadowDepth = 6,
            BackColor = Theme.Surface,
            Padding = new Padding(18, 14, 18, 16)
        };

        var statusLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
        statusLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var statusText = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = Padding.Empty };
        _statusTitle.SetBounds(0, 0, 500, 24);
        _statusTitle.Font = Theme.H2;
        _statusTitle.ForeColor = Theme.Amber;
        _statusTitle.Text = "●  Checking...";
        _statusDetails.SetBounds(0, 25, 500, 19);
        _statusDetails.Font = Theme.Small;
        _statusDetails.ForeColor = Theme.Muted;
        _statusDetails.AutoEllipsis = true;
        _statusDetails.Text = "Detecting RDP Wrapper...";
        statusText.Controls.Add(_statusDetails);
        statusText.Controls.Add(_statusTitle);
        statusText.Resize += (_, _) =>
        {
            _statusTitle.Width = statusText.ClientSize.Width;
            _statusDetails.Width = statusText.ClientSize.Width;
        };

        _fixButton.Dock = DockStyle.Fill;
        _fixButton.Margin = new Padding(0, 4, 0, 4);

        statusLayout.Controls.Add(statusText, 0, 0);
        statusLayout.Controls.Add(_fixButton, 1, 0);
        statusCard.Controls.Add(statusLayout);
        statusHost.Controls.Add(statusCard);

        // ---------- Profile list ----------
        var listHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            Margin = Padding.Empty,
            Padding = new Padding(16, 6, 16, 6)
        };
        _list.Dock = DockStyle.Fill;
        _list.FlowDirection = FlowDirection.TopDown;
        _list.WrapContents = false;
        _list.AutoScroll = true;
        _list.BackColor = Theme.Bg;
        listHost.Controls.Add(_list);

        // ---------- Log ----------
        _logPanel.Dock = DockStyle.Fill;
        _logPanel.Margin = Padding.Empty;
        _logPanel.Radius = 10;
        _logPanel.BorderThickness = 1;
        _logPanel.BorderColor = Theme.Border;
        _logPanel.ShadowDepth = 0;
        _logPanel.BackColor = Theme.Surface;
        _logPanel.Padding = new Padding(1);
        _logPanel.Visible = false;
        _logBox.Dock = DockStyle.Fill;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.BorderStyle = BorderStyle.None;
        _logBox.BackColor = Theme.Surface;
        _logBox.ForeColor = Theme.Muted;
        _logBox.Font = Theme.Mono;
        _logPanel.Controls.Add(_logBox);

        // ---------- Footer ----------
        var footerHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            Margin = Padding.Empty,
            Padding = new Padding(16, 15, 16, 15)
        };
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Bg
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var footerButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        _addButton.Margin = Padding.Empty;
        footerButtons.Controls.Add(_addButton);
        footerButtons.Controls.Add(_settingsButton);
        footerButtons.Controls.Add(_folderButton);
        footerButtons.Controls.Add(_iniButton);

        _logButton.Dock = DockStyle.Fill;
        _logButton.Margin = new Padding(6, 0, 0, 0);

        footer.Controls.Add(footerButtons, 0, 0);
        footer.Controls.Add(_logButton, 1, 0);
        footerHost.Controls.Add(footer);

        _root.Controls.Add(_bar, 0, 0);
        _root.Controls.Add(statusHost, 0, 1);
        _root.Controls.Add(listHost, 0, 2);
        _root.Controls.Add(_logPanel, 0, 3);
        _root.Controls.Add(footerHost, 0, 4);
        Controls.Add(_root);
    }

    private void WireEvents()
    {
        _fixButton.Click += async (_, _) => await OnFixAsync();
        _addButton.Click += async (_, _) => await OnAddProfileAsync();
        _settingsButton.Click += (_, _) => OnSettings();
        _folderButton.Click += (_, _) => OpenFolder();
        _iniButton.Click += async (_, _) => await RunIniUpdateAsync();
        _logButton.Click += (_, _) => ShowLog(!_logVisible);
        _list.SizeChanged += (_, _) => ResizeRows();
    }

    // ======================= profiles =======================

    private void RebuildRows()
    {
        _list.SuspendLayout();
        foreach (var control in _list.Controls.Cast<Control>().ToList())
            control.Dispose();
        _list.Controls.Clear();
        _rows.Clear();
        _emptyLabel = null;

        if (_store.Config.Profiles.Count == 0)
        {
            _emptyLabel = new Label
            {
                Text = "No profiles yet.\nClick \"Add profile\" to create your first bot.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Height = 90,
                Width = Math.Max(600, _list.ClientSize.Width - 6),
                Margin = new Padding(0, 36, 0, 0)
            };
            _list.Controls.Add(_emptyLabel);
        }
        else
        {
            foreach (var profile in _store.Config.Profiles)
            {
                var row = new ProfileRow(profile);
                row.StartRequested += async (_, _) => await OnStartProfileAsync(row);
                row.StopRequested += async (_, _) => await OnStopProfileAsync(row);
                row.DeleteRequested += async (_, _) => await OnDeleteProfileAsync(row);
                _rows.Add(row);
                _list.Controls.Add(row);
            }
        }

        _list.ResumeLayout();
        ResizeRows();
        RefreshSessionStates();
        AnimateRowsIn();
    }

    private void AnimateRowsIn()
    {
        // Staggered entrance: each card grows from 0 with a small delay (principle 3).
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            var target = row.Height;
            row.Height = 0;
            var delay = i * Motion.Stagger;
            Motion.Tween(0, target, Motion.Base, Ease.Out, v => row.Height = (int)Math.Round(v), null, delay);
        }
    }

    private void ResizeRows()
    {
        var width = Math.Max(600, _list.ClientSize.Width - 4);
        foreach (var row in _rows)
            row.Width = width;
        if (_emptyLabel != null)
            _emptyLabel.Width = width;
    }

    private void RefreshSessionStates()
    {
        try
        {
            var sessions = SessionManager.GetSessions();
            foreach (var row in _rows)
            {
                var match = sessions.FirstOrDefault(s =>
                    s.SessionId > 0 &&
                    !string.IsNullOrEmpty(s.Username) &&
                    s.Username.Equals(row.Profile.Username, StringComparison.OrdinalIgnoreCase) &&
                    (s.State == WtsConnectState.Active || s.State == WtsConnectState.Disconnected));

                if (match == null)
                    row.SetStatus("● Offline", Theme.Muted, false);
                else if (match.State == WtsConnectState.Active)
                    row.SetStatus("● Active", Theme.Green, true);
                else
                    row.SetStatus("● Disconnected", Theme.Amber, true);
            }

            var active = _rows.Count(r => r.Active);
            _summary.Text = $"Profiles: {_store.Config.Profiles.Count}   ·   Active: {active}";
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not refresh session states: " + ex.Message);
        }
    }

    private string SuggestUsername()
    {
        for (var i = 1; i < 1000; i++)
        {
            var name = $"RobloxBot_{i}";
            if (!_store.Config.Profiles.Any(p => p.Username.Equals(name, StringComparison.OrdinalIgnoreCase)))
                return name;
        }

        return "RobloxBot_" + Guid.NewGuid().ToString("N")[..4];
    }

    private string NextHost()
    {
        var used = new HashSet<string>(_store.Config.Profiles.Select(p => p.Host), StringComparer.OrdinalIgnoreCase);
        for (var third = 0; third <= 255; third++)
        {
            for (var fourth = third == 0 ? 2 : 1; fourth <= 254; fourth++)
            {
                var host = $"127.0.{third}.{fourth}";
                if (!used.Contains(host)) return host;
            }
        }

        return "127.0.0.2";
    }

    // ======================= actions =======================

    private async Task OnAddProfileAsync()
    {
        if (_busy) return;

        using var dialog = new AddProfileDialog(SuggestUsername());
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        if (_store.Config.Profiles.Any(p => p.Username.Equals(dialog.Username, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(this, "A profile with this name already exists.", "Profile",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetBusy(true);
        try
        {
            var exists = await Task.Run(() => UserManager.Exists(dialog.Username));
            if (exists)
            {
                var answer = MessageBox.Show(this,
                    $"The Windows user \"{dialog.Username}\" already exists.\n\n" +
                    "Reset its password to the one you entered and use it for this profile?",
                    "User already exists", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes) return;

                await Task.Run(() => UserManager.SetPassword(dialog.Username, dialog.Password));
            }
            else
            {
                await Task.Run(() => UserManager.Create(dialog.Username, dialog.Password));
            }

            await Task.Run(() => UserManager.EnsureRdpGroupMembership(dialog.Username));

            var profile = new BotProfile
            {
                Username = dialog.Username,
                DisplayName = dialog.DisplayName,
                Host = NextHost(),
                PasswordProtected = _store.Protect(dialog.Password)
            };

            _store.Config.Profiles.Add(profile);
            _store.Save();
            RebuildRows();
            AppendLog($"Added profile {profile.Username} -> {profile.Host}");
            FlashSuccess(_addButton, "✓  Added");
        }
        catch (Exception ex)
        {
            ShowError("Could not create profile", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task OnStartProfileAsync(ProfileRow row)
    {
        if (_busy) return;
        var profile = row.Profile;

        if (!_multi.IsReady)
        {
            var answer = MessageBox.Show(this,
                "Multi-session is not enabled. RDP may take over the current console session,\n" +
                "and parallel windows will not work.\n\nStart anyway?",
                "Multi-session", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes) return;
        }

        var password = _store.Unprotect(profile.PasswordProtected);
        if (string.IsNullOrEmpty(password))
        {
            using var dialog = new PasswordDialog(profile.Username);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            password = dialog.Password;
            profile.PasswordProtected = _store.Protect(password);
            _store.Save();
        }

        try
        {
            if (_store.Config.Settings.LowResourceMode)
                await Task.Run(() => RdpTweaks.ApplyPerformanceProfile(profile.Username));

            await Task.Run(() => SessionManager.Launch(profile, password, _store.Config.Settings));
            AppendLog($"Starting session {profile.Username} -> {profile.Host}:{_store.Config.Settings.Port}");
            await Task.Delay(1200);
            RefreshSessionStates();
        }
        catch (Exception ex)
        {
            ShowError("Could not start session", ex);
        }
    }

    private async Task OnStopProfileAsync(ProfileRow row)
    {
        if (_busy) return;
        var profile = row.Profile;

        var answer = MessageBox.Show(this,
            $"End the session \"{profile.EffectiveName}\"?\n\nAll programs in this session will be closed.",
            "End session", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        SetBusy(true);
        try
        {
            await Task.Run(() => SessionManager.Logoff(profile.Username));
            AppendLog($"Session {profile.Username} ended");
            await Task.Delay(800);

            if (_store.Config.Settings.LowResourceMode)
                await Task.Run(() => RdpTweaks.ApplyPerformanceProfile(profile.Username));

            RefreshSessionStates();
        }
        catch (Exception ex)
        {
            ShowError("Could not end session", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task OnDeleteProfileAsync(ProfileRow row)
    {
        if (_busy) return;
        var profile = row.Profile;

        var answer = MessageBox.Show(this,
            $"Delete profile \"{profile.EffectiveName}\"?\n\n" +
            $"Yes - delete the profile and the Windows account \"{profile.Username}\".\n" +
            "No - delete only the profile (keep the Windows account).\n" +
            "Cancel - do nothing.",
            "Delete profile", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        if (answer == DialogResult.Cancel) return;

        SetBusy(true);
        try
        {
            if (answer == DialogResult.Yes)
            {
                try { await Task.Run(() => SessionManager.Logoff(profile.Username)); }
                catch (Exception ex) { Logger.Warn("Logoff before delete: " + ex.Message); }

                await Task.Run(() =>
                {
                    UserManager.RemoveRdpGroupMembership(profile.Username);
                    UserManager.Delete(profile.Username);
                });
            }

            SessionManager.DeleteCredentials(profile.Host);
            try { File.Delete(AppPaths.RdpFile(profile.Username)); } catch { }

            _store.Config.Profiles.Remove(profile);
            _store.Save();
            RebuildRows();
            AppendLog($"Profile {profile.Username} deleted");
        }
        catch (Exception ex)
        {
            ShowError("Could not delete profile", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OnSettings()
    {
        using var dialog = new SettingsDialog(_store.Config.Settings);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _store.Config.Settings = dialog.Result;
        _store.Save();

        if (dialog.Result.SuppressWhenMinimized)
            RdpTweaks.ApplySuppressWhenMinimized();
        else
            RdpTweaks.RemoveSuppressWhenMinimized();

        _timer.Interval = Math.Max(1500, dialog.Result.RefreshSeconds * 1000);
        AppendLog("Settings saved");
    }

    // ======================= multi-session =======================

    private async Task RefreshStatusAsync()
    {
        try
        {
            var info = await Task.Run(MultiSession.GetInfo);
            _multi = info;
            ApplyStatus(info);
        }
        catch (Exception ex)
        {
            Logger.Error("Could not refresh multi-session status", ex);
        }
    }

    private void ApplyStatus(MultiSessionInfo info)
    {
        var color = info.Status switch
        {
            MultiSessionStatus.Ready => Theme.Green,
            MultiSessionStatus.ServiceStopped => Theme.Red,
            MultiSessionStatus.Error => Theme.Red,
            _ => Theme.Amber
        };

        _statusTitle.Text = "●  " + info.Title;
        _statusTitle.ForeColor = color;
        _statusDetails.Text = info.Details;

        _fixButton.Text = info.Status switch
        {
            MultiSessionStatus.Ready => "Check",
            MultiSessionStatus.ServiceStopped => "Start service",
            MultiSessionStatus.UnsupportedBuild => "Update INI",
            _ => "Enable multi-session"
        };

        _fixButton.Enabled = !_busy;
        _iniButton.Enabled = !_busy && info.Status != MultiSessionStatus.NotInstalled;
    }

    private async Task OnFixAsync()
    {
        if (_busy) return;

        switch (_multi.Status)
        {
            case MultiSessionStatus.Ready:
                await RefreshStatusAsync();
                break;
            case MultiSessionStatus.ServiceStopped:
                await RunServiceStartAsync();
                break;
            case MultiSessionStatus.UnsupportedBuild:
                await RunIniUpdateAsync();
                break;
            default:
                await RunInstallAsync();
                break;
        }
    }

    private async Task RunInstallAsync()
    {
        var answer = MessageBox.Show(this,
            "RDP Wrapper 1.6.2 (stascorp/rdpwrap) will be downloaded and installed,\n" +
            "then the latest rdpwrap.ini will be applied.\n\n" +
            "The TermService service will restart - active RDP sessions will be disconnected.\n\nContinue?",
            "Enable multi-session", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        SetBusy(true);
        ShowLog(true);
        AppendLog("=== Installing RDP Wrapper ===");

        try
        {
            var info = await MultiSession.InstallAsync(CreateProgress(), CancellationToken.None);
            _multi = info;
            ApplyStatus(info);
            AppendLog("Done: " + info.Details);
            MessageBox.Show(this, info.Details, "Multi-session enabled",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            FlashSuccess(_fixButton, "✓  Enabled");
        }
        catch (Exception ex)
        {
            ShowError("Could not install RDP Wrapper", ex);
        }
        finally
        {
            SetBusy(false);
            await RefreshStatusAsync();
        }
    }

    private async Task RunIniUpdateAsync()
    {
        if (_busy) return;

        var answer = MessageBox.Show(this,
            "Download the latest rdpwrap.ini and restart TermService?\n\n" +
            "Active RDP sessions will be disconnected.",
            "Update rdpwrap.ini", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        SetBusy(true);
        ShowLog(true);
        AppendLog("=== Updating rdpwrap.ini ===");

        try
        {
            var info = await MultiSession.UpdateIniAsync(CreateProgress(), CancellationToken.None);
            _multi = info;
            ApplyStatus(info);
            AppendLog("Done: " + info.Details);
            FlashSuccess(_fixButton, "✓  Updated");
        }
        catch (Exception ex)
        {
            ShowError("Could not update rdpwrap.ini", ex);
        }
        finally
        {
            SetBusy(false);
            await RefreshStatusAsync();
        }
    }

    private async Task RunServiceStartAsync()
    {
        if (_busy) return;

        SetBusy(true);
        AppendLog("=== Starting TermService ===");
        try
        {
            await Task.Run(() => MultiSession.StartService(CreateProgress()));
            AppendLog("TermService started");
        }
        catch (Exception ex)
        {
            ShowError("Could not start the TermService service", ex);
        }
        finally
        {
            SetBusy(false);
            await RefreshStatusAsync();
        }
    }

    private IProgress<string> CreateProgress() => new Progress<string>(line =>
    {
        foreach (var part in line.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            AppendLog(part);
            _statusDetails.Text = part.Length > 130 ? part[..130] + "…" : part;
        }
    });

    // ======================= helpers =======================

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _addButton.Enabled = !busy;
        _settingsButton.Enabled = !busy;
        _folderButton.Enabled = !busy;
        _iniButton.Enabled = !busy && _multi.Status != MultiSessionStatus.NotInstalled;
        _logButton.Enabled = !busy;
        _fixButton.Enabled = !busy;
        foreach (var row in _rows) row.SetBusy(busy);
    }

    private void ShowLog(bool visible)
    {
        _logVisible = visible;
        _root.RowStyles[3].Height = visible ? 176 : 0;
        _logPanel.Visible = visible;
        _logButton.Text = visible ? "Hide log" : "Log";
    }

    private void AppendLog(string text)
    {
        if (_logBox.TextLength > 160_000) _logBox.Clear();
        _logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    }

    /// <summary>Brief success feedback on a button (Secondary action).</summary>
    private void FlashSuccess(RoundedButton button, string okText)
    {
        var restore = button.Text;
        button.Text = okText;
        var t = new System.Windows.Forms.Timer { Interval = 1800 };
        t.Tick += (_, _) =>
        {
            t.Stop();
            t.Dispose();
            button.Text = restore;
        };
        t.Start();
    }

    private void ShowError(string title, Exception ex)
    {
        Logger.Error(title, ex);
        AppendLog($"[ERROR] {title}: {ex.Message}");
        ShowLog(true);
        MessageBox.Show(this, $"{title}\n\n{ex.Message}\n\nDetails in the log:\n{Logger.FilePath}",
            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void OpenFolder()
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
            ShowError("Could not open the folder", ex);
        }
    }
}
