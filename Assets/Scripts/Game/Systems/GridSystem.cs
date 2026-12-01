using System;
using System.Collections.Generic;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
#pragma warning disable 0618 // 本文件整体已废弃，内部仍引用废弃的方形类型
    /// <summary>
    /// 宗门网格地块系统：种子 + 遗迹模板生成地图（同种子同地图），
    /// 提供开垦/清理/挖掘/建造占位/可建判断。纯 C#（无 UnityEngine），可单测。
    /// </summary>
    [Obsolete("方形网格已废弃，改用 HexMapSystem。")]
    public sealed class GridSystem
    {
        public const int MinSize = 48;
        public const int MaxSize = 96;

        private GridTile[] _tiles;
        private int _width;
        private int _height;
        private int _seed;

        // 遗迹模板定位：修复类建筑 key → 遗址地块
        private readonly Dictionary<string, GridPos> _ruinSites = new Dictionary<string, GridPos>();
        private GridPos _spiritSpring;

        public int Width => _width;
        public int Height => _height;
        public int Seed => _seed;
        public IReadOnlyDictionary<string, GridPos> RuinSites => _ruinSites;
        public GridPos SpiritSpring => _spiritSpring;

        /// <summary>按宗门等级推算地图尺寸（0 星 48 → 9 星 96）。</summary>
        public static int MapSizeForLevel(int sectLevel)
        {
            if (sectLevel <= 0) return MinSize;
            if (sectLevel <= 3) return 64;
            if (sectLevel <= 6) return 80;
            return MaxSize;
        }

        public void Generate(int seed, int size)
        {
            _seed = seed;
            size = Math.Max(MinSize, Math.Min(MaxSize, size));
            _width = size;
            _height = size;
            _tiles = new GridTile[size * size];
            _ruinSites.Clear();

            var rng = new Random(seed);

            // 1) 全部土地（未开垦）
            for (int i = 0; i < _tiles.Length; i++)
                _tiles[i] = new GridTile { Terrain = (byte)TerrainType.Land };

            // 2) 边界山壁（天然边界）
            for (int x = 0; x < size; x++)
                for (int z = 0; z < size; z++)
                    if (x == 0 || z == 0 || x == size - 1 || z == size - 1)
                        SetTerrain(x, z, TerrainType.Rock);

            // 3) 散布地形/资源
            Scatter(TerrainType.Rock, size * size / 16, rng);
            Scatter(TerrainType.Vein, size * size / 45, rng);
            Scatter(TerrainType.WildPlant, size * size / 28, rng);
            Scatter(TerrainType.Water, size * size / 70, rng);

            // 4) 遗迹模板（大殿/山门/掌门洞府遗址 + 灵泉 + 废墟）
            PlaceRuinTemplate(rng);
        }

        public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < _width && z < _height;

        public GridTile GetTile(int x, int z)
        {
            if (!InBounds(x, z)) return default;
            return _tiles[z * _width + x];
        }

        public bool TryGetTile(int x, int z, out GridTile tile)
        {
            tile = GetTile(x, z);
            return InBounds(x, z);
        }

        // ---- 开荒交互 ----

        /// <summary>清理废墟/杂草：废墟→石料、野生灵植→草药，变为土地（待开垦）。</summary>
        public bool Clear(int x, int z, out string resourceKey, out int amount)
        {
            resourceKey = null; amount = 0;
            if (!InBounds(x, z)) return false;
            ref var t = ref TileRef(x, z);
            if (t.BuildingEntity != 0 || t.Reclaimed) return false;

            var terrain = (TerrainType)t.Terrain;
            if (terrain == TerrainType.WildPlant) { resourceKey = GameConfig.ResourceCaoYao; amount = 1; }
            else if (terrain == TerrainType.Ruin) { resourceKey = GameConfig.ResourceShiLiao; amount = 1; }
            else return false;

            t.Terrain = (byte)TerrainType.Land;
            EventBus.Publish(new TileChangedEvent(x, z));
            return true;
        }

        /// <summary>开垦：把平整土地变为可建造地块。</summary>
        public bool Reclaim(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            ref var t = ref TileRef(x, z);
            if (t.BuildingEntity != 0 || t.Reclaimed) return false;
            if ((TerrainType)t.Terrain != TerrainType.Land) return false;
            t.Reclaimed = true;
            t.Buildable = true;
            return true;
        }

        /// <summary>挖掘：岩石→石料、矿脉→矿石，变为土地（待开垦）。</summary>
        public bool Dig(int x, int z, out string resourceKey, out int amount)
        {
            resourceKey = null; amount = 0;
            if (!InBounds(x, z)) return false;
            ref var t = ref TileRef(x, z);
            if (t.BuildingEntity != 0 || t.Reclaimed) return false;

            var terrain = (TerrainType)t.Terrain;
            if (terrain == TerrainType.Rock) { resourceKey = GameConfig.ResourceShiLiao; amount = 2; }
            else if (terrain == TerrainType.Vein) { resourceKey = GameConfig.ResourceKuangShi; amount = 2; }
            else return false;

            t.Terrain = (byte)TerrainType.Land;
            EventBus.Publish(new TileChangedEvent(x, z));
            return true;
        }

        // ---- 建造占位 ----

        /// <summary>按建筑动词判断地块是否可建（修复→废墟遗址；新建/开垦→已开垦土地）。</summary>
        public bool CanBuildAt(int x, int z, string verb)
        {
            if (!InBounds(x, z)) return false;
            var t = GetTile(x, z);
            if (t.BuildingEntity != 0) return false;
            if (verb == "repair")
                return (TerrainType)t.Terrain == TerrainType.Ruin;
            return t.Buildable && (TerrainType)t.Terrain == TerrainType.Land;
        }

        /// <summary>修复类建筑的原址（遗址模板定位；未配置则退回地图中心）。</summary>
        public GridPos FindRuinSite(string buildingKey)
        {
            if (_ruinSites.TryGetValue(buildingKey, out var p))
                return p;
            return new GridPos(_width / 2, _height / 2);
        }

        /// <summary>寻找最靠近地图中心的可建空地（无则返回 (-1,-1)）。</summary>
        public GridPos FindFreeBuildableTile(string verb)
        {
            int cx = _width / 2, cz = _height / 2;
            int bestDist = int.MaxValue;
            var best = new GridPos(-1, -1);
            for (int z = 0; z < _height; z++)
                for (int x = 0; x < _width; x++)
                    if (CanBuildAt(x, z, verb))
                    {
                        int dx = x - cx, dz = z - cz;
                        int d = dx * dx + dz * dz;
                        if (d < bestDist) { bestDist = d; best = new GridPos(x, z); }
                    }
            return best;
        }

        public bool ClaimTile(int x, int z, int buildingEntity)
        {
            if (!InBounds(x, z)) return false;
            ref var t = ref TileRef(x, z);
            if (t.BuildingEntity != 0) return false;
            t.BuildingEntity = buildingEntity;
            t.Reclaimed = true;
            t.Buildable = true;
            return true;
        }

        public void FreeTile(int x, int z)
        {
            if (!InBounds(x, z)) return;
            ref var t = ref TileRef(x, z);
            t.BuildingEntity = 0;
        }

        public int ReclaimedCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _tiles.Length; i++)
                    if (_tiles[i].Reclaimed) c++;
                return c;
            }
        }

        // ---- 内部 ----

        private ref GridTile TileRef(int x, int z) => ref _tiles[z * _width + x];

        private void SetTerrain(int x, int z, TerrainType type)
        {
            ref var t = ref TileRef(x, z);
            t.Terrain = (byte)type;
            t.Reclaimed = false;
            t.Buildable = false;
            t.BuildingEntity = 0;
        }

        private void Scatter(TerrainType type, int count, Random rng)
        {
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(1, _width - 1);
                int z = rng.Next(1, _height - 1);
                if (GetTile(x, z).Terrain == (byte)TerrainType.Land)
                    SetTerrain(x, z, type);
            }
        }

        private void Stamp(TerrainType type, int cx, int cz, int w, int d)
        {
            for (int x = cx - w / 2; x <= cx + w / 2; x++)
                for (int z = cz - d / 2; z <= cz + d / 2; z++)
                    if (InBounds(x, z))
                        SetTerrain(x, z, type);
        }

        private void PlaceRuinTemplate(Random rng)
        {
            int size = _width;
            int cx = size / 2;
            int cz = size / 2;

            // 中央区清为已开垦土地（开局局部可建，约占 20%）
            for (int x = cx - 6; x <= cx + 6; x++)
                for (int z = cz - 6; z <= cz + 6; z++)
                {
                    if (!InBounds(x, z)) continue;
                    var t = GetTile(x, z);
                    if (t.Terrain == (byte)TerrainType.Water) continue;
                    ref var r = ref TileRef(x, z);
                    r.Terrain = (byte)TerrainType.Land;
                    r.Reclaimed = true;
                    r.Buildable = true;
                }

            // 大殿遗址：中央 3×3（修复）
            Stamp(TerrainType.Ruin, cx, cz, 3, 3);
            _ruinSites[GameConfig.BuildingDaDian] = new GridPos(cx, cz);

            // 山门遗址：南侧（Z 增大方向）
            int gateZ = cz + size / 4;
            Stamp(TerrainType.Ruin, cx, gateZ, 3, 1);
            _ruinSites[GameConfig.BuildingShanMen] = new GridPos(cx, gateZ);

            // 掌门洞府遗址：西北
            int caveX = cx - size / 4;
            int caveZ = cz - size / 4;
            Stamp(TerrainType.Ruin, caveX, caveZ, 2, 2);
            _ruinSites["zhangMenDongFu"] = new GridPos(caveX, caveZ);

            // 灵泉：东北侧（宗门命脉，水域）
            _spiritSpring = new GridPos(cx + size / 5, cz - size / 5);
            SetTerrain(_spiritSpring.X, _spiritSpring.Z, TerrainType.Water);

            // 废墟散布（中央区周边，供清理开荒）
            int ruinCount = size / 3;
            for (int i = 0; i < ruinCount; i++)
            {
                int x = rng.Next(2, size - 2);
                int z = rng.Next(2, size - 2);
                if (GetTile(x, z).Terrain == (byte)TerrainType.Land
                    && Math.Abs(x - cx) > 3 && Math.Abs(z - cz) > 3)
                    SetTerrain(x, z, TerrainType.Ruin);
            }
        }
    }
#pragma warning restore 0618
}
