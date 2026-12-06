using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;

namespace GitHubBoost.Core;

/// <summary>
/// 双阶段并发测速：先 TCP 建连，再带 SNI 做 TLS 握手（证书校验开启），
/// 只有真正能够完成 TLS 的 IP 才算可用，能自动淘汰被劫持/污染的地址。
/// </summary>
public static class SpeedTester
{
    private const int MaxParallel = 24;

    public static async Task<List<ProbeResult>> RunAsync(
        Dictionary<string, List<string>> map,
        IProgress<ProbeResult> progress,
        CancellationToken ct)
    {
        var results = new List<ProbeResult>();
        var gate = new object();
        using var sem = new SemaphoreSlim(MaxParallel);

        var tasks = new List<Task>();
        foreach (var kv in map)
        {
            foreach (var ip in kv.Value)
            {
                var host = kv.Key;
                var addr = ip;
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync(ct).ConfigureAwait(false);
                    try
                    {
                        var r = await ProbeAsync(host, addr, 2500, ct).ConfigureAwait(false);
                        lock (gate)
                        {
                            results.Add(r);
                            progress?.Report(r);
                        }
                    }
                    finally { sem.Release(); }
                }, ct));
            }
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return results;
    }

    public static async Task<ProbeResult> ProbeAsync(string host, string ip, int timeoutMs, CancellationToken ct)
    {
        var r = new ProbeResult { Host = host, Ip = ip };
        if (!IPAddress.TryParse(ip, out var addr))
        {
            r.Status = ProbeStatus.Failed;
            r.Note = "非法 IP";
            return r;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeoutMs);
        var sw = Stopwatch.StartNew();

        try
        {
            using var tcp = new TcpClient { NoDelay = true };
            await tcp.ConnectAsync(addr, 443, cts.Token).ConfigureAwait(false);
            r.TcpMs = (int)sw.ElapsedMilliseconds;

            using var ssl = new SslStream(tcp.GetStream(), false);
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = host,
                EnabledSslProtocols = SslProtocols.None,
                CertificateRevocationCheckMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck
            }, cts.Token).ConfigureAwait(false);

            r.TotalMs = (int)sw.ElapsedMilliseconds;
            r.Status = ProbeStatus.Ok;
        }
        catch (Exception ex)
        {
            r.TotalMs = (int)sw.ElapsedMilliseconds;
            var isTimeout = ex is OperationCanceledException || ex is TaskCanceledException;
            var isReset = ex is IOException || ex is SocketException || ex is AuthenticationException;

            if (r.TcpMs < 0)
            {
                r.Status = isTimeout ? ProbeStatus.Timeout : ProbeStatus.Failed;
                r.Note = isTimeout ? "TCP 超时" : "TCP 不可达";
            }
            else
            {
                r.Status = ProbeStatus.TcpOnly;
                r.Note = isReset ? "TLS 被阻断" : "TLS 失败";
            }
        }

        return r;
    }
}