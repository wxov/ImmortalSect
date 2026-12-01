using System.Collections.Generic;
using System.IO;
using ImmortalSect.Core.Serialization;

namespace ImmortalSect.Framework.HotUpdate
{
    /// <summary>
    /// 热更配置（StreamingAssets/hot_update.json，由编辑器工具 HotUpdateBuild 生成）：
    /// 版本号、远程资源地址、需下载的 Addressables keys、是否启用启动检查。
    /// </summary>
    public sealed class UpdateConfig
    {
        public string Version = "0.0.0";                 // 客户端版本
        public string ResourceVersion = "0";             // Addressables 内容版本
        public string RemoteUrl = "http://127.0.0.1:8000/";  // 远程资源根地址（本地热更服务器）
        public bool EnableStartupCheck = false;          // 启动时自动检查热更
        public string[] DownloadKeys = { "hotupdate" };  // 预下载的 Addressables 标签（远程组的 "hotupdate" 标签）

        public const string FileName = "hot_update.json";

        public static UpdateConfig Load(string directory)
        {
            var path = Path.Combine(directory, FileName);
            if (!File.Exists(path))
                return new UpdateConfig();

            try
            {
                var root = (Dictionary<string, object>)Json.Parse(File.ReadAllText(path));
                var config = new UpdateConfig
                {
                    Version = GetString(root, "version") ?? "0.0.0",
                    ResourceVersion = GetString(root, "resourceVersion") ?? "0",
                    RemoteUrl = GetString(root, "remoteUrl") ?? "http://127.0.0.1:8000/",
                    EnableStartupCheck = GetBool(root, "enableStartupCheck"),
                };
                if (root.TryGetValue("downloadKeys", out var keys) && keys is List<object> list)
                {
                    var arr = new string[list.Count];
                    for (int i = 0; i < list.Count; i++)
                        arr[i] = list[i] as string;
                    config.DownloadKeys = arr;
                }
                return config;
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning($"[HotUpdate] 热更配置解析失败，使用默认值：{e.Message}");
                return new UpdateConfig();
            }
        }

        private static string GetString(Dictionary<string, object> root, string key)
            => root.TryGetValue(key, out var v) ? v as string : null;

        private static bool GetBool(Dictionary<string, object> root, string key)
            => root.TryGetValue(key, out var v) && v is bool b && b;
    }
}
