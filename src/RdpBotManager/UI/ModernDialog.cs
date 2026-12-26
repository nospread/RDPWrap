using System.Drawing;

namespace RdpBotManager.UI;

/// <summary>
/// Borderless rounded modal with a custom title bar, native drop shadow
/// and an entrance animation (fade + scale from the center — origin awareness).
/// Layout is scaled explicitly through <see cref="Ui"/>, so WinForms auto-scaling
/// is disabled to keep custom-painted controls aligned with native fields.
/// </summary>
public class ModernDialog : Form
{
    protected Panel Content { get; }
    private readonly CustomTitleBar _bar;
    private Tween? _openTween;

    public ModernDialog(string title, bool showMinimize = false, bool showMaximize = false)
    {
        AutoScaleMode = AutoScaleMode.None;
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        DoubleBuffered = true;

        _bar = new CustomTitleBar(this, title, showMinimize, showMaximize);
        Content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };

        Controls.Add(Content);
        Controls.Add(_bar);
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        UpdateRegion();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Motion.Reduced)
        {
            Opacity = 1;
            UpdateRegion();
            return;
        }

        Opacity = 0;
        ApplyScale(0);
        _openTween?.Dispose();
        _openTween = Motion.Tween(0, 1, Motion.Slow, Ease.Out, v =>
        {
            Opacity = v;
            ApplyScale(v);
        }, () =>
        {
            Opacity = 1;
            UpdateRegion();
            _openTween = null;
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _openTween?.Dispose();
            _openTween = null;
        }
        base.Dispose(disposing);
    }

    private void ApplyScale(double t)
    {
        var scale = 0.96 + 0.04 * t;
        var w = (int)Math.Round(ClientSize.Width * scale);
        var h = (int)Math.Round(ClientSize.Height * scale);
        var x = (ClientSize.Width - w) / 2;
        var y = (ClientSize.Height - h) / 2;
        SetRegion(new Rectangle(x, y, w, h));
    }

    private void UpdateRegion() => SetRegion(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));

    private void SetRegion(Rectangle bounds)
    {
        Region? oldRegion = null;
        if (Region != null) oldRegion = Region;
        Region = Theme.RoundedRegion(bounds, Ui.S(Theme.WindowRadius));
        oldRegion?.Dispose();
    }
}
