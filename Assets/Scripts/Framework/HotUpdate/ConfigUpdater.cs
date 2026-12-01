using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using ImmortalSect.Core.Serialization;

namespace ImmortalSect.Framework.HotUpdate
{
    /// <summary>配置热更结果。</summary>
    public sealed class ConfigUpdateResult
    {
        public bool Applied;          // 有配置文件更新
        public int ChangedCount;      // 更新的文件数
        public string RemoteVersion = "";
        public string Message = "";
    }

    /// <summary>远程配置清单条目（由编辑器工具「打包配置热更包」生成）。</summary>
    public sealed class ConfigFileEntry
    {
        public string Name;
        public string Md5;
        public long Size;
    }

    /// <summary>
    /// 配置热更（Framework/HotUpdate）：远程清单比对 → 增量下载到
    /// `persistentDataPath/patch/data/` → 校验 md5 落盘。
    /// 应用由调用方执行（GameBoot.ReloadGame(patchDir) → ConfigManager patch 优先 + 重建 GameState）。
    /// </summary>
    public static class ConfigUpdater
    {
        public const string ManifestFileName = "config_manifest.json";

        /// <summary>热更 patch 目录（ConfigDatabase 目录优先级最高）。</summary>
        public static string PatchDir => Path.Combine(Application.persistentDataPath, "patch", "data");

        /// <summary>
        /// 检查并下载配置更新。onProgress 0..1；结果写入 result（下载失败只记录 Message，不中断协程）。
        /// </summary>
        public static IEnumerator CheckAndUpdate(string remoteUrl, string localDir, Action<float> onProgress, ConfigUpdateResult result)
        {
            result.Applied = false;
            result.ChangedCount = 0;
            result.RemoteVersion = "";

            if (string.IsNullOrEmpty(remoteUrl) || string.IsNullOrEmpty(localDir))
            {
                result.Message = "配置热更未启用（无远程地址/随包目录）";
                yield break;
            }

            string baseUrl = remoteUrl.TrimEnd('/') + "/";

            // 1) 下载远程清单
            var manifest = new List<ConfigFileEntry>();
            string manifestError = null;
            using (var req = UnityWebRequest.Get(baseUrl + ManifestFileName))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                    manifestError = req.error ?? "清单下载失败";
                else
                    manifestError = ParseManifest(req.downloadHandler.text, manifest, out string version);
            }
            if (manifestError != null)
            {
                result.Message = "配置热更清单不可用：" + manifestError;
                yield break;
            }

            // 2) 比对 md5，收集需要下载的文件（patch 目录已有的文件优先比对）
            var toDownload = new List<ConfigFileEntry>();
            foreach (var entry in manifest)
            {
                string local = FindLocal(localDir, entry.Name);
                if (local != null && string.Equals(Md5Of(local), entry.Md5, StringComparison.OrdinalIgnoreCase))
                    continue; // 本地已是最新
                toDownload.Add(entry);
            }

            if (toDownload.Count == 0)
            {
                result.Message = "配置已是最新（清单共 " + manifest.Count + " 个文件）";
                yield break;
            }

            // 3) 增量下载 + md5 校验
            Directory.CreateDirectory(PatchDir);
            int done = 0;
            foreach (var entry in toDownload)
            {
                onProgress?.Invoke((float)done / toDownload.Count);
                byte[] data = null;
                string error = null;
                using (var req = UnityWebRequest.Get(baseUrl + entry.Name))
                {
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                        error = req.error ?? "下载失败";
                    else
                        data = req.downloadHandler.data;
                }
                if (error != null)
                {
                    result.Message = $"配置下载失败（{entry.Name}）：{error}";
                    onProgress?.Invoke(1f);
                    yield break;
                }

                string actual = Md5Of(data);
                if (!string.Equals(actual, entry.Md5, StringComparison.OrdinalIgnoreCase))
                {
                    result.Message = $"配置校验失败（{entry.Name}）：期望 {entry.Md5}，实际 {actual}";
                    onProgress?.Invoke(1f);
                    yield break;
                }

                string tmp = Path.Combine(PatchDir, entry.Name + ".tmp");
                File.WriteAllBytes(tmp, data);
                string target = Path.Combine(PatchDir, entry.Name);
                if (File.Exists(target))
                    File.Delete(target);
                File.Move(tmp, target);

                done++;
                result.ChangedCount = done;
            }

            result.Applied = result.ChangedCount > 0;
            result.Message = $"配置热更下载完成：{result.ChangedCount}/{toDownload.Count} 个文件（版本 {result.RemoteVersion}）";
            onProgress?.Invoke(1f);
        }

        /// <summary>解析清单 JSON；version 通过 out 返回（清单缺少版本字段时为空串，不视为错误）。</summary>
        private static string ParseManifest(string text, List<ConfigFileEntry> entries, out string version)
        {
            version = "";
            try
            {
                var root = (Dictionary<string, object>)Json.Parse(text);
                if (root.TryGetValue("version", out var v))
                    version = v as string ?? "";

                if (!root.TryGetValue("files", out var files) || !(files is List<object> list))
                    return "清单缺少 files 字段";

                foreach (var item in list)
                {
                    if (!(item is Dictionary<string, object> d))
                        continue;
                    entries.Add(new ConfigFileEntry
                    {
                        Name = d.TryGetValue("name", out var n) ? n as string : null,
                        Md5 = d.TryGetValue("md5", out var m) ? m as string : null,
                        Size = d.TryGetValue("size", out var s) ? Convert.ToInt64(s) : 0L,
                    });
                }
                return entries.Count == 0 ? "清单文件列表为空" : null;
            }
            catch (Exception e)
            {
                return "清单解析失败：" + e.Message;
            }
        }

        /// <summary>在 patch 目录与随包目录中查找文件（patch 优先）。</summary>
        private static string FindLocal(string localDir, string name)
        {
            string patch = Path.Combine(PatchDir, name);
            if (File.Exists(patch))
                return patch;
            string bundled = Path.Combine(localDir, name);
            return File.Exists(bundled) ? bundled : null;
        }

        private static string Md5Of(string path)
        {
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(path))
                return ToHex(md5.ComputeHash(stream));
        }

        private static string Md5Of(byte[] data)
        {
            using (var md5 = MD5.Create())
                return ToHex(md5.ComputeHash(data));
        }

        private static string ToHex(byte[] hash)
        {
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
