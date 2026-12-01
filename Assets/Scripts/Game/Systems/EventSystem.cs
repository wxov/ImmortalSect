using System;
using System.Linq;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>随机事件系统：按固定间隔加权抽取事件，应用资源增减效果。</summary>
    public sealed class EventSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly int _sectEntity;
        private readonly GameConfigData _config;
        private readonly Random _rng = new Random(20261113);
        private int _tick;

        public int TriggeredCount { get; private set; }

        /// <summary>事件间隔缩放（难度：普通 1.0 / 困难 0.8 / 地狱 0.6）。</summary>
        public float IntervalScale { get; set; } = 1f;

        public EventSystem(EcsWorld world, int sectEntity, GameConfigData config)
        {
            _world = world;
            _sectEntity = sectEntity;
            _config = config;
        }

        public void Run()
        {
            _tick++;
            int interval = Math.Max(1, (int)(GameConfig.EventIntervalDays * IntervalScale));
            if (_tick % interval != 0)
                return;
            Roll();
        }

        private void Roll()
        {
            if (_config.Events.Count == 0)
                return;

            int total = _config.Events.Sum(e => e.Weight);
            int roll = _rng.Next(total);
            EventInfo chosen = null;
            int acc = 0;
            foreach (var e in _config.Events)
            {
                acc += e.Weight;
                if (roll < acc) { chosen = e; break; }
            }
            if (chosen == null)
                return;

            ref var sect = ref _world.GetPool<SectState>().Get(_sectEntity);
            foreach (var kv in chosen.Effects)
                sect.Add(kv.Key, kv.Value);

            TriggeredCount++;
            EventBus.Publish(new EventTriggeredEvent(chosen.Key, chosen.Name));
        }
    }
}
