using System.Windows;

namespace PidSimulator;

public partial class App : Application
{
    /// <summary>是否以升级助手模式启动</summary>
    bool helperMode;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 升级助手模式：不弹主窗口，只完成「等待主进程退出 → 覆盖目录 → 拉起新版本」后退出。
        if (UpdateHelper.IsHelperMode(e.Args))
        {
            helperMode = true;
            if (!UpdateHelper.TryGetArgs(e.Args, out var staging, out var target,
                    out var mainPid, out var noLaunch, out var elevated))
            {
                AppLogger.Error("升级助手：参数无效", nameof(App));
                Shutdown(2);
                return;
            }
            Shutdown(UpdateHelper.Run(staging, target, mainPid, noLaunch, elevated));
            return;
        }

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        AppLogger.Info("应用启动");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // 助手进程不记录应用退出日志，避免与主程序日志混在一起
        if (!helperMode)
            AppLogger.Info("应用退出", nameof(App));
        AppLogger.Shutdown();
        base.OnExit(e);
    }
}
