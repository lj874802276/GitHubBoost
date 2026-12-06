using System.Drawing.Drawing2D;

namespace GitHubBoost.UI;

/// <summary>朴素状态标签：统一高度、低饱和灰阶，可带前缀符号或品牌图标。</summary>
public class Chip : Control
{
    private bool _hover;
    private int _textLeft = 12;
    private Image _glyph;

    /// <summary>前缀符号，例如 "?" 或 "·"。</summary>
    public string Lead { get; set; } = string.Empty;

    /// <summary>前缀图标（品牌图标位图）。文字为空时按纯图标按钮显示。</summary>
    public Image Glyph
    {
        get => _glyph;
        set { _glyph = value; Recalc(); Invalidate(); }
    }

    /// <summary>是否可点击（仅影响鼠标指针与悬停反馈）。</summary>
    public bool Clickable { get; set; }

    public Chip(string text, bool clickable = false, string lead = "")
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        Text = text;
        Lead = lead;
        Clickable = clickable;
        Font = Theme.F(8.5f);
        BackColor = Theme.Bg;
        if (clickable) Cursor = Cursors.Hand;
        Recalc();
    }

    private bool IconOnly => _glyph != null && string.IsNullOrEmpty(Text);

    private void Recalc()
    {
        if (IconOnly)
        {
            _textLeft = 0;
            Size = new Size(34, 24);
            return;
        }

        int lead = string.IsNullOrEmpty(Lead) ? 0 : TextRenderer.MeasureText(Lead, Font).Width + 6;
        int glyph = _glyph != null ? 21 : 0;
        _textLeft = 11 + lead + glyph;
        int w = _textLeft + TextRenderer.MeasureText(Text, Font).Width + 11;
        Size = new Size(w, 24);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Gfx.RoundRect(r, 12))
        {
            using var fill = new SolidBrush(_hover && Clickable
                ? Color.FromArgb(28, 34, 41)
                : Color.FromArgb(22, 27, 34));
            g.FillPath(fill, path);
            using var pen = new Pen(_hover && Clickable
                ? Color.FromArgb(70, 78, 88)
                : Color.FromArgb(40, 46, 54));
            g.DrawPath(pen, path);
        }

        int x = 9;
        if (_glyph != null)
        {
            int side = IconOnly ? 18 : 15;
            int gx = IconOnly ? (Width - side) / 2 : x;
            int gy = (Height - side) / 2;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(_glyph, new Rectangle(gx, gy, side, side));
            if (!IconOnly) x += 21;
        }

        if (!string.IsNullOrEmpty(Lead))
            Gfx.Text(g, Lead, Font, Theme.Dim,
                new Rectangle(x, 0, Width - 22, Height),
                ContentAlignment.MiddleLeft, TextFormatFlags.SingleLine);

        if (!IconOnly)
            Gfx.Text(g, Text, Font, _hover && Clickable ? Theme.Text : Theme.Muted,
                new Rectangle(_textLeft, 0, Width - _textLeft - 8, Height),
                ContentAlignment.MiddleLeft, TextFormatFlags.SingleLine);
    }
}