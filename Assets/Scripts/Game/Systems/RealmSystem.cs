using System;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>
    /// 弟子成长：每日累积修为，满 100 突破（成功率按境界配置），失败回退；寿元每日递减，归零坐化。
    /// 渡劫/走火入魔/转世在 M2 细化。
    /// </summary>
    public sealed class RealmSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly GameConfigData _config;
        private readonly Random _rng = new Random(20261112);

        public RealmSystem(EcsWorld world, GameConfigData config)
        {
            _world = world;
            _config = config;
        }

        public void Run()
        {
            var realmPool = _world.GetPool<Realm>();
            var lifePool = _world.GetPool<Lifespan>();

            for (int i = realmPool.Count - 1; i >= 0; i--)
            {
                int e = realmPool.GetEntity(i);
                ref var realm = ref realmPool.GetRaw(i);

                realm.Cultivation += GameConfig.CultivationPerDay;
                if (realm.Cultivation >= 100f)
                {
                    if (_rng.NextDouble() < BreakthroughBase(realm.RealmId))
                    {
                        int layers = _config.Realms.TryGetValue(realm.RealmId, out var info) ? info.Layers : 1;
                        if (realm.Layer < layers)
                            realm.Layer++;
                        else { realm.RealmId++; realm.Layer = 1; }
                        EventBus.Publish(new BreakthroughEvent(e, realm.RealmId, realm.Layer));
                        realm.Cultivation = 0f;
                    }
                    else
                    {
                        realm.Cultivation = 50f; // 失败回退一半
                    }
                }

                if (lifePool.Has(e))
                {
                    ref var life = ref lifePool.Get(e);
                    life.Days--;
                    if (life.Days <= 0)
                    {
                        _world.DelEntity(e);
                        EventBus.Publish(new DiscipleDeathEvent(e));
                    }
                }
            }
        }

        private float BreakthroughBase(int realmId)
        {
            return _config.Realms.TryGetValue(realmId, out var info) ? info.BreakthroughBase : 0.5f;
        }
    }
}
