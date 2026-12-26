using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using RdpBotManager.Models;

namespace RdpBotManager.UI;

/// <summary>
/// Compact profile card: avatar, name/host block, session state and row actions.
/// The card surface sits above a reserved soft shadow; hover eases the fill and
/// border so the row responds without shifting any layout.
/// </summary>
internal sealed class ProfileRow : RoundedPanel
{
    private const int Pad = 14;
    private const int AvatarSize = 34;
    private const int ActionHeight = 32;
    private const int StartWidth = 78;
    private const int StopWidth = 66;
    private const int DeleteWidth = 32;
    private const int ActionGap = 8;
    private const int StatusWidth = 94;
    private const int Shadow = 6;

    public BotProfile Profile { get; }
    public bool Active { get; private set; }

    public event EventHandler? StartRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? DeleteRequested;

    private readonly Label _name;
    private readonly Label _user;
    private readonly Label _status;
    private readonly Panel _info;
    private readonly RoundedButton _start;
    private readonly RoundedButton _stop;
    private readonly RoundedButton _delete;
    private Tween? _hoverTween;

    public ProfileRow(BotProfile profile)
    {
        Profile = profile;
        Radius = Theme.CardRadius;
        BorderThickness = 1;
        BorderColor = Theme.Border;
        HoverBorderColor = Theme.BorderStrong;
        HoverColor = Theme.RowHover;
        BackColor = Theme.Surface;
        ShadowDepth = Shadow;
        Margin = Ui.Pad(0, 0, 0, 4);
        Height = Ui.S(66 + Shadow);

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
            BackColor = Color.Transparent,
            UseMnemonic = false,
            AutoEllipsis = true
        };

        _info = new Panel { BackColor = Color.Transparent };
        _info.Controls.Add(_user);
        _info.Controls.Add(_name);

        _start = Theme.Button("Start", primary: true, width: StartWidth, height: ActionHeight);
        _stop = Theme.Button("Stop", width: StopWidth, height: ActionHeight);
        _delete = Theme.Button("✕", width: DeleteWidth, height: ActionHeight);
        _delete.ForeColor = Theme.Muted;
        _delete.AccessibleName = "Delete Profile";

        Controls.Add(_info);
        Controls.Add(_status);
        Controls.Add(_start);
        Controls.Add(_stop);
        Controls.Add(_delete);

        _start.Click += (_, _) => StartRequested?.Invoke(this, EventArgs.Empty);
        _stop.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);
        _delete.Click += (_, _) => DeleteRequested?.Invoke(this, EventArgs.Empty);

        HookHover(this);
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

    private void HookHover(Control control)
    {
        control.MouseEnter += (_, _) => RunHover(1);
        control.MouseLeave += (_, _) =>
        {
            if (!ClientRectangle.Contains(PointToClient(Cursor.Position))) RunHover(0);
        };
        foreach (Control child in control.Controls) HookHover(child);
    }

    private void RunHover(double target)
    {
        if (Motion.Reduced)
        {
            _hoverTween?.Dispose();
            _hoverTween = null;
            HoverAmount = target;
            Invalidate(true);
            return;
        }
        _hoverTween?.Dispose();
        _hoverTween = Motion.Tween(HoverAmount, target, Motion.Fast, Ease.Out, v =>
        {
            HoverAmount = v;
            Invalidate(true);
        });
    }

    private void LayoutChildren()
    {
        if (_info is null) return;

        var surface = (int)Math.Round(SurfaceHeight);
        var right = Width - Pad;
        var actionsWidth = StartWidth + ActionGap + StopWidth + ActionGap + DeleteWidth;
        var actionsX = right - actionsWidth;
        var actionTop = (surface - ActionHeight) / 2;

        _start.SetBounds(actionsX, actionTop, StartWidth, ActionHeight);
        _stop.SetBounds(actionsX + StartWidth + ActionGap, actionTop, StopWidth, ActionHeight);
        _delete.SetBounds(actionsX + StartWidth + ActionGap + StopWidth + ActionGap, actionTop, DeleteWidth, ActionHeight);

        var statusX = actionsX - 10 - StatusWidth;
        _status.SetBounds(statusX, 0, StatusWidth, surface);

        var infoLeft = Pad + AvatarSize + 12;
        var infoWidth = Math.Max(Ui.S(60), statusX - 8 - infoLeft);
        _info.SetBounds(infoLeft, 0, infoWidth, surface);
        _name.SetBounds(0, 13, infoWidth, 20);
        _user.SetBounds(0, 33, infoWidth, 17);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        var rect = new RectangleF(Pad, (SurfaceHeight - AvatarSize) / 2f, AvatarSize, AvatarSize);

        using (var sh = new SolidBrush(Color.FromArgb(46, 0, 0, 0)))
            g.FillEllipse(sh, rect.X, rect.Y + 1.5f, rect.Width, rect.Height);

        using (var fill = new LinearGradientBrush(
            rect,
            Color.FromArgb(0x6F, 0x6B, 0xF3),
            Color.FromArgb(0x54, 0x51, 0xD8),
            60f))
        {
            g.FillEllipse(fill, rect);
        }

        using (var pen = new Pen(Color.FromArgb(22, 255, 255, 255), 1f))
            g.DrawEllipse(pen, rect);

        var letter = string.IsNullOrEmpty(Profile.EffectiveName) ? "?" : Profile.EffectiveName[..1].ToUpperInvariant();
        using var tb = new SolidBrush(Theme.AvatarFg);
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(letter, Theme.AvatarFont, tb, rect, fmt);
    }
}
