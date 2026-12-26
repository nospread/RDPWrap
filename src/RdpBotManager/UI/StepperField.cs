using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace RdpBotManager.UI;

/// <summary>
/// Compact custom field replacing native NumericUpDown and ComboBox:
/// a rounded dark field with a narrow chevron column. Numeric mode supports
/// typing, Up/Down keys, mouse wheel and press-and-hold stepping; choice mode
/// cycles through A–Z with the same chevrons, wheel and keyboard.
/// </summary>
internal sealed class StepperField : RoundedPanel
{
    private enum FieldMode { Numeric, Choice }

    private readonly FieldMode _mode;
    private readonly TextBox? _edit;
    private readonly string[] _items;
    private readonly int _step;
    private readonly System.Windows.Forms.Timer _repeat = new() { Interval = 70 };

    private int _value;
    private int _minimum;
    private int _maximum;
    private int _selectedIndex;
    private int _repeatDelta;
    private int _hotPart;      // 0 none, 1 up, 2 down, 3 body
    private int _pressedPart;  // 0 none, 1 up, 2 down
    private bool _held;
    private double _hoverT;
    private double _focusT;
    private Tween? _hoverTween;
    private Tween? _focusTween;

    public event EventHandler? ValueChanged;
    public event EventHandler? SelectedIndexChanged;

    // ---------- numeric stepper ----------
    public StepperField(string accessibleName, int minimum, int maximum, int value, int step = 1)
    {
        _mode = FieldMode.Numeric;
        _minimum = minimum;
        _maximum = maximum;
        _step = Math.Max(1, step);
        _items = Array.Empty<string>();
        _value = Math.Clamp(value, minimum, maximum);

        InitChrome(accessibleName, AccessibleRole.SpinButton, tabStop: false);

        _edit = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = true,
            BackColor = Theme.FieldFill(0),
            ForeColor = Theme.Text,
            Font = Theme.Body,
            AccessibleName = accessibleName,
            Text = _value.ToString(CultureInfo.InvariantCulture),
            TabIndex = TabIndex
        };
        _edit.MouseEnter += (_, _) => { if (Enabled) RunHover(1); };
        _edit.MouseLeave += (_, _) => { if (Enabled && !ContainsCursor()) RunHover(0); };
        _edit.GotFocus += (_, _) => RunFocus(1);
        _edit.LostFocus += (_, _) => { CommitEdit(); RunFocus(0); };
        _edit.KeyDown += OnEditKeyDown;
        _edit.MouseWheel += OnEditMouseWheel;
        Controls.Add(_edit);

        _repeat.Tick += (_, _) =>
        {
            _repeat.Interval = 70;
            Step(_repeatDelta);
        };
    }

    // ---------- A–Z choice field ----------
    public StepperField(string accessibleName, IReadOnlyList<string> items, int selectedIndex)
    {
        _mode = FieldMode.Choice;
        _items = items.ToArray();
        _minimum = 0;
        _maximum = Math.Max(0, _items.Length - 1);
        _selectedIndex = Math.Clamp(selectedIndex, 0, _maximum);
        _step = 1;

        InitChrome(accessibleName, AccessibleRole.ComboBox, tabStop: true);
        AccessibleDescription = SelectedItem;

        _repeat.Tick += (_, _) =>
        {
            _repeat.Interval = 90;
            Step(_repeatDelta);
        };
    }

    private void InitChrome(string accessibleName, AccessibleRole role, bool tabStop)
    {
        Radius = Theme.ControlRadius;
        BorderThickness = 0;
        ShadowDepth = 0;
        BackColor = Theme.FieldFill(0);
        Size = Ui.Size(84, Theme.ControlHeight);
        Font = Theme.Body;
        AccessibleRole = role;
        AccessibleName = accessibleName;
        TabStop = tabStop;
        Cursor = tabStop ? Cursors.Hand : Cursors.Default;
    }

    // ---------- public values ----------
    public int Value
    {
        get
        {
            CommitEdit();
            return _value;
        }
        set
        {
            if (_mode != FieldMode.Numeric) return;
            var v = Math.Clamp(value, _minimum, _maximum);
            if (_value == v) return;
            _value = v;
            if (_edit != null) SetEditText(_value);
        }
    }

    public int Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            if (_maximum < _minimum) _maximum = _minimum;
            _value = Math.Clamp(_value, _minimum, _maximum);
            if (_edit != null) SetEditText(_value);
        }
    }

    public int Maximum
    {
        get => _maximum;
        set
        {
            _maximum = Math.Max(value, _minimum);
            _value = Math.Clamp(_value, _minimum, _maximum);
            if (_edit != null) SetEditText(_value);
        }
    }

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => ChangeSelection(value, wrap: false);
    }

    public string? SelectedItem =>
        _items.Length == 0 ? null : _items[Math.Clamp(_selectedIndex, 0, _items.Length - 1)];

    // ---------- editing ----------
    private void SetEditText(int value)
    {
        if (_edit is null) return;
        var text = value.ToString(CultureInfo.InvariantCulture);
        if (_edit.Text != text) _edit.Text = text;
    }

    /// <summary>Parse and clamp the typed text; called on focus loss and by Value.</summary>
    private void CommitEdit()
    {
        if (_mode != FieldMode.Numeric || _edit is null) return;
        var raw = _edit.Text.Trim();
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            parsed = _value;
        var clamped = Math.Clamp(parsed, _minimum, _maximum);
        SetEditText(clamped);
        if (clamped == _value) return;
        _value = clamped;
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Step(int delta)
    {
        if (!Enabled) return;
        if (_mode == FieldMode.Numeric)
        {
            CommitEdit();
            var next = Math.Clamp(_value + delta * _step, _minimum, _maximum);
            if (next == _value) return;
            _value = next;
            SetEditText(_value);
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            ChangeSelection(_selectedIndex + delta, wrap: false);
        }
    }

    private void ChangeSelection(int index, bool wrap)
    {
        if (_items.Length == 0) return;
        if (wrap)
            index = ((index % _items.Length) + _items.Length) % _items.Length;
        else
            index = Math.Clamp(index, 0, _items.Length - 1);
        if (index == _selectedIndex) return;
        _selectedIndex = index;
        AccessibleDescription = SelectedItem;
        Invalidate();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up)
        {
            Step(1);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode == Keys.Down)
        {
            Step(-1);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            // Commit, then let the dialog's default button handle Return.
            CommitEdit();
        }
    }

    private void OnEditMouseWheel(object? sender, MouseEventArgs e)
    {
        if (!Enabled) return;
        Step(e.Delta > 0 ? 1 : -1);
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!Enabled) return;
        Step(e.Delta > 0 ? 1 : -1);
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
    }

    // ---------- layout ----------
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_edit is null) return;
        var natural = _edit.PreferredHeight;
        var h = Math.Min(Height, Math.Max(1, natural));
        var x = Ui.S(11);
        var zoneLeft = Width - Ui.S(24);
        var w = Math.Max(Ui.S(12), zoneLeft - x - Ui.S(2));
        var target = new Rectangle(x, (Height - h) / 2, w, h);
        if (_edit.Bounds != target) _edit.Bounds = target;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (_mode == FieldMode.Choice) RunFocus(1);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        EndStep();
        if (_mode == FieldMode.Choice) RunFocus(0);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            EndStep();
            RunHover(0);
            RunFocus(0);
        }
        Cursor = Enabled && _mode == FieldMode.Choice ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _repeat.Dispose();
            _hoverTween?.Dispose();
            _focusTween?.Dispose();
        }
        base.Dispose(disposing);
    }

    // ---------- pointer interaction ----------
    private bool ContainsCursor() => ClientRectangle.Contains(PointToClient(Cursor.Position));

    private int ChevronZoneLeft => Width - Ui.S(24);

    private int HitChevron(Point p)
    {
        if (p.X < ChevronZoneLeft || p.X >= Width) return 0;
        if (p.Y < 2 || p.Y > Height - 2) return 0;
        return p.Y < Height / 2f ? 1 : 2;
    }

    private void SetHot(int part)
    {
        if (_hotPart == part) return;
        _hotPart = part;
        if (_mode == FieldMode.Numeric)
            Cursor = (part == 1 || part == 2) && Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled) RunHover(1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!ContainsCursor())
        {
            EndStep();
            SetHot(0);
            if (Enabled) RunHover(0);
        }
        else
        {
            SetHot(0);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!Enabled) return;
        var part = HitChevron(e.Location);
        if (_mode == FieldMode.Choice && part == 0) part = 3;
        SetHot(part);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled) return;

        if (_mode == FieldMode.Numeric)
        {
            var part = HitChevron(e.Location);
            _edit?.Focus();
            if (part != 0) BeginStep(part);
            return;
        }

        if (CanFocus) Focus();
        var zone = HitChevron(e.Location);
        if (zone == 0)
        {
            // Clicking the value cycles to the next entry (wraps A -> Z).
            ChangeSelection(_selectedIndex + 1, wrap: true);
        }
        else
        {
            BeginStep(zone);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        EndStep();
    }

    private void BeginStep(int part)
    {
        _pressedPart = part;
        _repeatDelta = part == 1 ? 1 : -1;
        Step(_repeatDelta);
        _held = true;
        _repeat.Interval = 420;
        _repeat.Start();
        Capture = true;
        Invalidate();
    }

    private void EndStep()
    {
        if (!_held && _pressedPart == 0) return;
        _held = false;
        _pressedPart = 0;
        _repeat.Stop();
        if (Capture) Capture = false;
        Invalidate();
    }

    // ---------- keyboard (choice mode) ----------
    protected override bool IsInputKey(Keys keyData) =>
        keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Home || keyData == Keys.End ||
        base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_mode == FieldMode.Choice && Enabled)
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                case Keys.Right:
                    Step(1);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.Down:
                case Keys.Left:
                    Step(-1);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.Home:
                    ChangeSelection(0, wrap: false);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.End:
                    ChangeSelection(_items.Length - 1, wrap: false);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.Space:
                    ChangeSelection(_selectedIndex + 1, wrap: true);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
            }
        }
        base.OnKeyDown(e);
    }

    // ---------- hover / focus motion ----------
    private void RunHover(double target)
    {
        _hoverTween?.Dispose();
        if (Motion.Reduced)
        {
            ApplyHover(target);
            return;
        }
        _hoverTween = Motion.Tween(_hoverT, target, Motion.Fast, Ease.Out, ApplyHover);
    }

    private void ApplyHover(double v)
    {
        _hoverT = v;
        var fill = Theme.FieldFill(v);
        BackColor = fill;
        if (_edit != null && _edit.BackColor != fill) _edit.BackColor = fill;
        Invalidate();
    }

    private void RunFocus(double target)
    {
        _focusTween?.Dispose();
        _focusTween = Motion.Tween(_focusT, target, Motion.Fast, Ease.Out, v =>
        {
            _focusT = v;
            Invalidate();
        });
    }

    // ---------- painting ----------
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        var zoneLeft = ChevronZoneLeft;
        var height = (float)Height;
        var active = Enabled ? Theme.Text : Theme.Muted;

        // Hairline between the value area and the chevron column.
        using (var sep = new Pen(Theme.WithAlpha(Theme.Border, 210), 1f))
            g.DrawLine(sep, zoneLeft + 0.5f, 6f, zoneLeft + 0.5f, height - 6f);

        // Hot/pressed background for the hovered chevron half.
        for (var part = 1; part <= 2; part++)
        {
            if (_hotPart != part && _pressedPart != part) continue;
            var rect = new RectangleF(
                zoneLeft + 2f,
                part == 1 ? 2.5f : height / 2f + 0.75f,
                Width - zoneLeft - 4.5f,
                height / 2f - 3.75f);
            using var path = Theme.RoundedPath(rect, 5f);
            using var brush = new SolidBrush(Color.FromArgb(_pressedPart == part ? 44 : 22, 255, 255, 255));
            g.FillPath(brush, path);
        }

        // Chevrons.
        var cx = zoneLeft + (Width - zoneLeft) / 2f - 0.5f;
        var upColor = _pressedPart == 1 || _hotPart == 1 ? active : Theme.Muted;
        var downColor = _pressedPart == 2 || _hotPart == 2 ? active : Theme.Muted;
        if (!Enabled)
        {
            upColor = Theme.WithAlpha(Theme.Muted, 120);
            downColor = Theme.WithAlpha(Theme.Muted, 120);
        }
        DrawChevron(g, cx, height * 0.32f, up: true, upColor);
        DrawChevron(g, cx, height * 0.68f, up: false, downColor);

        // Selected value in choice mode (numeric mode has the inner TextBox).
        if (_mode == FieldMode.Choice && _items.Length > 0)
        {
            var textRect = new RectangleF(Ui.S(11), 0, Math.Max(1f, zoneLeft - Ui.S(15)), height);
            using var tb = new SolidBrush(active);
            using var fmt = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap,
                Trimming = StringTrimming.EllipsisCharacter
            };
            g.DrawString(_items[Math.Clamp(_selectedIndex, 0, _items.Length - 1)], Font, tb, textRect, fmt);
        }

        Theme.DrawFieldChrome(g, new RectangleF(0, 0, Width, height), Ui.S(Radius), _hoverT, _focusT);
    }

    private static void DrawChevron(Graphics g, float cx, float cy, bool up, Color color)
    {
        var w = Ui.S(3.1f);
        var h = Ui.S(1.9f);
        var points = up
            ? new[] { new PointF(cx - w, cy + h), new PointF(cx, cy - h), new PointF(cx + w, cy + h) }
            : new[] { new PointF(cx - w, cy - h), new PointF(cx, cy + h), new PointF(cx + w, cy - h) };
        using var pen = new Pen(color, Ui.S(1.5f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(pen, points);
    }
}
