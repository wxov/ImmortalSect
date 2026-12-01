using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>生产系统：按配方推进生产，完成时消耗原料、产出产物并发事件。</summary>
    public sealed class ProductionSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly int _sectEntity;
        private readonly GameConfigData _config;

        public ProductionSystem(EcsWorld world, int sectEntity, GameConfigData config)
        {
            _world = world;
            _sectEntity = sectEntity;
            _config = config;
        }

        public void Run()
        {
            var prodPool = _world.GetPool<ProductionProgress>();
            var sectPool = _world.GetPool<SectState>();

            for (int i = 0; i < prodPool.Count; i++)
            {
                ref var p = ref prodPool.GetRaw(i);
                p.Progress += 1f; // 每 tick 推进 1 天
                if (p.Progress < p.Duration)
                    continue;

                p.Progress = 0f;
                if (!_config.Recipes.TryGetValue(p.RecipeId, out var recipe))
                    continue;

                ref var sect = ref sectPool.Get(_sectEntity);

                // 检查原料
                bool afford = true;
                foreach (var kv in recipe.Input)
                {
                    if (sect.Get(kv.Key) < kv.Value) { afford = false; break; }
                }
                if (!afford)
                    continue; // 原料不足，等待

                foreach (var kv in recipe.Input)
                    sect.Add(kv.Key, -kv.Value);
                foreach (var kv in recipe.Output)
                {
                    sect.Add(kv.Key, kv.Value);
                    EventBus.Publish(new ProductionCompletedEvent(kv.Key, kv.Value));
                }
            }
        }
    }
}
