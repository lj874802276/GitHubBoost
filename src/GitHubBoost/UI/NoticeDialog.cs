using System.Drawing.Drawing2D;

namespace GitHubBoost.UI;

public enum NoticeKind { Info, Warning, Error }

/// <summary>统一风格的提示/确认对话框，替代系统 MessageBox。</summary>
public sealed class NoticeDialog : Form
{
    private const int W = 440;
    private const int IconBox = 30;
    private const int TextLeft = 74;
    private const int PadRight = 26;

    private Point _dragFrom;
    private bool _dragging;

    private NoticeDialog(string title, string message, NoticeKind kind,
        bool confirm, string okText, string cancelText)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.F(9.5f);
        DoubleBuffered = true;
        KeyPreview = true;
        ClientSize = new Size(W, 200);

        var accent = kind switch
        {
            NoticeKind.Error => Theme.Bad,
            NoticeKind.Warning => Theme.Warn,
            _ => Color.FromArgb(118, 148, 186)
        };
        var glyph = kind switch
        {
            NoticeKind.Error => "!",
            NoticeKind.Warning => "!",
            _ => "i"
        };

        Controls.Add(new IconBadge(accent, glyph)
        {
            Location = new Point(26, 26),
            Size = new Size(IconBox, IconBox)
        });

        int textWidth = W - TextLeft - PadRight;

        var lblTitle = new Label
        {
            Text = title,
            Font = Theme.F(11.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(TextLeft, 27),
            AutoSize = true,
            BackColor = Color.Transparent
        };
        Controls.Add(lblTitle);

        var lblMsg = new Label
        {
            Text = message,
            Font = Theme.F(9f),
            ForeColor = Theme.Muted,
            Location = new Point(TextLeft, 27 + lblTitle.PreferredHeight + 10),
            MaximumSize = new Size(textWidth, 0),
            AutoSize = true,
            BackColor = Color.Transparent
        };
        Controls.Add(lblMsg);

        int y = lblMsg.Bottom + 26;

        var primary = new RoundButton
        {
            Text = okText,
            Primary = true,
            TextColor = Color.White,
            Size = new Size(Math.Max(96, TextRenderer.MeasureText(okText, Theme.F(9.5f, FontStyle.Bold)).Width + 36), 36),
            Font = Theme.F(9.5f, FontStyle.Bold)
        };
        primary.Location = new Point(W - PadRight - primary.Width, y);
        primary.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
        Controls.Add(primary);

        if (confirm)
        {
            var cancel = new RoundButton
            {
                Text = cancelText,
                Size = new Size(Math.Max(96, TextRenderer.MeasureText(cancelText, Theme.F(9.5f)).Width + 36), 36),
                Font = Theme.F(9.5f)
            };
            cancel.Location = new Point(primary.Left - 10 - cancel.Width, y);
            cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);
        }

        ClientSize = new Size(W, y + 36 + 24);

        foreach (Control c in Controls)
        {
            c.MouseDown += DragBegin;
            c.MouseMove += DragMove;
            c.MouseUp += (_, _) => _dragging = false;
        }
        MouseDown += DragBegin;
        MouseMove += DragMove;
        MouseUp += (_, _) => _dragging = false;

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        };
    }

    private void DragBegin(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        _dragFrom = Cursor.Position;
    }

    private void DragMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        var now = Cursor.Position;
        Location = new Point(Location.X + now.X - _dragFrom.X, Location.Y + now.Y - _dragFrom.Y);
        _dragFrom = now;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return cp;
        }
    }

    public static void Show(IWin32Window owner, string title, string message,
        NoticeKind kind = NoticeKind.Info)
    {
        using var dlg = new NoticeDialog(title, message, kind, false, "知道了", "取消");
        if (owner != null) dlg.ShowDialog(owner);
        else dlg.ShowDialog();
    }

    public static bool Confirm(IWin32Window owner, string title, string message,
        string okText = "确定", string cancelText = "取消", NoticeKind kind = NoticeKind.Info)
    {
        using var dlg = new NoticeDialog(title, message, kind, true, okText, cancelText);
        var r = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
        return r == DialogResult.OK;
    }

    /// <summary>左侧圆形提示图标。</summary>
    private sealed class IconBadge : Control
    {
        private readonly Color _color;
        private readonly string _glyph;

        public IconBadge(Color color, string glyph)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _color = color;
            _glyph = glyph;
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Theme.Bg);

            using (var fill = new SolidBrush(Color.FromArgb(30, _color)))
                g.FillEllipse(fill, 0, 0, Width - 1, Height - 1);
            using (var pen = new Pen(Color.FromArgb(150, _color), 1.2f))
                g.DrawEllipse(pen, 0.5f, 0.5f, Width - 2, Height - 2);

            Gfx.Text(g, _glyph, Theme.F(11f, FontStyle.Bold), _color,
                new Rectangle(0, 0, Width, Height), ContentAlignment.MiddleCenter,
                TextFormatFlags.SingleLine);
        }
    }
}