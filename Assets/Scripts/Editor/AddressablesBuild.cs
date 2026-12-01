using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace ImmortalSect.EditorTools
{
    /// <summary>
    /// 资源热更构建（Addressables，与 Framework/HotUpdate/UpdateManager 配套）：
    /// - 菜单「资源/3. 标记热更标签」：给远程组条目打 "hotupdate" 标签，
    ///   运行期 UpdateManager 按 hot_update.json 的 downloadKeys=["hotupdate"] 预下载这些远程依赖。
    /// - 菜单「资源/4. 构建并打包资源热更包」：Addressables 内容构建 →
    ///   拷贝远程产物（ServerData/&lt;BuildTarget&gt;，含 catalog）到 Build/AddressablesUpdate/，整目录上传热更服务器。
    /// 全流程见 `Doc/技术文档/12-资源管理与热更.md`。
    /// </summary>
    public static class AddressablesBuild
    {
        /// <summary>热更标签（运行期预下载的远程依赖集合）。</summary>
        public const string HotUpdateLabel = "hotupdate";

        /// <summary>使用远程构建/加载路径的组（这些组的内容参与资源热更）。</summary>
        private static bool IsRemoteGroup(string groupName)
            => groupName == "Prefabs_UI" || groupName == "Prefabs_Art" || groupName == "Remote" || groupName == "Scenes";

        [MenuItem("ImmortalSect/资源/3. 标记热更标签", false, 602)]
        public static void AssignHotUpdateLabel()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                DialogNoSettings();
                return;
            }

            if (!settings.GetLabels().Contains(HotUpdateLabel))
                settings.AddLabel(HotUpdateLabel);

            int count = 0;
            foreach (var group in settings.groups)
            {
                if (group == null || !IsRemoteGroup(group.Name))
                    continue;
                foreach (var entry in group.entries)
                {
                    if (entry != null && !entry.labels.Contains(HotUpdateLabel))
                    {
                        entry.SetLabel(HotUpdateLabel, true, false);
                        count++;
                    }
                }
            }
            EditorUtility.DisplayDialog("标签标记完成",
                $"已给远程组条目打上 \"{HotUpdateLabel}\" 标签（{count} 项）。\n" +
                "运行期 hot_update.json 的 downloadKeys 应为 [\"hotupdate\"]。", "好");
        }

        [MenuItem("ImmortalSect/资源/4. 构建并打包资源热更包", false, 603)]
        public static void BuildContentUpdatePackage()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                DialogNoSettings();
                return;
            }

            // 内容构建：本地组产物落 StreamingAssets，远程组产物落 ServerData/<BuildTarget>
            // 注意：2.x 的静态 BuildPlayerContent() 返回 void（无结果对象），成败看 Console 日志与产物目录
            AddressableAssetSettings.BuildPlayerContent();
            EditorUtility.ClearProgressBar();

            // 打包远程产物（含 catalog 与 bundle）→ Build/AddressablesUpdate/
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string serverData = Path.Combine(projectRoot, "ServerData", EditorUserBuildSettings.activeBuildTarget.ToString());
            string outDir = Path.Combine(projectRoot, "Build", "AddressablesUpdate");

            if (!Directory.Exists(serverData))
            {
                Debug.LogWarning("[Addressables] 未找到远程产物目录：" + serverData +
                    "（无远程组内容则无需热更包；若 Console 有 Addressables 报错，请先解决构建错误）");
                return;
            }

            if (Directory.Exists(outDir))
                Directory.Delete(outDir, true);
            CopyDirectory(serverData, outDir);

            Debug.Log("[Addressables] 资源热更包已生成：" + outDir + " → 整目录上传热更服务器（与 hot_update.json 的 remoteUrl 对应）");
            EditorUtility.DisplayDialog("资源热更包已生成",
                outDir + "\n\n远程内容（含 catalog）已打包。上传到热更服务器后：\n" +
                "客户端启动检查会自动更新 catalog 并下载 \"hotupdate\" 标签资源。\n\n" +
                "注意：客户端应用版本必须一致；增量更新用 Addressables Groups 窗口的 Update a Previous Build（保留 content_state.bin）。", "好");
        }

        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(target, Path.GetFileName(dir)));
        }

        private static void DialogNoSettings()
            => EditorUtility.DisplayDialog("未初始化 Addressables", "请先运行菜单「ImmortalSect/热更/1. 初始化 Addressables 设置」。", "好");
    }
}
