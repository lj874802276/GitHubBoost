using System.Net;

namespace GitHubBoost.Core;

/// <summary>单个 域名-IP 的探测结果。</summary>
public sealed class ProbeResult
{
    public string Host { get; init; }
    public string Ip { get; init; }
    public int TcpMs { get; set; } = -1;
    /// <summary>TCP + TLS 完整握手耗时。</summary>
    public int TotalMs { get; set; } = -1;
    public ProbeStatus Status { get; set; } = ProbeStatus.Pending;
    public string Note { get; set; } = "";

    /// <summary>用于排序的得分：TLS 成功优先，其次总耗时，再其次 TCP 耗时。</summary>
    public int Score => Status switch
    {
        ProbeStatus.Ok => TotalMs,
        ProbeStatus.TcpOnly => 100_000 + TcpMs,
        _ => int.MaxValue
    };
}

public enum ProbeStatus
{
    Pending,
    Ok,        // TCP + TLS 均成功
    TcpOnly,   // TCP 通，TLS 被重置（典型为网络层阻断）
    Timeout,
    Failed
}

/// <summary>每个域名的最终择优结果。</summary>
public sealed class HostChoice
{
    public string Host { get; init; }
    public ProbeResult Best { get; set; }
    public int CandidateCount { get; set; }
    /// <summary>无可用 IP 时的失败原因（用于界面展示）。</summary>
    public string FailNote { get; set; } = "";
}

public sealed class AccelOutcome
{
    public List<HostChoice> Choices { get; } = new();
    public List<ProbeResult> AllProbes { get; } = new();
    public string SourceLabel { get; set; } = "";
    public int SourceDomainCount { get; set; }
    public int AppliedCount { get; set; }
    /// <summary>本次顺带清理掉的 GitHub 旧记录条数。</summary>
    public int CleanedCount { get; set; }
    public long ElapsedMs { get; set; }
    public bool GithubReachable { get; set; }
    public int GithubLatencyMs { get; set; } = -1;
    public string GithubMessage { get; set; } = "";
    public List<string> BlockedHosts { get; } = new();
}

public static class Util
{
    public static bool LooksLikeIp(string s) =>
        !string.IsNullOrWhiteSpace(s) && IPAddress.TryParse(s.Trim(), out _);

    /// <summary>返回可读的延迟文本。</summary>
    public static string Ms(int ms) => ms < 0 ? "—" : ms + " ms";
}