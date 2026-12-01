using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmortalSect.Framework.Pool
{
    /// <summary>
    /// 按 key 分池的 GameObject 池注册表（「一个 Prefab 一个池」）：
    /// 首次访问按工厂提供者创建实例并建池（工厂可含缺资源回退逻辑）；池配置以首次 GetPool 为准。
    /// </summary>
    public sealed class GameObjectPoolRegistry
    {
        private readonly Dictionary<string, GameObjectPool> _pools = new Dictionary<string, GameObjectPool>();
        private readonly Func<string, GameObject> _factoryProvider;

        public GameObjectPoolRegistry(Func<string, GameObject> factoryProvider)
        {
            _factoryProvider = factoryProvider ?? throw new ArgumentNullException(nameof(factoryProvider));
        }

        /// <summary>取（或惰性创建）某 key 的对象池。</summary>
        public GameObjectPool GetPool(string key, Transform parent = null, Action<GameObject> reset = null, int maxCapacity = 0, int prewarm = 0)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                pool = new GameObjectPool(() => _factoryProvider(key), parent, reset, maxCapacity, prewarm);
                _pools[key] = pool;
            }
            return pool;
        }

        public GameObject Get(string key, Vector3 position, Quaternion rotation)
            => GetPool(key).Get(position, rotation);

        public void Release(string key, GameObject go)
            => GetPool(key).Release(go);

        public void Prewarm(string key, int count)
            => GetPool(key).Prewarm(count);

        public void ClearAll()
        {
            foreach (var pool in _pools.Values)
                pool.Clear();
        }
    }
}
