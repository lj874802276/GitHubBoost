using System.Diagnostics;
using System.Security.Principal;
using System.Text;

namespace GitHubBoost.Core;

/// <summary>
/// hosts 文件的安全读写：只操作自己写入的区块，其余内容按原字节保留。
/// </summary>
public static class HostsFile
{
    private const string Tag = "GitHubBoost";
    private const string BeginMark = "# ==== GitHubBoost BEGIN (auto generated, do not edit) ====";
    private const string EndMark = "# ==== GitHubBoost END ====";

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

    /// <summary>写入加速区块。返回实际写入条数。</summary>
    public static int Apply(IReadOnlyList<KeyValuePair<string, string>> entries)
    {
        if (!IsElevated) throw new UnauthorizedAccessException("需要管理员权限才能修改 hosts。");
        if (!IsWritable) throw new UnauthorizedAccessException("hosts 文件被占用或无权写入，请检查杀毒软件锁定。");

        var original = ReadRaw();
        Backup(original);

        var body = new StringBuilder();
        body.Append(NormalizeNewlines(StripBlock(original)).TrimEnd());
        if (body.Length > 0) body.Append("\r\n");
        body.Append("\r\n");
        body.Append(BeginMark).Append("\r\n");
        body.Append("# Updated: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("\r\n");
        body.Append("# Source : https://github.com/521xueweihan/GitHub520").Append("\r\n");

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

        // 回读校验
        var check = ReadRaw();
        if (!check.Contains(BeginMark, StringComparison.Ordinal))
            throw new IOException("hosts 写入校验失败。");

        return count;
    }

    /// <summary>移除本工具写入的区块，恢复原始 hosts。</summary>
    public static bool Restore()
    {
        if (!IsElevated) throw new UnauthorizedAccessException("需要管理员权限才能修改 hosts。");
        var original = ReadRaw();
        if (!original.Contains(BeginMark, StringComparison.Ordinal)) return false;

        Backup(original);
        WriteRaw(NormalizeNewlines(StripBlock(original)));
        return true;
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