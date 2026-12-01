using System;
using System.Collections.Generic;
using UnityEngine;
using ImmortalSect.Core.Pool;

namespace ImmortalSect.Framework.Pool
{
    /// <summary>
    /// GameObject 对象池（引擎相关，按分层放 Framework）：
    /// 空闲对象 SetActive(false) 存 Stack；Get 激活并定位；Release 隐藏、复位父级并重置状态。
    /// 重置：组件实现 Core.Pool.IPoolable 的自动调 Reset()，另可传 reset 回调（如清高亮/回父级）。
    /// 可选：prewarm 预热 / maxCapacity 空闲上限（超出销毁）/ Trim 收缩 / Clear 清空。
    /// </summary>
    public sealed class GameObjectPool
    {
        private readonly Func<GameObject> _factory;
        private readonly Stack<GameObject> _free = new Stack<GameObject>();
        private readonly Action<GameObject> _reset;
        private readonly int _maxCapacity;
        private readonly Transform _parent;
        private readonly List<IPoolable> _poolableBuffer = new List<IPoolable>();

        /// <param name="prefab">池化对象的预制体。</param>
        /// <param name="parent">实例父节点（可空 = 场景根）。</param>
        /// <param name="reset">归还时的额外重置回调（可空）。</param>
        /// <param name="maxCapacity">空闲缓存上限；0 = 不限。Release 超出时直接销毁。</param>
        /// <param name="prewarm">开局预热数量。</param>
        public GameObjectPool(GameObject prefab, Transform parent = null, Action<GameObject> reset = null, int maxCapacity = 0, int prewarm = 0)
            : this(() => UnityEngine.Object.Instantiate(prefab ?? throw new ArgumentNullException(nameof(prefab)), parent), parent, reset, maxCapacity, prewarm)
        {
        }

        /// <param name="factory">创建新实例的工厂（池空时调用；可含缺资源回退逻辑）。</param>
        /// <param name="parent">实例父节点（可空 = 场景根）。</param>
        /// <param name="reset">归还时的额外重置回调（可空）。</param>
        /// <param name="maxCapacity">空闲缓存上限；0 = 不限。Release 超出时直接销毁。</param>
        /// <param name="prewarm">开局预热数量。</param>
        public GameObjectPool(Func<GameObject> factory, Transform parent = null, Action<GameObject> reset = null, int maxCapacity = 0, int prewarm = 0)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _parent = parent;
            _reset = reset;
            _maxCapacity = maxCapacity;
            if (prewarm > 0)
                Prewarm(prewarm);
        }

        /// <summary>当前空闲数量。</summary>
        public int FreeCount => _free.Count;

        /// <summary>取一个实例：激活 + 定位 + 旋转。</summary>
        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            var go = _free.Count > 0 ? _free.Pop() : Instantiate();
            go.transform.SetParent(_parent, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.SetActive(true);
            return go;
        }

        /// <summary>归还实例：重置状态后隐藏；超出空闲上限则直接销毁。</summary>
        public void Release(GameObject go)
        {
            if (go == null)
                return;
            ResetItem(go);
            go.SetActive(false);
            if (_maxCapacity > 0 && _free.Count >= _maxCapacity)
            {
                UnityEngine.Object.Destroy(go);
                return;
            }
            go.transform.SetParent(_parent, false);
            _free.Push(go);
        }

        /// <summary>预热：批量创建隐藏实例（受 maxCapacity 限制）。</summary>
        public void Prewarm(int count)
        {
            while (_free.Count < count)
            {
                if (_maxCapacity > 0 && _free.Count >= _maxCapacity)
                    break;
                var go = Instantiate();
                go.SetActive(false);
                _free.Push(go);
            }
        }

        /// <summary>收缩：只保留最多 maxKeep 个空闲实例，其余销毁。</summary>
        public void Trim(int maxKeep)
        {
            while (_free.Count > maxKeep)
                UnityEngine.Object.Destroy(_free.Pop());
        }

        /// <summary>清空所有空闲实例。</summary>
        public void Clear()
        {
            while (_free.Count > 0)
                UnityEngine.Object.Destroy(_free.Pop());
        }

        private GameObject Instantiate()
            => _factory();

        private void ResetItem(GameObject go)
        {
            // 零分配：用缓存的 List 收集实现了 IPoolable 的组件并重置
            go.GetComponentsInChildren(true, _poolableBuffer);
            for (int i = 0; i < _poolableBuffer.Count; i++)
                _poolableBuffer[i].Reset();
            _poolableBuffer.Clear();
            _reset?.Invoke(go);
        }
    }
}
