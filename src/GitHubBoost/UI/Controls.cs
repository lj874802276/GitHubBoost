using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GitHubBoost.UI;

public static class Theme
{
    public static readonly Color Bg = Color.FromArgb(13, 17, 23);
    public static readonly Color Card = Color.FromArgb(22, 27, 34);
    public static readonly Color CardHover = Color.FromArgb(28, 35, 43);
    public static readonly Color Border = Color.FromArgb(48, 54, 61);
    public static readonly Color Text = Color.FromArgb(230, 237, 243);
    public static readonly Color Muted = Color.FromArgb(139, 148, 158);
    public static readonly Color Dim = Color.FromArgb(110, 118, 129);
    public static readonly Color Green = Color.FromArgb(35, 134, 54);
    public static readonly Color GreenHi = Color.FromArgb(46, 160, 67);
    public static readonly Color GreenLight = Color.FromArgb(63, 185, 80);
    public static readonly Color Amber = Color.FromArgb(210, 153, 34);
    public static readonly Color Red = Color.FromArgb(248, 81, 73);
    public static readonly Color Blue = Color.FromArgb(56, 139, 253);

    // 低饱和语义色，用于状态文字与数值，避免刺眼
    public static readonly Color Ok = Color.FromArgb(96, 168, 106);
    public static readonly Color Warn = Color.FromArgb(190, 152, 78);
    public static readonly Color Bad = Color.FromArgb(200, 122, 112);

    public static Font F(float size, FontStyle style = FontStyle.Regular) =>
        new("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
}

public static class Gfx
{
    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        radius = Math.Max(1, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void Text(Graphics g, string s, Font f, Color c, Rectangle r,
        ContentAlignment align = ContentAlignment.MiddleLeft,
        TextFormatFlags extra = TextFormatFlags.NoPrefix)
    {
        var flags = extra | TextFormatFlags.NoPadding;
        switch (align)
        {
            case ContentAlignment.MiddleLeft: flags |= TextFormatFlags.Left | TextFormatFlags.VerticalCenter; break;
            case ContentAlignment.MiddleCenter: flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter; break;
            case ContentAlignment.MiddleRight: flags |= TextFormatFlags.Right | TextFormatFlags.VerticalCenter; break;
            case ContentAlignment.TopLeft: flags |= TextFormatFlags.Left | TextFormatFlags.Top; break;
            case ContentAlignment.BottomLeft: flags |= TextFormatFlags.Left | TextFormatFlags.Bottom; break;
        }
        TextRenderer.DrawText(g, s, f, r, c, flags);
    }
}

/// <summary>深色圆角卡片容器。</summary>
public class RoundPanel : Panel
{
    public int Radius { get; set; } = 14;
    public Color FillColor { get; set; } = Theme.Card;
    public Color StrokeColor { get; set; } = Theme.Border;
    public int StrokeWidth { get; set; } = 1;

    public RoundPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = FillColor;
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Parent != null) g.Clear(Parent.BackColor);
        else g.Clear(Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Gfx.RoundRect(r, Radius);
        using var brush = new SolidBrush(FillColor);
        g.FillPath(brush, path);
        if (StrokeWidth > 0 && StrokeColor.A > 0)
        {
            using var pen = new Pen(StrokeColor, StrokeWidth);
            g.DrawPath(pen, path);
        }
    }
}

/// <summary>自绘圆角按钮。</summary>
public class RoundButton : Control
{
    public int Radius { get; set; } = 10;
    public bool Primary { get; set; }
    public Color NormalFill { get; set; } = Theme.Card;
    public Color HoverFill { get; set; } = Theme.CardHover;
    public Color PressFill { get; set; } = Color.FromArgb(35, 42, 51);
    public Color StrokeColor { get; set; } = Theme.Border;
    public Color TextColor { get; set; } = Theme.Text;

    private bool _hover, _press;

    public RoundButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Font = Theme.F(10f, FontStyle.Bold);
        BackColor = Theme.Bg;
        TabStop = false;
        DoubleBuffered = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _press = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Gfx.RoundRect(r, Radius);

        Color fill;
        if (!Enabled) fill = Color.FromArgb(33, 38, 45);
        else if (Primary)
        {
            fill = _press ? Color.FromArgb(24, 88, 38)
                 : _hover ? Color.FromArgb(42, 138, 62)
                 : Color.FromArgb(34, 120, 52);
        }
        else fill = _press ? PressFill : (_hover ? HoverFill : NormalFill);

        using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);

        if (StrokeColor.A > 0 && !Primary)
        {
            using var pen = new Pen(Enabled ? StrokeColor : Color.FromArgb(40, 46, 54));
            g.DrawPath(pen, path);
        }

        var color = Enabled ? TextColor : Theme.Dim;
        Gfx.Text(g, Text, Font, color, r, ContentAlignment.MiddleCenter, TextFormatFlags.SingleLine);
    }
}

/// <summary>底部细进度条，支持确定进度与不确定流动效果。</summary>
public class ProgressLine : Control
{
    private readonly System.Windows.Forms.Timer _timer;
    private double _value;
    private int _pos = -60;
    private bool _indeterminate;

    public ProgressLine()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 4;
        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += (_, _) =>
        {
            _pos += 8;
            if (_pos > Width + 60) _pos = -80;
            Invalidate();
        };
        Visible = false;
    }

    public double Value
    {
        get => _value;
        set { _value = Math.Max(0, Math.Min(1, value)); Invalidate(); }
    }

    public bool Indeterminate
    {
        get => _indeterminate;
        set { _indeterminate = value; _timer.Enabled = value && Visible; Invalidate(); }
    }

    public void Start()
    {
        Visible = true;
        _value = 0;
        _pos = -80;
        Indeterminate = true;
        Invalidate();
    }

    public void Stop()
    {
        _timer.Enabled = false;
        Visible = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        using (var track = new SolidBrush(Color.FromArgb(33, 38, 45)))
            g.FillRectangle(track, 0, 0, Width, Height);

        if (_indeterminate)
        {
            int w = Math.Max(60, Width / 6);
            var r = new Rectangle(_pos, 0, w, Height);
            using var path = Gfx.RoundRect(r, Height / 2);
            using var brush = new SolidBrush(Theme.GreenHi);
            g.FillPath(brush, path);
        }
        else
        {
            int w = (int)(Width * _value);
            if (w > 0)
            {
                var r = new Rectangle(0, 0, w, Height);
                using var path = Gfx.RoundRect(r, Height / 2);
                using var brush = new SolidBrush(Theme.GreenHi);
                g.FillPath(brush, path);
            }
        }
    }
}