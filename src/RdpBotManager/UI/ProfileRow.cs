using RdpBotManager.Models;

namespace RdpBotManager.UI;

/// <summary>Profile list row: avatar, name, address, status, and action buttons.</summary>
internal sealed class ProfileRow : Panel
{
    public BotProfile Profile { get; }
    public bool Active { get; private set; }

    public event EventHandler? StartRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? DeleteRequested;

    private readonly Label _avatar;
    private readonly Panel _info;
    private readonly Label _name;
    private readonly Label _user;
    private readonly Label _status;
    private readonly FlowLayoutPanel _actions;
    private readonly Button _start;
    private readonly Button _stop;
    private readonly Button _delete;

    public ProfileRow(BotProfile profile)
    {
        Profile = profile;
        BackColor = Theme.Surface;
        Margin = new Padding(0, 0, 0, 8);
        Padding = new Padding(0);

        _avatar = new Label
        {
            Text = string.IsNullOrEmpty(profile.EffectiveName) ? "?" : profile.EffectiveName[..1].ToUpperInvariant(),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.AvatarBg,
            ForeColor = Theme.AvatarFg,
            Font = new Font("Segoe UI Semibold", 14f, FontStyle.Regular, GraphicsUnit.Point)
        };

        _name = new Label
        {
            Text = profile.EffectiveName,
            Font = Theme.H2,
            ForeColor = Theme.Text,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _user = new Label
        {
            Text = $"@{profile.Username}   ·   {profile.Host}",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _status = new Label
        {
            Text = "● Offline",
            Font = Theme.SmallBold,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleRight
        };

        _info = new Panel { BackColor = Color.Transparent };
        _info.Controls.Add(_user);
        _info.Controls.Add(_name);

        _start = Theme.Button("Start", primary: true, width: 112, height: 34);
        _stop = Theme.Button("Stop", width: 112, height: 34);
        _delete = Theme.Button("✕", width: 36, height: 34);
        _delete.ForeColor = Theme.Muted;

        _actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 18, 0, 0)
        };
        _actions.Controls.Add(_delete);
        _actions.Controls.Add(_stop);
        _actions.Controls.Add(_start);

        Controls.Add(_info);
        Controls.Add(_status);
        Controls.Add(_actions);
        Controls.Add(_avatar);

        _start.Click += (_, _) => StartRequested?.Invoke(this, EventArgs.Empty);
        _stop.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);
        _delete.Click += (_, _) => DeleteRequested?.Invoke(this, EventArgs.Empty);

        Height = 70;
    }

    public void SetStatus(string text, Color color, bool active)
    {
        Active = active;
        _status.Text = text;
        _status.ForeColor = color;
    }

    public void SetBusy(bool busy)
    {
        _start.Enabled = !busy;
        _stop.Enabled = !busy;
        _delete.Enabled = !busy;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        LayoutChildren();
    }

    private void LayoutChildren()
    {
        if (_avatar is null) return;

        const int pad = 14;
        const int actionsWidth = 288;
        const int statusWidth = 118;

        _avatar.SetBounds(pad, Math.Max(0, (Height - 44) / 2), 44, 44);

        var right = Width - pad;
        _actions.SetBounds(right - actionsWidth, 0, actionsWidth, Height);
        _status.SetBounds(right - actionsWidth - statusWidth, 0, statusWidth, Height);

        var infoLeft = pad + 44 + 12;
        var infoWidth = Math.Max(40, right - actionsWidth - statusWidth - infoLeft - 8);
        _info.SetBounds(infoLeft, 0, infoWidth, Height);
        _name.SetBounds(0, 12, infoWidth, 22);
        _user.SetBounds(0, 35, infoWidth, 18);
    }
}
