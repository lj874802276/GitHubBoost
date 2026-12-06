using System.Diagnostics;
using System.Net.Http;

namespace GitHubBoost.Core;

/// <summary>加速流程编排：取数据 → 测速 → 择优 → 写 hosts → 刷新 DNS → 验证。</summary>
public static class Accelerator
{
    public static async Task<AccelOutcome> RunAsync(
        IProgress<string> log,
        IProgress<double> progress,
        CancellationToken ct)
    {
        var total = Stopwatch.StartNew();
        var outcome = new AccelOutcome();

        log.Report("1/5  正在获取最新 IP 数据…");
        var (map, label) = await SourceProvider.LoadAsync(ct).ConfigureAwait(false);
        outcome.SourceLabel = label;
        outcome.SourceDomainCount = map.Count;

        if (map.Count == 0) throw new InvalidOperationException("没有获取到任何候选 IP，请检查网络后重试。");

        var candidateCount = map.Values.Sum(v => v.Count);
        log.Report($"     来源：{label}　域名 {map.Count} 个　候选 IP {candidateCount} 个");

        log.Report($"2/5  并发测速中（TCP + TLS 双阶段，{candidateCount} 个候选）…");
        var done = 0;
        var probeProgress = new Progress<ProbeResult>(_ =>
        {
            var d = Interlocked.Increment(ref done);
            progress.Report(Math.Min(0.75, d * 0.75 / Math.Max(1, candidateCount)));
        });

        var probes = await SpeedTester.RunAsync(map, probeProgress, ct).ConfigureAwait(false);
        outcome.AllProbes.AddRange(probes);

        var okCount = probes.Count(p => p.Status == ProbeStatus.Ok);
        log.Report($"     测速完成：{okCount}/{probes.Count} 个候选可完成 TLS 握手");

        log.Report("3/5  为每个域名挑选最优 IP…");
        foreach (var host in EmbeddedHosts.CoreDomains)
        {
            if (!map.ContainsKey(host)) continue;
            var cands = probes
                .Where(p => string.Equals(p.Host, host, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Score)
                .ToList();

            var best = cands.FirstOrDefault(p => p.Status == ProbeStatus.Ok);
            if (best == null && cands.Count > 0)
                outcome.BlockedHosts.Add($"{host}（{cands[0].Note}）");

            outcome.Choices.Add(new HostChoice
            {
                Host = host,
                Best = best,
                CandidateCount = cands.Count,
                FailNote = best == null && cands.Count > 0 ? cands[0].Note : ""
            });
        }

        var winners = outcome.Choices.Where(c => c.Best != null).ToList();
        if (winners.Count == 0) throw new InvalidOperationException("所有候选 IP 都无法完成握手，当前网络可能被完全阻断。");

        log.Report($"4/5  写入 hosts（{winners.Count} 条）…");
        var entries = winners
            .Select(c => new KeyValuePair<string, string>(c.Best.Ip, c.Host))
            .ToList();
        var applied = HostsFile.Apply(entries);
        outcome.AppliedCount = applied.Written;
        outcome.CleanedCount = applied.Cleaned;
        if (applied.Cleaned > 0)
            log.Report($"     已清理 {applied.Cleaned} 条失效的 GitHub 旧记录，hosts 现在只保留本次数据");
        HostsFile.FlushDns();
        progress.Report(0.9);

        log.Report("5/5  验证 GitHub 连通性…");
        var (reachable, ms, msg) = await VerifyAsync(ct).ConfigureAwait(false);
        outcome.GithubReachable = reachable;
        outcome.GithubLatencyMs = ms;
        outcome.GithubMessage = msg;

        outcome.ElapsedMs = total.ElapsedMilliseconds;
        progress.Report(1.0);
        return outcome;
    }

    /// <summary>还原：移除本工具写入的区块，并清理其它来源的 GitHub 旧记录。</summary>
    public static RestoreResult Restore()
    {
        var result = HostsFile.Restore();
        HostsFile.FlushDns();
        return result;
    }

    /// <summary>真实 HTTPS 验证，带证书校验。</summary>
    public static async Task<(bool ok, int ms, string msg)> VerifyAsync(CancellationToken ct)
    {
        var targets = new[]
        {
            "https://github.com/",
            "https://api.github.com/zen",
        };

        foreach (var url in targets)
        {
            try
            {
                using var handler = new HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.All };
                using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
                http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "GitHubBoost/1.0");

                var sw = Stopwatch.StartNew();
                using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                sw.Stop();

                if ((int)resp.StatusCode is >= 200 and < 400)
                    return (true, (int)sw.ElapsedMilliseconds, new Uri(url).Host + " 正常");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch { /* 换下一个目标 */ }
        }

        return (false, -1, "无法连通，请检查网络");
    }
}