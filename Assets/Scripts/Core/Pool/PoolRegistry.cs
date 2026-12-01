using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Pool
{
    /// <summary>
    /// 按 key 分池的注册表（「一个 Prefab / 一个类型一个池」）：
    /// 首次访问自动建池（惰性），支持按 key 预热 / 收缩 / 清空与整体清空。
    /// </summary>
    public sealed class PoolRegistry<TKey, T> where T : class
    {
        private readonly Dictionary<TKey, ObjectPool<T>> _pools = new Dictionary<TKey, ObjectPool<T>>();
        private readonly Func<TKey, Func<T>> _factoryProvider;
        private readonly Func<TKey, Action<T>> _resetProvider;
        private readonly int _defaultMaxCapacity;

        /// <param name="factoryProvider">按 key 提供工厂（创建该 key 的新实例）。</param>
        /// <param name="resetProvider">按 key 提供重置回调（可空）。</param>
        /// <param name="defaultMaxCapacity">各池默认空闲上限；0 = 不限。</param>
        public PoolRegistry(Func<TKey, Func<T>> factoryProvider, Func<TKey, Action<T>> resetProvider = null, int defaultMaxCapacity = 0)
        {
            _factoryProvider = factoryProvider ?? throw new ArgumentNullException(nameof(factoryProvider));
            _resetProvider = resetProvider;
            _defaultMaxCapacity = defaultMaxCapacity;
        }

        /// <summary>取（或惰性创建）某 key 的对象池。</summary>
        public ObjectPool<T> GetPool(TKey key)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                pool = new ObjectPool<T>(_factoryProvider(key), _resetProvider?.Invoke(key), _defaultMaxCapacity);
                _pools[key] = pool;
            }
            return pool;
        }

        public T Get(TKey key) => GetPool(key).Get();
        public void Release(TKey key, T item) => GetPool(key).Release(item);
        public void Prewarm(TKey key, int count) => GetPool(key).Prewarm(count);
        public void Trim(TKey key, int maxKeep) => GetPool(key).Trim(maxKeep);
        public void Clear(TKey key) => GetPool(key).Clear();

        public void ClearAll()
        {
            foreach (var pool in _pools.Values)
                pool.Clear();
        }
    }
}
