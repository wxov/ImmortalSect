using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using ImmortalSect.Framework.Resource;

namespace ImmortalSect.Framework.HotUpdate
{
    /// <summary>热更检查结果。</summary>
    public sealed class UpdateResult
    {
        public bool HasCatalogUpdate;   // 有 catalog 更新
        public long DownloadBytes;      // 需下载字节数
        public bool Failed;             // 检查/下载失败
        public string Message;          // 人读描述
        public ConfigUpdateResult Config; // 配置热更结果
    }

    /// <summary>
    /// 热更管理器（引擎胶水，Framework 层）：
    /// 1) 配置热更（ConfigUpdater：清单比对 + 增量下载 + 应用重建）→ 2) Addressables catalog 检查/更新 → 3) 远程依赖下载（进度回调）。
    /// HybridCLR 代码热更的 DLL 加载见 HybridCLRLauncher（启动时自动执行）。
    /// </summary>
    public sealed class UpdateManager : MonoBehaviour
    {
        public static UpdateManager Instance { get; private set; }

        public UpdateConfig Config { get; private set; }
        public bool Checking { get; private set; }

        public event Action<UpdateResult> OnCheckCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Config = UpdateConfig.Load(Application.streamingAssetsPath);
            if (Config.EnableStartupCheck)
                CheckForUpdates(null);
        }

        /// <summary>检查并应用热更（catalog → 下载远程依赖）；progress 0..1，完成后回调结果。</summary>
        public void CheckForUpdates(Action<float> onProgress)
        {
            if (Checking)
                return;
            StartCoroutine(CheckRoutine(onProgress));
        }

        /// <summary>
        /// 注意：C# 不允许在带 catch 的 try 块里 yield（CS1626），
        /// 因此 try/catch 只包同步 API 调用，yield 一律在 try 外。
        /// </summary>
        private IEnumerator CheckRoutine(Action<float> onProgress)
        {
            Checking = true;
            var result = new UpdateResult();

            // 1) 配置热更（最高优先级；失败不阻断资源热更）
            result.Config = new ConfigUpdateResult();
            yield return ConfigUpdater.CheckAndUpdate(
                Config.RemoteUrl,
                GameBoot.Instance != null ? GameBoot.Instance.ConfigDir : null,
                onProgress, result.Config);
            if (result.Config.Applied && GameBoot.Instance != null)
                GameBoot.Instance.ReloadGame(ConfigUpdater.PatchDir);

            // 2) catalog 检查
            AsyncOperationHandle<List<string>> check = default;
            string error = null;
            try
            {
                check = UnityEngine.AddressableAssets.Addressables.CheckForCatalogUpdates(false);
            }
            catch (Exception e)
            {
                error = e.Message;
            }
            if (error != null)
            {
                Finish(result, error);
                yield break;
            }
            yield return check;

            if (check.Status == AsyncOperationStatus.Succeeded && check.Result != null && check.Result.Count > 0)
            {
                result.HasCatalogUpdate = true;
                AsyncOperationHandle update = default;
                try
                {
                    update = UnityEngine.AddressableAssets.Addressables.UpdateCatalogs(check.Result, false);
                }
                catch (Exception e)
                {
                    error = e.Message;
                }
                if (error != null)
                {
                    UnityEngine.AddressableAssets.Addressables.Release(check);
                    Finish(result, error);
                    yield break;
                }
                yield return update;
            }
            UnityEngine.AddressableAssets.Addressables.Release(check);

            // 2) 远程依赖下载大小
            AsyncOperationHandle<long> size = default;
            try
            {
                size = UnityEngine.AddressableAssets.Addressables.GetDownloadSizeAsync(Config.DownloadKeys);
            }
            catch (Exception e)
            {
                error = e.Message;
            }
            if (error != null)
            {
                Finish(result, error);
                yield break;
            }
            yield return size;
            result.DownloadBytes = size.Status == AsyncOperationStatus.Succeeded ? size.Result : 0L;
            UnityEngine.AddressableAssets.Addressables.Release(size);

            // 3) 下载远程依赖（进度回调）
            if (result.DownloadBytes > 0)
            {
                AsyncOperationHandle download = default;
                try
                {
                    download = UnityEngine.AddressableAssets.Addressables.DownloadDependenciesAsync(
                        Config.DownloadKeys, UnityEngine.AddressableAssets.Addressables.MergeMode.Union, false);
                }
                catch (Exception e)
                {
                    error = e.Message;
                }
                if (error != null)
                {
                    Finish(result, error);
                    yield break;
                }

                while (!download.IsDone)
                {
                    if (download.IsValid() && result.DownloadBytes > 0)
                        onProgress?.Invoke(Mathf.Clamp01(download.PercentComplete));
                    yield return null;
                }
                onProgress?.Invoke(1f);
                result.Failed = download.Status != AsyncOperationStatus.Succeeded;
                UnityEngine.AddressableAssets.Addressables.Release(download);
            }

            Finish(result, null);
        }

        private void Finish(UpdateResult result, string error)
        {
            Checking = false;
            if (error != null)
            {
                result.Failed = true;
                result.Message = "热更不可用：" + error;
            }
            else
            {
                string configPart = result.Config?.Message ?? "";
                string separator = string.IsNullOrEmpty(configPart) ? "" : " · ";
                result.Message = result.Failed
                    ? "热更下载失败，请检查远程服务器。"
                    : $"热更完成：{configPart}{separator}catalog{(result.HasCatalogUpdate ? "已更新" : "无变化")} · 资源下载 {result.DownloadBytes / 1024f / 1024f:F2} MB";
            }
            Debug.Log("[HotUpdate] " + result.Message);
            OnCheckCompleted?.Invoke(result);
        }
    }
}
