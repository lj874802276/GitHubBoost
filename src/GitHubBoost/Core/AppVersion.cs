using System.Reflection;

namespace GitHubBoost.Core;

/// <summary>
/// 版本号唯一来源是 csproj 的 &lt;Version&gt;，这里只负责读出来，
/// 保证界面显示的版本和 exe 文件属性、GitHub Release 标签一致。
/// </summary>
public static class AppVersion
{
    /// <summary>纯数字版本，如 1.0.1。</summary>
    public static string Number { get; } = Resolve();

    /// <summary>带前缀的显示文本，如 v1.0.1。</summary>
    public static string Tag => "v" + Number;

    private static string Resolve()
    {
        try
        {
            var asm = typeof(AppVersion).Assembly;

            var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(info))
            {
                // 去掉 SourceLink 追加的 +提交哈希
                var cut = info.IndexOf('+');
                return cut > 0 ? info[..cut] : info;
            }

            var v = asm.GetName().Version;
            return v == null ? "1.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
        catch { return "1.0.0"; }
    }
}