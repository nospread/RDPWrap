using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using RdpBotManager.Models;

namespace RdpBotManager.UI;

/// <summary>
/// Rounded profile card: circular avatar, name, address, status and action buttons.
/// Hover subtly lightens the card (Solid drawing / feedback).
/// </summary>
internal sealed class ProfileRow : RoundedPanel
{
    public BotProfile Profile { get; }
    public bool Active { get; private set; }

    public event EventHandler? StartRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? DeleteRequested;

    private readonly Label _name;
    private readonly Label _user;
    private readonly Label _status;
    private readonly Panel _info;
    private readonly FlowLayoutPanel _actions;
    private readonly RoundedButton _start;
    private readonly RoundedButton _stop;
    private readonly RoundedButton _delete;
    private Tween? _hoverTween;

    public ProfileRow(BotProfile profile)
    {
        Profile = profile;
        Radius = 14;
        BorderThickness = 1;
        BorderColor = Theme.Border;
        HoverColor = Theme.SurfaceAlt;
        BackColor = Theme.Surface;
        Margin = new Padding(0, 0, 0, 8);
        Height = 76;

        _name = new Label
        {
            Text = profile.EffectiveName,
            Font = Theme.H2,
            ForeColor = Theme.Text,
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.Transparent
        };

        _user = new Label
        {
            Text = $"@{profile.Username}   ·   {profile.Host}",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.Transparent
        };

        _status = new Label
        {
            Text = "● Offline",
            Font = Theme.SmallBold,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = Color.Transparent
        };

        _info = new Panel { BackColor = Color.Transparent };
        _info.Controls.Add(_user);
        _info.Controls.Add(_name);

        _start = Theme.Button("Start", primary: true, width: 112, height: 34);
        _stop = Theme.Button("Stop", width: 112, height: 34);
        _delete = Theme.Button("✕", width: 38, height: 34);
        _delete.ForeColor = Theme.Muted;

        _actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 21, 0, 0)
        };
        _actions.Controls.Add(_delete);
        _actions.Controls.Add(_stop);
        _actions.Controls.Add(_start);

        Controls.Add(_info);
        Controls.Add(_status);
        Controls.Add(_actions);

        _start.Click += (_, _) => StartRequested?.Invoke(this, EventArgs.Empty);
        _stop.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);
        _delete.Click += (_, _) => DeleteRequested?.Invoke(this, EventArgs.Empty);

        LayoutChildren();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _hoverTween?.Dispose();
        base.Dispose(disposing);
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

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        RunHover(1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        RunHover(0);
    }

    private void RunHover(double target)
    {
        if (Motion.Reduced) { HoverAmount = target; InvalidateAll(); return; }
        _hoverTween?.Dispose();
        _hoverTween = Motion.Tween(HoverAmount, target, Motion.Fast, Ease.Out, v =>
        {
            HoverAmount = v;
            InvalidateAll();
        });
    }

    private void InvalidateAll()
    {
        Invalidate();
        foreach (Control c in Controls) c.Invalidate();
    }

    private void LayoutChildren()
    {
        if (_info is null) return;

        const int pad = 16;
        const int avatarSize = 46;
        const int actionsWidth = 300;
        const int statusWidth = 118;

        var right = Width - pad;
        _actions.SetBounds(right - actionsWidth, 0, actionsWidth, Height);
        _status.SetBounds(right - actionsWidth - statusWidth, 0, statusWidth, Height);

        var infoLeft = pad + avatarSize + 14;
        var infoWidth = Math.Max(60, right - actionsWidth - statusWidth - infoLeft - 10);
        _info.SetBounds(infoLeft, 0, infoWidth, Height);
        _name.SetBounds(0, 13, infoWidth, 22);
        _user.SetBounds(0, 37, infoWidth, 18);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        const int size = 46;
        var y = (Height - size) / 2;
        var rect = new RectangleF(16, y, size, size);
        using (var b = new SolidBrush(Theme.AvatarBg))
            g.FillEllipse(b, rect);
        using (var pen = new Pen(Theme.Lerp(Theme.AvatarBg, Color.White, 0.14), 1f))
            g.DrawEllipse(pen, rect);

        var letter = string.IsNullOrEmpty(Profile.EffectiveName) ? "?" : Profile.EffectiveName[..1].ToUpperInvariant();
        using (var tb = new SolidBrush(Theme.AvatarFg))
        using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString(letter, Theme.AvatarFont, tb, rect, fmt);
    }
}
