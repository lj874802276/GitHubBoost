using System.Diagnostics;
using System.Security.Principal;
using System.Text;

namespace GitHubBoost.Core;

/// <summary>写入结果：本次写入条数 / 顺带清理掉的失效旧记录条数。</summary>
public readonly record struct ApplyResult(int Written, int Cleaned);

/// <summary>还原结果：是否移除了加速区块 / 清理掉的旧记录条数。</summary>
public readonly record struct RestoreResult(bool RemovedBlock, int Cleaned)
{
    public bool Changed => RemovedBlock || Cleaned > 0;
}

/// <summary>
/// hosts 文件的安全读写。
/// 原则：加速前先清掉所有 GitHub 相关旧记录，保证 hosts 里只有本次写入的这一份。
/// </summary>
public static class HostsFile
{
    private const string Tag = "GitHubBoost";
    private const string BeginMark = "# ==== GitHubBoost BEGIN (auto generated, do not edit) ====";
    private const string EndMark = "# ==== GitHubBoost END ====";

    /// <summary>这些后缀的域名归本工具管，旧记录一律清理（含手工粘贴、别的工具留下的）。</summary>
    private static readonly string[] OwnedSuffixes =
    {
        "github.com",
        "githubusercontent.com",
        "githubassets.com",
        "github.io",
        "githubstatus.com",
        "github.blog",
        "github.community",
        "github.dev",
        "ghcr.io",
        "vscode.dev",
    };

    public static string FilePath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");

    public static string BackupDir { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GitHubBoost", "backup");

    public static bool IsElevated
    {
        get
        {
            try
            {
                using var id = WindowsIdentity.GetCurrent();
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }

    public static bool IsWritable
    {
        get
        {
            try
            {
                using var fs = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
                return true;
            }
            catch { return false; }
        }
    }

    /// <summary>Latin1 做字节级无损映射，保证原有中文/ANSI 注释不被改写。</summary>
    private static string ReadRaw()
    {
        var bytes = File.ReadAllBytes(FilePath);
        // UTF-16 的 hosts 极罕见，做一个保护性判断
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        return Encoding.Latin1.GetString(bytes);
    }

    private static void WriteRaw(string text) =>
        File.WriteAllBytes(FilePath, Encoding.Latin1.GetBytes(text));

    public static bool IsApplied()
    {
        try { return ReadRaw().Contains(BeginMark, StringComparison.Ordinal); }
        catch { return false; }
    }

    /// <summary>域名是否属于 GitHub 相关（含子域）。</summary>
    private static bool IsOwnedHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        foreach (var suffix in OwnedSuffixes)
        {
            if (host.Equals(suffix, StringComparison.OrdinalIgnoreCase)) return true;
            if (host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    /// <summary>一行有效映射且指向 GitHub 域名 → 归本工具清理。</summary>
    private static bool IsOwnedLine(string line)
    {
        var t = line.Trim();
        if (t.Length == 0 || t[0] == '#') return false;

        var parts = t.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return false;
        if (!Util.LooksLikeIp(parts[0])) return false;

        // hosts 一行可以写多个域名，任一命中即整行清理
        for (int i = 1; i < parts.Length; i++)
        {
            var h = parts[i];
            if (h.StartsWith('#')) break;          // 行尾注释，后面不再是域名
            var bare = h.TrimEnd('.');
            if (IsOwnedHost(bare)) return true;
        }
        return false;
    }

    /// <summary>删除所有未被注释的 GitHub 旧记录，返回清理条数。</summary>
    private static (string text, int cleaned) StripOwnedLines(string text)
    {
        var lines = text.Split('\n');
        var kept = new List<string>(lines.Length);
        int cleaned = 0;

        foreach (var line in lines)
        {
            var cr = line.EndsWith('\r');
            var body = cr ? line[..^1] : line;

            if (IsOwnedLine(body)) { cleaned++; continue; }

            kept.Add(body);
            if (cr) kept[^1] = body + "\r";
        }

        return (string.Join('\n', kept), cleaned);
    }

    /// <summary>hosts 里是否存在 GitHub 旧记录（不含本工具区块，也不含已注释行）。</summary>
    public static bool HasOwnedLines()
    {
        try
        {
            var text = StripBlock(ReadRaw());
            var (_, cleaned) = StripOwnedLines(text);
            return cleaned > 0;
        }
        catch { return false; }
    }

    /// <summary>读取当前已写入的条目数。</summary>
    public static int AppliedCount()
    {
        try
        {
            var text = ReadRaw();
            int i = text.IndexOf(BeginMark, StringComparison.Ordinal);
            int j = text.IndexOf(EndMark, StringComparison.Ordinal);
            if (i < 0 || j <= i) return 0;
            var block = text.Substring(i, j - i);
            return block.Split('\n').Count(l =>
            {
                var t = l.Trim();
                return t.Length > 0 && !t.StartsWith('#');
            });
        }
        catch { return 0; }
    }

    /// <summary>读出区块内已写入的条目，供界面在重启后回显。</summary>
    public static List<KeyValuePair<string, string>> ReadBlockEntries()
    {
        var list = new List<KeyValuePair<string, string>>();
        try
        {
            var text = ReadRaw();
            int i = text.IndexOf(BeginMark, StringComparison.Ordinal);
            int j = text.IndexOf(EndMark, StringComparison.Ordinal);
            if (i < 0 || j <= i) return list;

            foreach (var raw in text.Substring(i, j - i).Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2 || !Util.LooksLikeIp(parts[0])) continue;
                list.Add(new KeyValuePair<string, string>(parts[0], parts[1]));
            }
        }
        catch { }
        return list;
    }
    /// <summary>当前生效的 GitHub 旧记录条数（不含本工具区块）。</summary>
    public static int OwnedLineCount()
    {
        try
        {
            var (_, cleaned) = StripOwnedLines(StripBlock(ReadRaw()));
            return cleaned;
        }
        catch { return 0; }
    }

    private static string StripBlock(string text)
    {
        int i = text.IndexOf(BeginMark, StringComparison.Ordinal);
        while (i >= 0)
        {
            int j = text.IndexOf(EndMark, StringComparison.Ordinal);
            if (j < 0) { text = text.Substring(0, i); break; }
            j += EndMark.Length;
            if (j < text.Length && text[j] == '\r') j++;
            if (j < text.Length && text[j] == '\n') j++;
            text = text.Remove(i, j - i);
            i = text.IndexOf(BeginMark, StringComparison.Ordinal);
        }
        return text;
    }

    private static string NormalizeNewlines(string s) =>
        s.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");

    /// <summary>
    /// 写入加速区块。写入前会先删除 hosts 中所有 GitHub 相关旧记录，
    /// 保证文件里只保留本次这份最新数据。
    /// </summary>
    public static ApplyResult Apply(IReadOnlyList<KeyValuePair<string, string>> entries)
    {
        if (!IsElevated) throw new UnauthorizedAccessException("需要管理员权限才能修改 hosts。");
        if (!IsWritable) throw new UnauthorizedAccessException("hosts 文件被占用或无权写入，请检查杀毒软件锁定。");

        var original = ReadRaw();
        Backup(original);

        // 1) 去掉上一次写的区块  2) 去掉其它来源的 GitHub 旧记录
        var rest = NormalizeNewlines(StripBlock(original));
        var (cleanedText, cleaned) = StripOwnedLines(rest);

        var body = new StringBuilder();
        body.Append(cleanedText.TrimEnd());
        if (body.Length > 0) body.Append("\r\n");
        body.Append("\r\n");
        body.Append(BeginMark).Append("\r\n");
        body.Append("# Updated: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("\r\n");
        body.Append("# Source : https://github.com/521xueweihan/GitHub520").Append("\r\n");
        // hosts 用 Latin1 写入，注释必须是纯 ASCII，否则中文会变成问号
        body.Append("# Note   : rebuilt on every run; stale GitHub entries are removed").Append("\r\n");

        int count = 0;
        foreach (var kv in entries)
        {
            var ip = kv.Key?.Trim();
            var host = kv.Value?.Trim();
            if (!Util.LooksLikeIp(ip) || string.IsNullOrWhiteSpace(host)) continue;
            body.Append(ip).Append('\t').Append(host).Append("\r\n");
            count++;
        }

        body.Append(EndMark).Append("\r\n");
        WriteRaw(body.ToString());

        // 回读校验：区块在，且区块外不再有 GitHub 旧记录
        var check = ReadRaw();
        if (!check.Contains(BeginMark, StringComparison.Ordinal))
            throw new IOException("hosts 写入校验失败。");

        var (_, leftover) = StripOwnedLines(StripBlock(check));
        if (leftover > 0)
            throw new IOException($"hosts 清理不彻底，仍有 {leftover} 条 GitHub 旧记录未被移除。");

        return new ApplyResult(count, cleaned);
    }

    /// <summary>
    /// 移除本工具写入的区块，同时清掉其它来源的 GitHub 旧记录，
    /// 让 hosts 回到系统默认解析状态（旧记录已随备份保留）。
    /// </summary>
    public static RestoreResult Restore()
    {
        if (!IsElevated) throw new UnauthorizedAccessException("需要管理员权限才能修改 hosts。");

        var original = ReadRaw();
        bool hasBlock = original.Contains(BeginMark, StringComparison.Ordinal);

        var rest = NormalizeNewlines(StripBlock(original));
        var (cleanedText, cleaned) = StripOwnedLines(rest);

        if (!hasBlock && cleaned == 0) return new RestoreResult(false, 0);

        Backup(original);
        WriteRaw(cleanedText.TrimEnd() + "\r\n");
        return new RestoreResult(hasBlock, cleaned);
    }

    private static void Backup(string content)
    {
        try
        {
            Directory.CreateDirectory(BackupDir);
            var file = Path.Combine(BackupDir, $"hosts_{DateTime.Now:yyyyMMdd_HHmmss}.bak");
            File.WriteAllText(file, content, Encoding.UTF8);

            // 仅保留最近 10 份
            var olds = new DirectoryInfo(BackupDir).GetFiles("hosts_*.bak")
                .OrderByDescending(f => f.LastWriteTime).Skip(10).ToList();
            foreach (var f in olds) { try { f.Delete(); } catch { } }
        }
        catch { /* 备份失败不阻断主流程 */ }
    }

    public static void FlushDns()
    {
        try
        {
            var psi = new ProcessStartInfo("ipconfig.exe", "/flushdns")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(6000);
        }
        catch { }
    }
}