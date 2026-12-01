using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ImmortalSect.EditorTools
{
    /// <summary>命令行构建入口（-executeMethod ImmortalSect.EditorTools.BuildScript.BuildWindows）。</summary>
    public static class BuildScript
    {
        public static void BuildWindows()
        {
            SyncConfigToStreamingAssets();
            var scenes = new[] { "Assets/Scenes/SampleScene.unity" };
            var output = "Build/Win64/ImmortalSect.exe";
            var result = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (result.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                Debug.Log("[Build] 成功: " + output);
            else
                Debug.LogError("[Build] 失败: " + result.summary.result);
        }

        /// <summary>
        /// 把 Data/Config（导出数据唯一出处）同步到 StreamingAssets/data（构建包运行期读取处）。
        /// 构建前自动调用；也可菜单手动同步。
        /// </summary>
        [MenuItem("ImmortalSect/配置/同步 Data/Config → StreamingAssets", false, 300)]
        public static void SyncConfigToStreamingAssets()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath); // <项目>
            string source = Path.Combine(projectRoot, "Data", "Config");
            string target = Path.Combine(Application.dataPath, "StreamingAssets", "data");

            if (!Directory.Exists(source))
            {
                Debug.LogWarning("[Build] 找不到导出数据目录，请先运行 Data/Excel/export_full.py：" + source);
                return;
            }

            Directory.CreateDirectory(target);
            int copied = 0;
            foreach (var file in Directory.GetFiles(source, "*.json"))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
                copied++;
            }
            foreach (var file in Directory.GetFiles(source, "*.bin"))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
                copied++;
            }
            Debug.Log($"[Build] 已同步 {copied} 个配置产物到 {target}");
        }

        /// <summary>
        /// 打包配置热更包：把 Data/Config（导出数据唯一出处）拷贝到 Build/ConfigUpdate/，
        /// 并生成 config_manifest.json（版本 + 每个文件的 md5/size）。把整个目录上传到热更服务器根目录即可。
        /// 客户端 ConfigUpdater 会下载清单比对 md5，增量下载到 persistentDataPath/patch/data/ 并应用。
        /// </summary>
        [MenuItem("ImmortalSect/热更/3. 打包配置热更包", false, 502)]
        public static void BuildConfigUpdatePackage()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string source = Path.Combine(projectRoot, "Data", "Config");
            string outDir = Path.Combine(projectRoot, "Build", "ConfigUpdate");

            if (!Directory.Exists(source))
            {
                Debug.LogWarning("[Build] 找不到导出数据目录，请先运行 Data/Excel/export_full.py：" + source);
                return;
            }

            if (Directory.Exists(outDir))
                Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);

            var files = new List<string>();
            foreach (var ext in new[] { "*.json", "*.bin" })
            {
                foreach (var file in Directory.GetFiles(source, ext))
                {
                    if (Path.GetFileName(file).StartsWith("_")) // 跳过 _manifest/_localization_report 等元文件
                        continue;
                    File.Copy(file, Path.Combine(outDir, Path.GetFileName(file)), true);
                    files.Add(Path.GetFileName(file));
                }
            }
            files.Sort();

            string version = DateTime.Now.ToString("yyyyMMdd.HHmmss");
            var json = new StringBuilder();
            json.AppendLine("{");
            json.AppendLine("  \"version\": \"" + version + "\",");
            json.AppendLine("  \"files\": [");
            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                string path = Path.Combine(outDir, file);
                string md5 = Md5Hex(path);
                long size = new FileInfo(path).Length;
                json.Append("    { \"name\": \"" + file + "\", \"md5\": \"" + md5 + "\", \"size\": " + size + " }");
                json.AppendLine(i == files.Count - 1 ? "" : ",");
            }
            json.AppendLine("  ]");
            json.AppendLine("}");

            File.WriteAllText(Path.Combine(outDir, "config_manifest.json"), json.ToString(), Encoding.UTF8);
            Debug.Log($"[Build] 配置热更包已生成：{outDir}（{files.Count} 个文件，版本 {version}）→ 上传该目录到热更服务器");
            EditorUtility.DisplayDialog("配置热更包已生成",
                outDir + "\n\n包含 " + files.Count + " 个配置文件 + config_manifest.json（版本 " + version + "）。\n" +
                "把整个目录上传到热更服务器根目录（与 hot_update.json 的 remoteUrl 对应）。", "好");
        }

        private static string Md5Hex(string path)
        {
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(path))
            {
                var hash = md5.ComputeHash(stream);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (var b in hash)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
