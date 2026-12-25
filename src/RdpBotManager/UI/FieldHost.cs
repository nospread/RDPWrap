using System.Drawing;

namespace RdpBotManager.UI;

/// <summary>Rounded host for a borderless inner field (TextBox / NumericUpDown).</summary>
internal sealed class FieldHost : RoundedPanel
{
    public Control Inner { get; }

    public FieldHost(Control inner, int width = 300, int height = 28)
    {
        Inner = inner;
        Radius = 9;
        BorderThickness = 1;
        BorderColor = Theme.Border;
        ShadowDepth = 0;
        BackColor = Theme.SurfaceAlt;
        Width = width;
        Height = height;
        Padding = new Padding(8, 0, 0, 0);

        inner.Dock = DockStyle.Fill;
        inner.BackColor = Theme.SurfaceAlt;
        inner.ForeColor = Theme.Text;
        inner.Font = Theme.Body;
        switch (inner)
        {
            case TextBoxBase textBox:
                textBox.BorderStyle = BorderStyle.None;
                break;
            case UpDownBase upDown:
                upDown.BorderStyle = BorderStyle.None;
                break;
        }
        inner.Margin = new Padding(0);
        inner.Resize += (_, _) => RoundInner();
        Controls.Add(inner);
        RoundInner();
    }

    /// <summary>Clip the inner field to a rounded shape so the corners stay round.</summary>
    private void RoundInner()
    {
        if (Inner.Width <= 0 || Inner.Height <= 0) return;
        Inner.Region = Theme.RoundedRegion(new Rectangle(0, 0, Inner.Width, Inner.Height), Radius - 1);
    }
}
