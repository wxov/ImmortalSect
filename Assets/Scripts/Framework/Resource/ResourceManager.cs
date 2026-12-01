using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace ImmortalSect.Framework.Resource
{
    /// <summary>
    /// 资源管理器（引擎胶水，Framework 层）：Addressables 异步加载为主（可寻址 + 依赖管理 + 远程热更），
    /// Addressables 不可用时自动回退 Resources（开发期免配置）。所有资源进出统一走这里，禁止散落 Resources.Load。
    /// </summary>
    public sealed class ResourceManager : MonoBehaviour
    {
        public static ResourceManager Instance { get; private set; }

        private readonly List<AsyncOperationHandle> _handles = new List<AsyncOperationHandle>();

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

        private void OnDestroy()
        {
            foreach (var handle in _handles)
                if (handle.IsValid())
                    UnityEngine.AddressableAssets.Addressables.Release(handle);
            _handles.Clear();
        }

        /// <summary>是否使用 Addressables（不可用时自动降级为 Resources，并在本会话内保持）。</summary>
        public bool UseAddressables { get; private set; } = true;

        /// <summary>异步加载资源（Addressables 优先，回退 Resources）。</summary>
        public void LoadAssetAsync<T>(string key, Action<T> onLoaded) where T : Object
        {
            if (UseAddressables)
            {
                try
                {
                    var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<T>(key);
                    _handles.Add(handle);
                    handle.Completed += h =>
                        onLoaded?.Invoke(h.Status == AsyncOperationStatus.Succeeded ? h.Result : null);
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[ResourceManager] Addressables 不可用，降级为 Resources：{e.Message}");
                    UseAddressables = false;
                }
            }

            var request = Resources.LoadAsync<T>(key);
            request.completed += _ => onLoaded?.Invoke(request.asset as T);
        }

        /// <summary>
        /// 同步加载资源（Addressables 优先，回退 Resources）。仅用于小资源（UI 预制体/音效），
        /// 主线程调用；key 与 Addressables address 一致（如 "UI/InGame/HUD"）。
        /// </summary>
        public T LoadAsset<T>(string key) where T : Object
        {
            if (UseAddressables)
            {
                try
                {
                    var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<T>(key);
                    return handle.WaitForCompletion();
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[ResourceManager] Addressables 不可用，降级为 Resources：{e.Message}");
                    UseAddressables = false;
                }
            }
            return Resources.Load<T>(key);
        }

        /// <summary>异步实例化（Addressables 优先，回退 Resources + Instantiate）。</summary>
        public void InstantiateAsync(string key, Transform parent, Action<GameObject> onLoaded)
        {
            LoadAssetAsync<GameObject>(key, prefab =>
            {
                if (prefab == null || this == null)
                {
                    onLoaded?.Invoke(null);
                    return;
                }
                onLoaded?.Invoke(Instantiate(prefab, parent));
            });
        }

        /// <summary>释放一个异步句柄（Addressables 引用计数）。</summary>
        public void Release(AsyncOperationHandle handle)
        {
            if (handle.IsValid())
            {
                UnityEngine.AddressableAssets.Addressables.Release(handle);
                _handles.Remove(handle);
            }
        }
    }
}
