using System.Reflection;

namespace GitHubBoost.UI;

/// <summary>内嵌的品牌图标：从程序集资源读取，单文件发布也能用。</summary>
public static class BrandIcons
{
    private static Image _github;
    private static Image _gitee;

    public static Image GitHub => _github ??= Load("github.png");
    public static Image Gitee => _gitee ??= Load("gitee.png");

    private static Image Load(string file)
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var s = asm.GetManifestResourceStream("GitHubBoost.Assets." + file);
            if (s == null) return null;
            using var copy = new MemoryStream();
            s.CopyTo(copy);
            copy.Position = 0;
            return Image.FromStream(copy);
        }
        catch { return null; }
    }
}