using System.Net;
using System.Net.Http;

namespace GitHubBoost.Core;

/// <summary>
/// 候选 IP 数据源：优先在线更新，失败自动回落到内置清单；两者合并扩大候选池。
/// </summary>
public static class SourceProvider
{
    private static readonly string[] OnlineSources =
    {
        "https://raw.hellogithub.com/hosts",
        "https://cdn.jsdelivr.net/gh/521xueweihan/GitHub520@main/hosts",
        "https://ghproxy.net/https://raw.githubusercontent.com/521xueweihan/GitHub520/main/hosts",
        "https://gh-proxy.com/https://raw.githubusercontent.com/521xueweihan/GitHub520/main/hosts",
    };

    public static HashSet<string> Whitelist { get; } = new(EmbeddedHosts.CoreDomains, StringComparer.OrdinalIgnoreCase);

    public static async Task<(Dictionary<string, List<string>> Map, string Label)> LoadAsync(CancellationToken ct)
    {
        var merged = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        string label;

        var online = await TryFetchOnlineAsync(ct);
        if (online != null)
        {
            Merge(merged, online);
            label = "在线源";
        }
        else
        {
            label = "内置源";
        }

        // 内置清单作为补充候选，扩大成功率
        Merge(merged, ParseBuiltin());

        if (merged.Count == 0) label = "无数据";

        return (merged, label);
    }

    private static void Merge(Dictionary<string, List<string>> target, Dictionary<string, List<string>> src)
    {
        foreach (var kv in src)
        {
            if (!Whitelist.Contains(kv.Key)) continue;
            if (!target.TryGetValue(kv.Key, out var list))
            {
                list = new List<string>();
                target[kv.Key] = list;
            }
            foreach (var ip in kv.Value)
            {
                if (!list.Contains(ip)) list.Add(ip);
            }
        }
    }

    private static async Task<Dictionary<string, List<string>>?> TryFetchOnlineAsync(CancellationToken ct)
    {
        foreach (var url in OnlineSources)
        {
            try
            {
                using var handler = new HttpClientHandler
                {
                    // 该源证书链偶有异常（受中间设备影响），仅拉取纯文本 IP 数据，并在后续做真实 TLS 校验
                    ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
                    AutomaticDecompression = DecompressionMethods.All
                };
                using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
                http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "GitHubBoost/1.0");

                var text = await http.GetStringAsync(url, ct);
                var map = ParseHostsText(text, "ip-first");
                if (map.Count >= 3) return map;
            }
            catch { /* 换下一个源 */ }
        }
        return null;
    }

    private static Dictionary<string, List<string>> ParseBuiltin()
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in EmbeddedHosts.Raw.Split('\n'))
        {
            var t = line.Trim();
            if (t.Length == 0 || t.StartsWith('#')) continue;
            var parts = t.Split('|');
            if (parts.Length != 2) continue;
            var host = parts[0].Trim().TrimEnd('.');
            var ips = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim()).Where(Util.LooksLikeIp).Distinct().ToList();
            if (ips.Count > 0) map[host] = ips;
        }
        return map;
    }

    private static Dictionary<string, List<string>> ParseHostsText(string text, string order)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;

            var hash = line.IndexOf('#');
            if (hash > 0) line = line.Substring(0, hash).Trim();

            var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            string ip, host;
            if (order == "ip-first")
            {
                ip = parts[0]; host = parts[1];
            }
            else
            {
                host = parts[0]; ip = parts[1];
            }

            host = host.TrimEnd('.');
            if (!Util.LooksLikeIp(ip)) continue;
            if (!Whitelist.Contains(host)) continue;

            if (!map.TryGetValue(host, out var list))
            {
                list = new List<string>();
                map[host] = list;
            }
            if (!list.Contains(ip)) list.Add(ip);
        }
        return map;
    }
}