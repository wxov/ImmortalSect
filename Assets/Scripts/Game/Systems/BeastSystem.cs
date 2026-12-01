using ImmortalSect.Core.Ecs;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;

namespace ImmortalSect.Game.Systems
{
    /// <summary>御兽系统：驯养灵兽（创建实体），灵兽每日成长、满 100 升级（上限 5 级）。</summary>
    public sealed class BeastSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly GameConfigData _config;

        public BeastSystem(EcsWorld world, GameConfigData config) { _world = world; _config = config; }

        public int TameBeast()
        {
            int e = _world.NewEntity();
            _world.GetPool<BeastTag>().Add(e);
            _world.GetPool<BeastLevel>().Add(e) = new BeastLevel { Level = 1 };
            _world.GetPool<BeastGrowth>().Add(e) = new BeastGrowth { Progress = 0f };
            return e;
        }

        public void Run()
        {
            var levelPool = _world.GetPool<BeastLevel>();
            var growthPool = _world.GetPool<BeastGrowth>();

            for (int i = 0; i < growthPool.Count; i++)
            {
                int e = growthPool.GetEntity(i);
                ref var g = ref growthPool.GetRaw(i);
                g.Progress += _config.BeastGrowthPerDay;
                if (g.Progress < 100f)
                    continue;

                g.Progress = 0f;
                ref var lv = ref levelPool.Get(e);
                if (lv.Level < 5)
                    lv.Level++;
            }
        }
    }
}
