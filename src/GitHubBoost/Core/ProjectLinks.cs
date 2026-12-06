using System.Diagnostics;

namespace GitHubBoost.Core;

/// <summary>
/// 项目主页地址的唯一来源：界面、帮助弹窗都从这里取，改一处即可。
/// </summary>
public static class ProjectLinks
{
    /// <summary>GitHub 仓库主页。</summary>
    public const string GitHub = "https://github.com/lj874802276/GitHubBoost";

    /// <summary>Gitee 镜像仓库主页（国内访问更快）。</summary>
    public const string Gitee = "https://gitee.com/Destiny_cc/GitHubBoost";

    /// <summary>GitHub 最新 Release 下载页。</summary>
    public const string Releases = GitHub + "/releases/latest";

    /// <summary>用默认浏览器打开指定地址，失败时返回错误信息。</summary>
    public static bool TryOpen(string url, out string error)
    {
        error = null;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}