using System.Text;
using System.Threading;
using System.Windows.Forms;
using GitHubBoost.Core;

namespace GitHubBoost;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // 自检模式：无界面跑完整流程（测速 -> 写 hosts -> 验证 -> 还原），结果写入日志文件
        if (args.Length > 0 && args[0] == "--selftest")
            return SelfTest.Run();

        // 静默还原：移除本工具写入的区块
        if (args.Length > 0 && args[0] == "--restore")
        {
            try { Accelerator.Restore(); return 0; }
            catch { return 1; }
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Application.ThreadException += (_, e) => ShowFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowFatal(e.ExceptionObject as Exception);


        // 直接打开使用帮助窗口
        if (args.Length > 0 && (args[0] == "--help" || args[0] == "-h" || args[0] == "/?"))
        {
            Application.Run(new UI.HelpDialog(HostsFile.IsElevated));
            return 0;
        }

        Application.Run(new UI.MainForm());
        return 0;
    }

    private static void ShowFatal(Exception ex)
    {
        try
        {
            UI.NoticeDialog.Show(null, "程序遇到问题",
                "抱歉，程序遇到未处理的问题：\n\n" + ex?.Message +
                "\n\n可以关闭后重新启动；若反复出现，请附上此提示内容提交 Issue。",
                UI.NoticeKind.Error);
        }
        catch { }
    }
}

internal static class SelfTest
{
    public static int Run()
    {
        var logPath = Path.Combine(Path.GetTempPath(), "GitHubBoost_selftest.log");
        var sb = new StringBuilder();
        void W(string s) { lock (sb) sb.AppendLine(s); }

        int code = 0;
        try
        {
            W($"elevated={HostsFile.IsElevated} hosts={HostsFile.FilePath}");
            W($"hostsWritable={HostsFile.IsWritable} alreadyApplied={HostsFile.IsApplied()}");

            var log = new Progress<string>(s => W("[step] " + s));
            var prog = new Progress<double>(_ => { });
            var outcome = Accelerator.RunAsync(log, prog, CancellationToken.None).GetAwaiter().GetResult();

            W($"RESULT source={outcome.SourceLabel} domains={outcome.SourceDomainCount} " +
              $"applied={outcome.AppliedCount} cleaned={outcome.CleanedCount} reachable={outcome.GithubReachable} " +
              $"latency={outcome.GithubLatencyMs}ms elapsed={outcome.ElapsedMs}ms");

            foreach (var c in outcome.Choices)
                W($"  {c.Host,-46} {(c.Best != null ? c.Best.Ip + "  " + c.Best.TotalMs + "ms" : "不可用")}");

            W($"hosts applied={HostsFile.IsApplied()} count={HostsFile.AppliedCount()}");

            var restore = Accelerator.Restore();
            W($"restored={restore.RemovedBlock} cleaned={restore.Cleaned} hostsAppliedAfter={HostsFile.IsApplied()} ownedLeft={HostsFile.OwnedLineCount()}");

            if (!outcome.GithubReachable) code = 2;
        }
        catch (Exception ex)
        {
            W("EXCEPTION: " + ex);
            code = 1;
        }

        try { lock (sb) File.WriteAllText(logPath, sb.ToString(), new UTF8Encoding(false)); } catch { }
        return code;
    }
}