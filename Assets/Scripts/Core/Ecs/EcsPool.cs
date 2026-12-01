using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Ecs
{
    public interface IEcsPool
    {
        void Del(int entity);
    }

    /// <summary>
    /// 类型化组件池（LeoEcsLite 薄封装）：Add/Get/Has/Del + 按序遍历（GetEntity/GetRaw/Count）。
    /// 组件必须是无引用的 struct（纯数据）。Add 幂等；Has 对已删除/无效实体返回 false（不抛异常）。
    /// </summary>
    public sealed class EcsPool<T> : IEcsPool where T : struct
    {
        private readonly EcsWorld _owner;
        private readonly Leopotam.EcsLite.EcsPool<T> _pool;
        private readonly List<int> _entities = new List<int>(); // 按添加顺序的项目实体 id（与 GetRaw 一一对应）

        internal EcsPool(EcsWorld owner)
        {
            _owner = owner;
            _pool = owner.Raw.GetPool<T>();
        }

        public int Count => _entities.Count;

        /// <summary>幂等添加：已有组件时返回现有引用。</summary>
        public ref T Add(int entity)
        {
            if (entity <= 0)
                throw new InvalidOperationException($"EcsPool<{typeof(T).Name}> 不能给无效实体 {entity} 添加组件");
            int leo = entity - 1;
            if (!_pool.Has(leo))
            {
                _pool.Add(leo);
                _entities.Add(entity);
                _owner.OnComponentAdded(entity);
            }
            return ref _pool.Get(leo);
        }

        public ref T Get(int entity)
        {
            if (entity <= 0 || !_owner.IsAlive(entity) || !_pool.Has(entity - 1))
                throw new InvalidOperationException($"EcsPool<{typeof(T).Name}> 无实体 {entity} 的组件（请先 Has 检查）");
            return ref _pool.Get(entity - 1);
        }

        public bool Has(int entity)
            => entity > 0 && _owner.IsAlive(entity) && _pool.Has(entity - 1);

        public void Del(int entity)
        {
            if (entity <= 0 || !_owner.IsAlive(entity))
                return;
            int leo = entity - 1;
            if (!_pool.Has(leo))
                return;
            _pool.Del(leo);
            _entities.Remove(entity);
            _owner.OnComponentRemoved(entity);
        }

        /// <summary>按序遍历：第 index 个实体 id（与 GetRaw 对应）。</summary>
        public int GetEntity(int index) => _entities[index];

        /// <summary>按序遍历：第 index 个组件值（引用）。</summary>
        public ref T GetRaw(int index) => ref _pool.Get(_entities[index] - 1);
    }
}
