using System.Drawing.Drawing2D;

namespace GitHubBoost.UI;

/// <summary>朴素状态标签：统一高度、低饱和灰阶，仅可选前缀图标。</summary>
public class Chip : Control
{
    private bool _hover;
    private int _textLeft = 12;

    /// <summary>前缀符号，例如 "?" 或 "·"。</summary>
    public string Lead { get; set; } = string.Empty;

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

    private void Recalc()
    {
        int lead = string.IsNullOrEmpty(Lead) ? 0 : TextRenderer.MeasureText(Lead, Font).Width + 6;
        _textLeft = 11 + lead;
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

        if (!string.IsNullOrEmpty(Lead))
            Gfx.Text(g, Lead, Font, Theme.Dim,
                new Rectangle(11, 0, Width - 22, Height),
                ContentAlignment.MiddleLeft, TextFormatFlags.SingleLine);

        Gfx.Text(g, Text, Font, _hover && Clickable ? Theme.Text : Theme.Muted,
            new Rectangle(_textLeft, 0, Width - _textLeft - 8, Height),
            ContentAlignment.MiddleLeft, TextFormatFlags.SingleLine);
    }
}