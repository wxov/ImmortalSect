using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Pool
{
    /// <summary>
    /// 通用对象池（纯 C#，单线程）。频繁 new/销毁的对象（子弹/特效/飘字/UI 列表项）改为池化，避免 GC 与分配开销：
    /// - Get：空闲优先（Stack），不足则工厂 new（扩容）；
    /// - Release：重置状态后放回；超出 maxCapacity（空闲上限）时丢弃；
    /// - Prewarm：开局把常用对象造好；Trim：收缩长期闲置；Clear：清空。
    /// 重置顺序：T 实现 IPoolable → 自动调 Reset()；再执行构造时传入的 reset 回调。
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _free = new Stack<T>();
        private readonly Func<T> _factory;
        private readonly Action<T> _reset;
        private readonly int _maxCapacity;

        /// <param name="factory">创建新实例的工厂（池空时调用）。</param>
        /// <param name="reset">归还时的状态重置回调（可空；IPoolable.Reset 始终优先执行）。</param>
        /// <param name="maxCapacity">空闲缓存上限；0 = 不限。Release 超出时直接丢弃该实例。</param>
        public ObjectPool(Func<T> factory, Action<T> reset = null, int maxCapacity = 0)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _reset = reset;
            _maxCapacity = maxCapacity;
        }

        /// <summary>当前空闲数量。</summary>
        public int FreeCount => _free.Count;

        /// <summary>空闲缓存上限（0 = 不限）。</summary>
        public int MaxCapacity => _maxCapacity;

        /// <summary>取一个实例：空闲优先，不足则 new。</summary>
        public T Get() => _free.Count > 0 ? _free.Pop() : _factory();

        /// <summary>归还实例：先重置状态再放回；超出空闲上限则丢弃（由 GC 回收）。</summary>
        public void Release(T item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));
            ResetItem(item);
            if (_maxCapacity > 0 && _free.Count >= _maxCapacity)
                return; // 池已满：丢弃，防止冗余堆积
            _free.Push(item);
        }

        /// <summary>预热：批量创建空闲实例（受 maxCapacity 限制）。</summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_maxCapacity > 0 && _free.Count >= _maxCapacity)
                    break;
                _free.Push(_factory());
            }
        }

        /// <summary>收缩：只保留最多 maxKeep 个空闲实例，其余丢弃（长期不用回收一部分）。</summary>
        public void Trim(int maxKeep)
        {
            while (_free.Count > maxKeep)
                _free.Pop();
        }

        /// <summary>清空所有空闲实例。</summary>
        public void Clear() => _free.Clear();

        private void ResetItem(T item)
        {
            if (item is IPoolable poolable)
                poolable.Reset();
            _reset?.Invoke(item);
        }
    }
}
