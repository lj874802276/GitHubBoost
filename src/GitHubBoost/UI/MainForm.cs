using System.Diagnostics;
using System.Runtime.InteropServices;
using GitHubBoost.Core;

namespace GitHubBoost.UI;

public sealed class MainForm : Form
{
    private readonly RoundPanel _card = new();
    private readonly Panel _header = new();
    private readonly StatusDot _dot = new();
    private readonly Label _stateLabel = new();
    private readonly Label _stateHint = new();
    private readonly Label _logLabel = new();
    private readonly DataGridView _grid = new();
    private readonly ProgressLine _progress = new();
    private readonly RoundButton _btnBoost = new();
    private readonly RoundButton _btnRestore = new();
    private readonly RoundButton _btnOpen = new();
    private readonly MetricTile _tileLatency = new("当前延迟");
    private readonly MetricTile _tileCount = new("生效域名");
    private readonly MetricTile _tileSource = new("数据来源");

    private readonly ToolTip _tips = new();
    private CancellationTokenSource _cts;
    private bool _busy;
    private int _appliedRecords;
    private bool _checking;
    private DateTime _lastCheck = DateTime.MinValue;

    public MainForm()
    {
        Text = "GitHub 直连加速";
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.F(9.5f);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(960, 700);
        MinimumSize = new Size(920, 640);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        KeyPreview = true;

        BuildHeader();
        BuildCard();
        BuildGrid();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(26, 20, 26, 14)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));   // header
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));  // card
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));   // buttons
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));   // gap
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // grid
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 4));    // progress
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));   // log

        _header.Dock = DockStyle.Fill;
        _header.Margin = new Padding(0);
        _card.Dock = DockStyle.Fill;
        _card.Margin = new Padding(0);
        _btnBoost.Text = "一键加速";
        _btnBoost.Primary = true;
        _btnBoost.TextColor = Color.White;
        _btnRestore.Text = "还原 hosts";
        _btnOpen.Text = "打开 GitHub";
        var btnBar = BuildButtonBar();

        _grid.Dock = DockStyle.Fill;
        _grid.Margin = new Padding(0, 8, 0, 6);
        _progress.Dock = DockStyle.Fill;
        _progress.Margin = new Padding(0);

        _logLabel.Dock = DockStyle.Fill;
        _logLabel.Text = "就绪";
        _logLabel.Font = Theme.F(9f);
        _logLabel.ForeColor = Theme.Muted;
        _logLabel.TextAlign = ContentAlignment.MiddleLeft;
        _logLabel.AutoEllipsis = true;
        _logLabel.BackColor = Theme.Bg;

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 268));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        footer.Controls.Add(_logLabel, 0, 0);
        footer.Controls.Add(BuildProjectLinks(), 1, 0);

        root.Controls.Add(_header, 0, 0);
        root.Controls.Add(_card, 0, 1);
        root.Controls.Add(btnBar, 0, 2);
        root.Controls.Add(_grid, 0, 4);
        root.Controls.Add(_progress, 0, 5);
        root.Controls.Add(footer, 0, 6);

        Controls.Add(root);

        _btnBoost.Click += async (_, _) => await BoostAsync();
        _btnRestore.Click += async (_, _) => await RestoreAsync();
        _btnOpen.Click += (_, _) => OpenGitHub();

        _tips.SetToolTip(_btnBoost, "重新测速并写入最快的可用 IP（快捷键 F5）");
        _tips.SetToolTip(_btnRestore, "移除本工具写入的 hosts 记录，恢复原始状态");
        _tips.SetToolTip(_btnOpen, "用默认浏览器打开 github.com");
        _tips.SetToolTip(_tileLatency, "点击可重新测量当前延迟");

        _tileLatency.Clickable = true;
        _tileLatency.Cursor = Cursors.Hand;
        _tileLatency.Click += async (_, _) => await RemeasureAsync();

        Activated += async (_, _) =>
        {
            if (_busy || _checking) return;
            if ((DateTime.Now - _lastCheck).TotalSeconds < 90) return;
            await RefreshLinkStatusAsync();
        };
        _card.Resize += (_, _) => LayoutTiles();
        FormClosing += (_, e) =>
        {
            if (_busy)
            {
                e.Cancel = !NoticeDialog.Confirm(this, "任务尚未完成",
                    "加速任务正在进行，现在退出会中止本次操作。\n已写入的记录不受影响，之后可以重新运行。",
                    "仍然退出", "继续等待", NoticeKind.Warning);
                if (e.Cancel) return;
            }
            try { _cts?.Cancel(); } catch { }
        };

        UpdateStateUi(HostsFile.IsApplied() ? AppState.Active : AppState.Idle);
        UpdateButtons();
    }

    private void BuildHeader()
    {
        var title = new Label
        {
            Text = "GitHub 直连加速",
            Font = Theme.F(19f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(0, 4),
            BackColor = Color.Transparent
        };
        var sub = new Label
        {
            Text = "智能 IP 选优 · 一键写入 hosts · 秒级生效",
            Font = Theme.F(9f),
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(2, 44),
            BackColor = Color.Transparent
        };

        var badges = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 225,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Bg,
            Padding = new Padding(0, 15, 0, 0)
        };

        var help = new Chip("使用帮助", true, "?") { Margin = new Padding(0, 0, 8, 0) };
        help.Click += (_, _) => ShowHelp();

        var ver = new Chip(AppVersion.Tag) { Margin = new Padding(0, 0, 8, 0) };

        badges.Controls.Add(ver);
        badges.Controls.Add(help);

        // 正常情况下不提示权限；只有确实以普通权限运行时才提醒
        if (!HostsFile.IsElevated)
            badges.Controls.Add(new Chip("未提权运行") { Margin = new Padding(0, 0, 8, 0) });

        _header.Controls.Add(badges);
        _header.Controls.Add(title);
        _header.Controls.Add(sub);
        _header.BackColor = Theme.Bg;
    }

    private void BuildCard()
    {
        _dot.Location = new Point(26, 42);
        _dot.Size = new Size(20, 20);

        _stateLabel.Text = "未加速";
        _stateLabel.Font = Theme.F(15f, FontStyle.Bold);
        _stateLabel.ForeColor = Theme.Text;
        _stateLabel.AutoSize = true;
        _stateLabel.Location = new Point(58, 30);
        _stateLabel.BackColor = Color.Transparent;

        _stateHint.Text = "正在测量当前延迟…";
        _stateHint.Font = Theme.F(9f);
        _stateHint.ForeColor = Theme.Muted;
        _stateHint.AutoSize = true;
        _stateHint.Location = new Point(59, 68);
        _stateHint.BackColor = Color.Transparent;

        _card.Radius = 14;
        _card.Controls.Add(_dot);
        _card.Controls.Add(_stateLabel);
        _card.Controls.Add(_stateHint);
        _card.Controls.Add(_tileLatency);
        _card.Controls.Add(_tileCount);
        _card.Controls.Add(_tileSource);
    }

    private FlowLayoutPanel BuildButtonBar()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Bg,
            Padding = new Padding(0, 10, 0, 0),
            Margin = new Padding(0)
        };

        foreach (var b in new[] { _btnBoost, _btnRestore, _btnOpen })
        {
            b.Size = new Size(152, 44);
            b.Margin = new Padding(0, 0, 12, 0);
            bar.Controls.Add(b);
        }

        return bar;
    }

    private void BuildGrid()
    {
        _grid.BackgroundColor = Theme.Bg;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.GridColor = Color.FromArgb(30, 36, 43);
        _grid.RowHeadersVisible = false;
        _grid.ColumnHeadersVisible = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AllowUserToResizeColumns = false;
        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.ColumnHeadersHeight = 34;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.RowTemplate.Height = 27;
        _grid.Font = Theme.F(9f);
        _grid.ScrollBars = ScrollBars.Vertical;

        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(18, 23, 30),
            ForeColor = Theme.Muted,
            SelectionBackColor = Color.FromArgb(18, 23, 30),
            SelectionForeColor = Theme.Muted,
            Font = Theme.F(8.5f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Bg,
            ForeColor = Theme.Text,
            SelectionBackColor = Color.FromArgb(24, 30, 38),
            SelectionForeColor = Theme.Text,
            Padding = new Padding(8, 0, 0, 0)
        };
        _grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(16, 21, 28)
        };

        _grid.Columns.Add(NewColumn("域名", 320, DataGridViewAutoSizeColumnMode.Fill, 45));
        _grid.Columns.Add(NewColumn("最优 IP", 150, DataGridViewAutoSizeColumnMode.None, 0));
        _grid.Columns.Add(NewColumn("延迟", 90, DataGridViewAutoSizeColumnMode.None, 0));
        _grid.Columns.Add(NewColumn("状态", 130, DataGridViewAutoSizeColumnMode.None, 0));

        _grid.HandleCreated += (_, _) => ApplyDarkScrollbar();
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc cb, IntPtr p);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    /// <summary>让表格及其滚动条跟随深色主题。</summary>
    private void ApplyDarkScrollbar()
    {
        try
        {
            SetWindowTheme(_grid.Handle, "DarkMode_Explorer", null);
            EnumChildWindows(_grid.Handle, (h, _) =>
            {
                SetWindowTheme(h, "DarkMode_Explorer", null);
                return true;
            }, IntPtr.Zero);
            _grid.Invalidate();
        }
        catch { }
    }

    private static DataGridViewTextBoxColumn NewColumn(string header, int width,
        DataGridViewAutoSizeColumnMode mode, float fillWeight)
    {
        var col = new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            Width = width,
            AutoSizeMode = mode,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            ReadOnly = true
        };
        if (mode == DataGridViewAutoSizeColumnMode.Fill) col.FillWeight = fillWeight;
        return col;
    }

    private void LayoutTiles()
    {
        const int w = 132, h = 76, gap = 10;
        int total = w * 3 + gap * 2;
        int x = Math.Max(300, _card.Width - 24 - total);
        int y = (_card.Height - h) / 2;

        _tileLatency.Location = new Point(x, y);
        _tileCount.Location = new Point(x + w + gap, y);
        _tileSource.Location = new Point(x + 2 * (w + gap), y);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayoutTiles();
        ApplyDarkScrollbar();
        _ = RefreshLinkStatusAsync();
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Windows 10/11 深色标题栏。</summary>
    private void ApplyDarkTitleBar()
    {
        try
        {
            int on = 1;
            // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Win10 20H1+)；19 = 旧版本
            if (DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)) != 0)
                DwmSetWindowAttribute(Handle, 19, ref on, sizeof(int));

            // 30 = DWMWA_CAPTION_COLOR，设置为与界面一致的深色
            int caption = ColorTranslator.ToWin32(Color.FromArgb(13, 17, 23));
            DwmSetWindowAttribute(Handle, 35 /* DWMWA_CAPTION_COLOR */, ref caption, sizeof(int));

            int border = ColorTranslator.ToWin32(Color.FromArgb(48, 54, 61));
            DwmSetWindowAttribute(Handle, 34 /* DWMWA_BORDER_COLOR */, ref border, sizeof(int));
        }
        catch { }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDarkTitleBar();
    }

    private enum AppState { Idle, Busy, Active, Error }

    private void UpdateStateUi(AppState state, string hint = null)
    {
        switch (state)
        {
            case AppState.Idle:
                _dot.DotColor = Theme.Dim;
                _stateLabel.Text = "未加速";
                _stateLabel.ForeColor = Theme.Text;
                break;
            case AppState.Busy:
                _dot.DotColor = Theme.Warn;
                _stateLabel.Text = "处理中…";
                _stateLabel.ForeColor = Theme.Text;
                break;
            case AppState.Active:
                _dot.DotColor = Theme.Ok;
                _stateLabel.Text = "已加速";
                _stateLabel.ForeColor = Theme.Ok;
                break;
            case AppState.Error:
                _dot.DotColor = Theme.Bad;
                _stateLabel.Text = "连接异常";
                _stateLabel.ForeColor = Theme.Bad;
                break;
        }

        if (hint != null) _stateHint.Text = hint;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateButtons();

        if (busy)
        {
            _progress.Start();
            UpdateStateUi(AppState.Busy, "正在测速并挑选最快线路，请稍候…");
        }
        else
        {
            _progress.Stop();
        }
        Cursor = busy ? Cursors.AppStarting : Cursors.Default;
    }

    private void SetLog(string text)
    {
        _logLabel.Text = text;
    }

    private void UpdateButtons()
    {
        _btnBoost.Enabled = !_busy;
        _btnRestore.Enabled = !_busy && (HostsFile.IsApplied() || HostsFile.HasOwnedLines());
        _btnOpen.Enabled = !_busy;
    }

    private async Task BoostAsync()
    {
        if (_busy) return;

        if (!HostsFile.IsElevated)
        {
            NoticeDialog.Show(this, "需要管理员权限",
                "写入 hosts 需要管理员权限。\n请关闭本窗口，右键 GitHubBoost.exe 选择「以管理员身份运行」后重试。",
                NoticeKind.Warning);
            return;
        }
        if (!HostsFile.IsWritable)
        {
            NoticeDialog.Show(this, "无法访问 hosts 文件",
                "hosts 文件当前被占用或没有写入权限，常见原因是杀毒软件的实时防护正在锁定该文件。\n临时关闭防护后重试即可。",
                NoticeKind.Warning);
            return;
        }

        SetBusy(true);
        _grid.Rows.Clear();
        _cts = new CancellationTokenSource();

        try
        {
            var log = new Progress<string>(SetLog);
            var prog = new Progress<double>(p => _progress.Value = p);

            var outcome = await Accelerator.RunAsync(log, prog, _cts.Token);

            FillGrid(outcome);
            _appliedRecords = outcome.AppliedCount;

            _tileLatency.SetValue(
                outcome.GithubReachable ? outcome.GithubLatencyMs + " ms" : "—",
                outcome.GithubReachable ? Theme.Ok : Theme.Bad);
            _tileCount.SetValue(outcome.AppliedCount + " 条", Theme.Text);
            _tileSource.SetValue(outcome.SourceLabel, Theme.Text);

            if (outcome.GithubReachable)
            {
                UpdateStateUi(AppState.Active,
                    $"已生效 {outcome.AppliedCount} 条 · 当前延迟 {outcome.GithubLatencyMs} ms · {DateTime.Now:HH:mm} 完成");
                var cleared = outcome.CleanedCount > 0 ? $"，并清理 {outcome.CleanedCount} 条旧记录" : "";
                SetLog($"加速完成 · 已写入 {outcome.AppliedCount} 条记录{cleared}，用时 {outcome.ElapsedMs / 1000.0:0.0} 秒，GitHub 可正常访问");
            }
            else
            {
                UpdateStateUi(AppState.Error,
                    $"已写入 {outcome.AppliedCount} 条，但当前仍无法访问 GitHub");
                SetLog("hosts 已更新，但 GitHub 仍不可达 · 可稍后重试，或检查当前网络是否限制访问");
            }
        }
        catch (OperationCanceledException)
        {
            SetLog("已取消本次操作");
            UpdateStateUi(HostsFile.IsApplied() ? AppState.Active : AppState.Idle);
        }
        catch (Exception ex)
        {
            UpdateStateUi(AppState.Error, ex.Message);
            SetLog("操作失败 · " + ex.Message);
        }
        finally
        {
            SetBusy(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void FillGrid(AccelOutcome outcome)
    {
        _grid.SuspendLayout();
        _grid.Rows.Clear();

        foreach (var c in outcome.Choices.OrderByDescending(x => x.Best != null))
        {
            var best = c.Best;
            var idx = _grid.Rows.Add(
                c.Host,
                best?.Ip ?? "—",
                best != null ? best.TotalMs + " ms" : "—",
                best != null ? "可用" : (string.IsNullOrEmpty(c.FailNote) ? "不可用" : c.FailNote));

            var row = _grid.Rows[idx];
            row.Cells[0].Style.ForeColor = Theme.Text;

            if (best != null)
            {
                row.Cells[1].Style.ForeColor = Theme.Text;
                row.Cells[2].Style.ForeColor = best.TotalMs < 300 ? Theme.Ok
                                                : best.TotalMs < 800 ? Theme.Warn
                                                : Color.FromArgb(200, 132, 84);
                row.Cells[3].Style.ForeColor = Theme.Ok;
            }
            else
            {
                row.Cells[0].Style.ForeColor = Theme.Dim;
                row.Cells[1].Style.ForeColor = Theme.Dim;
                row.Cells[3].Style.ForeColor = Theme.Bad;
            }
        }

        _grid.ResumeLayout();
        ApplyDarkScrollbar();
    }

    private async Task RestoreAsync()
    {
        if (_busy) return;
        if (!HostsFile.IsApplied() && !HostsFile.HasOwnedLines())
        {
            NoticeDialog.Show(this, "无需还原",
                "当前 hosts 中没有本工具写入的记录，系统状态未被改动。",
                NoticeKind.Info);
            return;
        }
        if (!HostsFile.IsElevated)
        {
            NoticeDialog.Show(this, "需要管理员权限",
                "还原 hosts 需要管理员权限。\n请右键 GitHubBoost.exe 选择「以管理员身份运行」后重试。",
                NoticeKind.Warning);
            return;
        }

        try
        {
            var res = Accelerator.Restore();
            _grid.Rows.Clear();
            _appliedRecords = 0;
            _tileLatency.SetValue("—");
            _tileCount.SetValue("0 条", Theme.Muted);
            UpdateStateUi(AppState.Idle, "已移除加速记录，hosts 已恢复原始状态");
            string msg;
            if (res.RemovedBlock && res.Cleaned > 0) msg = $"还原完成 · 已移除加速记录，并清理 {res.Cleaned} 条失效旧记录";
            else if (res.RemovedBlock) msg = "还原完成 · hosts 已恢复，原有记录未被改动";
            else msg = $"还原完成 · 已清理 {res.Cleaned} 条失效的旧记录";
            SetLog(msg);

            await RefreshLinkStatusAsync();
        }
        catch (Exception ex)
        {
            NoticeDialog.Show(this, "还原失败",
                ex.Message + "\n\nhosts 可能未改变。若多次失败，可在 \r\n%LOCALAPPDATA%\\GitHubBoost\\backup 中找到历史备份手动恢复。",
                NoticeKind.Error);
        }
    }

    private async Task RefreshLinkStatusAsync()
    {
        if (_checking) return;
        _checking = true;
        try
        {
            var (ok, ms, msg) = await Accelerator.VerifyAsync(CancellationToken.None);

            if (HostsFile.IsApplied())
            {
                _appliedRecords = HostsFile.AppliedCount();
                _tileCount.SetValue(_appliedRecords + " 条", Theme.Text);
                _tileLatency.SetValue(ok ? ms + " ms" : "—", ok ? Theme.Ok : Theme.Bad);
                _tileSource.SetValue("已写入", Theme.Text);
                if (_grid.Rows.Count == 0) FillGridFromHosts();
                UpdateStateUi(ok ? AppState.Active : AppState.Error,
                    ok ? $"已生效 {_appliedRecords} 条 · github.com {ms} ms · {DateTime.Now:HH:mm} 实测"
                       : "hosts 已写入，但当前仍不通，可尝试重新加速");
                SetLog(ok ? $"加速中 · {_appliedRecords} 条记录生效，当前延迟 {ms} ms"
                          : "hosts 已写入，但 GitHub 当前不可达 · 可点「一键加速」重新测速");
            }
            else
            {
                _tileLatency.SetValue(ok ? ms + " ms" : "—", ok ? Theme.Muted : Theme.Bad);
                _tileCount.SetValue("0 条", Theme.Muted);
                _tileSource.SetValue("—", Theme.Muted);
                UpdateStateUi(AppState.Idle, ok
                    ? $"当前可直连 · {DateTime.Now:HH:mm} 实测，点「当前延迟」可重测"
                    : "点击「一键加速」，自动挑选最快的可用 IP 并写入 hosts");
                SetLog(ok ? $"未加速 · GitHub 可直连，当前延迟 {ms} ms" : $"GitHub 不可达 · {msg}");
            }
        }
        catch { /* 静默 */ }
        finally
        {
            _checking = false;
            _lastCheck = DateTime.Now;
        }
    }

    /// <summary>重启后若 hosts 已有记录，把区块内容回显到表格，避免“32 条但表格空白”。</summary>
    private void FillGridFromHosts()
    {
        var entries = HostsFile.ReadBlockEntries();
        if (entries.Count == 0) return;

        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var kv in entries.OrderBy(e => e.Value, StringComparer.OrdinalIgnoreCase))
        {
            var idx = _grid.Rows.Add(kv.Value, kv.Key, "—", "已写入");
            var row = _grid.Rows[idx];
            row.Cells[0].Style.ForeColor = Theme.Text;
            row.Cells[1].Style.ForeColor = Theme.Text;
            row.Cells[2].Style.ForeColor = Theme.Dim;
            row.Cells[3].Style.ForeColor = Theme.Muted;
        }
        _grid.ResumeLayout();
        ApplyDarkScrollbar();
    }

    private async Task RemeasureAsync()
    {
        if (_busy || _checking) return;
        _tileLatency.SetValue("测速中…", Theme.Muted);
        SetLog("正在重新测量 GitHub 延迟…");
        await RefreshLinkStatusAsync();
    }

    /// <summary>底部右侧的项目入口：GitHub / Gitee 两个一键跳转。</summary>
    private FlowLayoutPanel BuildProjectLinks()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0, 4, 0, 0)
        };

        var gitee = new Chip("", true) { Glyph = BrandIcons.Gitee, Margin = new Padding(8, 0, 0, 0) };
        gitee.Click += (_, _) => OpenProject(ProjectLinks.Gitee, "Gitee");
        _tips.SetToolTip(gitee, "国内镜像仓库：" + ProjectLinks.Gitee);

        var github = new Chip("", true) { Glyph = BrandIcons.GitHub, Margin = new Padding(8, 0, 0, 0) };
        github.Click += (_, _) => OpenProject(ProjectLinks.GitHub, "GitHub");
        _tips.SetToolTip(github, "源码与更新记录：" + ProjectLinks.GitHub);

        var hint = new Label
        {
            Text = "免费开源 · 欢迎 Star",
            Font = Theme.F(8.5f),
            ForeColor = Theme.Dim,
            BackColor = Theme.Bg,
            AutoSize = true,
            Margin = new Padding(0, 2, 10, 0)
        };

        bar.Controls.Add(gitee);
        bar.Controls.Add(github);
        bar.Controls.Add(hint);
        return bar;
    }

    private void OpenProject(string url, string name)
    {
        if (ProjectLinks.TryOpen(url, out var err)) SetLog("已在浏览器打开" + name + "项目页");
        else SetLog("无法打开" + name + "项目页 · " + err);
    }
    private void ShowHelp()
    {
        using var dlg = new HelpDialog(HostsFile.IsElevated);
        dlg.ShowDialog(this);
    }

    private void OpenGitHub()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetLog("无法打开浏览器 · " + ex.Message);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5 && !_busy) { _ = BoostAsync(); e.Handled = true; }
        base.OnKeyDown(e);
    }
}