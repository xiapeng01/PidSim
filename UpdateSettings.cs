using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace PidSimulator
{
    /// <summary>原子写文件：先写临时文件再替换，避免写入中断留下半截配置。</summary>
    internal static class AtomicFile
    {
        public static void WriteAllText(string path, string content)
        {
            var dir = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(dir);
            var temp = path + ".tmp";
            File.WriteAllText(temp, content, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(temp, path, null);
                    return;
                }
                catch (IOException)
                {
                    // 某些文件系统不支持 Replace，退化为删除后移动
                }
            }
            File.Delete(path);
            File.Move(temp, path);
        }
    }

    /// <summary>
    /// 自动更新相关的持久化设置。
    /// 单独存 UpdateSettings.json，不进 ParameterFile：
    /// 避免导出 .pidsim 时把更新偏好一起带出去，也避免配置损坏牵连到更新功能。
    /// </summary>
    public class UpdateSettings
    {
        /// <summary>启动后自动检查新版本</summary>
        public bool AutoCheck { get; set; } = true;

        /// <summary>发现新版本时自动弹出提示窗口（关闭后只在状态栏显示）</summary>
        public bool AutoPrompt { get; set; } = true;

        /// <summary>用户选择跳过的版本号；为空表示不跳过任何版本</summary>
        public string? SkippedVersion { get; set; }

        /// <summary>上次检查时间：一段时间内不重复请求，避免频繁访问外网</summary>
        public DateTime LastCheckTime { get; set; }

        /// <summary>
        /// 期望的便携包类型：null = 按当前运行的版本自动判断；
        /// true = 自带运行时；false = 不含运行时。
        /// </summary>
        public bool? PreferSelfContained { get; set; }

        /// <summary>两次自动检查之间的最小间隔</summary>
        public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);

        static readonly string SettingsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PidSimulator");
        static string SettingsFilePath => Path.Combine(SettingsDir, "UpdateSettings.json");

        public UpdateSettings Clone() => (UpdateSettings)MemberwiseClone();

        public static UpdateSettings Load()
        {
            try
            {
                if (!File.Exists(SettingsFilePath)) return new UpdateSettings();
                var settings = JsonSerializer.Deserialize<UpdateSettings>(File.ReadAllText(SettingsFilePath));
                return settings ?? new UpdateSettings();
            }
            catch (Exception ex)
            {
                // 设置损坏只影响更新功能，不能影响主程序启动
                AppLogger.Exception("加载更新设置失败", ex);
                return new UpdateSettings();
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                AtomicFile.WriteAllText(SettingsFilePath,
                    JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex)
            {
                AppLogger.Exception("保存更新设置失败", ex);
            }
        }
    }
}
