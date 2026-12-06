using System.Runtime.InteropServices;
using GitHubBoost.Core;

namespace GitHubBoost.UI;

/// <summary>深色「使用帮助」弹窗（无边框卡片式）。</summary>
public sealed class HelpDialog : Form
{
    private const string BackupNote =
        "备份位置：%LOCALAPPDATA%\\GitHubBoost\\backup（保留最近 10 份）。\r\n" +
        "命令行静默还原：GitHubBoost.exe --restore";

    private Point _dragFrom;
    private bool _dragging;

    public HelpDialog(bool elevated)
    {
        Text = "使用帮助";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.F(9.5f);
        DoubleBuffered = true;
        KeyPreview = true;
        ClientSize = new Size(604, 560);

        int y = 26;

        AddLabel("使用帮助", Theme.F(16f, FontStyle.Bold), Theme.Text, 28, y);
        AddLabel("三步上手 · 随时可还原 · 不改动你原有的 hosts 记录",
            Theme.F(9f), Theme.Muted, 29, y + 34);
        y += 66;

        y = Section("一、三步上手",
            "1. 双击 GitHubBoost.exe，UAC 弹窗点「是」（写 hosts 必须管理员权限）。\r\n" +
            "2. 点「一键加速」，等 5~15 秒，左上状态显示「已加速」即完成。\r\n" +
            "3. 点「打开 GitHub」验证，或直接刷新浏览器。", y);

        y = Section("二、三个按钮",
            "一键加速（或按 F5）：取数据 → 测速 → 择优 → 写 hosts → 刷新 DNS → 验证。\r\n" +
            "还原 hosts：删掉本工具写入的区块，连同历史遗留的 GitHub 旧记录一起清理，其余原样保留。\r\n" +
            "打开 GitHub：用默认浏览器打开 github.com。", y);

        y = Section("三、表格怎么看",
            "延迟 = TCP 连接 + TLS 握手两段实测耗时相加，越小越快（绿 <300ms，橙 <800ms）。\r\n" +
            "点左上「当前延迟」卡片可以随时重新测速。\r\n" +
            "「TLS 被阻断」：该域名在当前网络被链路层拦截，换任何 IP 都没用，hosts 解决不了，" +
            "常见于 raw.githubusercontent.com、gist.github.com。", y);

        y = Section("四、安全与还原",
            "只在自己那段 BEGIN / END 标记之间增删，原有内容一个字节都不动；每次写入前自动备份。\r\n" +
            BackupNote, y);

        y = Section("五、项目主页",
            "源码、更新记录、问题反馈都在仓库里，两边内容一致，国内访问 Gitee 更快。\r\n" +
            "工具完全免费、没有任何收费功能；如果它帮你省了时间，欢迎在仓库点个 Star。", y);

        var ghLink = new Chip("GitHub 项目", true) { Glyph = BrandIcons.GitHub, Location = new Point(28, y) };
        ghLink.Click += (_, _) => ProjectLinks.TryOpen(ProjectLinks.GitHub, out _);
        Controls.Add(ghLink);

        var geLink = new Chip("Gitee 项目", true) { Glyph = BrandIcons.Gitee, Location = new Point(28 + ghLink.Width + 10, y) };
        geLink.Click += (_, _) => ProjectLinks.TryOpen(ProjectLinks.Gitee, out _);
        Controls.Add(geLink);

        y += 40;
        ClientSize = new Size(604, y + 62);

        var close = new RoundButton
        {
            Text = "知道了",
            Primary = true,
            TextColor = Color.White,
            Size = new Size(112, 38),
            Font = Theme.F(9.5f, FontStyle.Bold)
        };
        close.Location = new Point(ClientSize.Width - 28 - close.Width, y + 6);
        close.Click += (_, _) => Close();
        Controls.Add(close);

        var dismiss = new RoundButton
        {
            Text = "×",
            Size = new Size(32, 32),
            Radius = 8,
            StrokeColor = Color.FromArgb(0, 0, 0, 0),
            NormalFill = Theme.Bg,
            HoverFill = Color.FromArgb(45, 52, 60),
            TextColor = Theme.Muted,
            Font = Theme.F(13f)
        };
        dismiss.Location = new Point(ClientSize.Width - 28 - 30, 18);
        dismiss.Click += (_, _) => Close();
        Controls.Add(dismiss);

        if (!elevated)
        {
            var warn = new Label
            {
                Text = "当前非管理员运行，无法写入 hosts",
                Font = Theme.F(8.5f),
                ForeColor = Theme.Red,
                Location = new Point(28, y + 17),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            Controls.Add(warn);
        }

        foreach (Control c in Controls)
        {
            c.MouseDown += DragBegin;
            c.MouseMove += DragMove;
            c.MouseUp += (_, _) => _dragging = false;
        }
        MouseDown += DragBegin;
        MouseMove += DragMove;
        MouseUp += (_, _) => _dragging = false;

        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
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

    private void AddLabel(string text, Font font, Color color, int x, int y)
    {
        Controls.Add(new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            Location = new Point(x, y),
            AutoSize = true,
            BackColor = Color.Transparent
        });
    }

    private int Section(string heading, string body, int y)
    {
        y += 14;

        var h = new Label
        {
            Text = heading,
            Font = Theme.F(10.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(28, y),
            AutoSize = true,
            BackColor = Color.Transparent
        };
        Controls.Add(h);
        y += h.PreferredHeight + 8;

        var b = new Label
        {
            Text = body,
            Font = Theme.F(9f),
            ForeColor = Theme.Muted,
            Location = new Point(28, y),
            MaximumSize = new Size(548, 0),
            AutoSize = true,
            BackColor = Color.Transparent
        };
        Controls.Add(b);
        y += b.PreferredHeight + 6;

        Controls.Add(new Panel
        {
            BackColor = Color.FromArgb(26, 32, 39),
            Location = new Point(28, y + 6),
            Size = new Size(548, 1)
        });

        return y + 14;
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
}