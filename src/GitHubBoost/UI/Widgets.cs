using System.Drawing.Drawing2D;

namespace GitHubBoost.UI;

/// <summary>状态指示灯（带柔和光晕）。</summary>
public class StatusDot : Control
{
    private Color _color = Theme.Dim;

    public Color DotColor
    {
        get => _color;
        set { _color = value; Invalidate(); }
    }

    public StatusDot()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(20, 20);
        BackColor = Theme.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Card);

        int s = Math.Min(Width, Height);
        int core = (int)(s * 0.52f);
        int glow = s;

        using (var gb = new SolidBrush(Color.FromArgb(46, _color)))
            g.FillEllipse(gb, (s - glow) / 2f, (s - glow) / 2f, glow, glow);

        using (var b = new SolidBrush(_color))
            g.FillEllipse(b, (s - core) / 2f, (s - core) / 2f, core, core);
    }
}

/// <summary>指标小卡片：标题 + 数值。</summary>
public class MetricTile : RoundPanel
{
    private static readonly Color TileBg = Color.FromArgb(16, 21, 28);
    private readonly Label _caption;
    private readonly Label _value;

    public MetricTile(string caption)
    {
        Radius = 10;
        FillColor = TileBg;
        StrokeColor = Color.FromArgb(33, 40, 48);
        BackColor = TileBg;
        Size = new Size(132, 76);

        _caption = new Label
        {
            Text = caption,
            Font = Theme.F(8.5f),
            ForeColor = Theme.Muted,
            Location = new Point(13, 11),
            AutoSize = true,
            BackColor = Color.Transparent
        };
        _value = new Label
        {
            Text = "—",
            Font = Theme.F(14f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(12, 33),
            Size = new Size(108, 32),
            AutoSize = false,
            BackColor = Color.Transparent,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        Controls.Add(_caption);
        Controls.Add(_value);
    }

    /// <summary>是否可点击（鼠标变手型、边框提亮）。</summary>
    public bool Clickable { get; set; }

    protected override void OnMouseEnter(EventArgs e)
    {
        if (Clickable) { StrokeColor = Color.FromArgb(66, 76, 88); Invalidate(); }
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (Clickable) { StrokeColor = Color.FromArgb(33, 40, 48); Invalidate(); }
        base.OnMouseLeave(e);
    }

    public void SetValue(string text, Color? color = null)
    {
        _value.Text = text;
        _value.ForeColor = color ?? Theme.Text;
    }
}

/// <summary>右上角可点击的帮助胶囊按钮。</summary>
public class LinkPill : Control
{
    private bool _hover;
    private readonly int _textLeft;

    public Color Accent { get; set; } = Theme.Blue;

    public LinkPill(string text)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Text = text;
        Font = Theme.F(8.5f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        _textLeft = 28;
        var w = TextRenderer.MeasureText(text, Font).Width + _textLeft + 12;
        Size = new Size(w, 26);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Gfx.RoundRect(r, 13))
        {
            using var fill = new SolidBrush(Color.FromArgb(_hover ? 34 : 16, Accent));
            g.FillPath(fill, path);
            using var pen = new Pen(Color.FromArgb(_hover ? 130 : 70, Accent));
            g.DrawPath(pen, path);
        }

        // 左侧问号图标
        int cy = Height / 2;
        using (var pen = new Pen(Accent, 1.2f))
            g.DrawEllipse(pen, 9, cy - 7, 14, 14);
        Gfx.Text(g, "?", Theme.F(7.5f, FontStyle.Bold), Accent,
            new Rectangle(9, cy - 7, 14, 14), ContentAlignment.MiddleCenter, TextFormatFlags.SingleLine);

        Gfx.Text(g, Text, Font, _hover ? Color.FromArgb(190, Accent) : Accent,
            new Rectangle(_textLeft, 0, Width - _textLeft - 6, Height),
            ContentAlignment.MiddleLeft, TextFormatFlags.SingleLine);
    }
}

/// <summary>右上角胶囊标签。</summary>
public class Badge : Control
{
    private readonly Color _fore;
    private readonly Color _back;

    public Badge(string text, Color fore, Color back)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Text = text;
        _fore = fore;
        _back = back;
        Font = Theme.F(8.5f, FontStyle.Bold);
        var w = TextRenderer.MeasureText(text, Font).Width + 24;
        Size = new Size(w, 26);
        BackColor = Theme.Bg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Gfx.RoundRect(r, 13))
        {
            using var fill = new SolidBrush(Color.FromArgb(28, _back));
            g.FillPath(fill, path);
            using var pen = new Pen(Color.FromArgb(70, _fore));
            g.DrawPath(pen, path);
        }
        Gfx.Text(g, Text, Font, _fore, r, ContentAlignment.MiddleCenter, TextFormatFlags.SingleLine);
    }
}