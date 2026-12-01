using System;
using System.Collections.Generic;
using System.Linq;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>工作订单：一次可被弟子执行的施工/采集/开垦任务。</summary>
    public sealed class WorkOrder
    {
        public int Id;
        public string Type;
        public string TargetId;
        public int Priority;         // 1~5，越大越优先
        public float WorkRequired;
        public float WorkDone;
        public int AssignedDisciple; // 0=未分配
        public bool Done;
        public HexPos TargetPos;    // 工地六边形坐标（int.MinValue=无坐标）
    }

    /// <summary>
    /// 工作订单系统：空闲弟子按优先级接单，执行时推进工作并消耗精力；完成发事件；精力耗尽则休息恢复。
    /// </summary>
    public sealed class WorkOrderSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly List<WorkOrder> _orders = new List<WorkOrder>();
        private readonly List<string> _completedTargets = new List<string>();
        private int _nextId = 1;

        public WorkOrderSystem(EcsWorld world) { _world = world; }

        public int AddOrder(string type, string targetId, int priority, float work)
            => AddOrder(type, targetId, priority, work, new HexPos(int.MinValue, int.MinValue));

        public int AddOrder(string type, string targetId, int priority, float work, HexPos targetPos)
        {
            var o = new WorkOrder { Id = _nextId++, Type = type, TargetId = targetId, Priority = priority, WorkRequired = work, WorkDone = 0f, AssignedDisciple = 0, Done = false, TargetPos = targetPos };
            _orders.Add(o);
            return o.Id;
        }

        /// <summary>查询某弟子当前被分配的工地坐标（无则返回 false）。</summary>
        public bool TryGetAssignedTarget(int discipleEntity, out HexPos pos)
        {
            for (int i = 0; i < _orders.Count; i++)
            {
                var o = _orders[i];
                if (!o.Done && o.AssignedDisciple == discipleEntity)
                {
                    pos = o.TargetPos;
                    return true;
                }
            }
            pos = default;
            return false;
        }

        public int PendingCount => _orders.Count(o => !o.Done && o.AssignedDisciple == 0);
        public int CompletedCount => _orders.Count(o => o.Done);
        public IReadOnlyList<string> CompletedTargets => _completedTargets;

        public void Run()
        {
            var statePool = _world.GetPool<BehaviorState>();
            var energyPool = _world.GetPool<Energy>();

            // 1) 空闲弟子按优先级接单
            var pending = _orders.Where(o => !o.Done && o.AssignedDisciple == 0)
                                 .OrderByDescending(o => o.Priority).ToList();
            foreach (var order in pending)
            {
                int idle = FindIdleDisciple(statePool, energyPool);
                if (idle == 0) break;
                order.AssignedDisciple = idle;
                statePool.Get(idle).State = 1; // 工作
            }

            // 2) 推进工作、消耗精力
            foreach (var o in _orders)
            {
                if (o.Done) continue;
                int d = o.AssignedDisciple;
                if (d == 0) continue;

                ref var energy = ref energyPool.Get(d);
                if (energy.Current <= 0)
                {
                    statePool.Get(d).State = 2; // 休息
                    continue;
                }

                o.WorkDone += 1f;
                energy.Current -= 1;
                if (o.WorkDone >= o.WorkRequired)
                {
                    o.Done = true;
                    o.AssignedDisciple = 0;
                    statePool.Get(d).State = 0; // 待命
                    _completedTargets.Add(o.TargetId);
                    EventBus.Publish(new WorkOrderCompletedEvent(o.Id, o.Type, o.TargetId));
                }
            }

            // 3) 休息恢复精力
            for (int i = 0; i < statePool.Count; i++)
            {
                int e = statePool.GetEntity(i);
                if (statePool.Get(e).State != 2)
                    continue;
                ref var energy = ref energyPool.Get(e);
                energy.Current = Math.Min(energy.Max, energy.Current + 5);
                if (energy.Current >= energy.Max)
                    statePool.Get(e).State = 0;
            }
        }

        private int FindIdleDisciple(EcsPool<BehaviorState> statePool, EcsPool<Energy> energyPool)
        {
            for (int i = 0; i < statePool.Count; i++)
            {
                int e = statePool.GetEntity(i);
                if (statePool.Get(e).State == 0 && energyPool.Get(e).Current > 0)
                    return e;
            }
            return 0;
        }
    }
}
