namespace GitHubBoost.Core;

/// <summary>
/// 内置兜底 IP 候选池（2026-12 实测），在线数据源不可用时使用。
/// 每个域名给多个候选，运行时并发测速择优，避免单点失效。
/// 格式：host|ip1,ip2,...
/// </summary>
public static class EmbeddedHosts
{
    public const string Version = "2026-12-06";

    public const string Raw = """
github.com|57.155.223.240,20.205.243.166,20.27.177.113,140.82.113.4,140.82.114.4,140.82.112.3
api.github.com|20.205.243.168,20.205.243.166,140.82.113.5
gist.github.com|20.205.243.166,140.82.113.4
codeload.github.com|20.247.166.65,140.82.113.10
raw.githubusercontent.com|185.199.108.133,185.199.109.133,185.199.110.133,185.199.111.133
objects.githubusercontent.com|185.199.108.133,185.199.109.133,185.199.110.133,185.199.111.133
release-assets.githubusercontent.com|185.199.108.133,185.199.110.133,185.199.111.133
media.githubusercontent.com|185.199.108.133,185.199.110.133,185.199.111.133
user-images.githubusercontent.com|185.199.108.133,185.199.110.133,185.199.111.133
private-user-images.githubusercontent.com|185.199.108.133,185.199.110.133,185.199.111.133
avatars.githubusercontent.com|185.199.108.133,185.199.110.133,185.199.111.133
avatars0.githubusercontent.com|185.199.108.133,185.199.110.133
avatars1.githubusercontent.com|185.199.108.133,185.199.110.133
avatars2.githubusercontent.com|185.199.108.133,185.199.110.133
avatars3.githubusercontent.com|185.199.108.133,185.199.110.133
avatars4.githubusercontent.com|185.199.108.133,185.199.110.133
avatars5.githubusercontent.com|185.199.108.133,185.199.110.133
camo.githubusercontent.com|185.199.108.133,185.199.110.133
cloud.githubusercontent.com|185.199.108.133,185.199.110.133
desktop.githubusercontent.com|185.199.108.133,185.199.110.133
favicons.githubusercontent.com|185.199.108.133,185.199.110.133
gist.githubusercontent.com|185.199.108.133,185.199.110.133
github.githubassets.com|185.199.111.215,185.199.108.154
github.global.ssl.fastly.net|146.75.45.194,151.101.1.194
github.io|185.199.111.153,185.199.108.153
githubstatus.com|185.199.111.153
github.blog|185.199.111.105
github.community|140.82.114.18
education.github.com|140.82.113.22
central.github.com|140.82.114.22
collector.github.com|140.82.112.21
alive.github.com|140.82.114.26
live.github.com|140.82.114.26
pipelines.actions.githubusercontent.com|13.107.42.16
vscode.dev|150.171.110.107,150.171.110.106
""";

    /// <summary>需要写入 hosts 的域名（保持顺序）。</summary>
    public static string[] CoreDomains => new[]
    {
        "github.com",
        "api.github.com",
        "gist.github.com",
        "codeload.github.com",
        "raw.githubusercontent.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com",
        "media.githubusercontent.com",
        "user-images.githubusercontent.com",
        "private-user-images.githubusercontent.com",
        "avatars.githubusercontent.com",
        "avatars0.githubusercontent.com",
        "avatars1.githubusercontent.com",
        "avatars2.githubusercontent.com",
        "avatars3.githubusercontent.com",
        "avatars4.githubusercontent.com",
        "avatars5.githubusercontent.com",
        "camo.githubusercontent.com",
        "cloud.githubusercontent.com",
        "desktop.githubusercontent.com",
        "favicons.githubusercontent.com",
        "gist.githubusercontent.com",
        "github.githubassets.com",
        "github.global.ssl.fastly.net",
        "github.io",
        "githubstatus.com",
        "github.blog",
        "github.community",
        "education.github.com",
        "central.github.com",
        "collector.github.com",
        "alive.github.com",
        "live.github.com",
        "pipelines.actions.githubusercontent.com",
        "vscode.dev",
    };
}