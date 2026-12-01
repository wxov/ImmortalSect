using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace ImmortalSect.EditorTools.HotUpdate
{
    /// <summary>
    /// Addressables 一键初始化（菜单：ImmortalSect/热更/1. 初始化 Addressables）：
    /// - 创建 AddressableAssetSettings（含 Default Local Group）；
    /// - 创建 "Remote" 远程组（热更内容放这里），构建/加载路径指向配置的远程服务器；
    /// - 远程 URL 取 StreamingAssets/hot_update.json 的 remoteUrl（默认 http://127.0.0.1:8000）。
    /// 之后把需要热更的资源拖进 Remote 组，用 "Build/New Build/Default Build Script" 出包。
    /// </summary>
    public static class AddressablesSetup
    {
        private const string SettingsPath = "Assets/AddressableAssetsData/AddressableAssetSettings.asset";

        [MenuItem("ImmortalSect/热更/1. 初始化 Addressables 设置", false, 500)]
        public static void CreateSettings()
        {
            try
            {
                var settings = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(SettingsPath);
                if (settings == null)
                {
                    // 注意 2.x 的 Create 签名是 (configFolder, configName, ...)——传全路径会把 .asset 名当目录创建（Unity 会报 "it's a folder"）
                    Directory.CreateDirectory("Assets/AddressableAssetsData");
                    settings = AddressableAssetSettings.Create(
                        "Assets/AddressableAssetsData", "AddressableAssetSettings", true, true);
                    Debug.Log("[Addressables] 已创建设置：" + SettingsPath);
                }

                // 远程组（热更内容）
                AddressableAssetGroup remote = settings.FindGroup("Remote");
                if (remote == null)
                {
                    remote = settings.CreateGroup("Remote", false, false, true, null);
                    var schema = remote.AddSchema<BundledAssetGroupSchema>();
                    schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
                    schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
                    Debug.Log("[Addressables] 已创建 Remote 组（远程构建/加载路径）");
                }

                // 远程 URL 与热更配置保持一致
                string remoteUrl = ResolveRemoteUrl() + "[BuildTarget]";
                var profiles = settings.profileSettings;
                string profileId = profiles.GetProfileId("Default");
                if (profiles.GetValueByName(profileId, AddressableAssetSettings.kRemoteLoadPath) == null)
                    profiles.CreateValue(AddressableAssetSettings.kRemoteLoadPath, remoteUrl);
                else
                    profiles.SetValue(profileId, AddressableAssetSettings.kRemoteLoadPath, remoteUrl);

                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Addressables 初始化完成",
                    "已创建 AddressableAssetSettings + Remote 组。\n远程加载路径：" + remoteUrl +
                    "\n把热更资源拖进 Remote 组 → Addressables Groups 窗口 → Build/New Build。", "好");
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Addressables] 初始化失败：" + e.Message +
                    "\n请确认已安装 com.unity.addressables 包（Window/Package Manager）。");
            }
        }

        private static string ResolveRemoteUrl()
        {
            string config = Path.Combine(Application.dataPath, "StreamingAssets", "hot_update.json");
            if (!File.Exists(config))
                return "http://127.0.0.1:8000/Addressables/";
            try
            {
                var text = File.ReadAllText(config);
                int i = text.IndexOf("\"remoteUrl\"");
                if (i >= 0)
                {
                    int a = text.IndexOf('"', text.IndexOf(':', i) + 1) + 1;
                    int b = text.IndexOf('"', a);
                    string url = text.Substring(a, b - a).TrimEnd('/');
                    if (url.EndsWith("Addressables") == false)
                        url += "/Addressables";
                    return url + "/";
                }
            }
            catch { /* 解析失败用默认值 */ }
            return "http://127.0.0.1:8000/Addressables/";
        }
    }
}
