using System;
using System.Collections.Generic;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>
    /// 世界地图六边形地图：随机生成（种子），含湖泊/沃土/矿脉/废墟。
    /// 地图全平（无海拔、无斜坡）；河流/道路暂不生成（地形类型与渲染逻辑保留备用）。
    /// 纯 C#（无 UnityEngine），可单测；同种子同地图。宗门位于中心 (0,0)。
    /// </summary>
    public sealed class HexMapSystem
    {
        private readonly Dictionary<long, HexTile> _tiles = new Dictionary<long, HexTile>();
        private readonly Dictionary<string, HexPos> _ruinSites = new Dictionary<string, HexPos>();
        private int _radius;
        private int _seed;
        private HexPos _spiritSpring;

        public int Radius => _radius;
        public int Seed => _seed;
        public int Count => _tiles.Count;
        public IReadOnlyDictionary<string, HexPos> RuinSites => _ruinSites;
        public HexPos SpiritSpring => _spiritSpring;

        private static long Key(int q, int r) => HexPos.Key(q, r);
        private static void Unkey(long key, out int q, out int r) => HexPos.Unkey(key, out q, out r);

        // ---------------- 生成 ----------------

        public void Generate(int seed, int radius)
        {
            _seed = seed;
            _radius = Math.Max(3, radius);
            _tiles.Clear();
            _ruinSites.Clear();
            var rng = new Random(seed);

            // 1) 铺满半径内所有六边形，初始为 Land（地图全平，无海拔）
            for (int q = -_radius; q <= _radius; q++)
            {
                int rMin = Math.Max(-_radius, -q - _radius);
                int rMax = Math.Min(_radius, -q + _radius);
                for (int r = rMin; r <= rMax; r++)
                    _tiles[Key(q, r)] = new HexTile { Terrain = (byte)HexTerrain.Land };
            }

            // 2) 地形散布（与海拔无关：Rock/Vein/Forest/WildPlant）
            AssignBaseTerrain(rng);

            // 3) 湖泊（远离宗门中心，湖体 + 1 格缓冲在边界内）
            CarveLakes(rng);

            // 4) 湖沿岸 → 沃土
            AssignFertile();

            // 5) 遗迹模板（大殿/山门/掌门洞府/灵泉/废墟散布）
            PlaceRuinTemplate(rng);
        }

        /// <summary>
        /// 生成湖泊：湖体 = water 块；湖边界一圈清为 Land，渲染层按水邻掩码用 coast 块与普通地块衔接。
        /// 地图全平（无海拔约束），湖体 + 边界一圈必须完全在边界内。
        /// </summary>
        private void CarveLakes(Random rng)
        {
            var center = new HexPos(0, 0);
            int lakes = rng.Next(1, 3);
            int placed = 0, guard = 0;
            while (placed < lakes && guard < 500)
            {
                guard++;
                var lake = RandomHex(rng);
                if (lake.DistanceTo(center) < 5)
                    continue; // 远离宗门中心

                int size = rng.Next(2, 4);

                // 湖体 + 边界一圈必须在边界内（保证湖边界能用 coast 块完整衔接）
                int distToEdge = _radius - Math.Max(Math.Abs(lake.Q), Math.Max(Math.Abs(lake.R), Math.Abs(lake.Q + lake.R)));
                if (distToEdge <= size + 1)
                    continue;

                foreach (var p in AllPositions())
                {
                    int d = p.DistanceTo(lake);
                    if (d <= size)
                        SetTerrain(p, HexTerrain.Lake);   // 湖体 = water 块
                    else if (d == size + 1 && GetTile(p).Terrain != (byte)HexTerrain.Lake)
                        SetTerrain(p, HexTerrain.Land);   // 湖边界清为普通地块 → 渲染层放 coast 块
                }
                placed++;
            }
        }

        /// <summary>独立散布地形类型（Rock/Vein/Forest/WildPlant），与海拔无关（地图已全平）。</summary>
        private void AssignBaseTerrain(Random rng)
        {
            // 默认全 Land
            foreach (var k in new List<long>(_tiles.Keys))
            {
                Unkey(k, out int q, out int r);
                var t = _tiles[k];
                t.Terrain = (byte)HexTerrain.Land;
                _tiles[k] = t;
            }

            int total = _tiles.Count;
            ScatterTerrain(HexTerrain.Rock, total / 12, rng);
            ScatterTerrain(HexTerrain.Vein, total / 30, rng);
            ScatterTerrain(HexTerrain.Forest, total / 6, rng);
            ScatterTerrain(HexTerrain.WildPlant, total / 20, rng);
        }

        private void ScatterTerrain(HexTerrain terrain, int count, Random rng)
        {
            for (int i = 0; i < count; i++)
            {
                var p = RandomHex(rng);
                if (GetTile(p).Terrain == (byte)HexTerrain.Land)
                    SetTerrain(p, terrain);
            }
        }

        /// <summary>湖沿岸的 Land → 沃土（可开垦灵田/药圃）。</summary>
        private void AssignFertile()
        {
            var keys = new List<long>(_tiles.Keys);
            foreach (var k in keys)
            {
                Unkey(k, out int q, out int r);
                var pos = new HexPos(q, r);
                var t = _tiles[k];
                if (t.Terrain == (byte)HexTerrain.Land && AdjacentToLake(pos))
                    t.Terrain = (byte)HexTerrain.Fertile;
                _tiles[k] = t;
            }
        }

        private void PlaceRuinTemplate(Random rng)
        {
            var center = new HexPos(0, 0);

            // 中央区清为可建土地（开局局部可建）
            foreach (var k in new List<long>(_tiles.Keys))
            {
                Unkey(k, out int q, out int r);
                if (new HexPos(q, r).DistanceTo(center) <= 3)
                {
                    var t = _tiles[k];
                    if ((HexTerrain)t.Terrain == HexTerrain.Lake)
                        continue; // 不填湖
                    t.Terrain = (byte)HexTerrain.Land;
                    t.Reclaimed = true;
                    t.Buildable = true;
                    _tiles[k] = t;
                }
            }

            // 大殿遗址：中心
            SetTerrain(center, HexTerrain.Ruin);
            _ruinSites[GameConfig.BuildingDaDian] = center;

            // 山门遗址：南方（r 增大方向）
            var gate = new HexPos(0, 3);
            if (Contains(gate)) { SetTerrain(gate, HexTerrain.Ruin); _ruinSites[GameConfig.BuildingShanMen] = gate; }

            // 掌门洞府遗址：西北
            var cave = new HexPos(-2, -2);
            if (Contains(cave)) { SetTerrain(cave, HexTerrain.Ruin); _ruinSites["zhangMenDongFu"] = cave; }

            // 灵泉：东北（水面）
            _spiritSpring = new HexPos(2, -2);
            if (Contains(_spiritSpring)) SetTerrain(_spiritSpring, HexTerrain.Lake);

            // 废墟散布（中央区周边）
            int ruinCount = _radius * 2;
            for (int i = 0; i < ruinCount; i++)
            {
                var p = RandomHex(rng);
                var t = GetTile(p);
                if (p.DistanceTo(center) > 3 && t.Terrain == (byte)HexTerrain.Land)
                    SetTerrain(p, HexTerrain.Ruin);
            }
        }

        // ---------------- 查询 ----------------

        public bool Contains(HexPos p)
            => Math.Abs(p.Q) <= _radius && Math.Abs(p.R) <= _radius && Math.Abs(p.Q + p.R) <= _radius;

        public HexTile GetTile(HexPos p)
            => _tiles.TryGetValue(Key(p.Q, p.R), out var t) ? t : new HexTile { Terrain = (byte)HexTerrain.None };

        public bool TryGetTile(HexPos p, out HexTile tile)
        {
            tile = GetTile(p);
            return _tiles.ContainsKey(Key(p.Q, p.R));
        }

        /// <summary>返回所有地块坐标的**快照列表**（可在遍历时安全修改地图）。</summary>
        public List<HexPos> AllPositions()
        {
            var result = new List<HexPos>(_tiles.Count);
            foreach (var k in _tiles.Keys)
            {
                Unkey(k, out int q, out int r);
                result.Add(new HexPos(q, r));
            }
            return result;
        }

        private HexPos RandomHex(Random rng)
        {
            HexPos p;
            do { p = new HexPos(rng.Next(-_radius, _radius + 1), rng.Next(-_radius, _radius + 1)); }
            while (!Contains(p));
            return p;
        }

        /// <summary>是否与湖泊相邻。</summary>
        private bool AdjacentToLake(HexPos p)
        {
            for (int d = 0; d < 6; d++)
                if ((HexTerrain)GetTile(p.Neighbor(d)).Terrain == HexTerrain.Lake)
                    return true;
            return false;
        }

        // ---------------- 开荒交互 ----------------

        /// <summary>清理废墟/野生灵植/森林 → 土地（产出石料/草药/木材）。</summary>
        public bool Clear(HexPos p, out string resourceKey, out int amount)
        {
            resourceKey = null; amount = 0;
            if (!TryGetTile(p, out var t)) return false;
            if (t.BuildingEntity != 0 || t.Reclaimed) return false;

            var terrain = (HexTerrain)t.Terrain;
            switch (terrain)
            {
                case HexTerrain.WildPlant: resourceKey = GameConfig.ResourceCaoYao; amount = 1; break;
                case HexTerrain.Forest: resourceKey = GameConfig.ResourceShiLiao; amount = 1; break;
                case HexTerrain.Ruin: resourceKey = GameConfig.ResourceShiLiao; amount = 1; break;
                default: return false;
            }

            t.Terrain = (byte)HexTerrain.Land;
            _tiles[Key(p.Q, p.R)] = t;
            EventBus.Publish(new TileChangedEvent(p.Q, p.R));
            return true;
        }

        /// <summary>挖掘岩石/矿脉 → 土地（产出石料/矿石）。</summary>
        public bool Dig(HexPos p, out string resourceKey, out int amount)
        {
            resourceKey = null; amount = 0;
            if (!TryGetTile(p, out var t)) return false;
            if (t.BuildingEntity != 0 || t.Reclaimed) return false;

            var terrain = (HexTerrain)t.Terrain;
            if (terrain == HexTerrain.Rock) { resourceKey = GameConfig.ResourceShiLiao; amount = 2; }
            else if (terrain == HexTerrain.Vein) { resourceKey = GameConfig.ResourceKuangShi; amount = 2; }
            else return false;

            t.Terrain = (byte)HexTerrain.Land;
            _tiles[Key(p.Q, p.R)] = t;
            EventBus.Publish(new TileChangedEvent(p.Q, p.R));
            return true;
        }

        /// <summary>平整土地 → 可建造。</summary>
        public bool Reclaim(HexPos p)
        {
            if (!TryGetTile(p, out var t)) return false;
            if (t.BuildingEntity != 0 || t.Reclaimed) return false;
            if ((HexTerrain)t.Terrain != HexTerrain.Land) return false;
            t.Reclaimed = true;
            t.Buildable = true;
            _tiles[Key(p.Q, p.R)] = t;
            EventBus.Publish(new TileChangedEvent(p.Q, p.R)); // 刷新视觉：去掉环境装饰
            return true;
        }

        // ---------------- 建造 ----------------

        /// <summary>按建筑判断六边形是否可建（灵田/药圃仅沃土；修复仅废墟）。</summary>
        public bool CanBuildAt(HexPos p, string verb, string buildingKey)
        {
            if (!TryGetTile(p, out var t)) return false;
            if (t.BuildingEntity != 0) return false;

            if (verb == "repair")
                return (HexTerrain)t.Terrain == HexTerrain.Ruin;

            // 灵田/药圃只能在沃土开垦
            if (buildingKey == GameConfig.BuildingLingTian || buildingKey == "yaoPu")
                return (HexTerrain)t.Terrain == HexTerrain.Fertile;

            return t.Buildable && (HexTerrain)t.Terrain == HexTerrain.Land;
        }

        public HexPos FindRuinSite(string buildingKey)
        {
            if (_ruinSites.TryGetValue(buildingKey, out var p)) return p;
            return new HexPos(0, 0);
        }

        /// <summary>找离中心最近的可建地块。</summary>
        public HexPos FindFreeBuildableTile(string verb, string buildingKey)
        {
            var center = new HexPos(0, 0);
            HexPos best = default;
            int bestDist = int.MaxValue;
            bool found = false;
            foreach (var p in AllPositions())
            {
                if (!CanBuildAt(p, verb, buildingKey)) continue;
                int d = p.DistanceTo(center);
                if (d < bestDist) { bestDist = d; best = p; found = true; }
            }
            return found ? best : new HexPos(int.MinValue, int.MinValue);
        }

        public bool ClaimTile(HexPos p, int buildingEntity)
        {
            if (!TryGetTile(p, out var t)) return false;
            if (t.BuildingEntity != 0) return false;
            t.BuildingEntity = buildingEntity;
            t.Reclaimed = true;
            t.Buildable = true;
            _tiles[Key(p.Q, p.R)] = t;
            EventBus.Publish(new TileChangedEvent(p.Q, p.R)); // 刷新视觉：去掉环境装饰
            return true;
        }

        public void FreeTile(HexPos p)
        {
            if (!TryGetTile(p, out var t)) return;
            t.BuildingEntity = 0;
            _tiles[Key(p.Q, p.R)] = t;
        }

        private void SetTerrain(HexPos p, HexTerrain terrain)
        {
            if (!Contains(p)) return;
            var t = _tiles[Key(p.Q, p.R)];
            t.Terrain = (byte)terrain;
            if (terrain == HexTerrain.Ruin) { t.Reclaimed = false; t.Buildable = false; }
            _tiles[Key(p.Q, p.R)] = t;
        }
    }
}
