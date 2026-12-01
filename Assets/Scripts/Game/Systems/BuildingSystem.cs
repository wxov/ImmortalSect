using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>建筑系统：建造（扣除灵石、占位地块、施工计时、建成）、升级、容量。升级在 M2。</summary>
    public sealed class BuildingSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world;
        private readonly int _sectEntity;
        private readonly GameConfigData _config;
        private readonly HexMapSystem _hex;

        public BuildingSystem(EcsWorld world, int sectEntity, GameConfigData config, HexMapSystem hex)
        {
            _world = world;
            _sectEntity = sectEntity;
            _config = config;
            _hex = hex;
        }

        /// <summary>开始建造（扣除灵石、占用空地、创建建筑实体进入施工）。成功返回实体 id，失败返回 0。</summary>
        public int StartBuild(string buildingKey)
        {
            if (!_config.Buildings.TryGetValue(buildingKey, out var info))
                return 0;
            if (FindBuilding(buildingKey) != 0) // 每种建筑一座（升级在 M2）
                return 0;

            HexPos pos;
            if (info.Verb == "repair")
            {
                pos = _hex.FindRuinSite(buildingKey);
                if (!_hex.CanBuildAt(pos, info.Verb, buildingKey))
                    return 0;
            }
            else
            {
                pos = _hex.FindFreeBuildableTile(info.Verb, buildingKey);
                if (pos.Q == int.MinValue || pos.R == int.MinValue) // 哨兵值：未找到（Q 可能为负数，不能用 <0 判断）
                    return 0;
            }

            return StartBuildAt(buildingKey, pos);
        }

        /// <summary>在指定六边形地块开始建造（表现层点选地块下单）。</summary>
        public int StartBuildAt(string buildingKey, HexPos pos)
        {
            if (!_config.Buildings.TryGetValue(buildingKey, out var info))
                return 0;
            if (FindBuilding(buildingKey) != 0)
                return 0;
            if (!_hex.CanBuildAt(pos, info.Verb, buildingKey))
                return 0;

            var sectPool = _world.GetPool<SectState>();
            ref var sect = ref sectPool.Get(_sectEntity);
            if (!sect.TrySpend(GameConfig.ResourceLingShi, info.CostLingShi))
                return 0;

            int e = _world.NewEntity();
            _world.GetPool<BuildingTag>().Add(e);
            _world.GetPool<BuildingType>().Add(e) = new BuildingType { Key = buildingKey };
            _world.GetPool<BuildingLevel>().Add(e) = new BuildingLevel { Level = 0 };
            _world.GetPool<HexPos>().Add(e) = pos;
            _world.GetPool<ConstructionProgress>().Add(e) = new ConstructionProgress { Progress = 0f, Duration = info.BuildTime, Building = true };
            _world.GetPool<Capacity>().Add(e) = new Capacity { Max = info.CapacityPerLevel };
            _hex.ClaimTile(pos, e);
            return e;
        }

        /// <summary>升级建筑（已建成才可升级，成本/耗时随等级递增）。成功返回实体 id，失败返回 0。</summary>
        public int StartUpgrade(string buildingKey)
        {
            if (!_config.Buildings.TryGetValue(buildingKey, out var info))
                return 0;
            int e = FindBuilding(buildingKey);
            if (e == 0)
                return 0;

            int level = _world.GetPool<BuildingLevel>().Get(e).Level;
            if (level < 1)
                return 0;

            ref var c = ref _world.GetPool<ConstructionProgress>().Get(e);
            if (c.Building)
                return 0; // 已在施工

            int cost = info.CostLingShi * (level + 1);
            ref var sect = ref _world.GetPool<SectState>().Get(_sectEntity);
            if (!sect.TrySpend(GameConfig.ResourceLingShi, cost))
                return 0;

            c.Building = true;
            c.Progress = 0f;
            c.Duration = info.BuildTime + level;
            return e;
        }

        public void Run()
        {
            var constrPool = _world.GetPool<ConstructionProgress>();
            var levelPool = _world.GetPool<BuildingLevel>();
            var typePool = _world.GetPool<BuildingType>();

            for (int i = 0; i < constrPool.Count; i++)
            {
                int e = constrPool.GetEntity(i);
                ref var c = ref constrPool.GetRaw(i);
                if (!c.Building)
                    continue;

                c.Progress += 1f; // 每 tick 推进 1 天
                if (c.Progress < c.Duration)
                    continue;

                c.Building = false;
                levelPool.Get(e).Level++;

                // 刷新工位容量（容量 = 每级容量 × 等级）
                int level = levelPool.Get(e).Level;
                var key = typePool.Get(e).Key;
                if (_config.Buildings.TryGetValue(key, out var bInfo))
                    _world.GetPool<Capacity>().Get(e).Max = bInfo.CapacityPerLevel * level;

                ref var sect = ref _world.GetPool<SectState>().Get(_sectEntity);
                sect.Reputation += GameConfig.BuildingReputationReward;
                EventBus.Publish(new BuildingBuiltEvent(e, key));
            }
        }

        /// <summary>按建筑键查找建筑实体（0=不存在）。</summary>
        public int FindBuilding(string buildingKey)
        {
            var tagPool = _world.GetPool<BuildingTag>();
            var typePool = _world.GetPool<BuildingType>();
            for (int i = 0; i < tagPool.Count; i++)
            {
                int e = tagPool.GetEntity(i);
                if (typePool.Get(e).Key == buildingKey)
                    return e;
            }
            return 0;
        }
    }
}
