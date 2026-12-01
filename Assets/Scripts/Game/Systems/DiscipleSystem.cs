using System;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>弟子系统：招收（生成属性/潜力评级）。弟子行为状态机在 M2 落地。</summary>
    public sealed class DiscipleSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly GameConfigData _config;
        private readonly Random _rng = new Random(GameConfig.GridSeed);

        public DiscipleSystem(EcsWorld world, GameConfigData config) { _world = world; _config = config; }

        /// <summary>招收一波弟子（命令式入口，由 GameState 门面调用）。</summary>
        public void RecruitWave(int count)
        {
            var tagPool = _world.GetPool<DiscipleTag>();
            var attrPool = _world.GetPool<AttributeSet>();
            var potentialPool = _world.GetPool<PotentialLevel>();
            var profPool = _world.GetPool<AssignedProfession>();
            var realmPool = _world.GetPool<Realm>();
            var lifePool = _world.GetPool<Lifespan>();
            var statePool = _world.GetPool<BehaviorState>();
            var energyPool = _world.GetPool<Energy>();

            for (int i = 0; i < count; i++)
            {
                int e = _world.NewEntity();
                tagPool.Add(e);
                attrPool.Add(e) = RandomAttribute();
                potentialPool.Add(e) = new PotentialLevel { Tier = EvaluateTier(attrPool.Get(e)) };
                profPool.Add(e) = new AssignedProfession { Key = string.Empty };
                realmPool.Add(e) = new Realm { RealmId = 1, Layer = 1, Cultivation = 0f };
                lifePool.Add(e) = new Lifespan { Days = _config.InitialLifespanDays, Max = _config.InitialLifespanDays };
                statePool.Add(e) = new BehaviorState { State = 0 };
                energyPool.Add(e) = new Energy { Current = 100, Max = 100 };
                EventBus.Publish(new DiscipleRecruitedEvent(e));
            }
        }

        public void Run() { /* M0：招收为命令式，无每帧逻辑 */ }

        private AttributeSet RandomAttribute()
        {
            return new AttributeSet
            {
                LingLi = _rng.Next(1, 101),
                LingGen = _rng.Next(1, 101),
                HunLi = _rng.Next(1, 101),
                GenGu = _rng.Next(1, 101),
                WuXing = _rng.Next(1, 101),
                TiPo = _rng.Next(1, 101),
                JiYuan = _rng.Next(1, 101),
            };
        }

        private int EvaluateTier(AttributeSet a)
        {
            int total = a.Total;
            if (total >= 580) return 5; // 橙
            if (total >= 480) return 4; // 红
            if (total >= 380) return 3; // 金
            if (total >= 280) return 2; // 紫
            if (total >= 180) return 1; // 蓝
            return 0;                    // 绿
        }
    }
}
