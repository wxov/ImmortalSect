using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Ecs
{
    /// <summary>
    /// 实体容器（LeoEcsLite 薄封装）：实体 id 分配/回收，各类型组件池的登记与获取。
    /// 项目约定实体 id 从 1 开始（0 = 无效）；底层 Leo 从 0 开始，封装层做 +1 映射。
    /// 底层实现：Packages/com.leopotam.ecslite（MIT-Red）。
    /// </summary>
    public sealed class EcsWorld
    {
        private readonly Leopotam.EcsLite.EcsWorld _world = new Leopotam.EcsLite.EcsWorld();
        private readonly Dictionary<Type, IEcsPool> _pools = new Dictionary<Type, IEcsPool>();

        // 存活集合与每实体组件计数：Leo 会随组件增删自动销毁/回收实体，
        // 封装层自己维护存活语义（Has 对已删实体返回 false 而不是抛异常，与旧自研实现一致）。
        private readonly HashSet<int> _alive = new HashSet<int>();
        private readonly Dictionary<int, int> _componentCount = new Dictionary<int, int>();

        /// <summary>底层 LeoEcsLite 世界（仅内部封装层使用）。</summary>
        internal Leopotam.EcsLite.EcsWorld Raw => _world;

        internal bool IsAlive(int entity) => _alive.Contains(entity);

        internal void OnComponentAdded(int entity)
        {
            _alive.Add(entity);
            _componentCount.TryGetValue(entity, out int c);
            _componentCount[entity] = c + 1;
        }

        internal void OnComponentRemoved(int entity)
        {
            if (!_componentCount.TryGetValue(entity, out int c))
                return;
            if (c > 1)
            {
                _componentCount[entity] = c - 1;
                return;
            }
            // 最后一个组件移除：实体自动销毁（与 Leo 内部行为对齐）
            _componentCount.Remove(entity);
            _alive.Remove(entity);
        }

        /// <summary>新实体 id（项目约定从 1 开始）。</summary>
        public int NewEntity()
        {
            int id = _world.NewEntity() + 1;
            _alive.Add(id);
            return id;
        }

        public void DelEntity(int entity)
        {
            if (entity <= 0 || !_alive.Contains(entity))
                return;
            // 先经封装池同步遍历索引（存活标记在最后一个组件移除时自动清除）
            foreach (var pool in _pools.Values)
                pool.Del(entity);
            _world.DelEntity(entity - 1);
        }

        public EcsPool<T> GetPool<T>() where T : struct
        {
            var type = typeof(T);
            if (!_pools.TryGetValue(type, out var pool))
            {
                pool = new EcsPool<T>(this);
                _pools[type] = pool;
            }
            return (EcsPool<T>)pool;
        }
    }
}
