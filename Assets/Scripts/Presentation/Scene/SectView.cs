using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using ImmortalSect.Core.Events;
using ImmortalSect.Framework;
using ImmortalSect.Framework.Pool;
using ImmortalSect.Game;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Presentation.Scene
{
    /// <summary>
    /// 宗门场景表现（六边形地形）：六边形地块（地形块 + 装饰，地图全平）+ 建筑按 HexPos 摆放 + 弟子/主角。
    /// 视觉同步采用轮询（每帧读取 GameState）。
    /// </summary>
    public sealed class SectView : MonoBehaviour
    {
        private GameBoot _boot;
        private readonly Dictionary<long, HexVisual> _hexVisuals = new Dictionary<long, HexVisual>();
        // 地形块对象池（Framework/Pool）：按 key 分池，一个 Prefab 一个池
        private GameObjectPoolRegistry _blockPools;
        // 模型块三级分类：world →（地块 | 装饰）→ 实际预制体实例
        private Transform _worldRoot;
        private Transform _tileRoot;
        private Transform _decoRoot;
        private readonly HashSet<long> _streamNeeded = new HashSet<long>();
        private readonly List<long> _streamRemove = new List<long>();
        private Camera _cam;
        private int _streamFrame;

        [Header("地块流式加载")]
        public int tileBuffer = 4;            // 相机可见范围外的缓冲格数（缓冲区仍有地块）
        public int streamUpdateInterval = 4;  // 每 N 帧重新计算一次可见范围
        public int poolKeepPerKey = 8;        // 对象池每种地形块的最大缓存数（超出直接销毁，避免冗余模型堆积）
        private readonly Dictionary<string, GameObject> _buildingVisuals = new Dictionary<string, GameObject>();
        private readonly Dictionary<int, GameObject> _discipleVisuals = new Dictionary<int, GameObject>();
        private readonly HashSet<string> _prefabBuildings = new HashSet<string>();
        private readonly HashSet<int> _prefabDisciples = new HashSet<int>();
        private readonly Dictionary<int, GameObject> _constructionBars = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> _statusBubbles = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, Renderer> _statusBubbleRenderers = new Dictionary<int, Renderer>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private Material _statusBubbleMaterial;
        private GameObject _heroVisual;
        private Mesh _hexMesh; // 扁平六边形（缺地形块时的回退）

        /// <summary>单个地块的可视化：基础地形块 + 装饰块（均为对象池实例，无冗余根节点）。</summary>
        private struct HexVisual
        {
            public GameObject Base;
            public string BaseKey;
            public GameObject Deco;
            public string DecoKey;
        }

        private static long Pack(HexPos p) => HexPos.Key(p.Q, p.R);

        private void Awake()
        {
            // 字段初始化器不能引用实例成员（CS0236），改在 Awake 装配对象池
            _blockPools = new GameObjectPoolRegistry(CreateBlock);
        }

        private void Start()
        {
            _boot = GetComponent<GameBoot>();
            if (_boot?.Game == null)
                return;

            if (GetComponent<SectCameraController>() == null)
                gameObject.AddComponent<SectCameraController>();

            BuildGroundAndNavMesh();
            _cam = Camera.main;
            // 默认相机在宗门位置（原点）：先流式生成宗门周边地块，避免开局瞬时生成整张地图。
            StreamTiles(new HexPos(0, 0), true);
        }

        private void OnEnable() => EventBus.Subscribe<TileChangedEvent>(OnTileChanged);
        private void OnDisable() => EventBus.Unsubscribe<TileChangedEvent>(OnTileChanged);

        private void OnTileChanged(TileChangedEvent e)
        {
            if (_boot?.Game == null)
                return;
            RefreshHexTile(new HexPos(e.X, e.Z)); // X=Q, Z=R
        }

        private void Update()
        {
            if (_boot?.Game == null)
                return;
            SyncBuildings();
            SyncDisciples();
            SyncHero();
            StreamTiles(default, false);
        }

        // ---- 地面 + 寻路 ----

        private void BuildGroundAndNavMesh()
        {
            var g = _boot.Game;
            float extent = HexGeometry.Width * (g.HexMap.Radius + g.HexMap.Radius * 0.5f);

            // 隐身平面：只用于 NavMesh 寻路 + 地块点选 Raycast。
            // 注意：不能关 Renderer（否则 NavMeshSurface 不收集该物体），改用全透明材质隐藏。
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "NavMeshPickPlane";
            ground.transform.position = new Vector3(0f, -0.05f, 0f);
            ground.transform.localScale = new Vector3(extent * 0.2f, 1f, extent * 0.14f); // Plane 默认 10 单位

            var r = ground.GetComponent<Renderer>();
            if (r != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var mat = new Material(shader);
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0f)); // 全透明
                r.sharedMaterial = mat;
            }

            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.BuildNavMesh();
        }

        // ---- 六边形地形（使用 Art/Terrain 地形块） ----

        // 装饰变体池（按地块坐标哈希确定性选取，保证流式生成/回收后一致）
        private static readonly string[] RockDecor =
            { "rock", "rock_single_A", "rock_single_B", "rock_single_C", "rock_single_D", "rock_single_E" };
        private static readonly string[] ForestDecor =
            { "trees_A_small", "trees_A_medium", "trees_A_large", "trees_B_small", "trees_B_medium", "tree_single_A", "tree_single_B" };
        private static readonly string[] WaterDecor =
            { "waterlily_A", "waterlily_B", "waterplant_A", "waterplant_B", "waterplant_C" };
        private static readonly string[] HillDecor =
            { "hill_single_A", "hill_single_B", "hill_single_C", "hills_A", "hills_B", "hills_C" };
        private static readonly string[] HillTreeDecor =
            { "hills_A_trees", "hills_B_trees", "hills_C_trees" };
        private static readonly string[] MountainDecor =
            { "mountain_A", "mountain_B", "mountain_C",
              "mountain_A_grass", "mountain_B_grass", "mountain_C_grass",
              "mountain_A_grass_trees", "mountain_B_grass_trees", "mountain_C_grass_trees" };
        private static readonly string[] LoneTreeDecor = { "tree_single_A", "tree_single_B" };
        private static readonly string[] CloudDecor = { "cloud_small", "cloud_big" };

        private const float CloudHeight = 5f; // 云装饰漂浮高度

        /// <summary>按地形 + 坐标哈希选装饰块（确定性；含孤树/山丘/山/云等环境点缀）。</summary>
        private static string DecorationKey(HexTile t, HexPos p)
        {
            int h = TileHash(p);
            var terrain = (HexTerrain)t.Terrain;
            switch (terrain)
            {
                case HexTerrain.Rock:
                    return h % 10 < 2
                        ? MountainDecor[h % MountainDecor.Length]   // 约 20% 岩石地块升级为山
                        : RockDecor[h % RockDecor.Length];
                case HexTerrain.Vein:
                    return "vein";
                case HexTerrain.Forest:
                    return h % 10 < 1
                        ? HillTreeDecor[h % HillTreeDecor.Length]   // 约 10% 森林地块改为带树山丘
                        : ForestDecor[h % ForestDecor.Length];
                case HexTerrain.WildPlant:
                    return "wildPlant";
                case HexTerrain.Ruin:
                    return "ruin";
                case HexTerrain.Land:
                    if (t.Reclaimed) return null; // 已平整（可建）地块不放环境装饰，避免与建筑冲突
                    if (h % 1000 < 5) return CloudDecor[h % CloudDecor.Length];      // 约 0.5% 云
                    if (h % 100 < 4) return LoneTreeDecor[h % LoneTreeDecor.Length]; // 约 4% 孤树
                    if (h % 100 < 6) return HillDecor[h % HillDecor.Length];         // 约 2% 山丘
                    return null;
                case HexTerrain.Fertile:
                    if (h % 1000 < 5) return CloudDecor[h % CloudDecor.Length];      // 约 0.5% 云
                    if (h % 100 < 8) return LoneTreeDecor[h % LoneTreeDecor.Length]; // 约 8% 孤树（沃土更茂盛）
                    return null;
                case HexTerrain.River:
                case HexTerrain.Lake:
                    return h % 10 < 3 ? WaterDecor[h % WaterDecor.Length] : null; // 约 30% 水面装饰
                default:
                    return null;
            }
        }

        /// <summary>地块坐标 → 稳定非负哈希（装饰变体 / waterless 选取用）。</summary>
        private static int TileHash(HexPos p)
        {
            unchecked
            {
                int h = (int)((p.Q * 0x9E3779B1) ^ (p.R * 0x85EBCA77));
                h = (h ^ (h >> 13)) * 0x5BD1E995;
                return (h ^ (h >> 15)) & 0x7FFFFFFF;
            }
        }

        // 掩码 → 变体（bit d = 边 d 连接）。道路/河流与海岸同为 N↔S 镜像（边 d → 6-d）。
        private static readonly Dictionary<int, string> RiverTileByMask = new Dictionary<int, string>
        {
            [9] = "hex_river_A", [5] = "hex_river_B", [3] = "hex_river_C",
            [21] = "hex_river_D", [13] = "hex_river_E", [25] = "hex_river_F",
            [35] = "hex_river_G", [43] = "hex_river_H", [54] = "hex_river_I",
            [57] = "hex_river_J", [55] = "hex_river_K", [63] = "hex_river_L",
        };

        private static readonly Dictionary<int, string> RoadTileByMask = new Dictionary<int, string>
        {
            [9] = "hex_road_A", [5] = "hex_road_B", [3] = "hex_road_C",
            [21] = "hex_road_D", [13] = "hex_road_E", [25] = "hex_road_F",
            [35] = "hex_road_G", [43] = "hex_road_H", [54] = "hex_road_I",
            [57] = "hex_road_J", [55] = "hex_road_K", [63] = "hex_road_L",
            [1] = "hex_road_M",
        };

        // 底块：按连通掩码精确选择（2 段式带旋转对齐），找不到时回退统一块。
        // 地图全平：不再有斜坡块；河流/海岸按坐标哈希随机选用 waterless（干涸）变体，朝向与原变体一致。
        private (string key, int rotY) ChooseBaseTile(HexPos p, HexTile t)
        {
            var terrain = (HexTerrain)t.Terrain;
            switch (terrain)
            {
                case HexTerrain.River:
                {
                    int mask = RiverMask(p);
                    // 端点（源头/湖口）：并入湖面方向，让河道朝向湖面
                    if (PopCount(mask) <= 1)
                    {
                        mask |= LakeMask(p);
                        if (PopCount(mask) <= 1)
                        {
                            // 源头/孤立段（无湖）：直河 A 对齐唯一连接方向（无连接则默认朝向）
                            int d = PopCount(mask) == 1 ? FirstEdge(mask) : 0;
                            string k = !AdjacentToLake(p) && Waterless("hex_river_A", p) ? "hex_river_A_waterless" : "hex_river_A";
                            return (k, d * 60);
                        }
                    }

                    (string key, int rotY) seg = PopCount(mask) == 2
                        ? RiverSegmentTile(mask)
                        : RiverTileRotated(mask);
                    if (seg.key == null)
                        return ("hex_river_A", 0); // 兜底（理论不触发）
                    return !AdjacentToLake(p) && Waterless(seg.key, p)
                        ? (seg.key + "_waterless", seg.rotY) : seg;
                }
                case HexTerrain.Lake:
                    return ("hex_water", 0); // 湖面
                case HexTerrain.RiverCrossing:
                    return RiverCrossingTile(p);
                case HexTerrain.Road:
                {
                    int mask = RoadMask(p);
                    if (mask == 0)
                        return ("hex_road_A", 0);
                    if (PopCount(mask) == 2)
                        return RoadSegmentTile(mask);
                    return RoadTileByMask.TryGetValue(mask, out var v) ? (v, 0) : ("hex_road_A", 0);
                }
                case HexTerrain.Land:
                case HexTerrain.Fertile:
                {
                    // 海岸块只衔接湖泊；河流岸边保持普通地块，不放 coast/water
                    int lake = LakeMask(p);
                    if (lake != 0)
                    {
                        var coast = CoastTile(lake);
                        if (coast.key != null)
                            return coast; // 湖泊岸边始终有水，不用干涸变体
                    }
                    return ("hex_grass", 0);
                }
                default:
                    return ("hex_grass", 0);
            }
        }

        /// <summary>约 20% 概率选干涸（waterless）河流变体（朝向一致，见 KayKit地形块朝向映射.md）；湖泊岸边不使用。</summary>
        private static bool Waterless(string key, HexPos p)
        {
            if (!key.StartsWith("hex_river"))
                return false;
            return TileHash(p) % 10 < 2;
        }

        /// <summary>是否与湖泊相邻。湖泊岸边始终有水，不使用干涸（waterless）变体。</summary>
        private bool AdjacentToLake(HexPos p)
        {
            var g = _boot.Game;
            for (int d = 0; d < 6; d++)
                if ((HexTerrain)g.HexMap.GetTile(p.Neighbor(d)).Terrain == HexTerrain.Lake)
                    return true;
            return false;
        }

        // 河流连通：邻居为 River 或 RiverCrossing
        private int RiverMask(HexPos p)
        {
            var g = _boot.Game;
            int mask = 0;
            for (int d = 0; d < 6; d++)
            {
                var tt = (HexTerrain)g.HexMap.GetTile(p.Neighbor(d)).Terrain;
                if (tt == HexTerrain.River || tt == HexTerrain.RiverCrossing)
                    mask |= 1 << d;
            }
            return mask;
        }

        // 道路连通：邻居为 Road 或 RiverCrossing
        private int RoadMask(HexPos p)
        {
            var g = _boot.Game;
            int mask = 0;
            for (int d = 0; d < 6; d++)
            {
                var tt = (HexTerrain)g.HexMap.GetTile(p.Neighbor(d)).Terrain;
                if (tt == HexTerrain.Road || tt == HexTerrain.RiverCrossing)
                    mask |= 1 << d;
            }
            return mask;
        }

        // 邻居中的湖泊方向掩码（湖岸衔接 + 河流端点朝向湖面用）
        private int LakeMask(HexPos p)
        {
            var g = _boot.Game;
            int mask = 0;
            for (int d = 0; d < 6; d++)
            {
                var tt = (HexTerrain)g.HexMap.GetTile(p.Neighbor(d)).Terrain;
                if (tt == HexTerrain.Lake)
                    mask |= 1 << d;
            }
            return mask;
        }

        // 道路与河流交叉：河流走 0,3（E-W），道路走 2,5（A）或 1,4（B）
        private (string key, int rotY) RiverCrossingTile(HexPos p)
        {
            var g = _boot.Game;
            int riverMask = 0, roadMask = 0;
            for (int d = 0; d < 6; d++)
            {
                var tt = (HexTerrain)g.HexMap.GetTile(p.Neighbor(d)).Terrain;
                if (tt == HexTerrain.River || tt == HexTerrain.Lake)
                    riverMask |= 1 << d;
                else if (tt == HexTerrain.Road || tt == HexTerrain.RiverCrossing)
                    roadMask |= 1 << d;
            }

            int b1 = -1, r1 = -1;
            for (int d = 0; d < 6; d++)
            {
                if ((riverMask & (1 << d)) != 0 && b1 < 0) b1 = d;
                if ((roadMask & (1 << d)) != 0 && r1 < 0) r1 = d;
            }
            if (b1 < 0 || r1 < 0)
                return ("hex_river_crossing_A", 0);

            int offset = (r1 - b1 + 6) % 6;
            string key = (offset == 2 || offset == 4) ? "hex_river_crossing_A" : "hex_river_crossing_B";
            return (key, b1 * 60);
        }

        // 两段式（2 条边）河流：直河 A、宽弯 B、紧弯 C（道路/河流为 N↔S 镜像）
        private static (string, int) RiverSegmentTile(int mask)
        {
            int b1 = -1, b2 = -1;
            for (int d = 0; d < 6; d++)
                if ((mask & (1 << d)) != 0) { if (b1 < 0) b1 = d; else b2 = d; }

            int diff = (b2 - b1 + 6) % 6;
            if (diff == 3) return ("hex_river_A", b1 * 60);             // 直河（对边）
            if (diff == 2) return ("hex_river_B", b1 * 60);             // 宽弯（0→2）
            if (diff == 1) return ("hex_river_C", b1 * 60);             // 紧弯（0→1）
            if (diff == 4) return ("hex_river_B", (b1 + 4) % 6 * 60);   // 宽弯镜像（0→4）
            return ("hex_river_C", (b1 + 5) % 6 * 60);                  // 紧弯镜像（0→5，diff==5）
        }

        private static (string, int) RoadSegmentTile(int mask)
        {
            int b1 = -1, b2 = -1;
            for (int d = 0; d < 6; d++)
                if ((mask & (1 << d)) != 0) { if (b1 < 0) b1 = d; else b2 = d; }

            int diff = (b2 - b1 + 6) % 6;
            if (diff == 3) return ("hex_road_A", b1 * 60);             // 直路（对边）
            if (diff == 2) return ("hex_road_B", b1 * 60);             // 宽弯（0→2）
            if (diff == 1) return ("hex_road_C", b1 * 60);             // 紧弯（0→1）
            if (diff == 4) return ("hex_road_B", (b1 + 4) % 6 * 60);   // 宽弯镜像（0→4）
            return ("hex_road_C", (b1 + 5) % 6 * 60);                  // 紧弯镜像（0→5，diff==5）
        }

        /// <summary>旋转匹配河流交汇变体（D~L 的任意朝向）。</summary>
        private (string key, int rotY) RiverTileRotated(int mask)
        {
            for (int rot = 0; rot < 6; rot++)
                foreach (var kv in RiverTileByMask)
                    if (RotateMask(kv.Key, rot) == mask)
                        return (kv.Value, rot * 60);
            return (null, 0);
        }

        private static int FirstEdge(int mask)
        {
            for (int d = 0; d < 6; d++)
                if ((mask & (1 << d)) != 0)
                    return d;
            return 0;
        }

        private static int RotateMask(int mask, int steps)
        {
            int result = 0;
            for (int d = 0; d < 6; d++)
                if ((mask & (1 << d)) != 0)
                    result |= 1 << (((d + steps) % 6 + 6) % 6);
            return result;
        }

        private static int PopCount(int x)
        {
            int c = 0;
            while (x != 0) { x &= x - 1; c++; }
            return c;
        }

        // 岸边：取水邻掩码里最长的一段连续水边（1~4 边 → coast_A~D），
        // 旋转使海岸块的水边对齐到实际水邻方向（变体水边：A=4，B=4,5，C=3,4,5，D=2,3,4,5）。
        private (string key, int rotY) CoastTile(int waterMask)
        {
            if (waterMask == 0)
                return (null, 0);

            int bestLen = 0, bestStart = 0;
            for (int d = 0; d < 6; d++)
            {
                if ((waterMask & (1 << d)) == 0)
                    continue;
                int len = 1;
                while (len < 6 && (waterMask & (1 << ((d + len) % 6))) != 0)
                    len++;
                if (len > bestLen) { bestLen = len; bestStart = d; }
            }

            string key;
            switch (bestLen)
            {
                case 1: key = "hex_coast_A"; break;
                case 2: key = "hex_coast_B"; break;
                case 3: key = "hex_coast_C"; break;
                default: key = "hex_coast_D"; break; // ≥4 边
            }

            int patternStart = bestLen == 1 ? 4 : bestLen == 2 ? 4 : bestLen == 3 ? 3 : 2;
            int rot = (bestStart - patternStart + 6) % 6;
            return (key, rot * 60);
        }

        /// <summary>相机裁剪 + 对象池：只生成「相机可见范围 + 缓冲区」内的地块，其余归还对象池。</summary>
        private void StreamTiles(HexPos focus, bool force)
        {
            if (!force)
            {
                _streamFrame++;
                if (_streamFrame % Mathf.Max(1, streamUpdateInterval) != 0)
                    return;
                if (_cam == null) _cam = Camera.main;
                if (_cam == null) return;
                focus = CameraGroundFocus();
            }

            var map = _boot.Game.HexMap;
            int mapRadius = map.Radius;

            // 可见半径：相机到地面焦点的距离换算成六边形格数，乘 1.5 余量再加缓冲区。
            float dist = _cam != null
                ? Vector3.Distance(_cam.transform.position, HexGeometry.ToWorld(focus, 0f))
                : HexGeometry.Width * 6f;
            int visibleRadius = Mathf.CeilToInt(dist / HexGeometry.Width * 1.5f) + tileBuffer;
            visibleRadius = Mathf.Clamp(visibleRadius, 4, mapRadius + 1);

            // 需要的坐标集合（六边形距离 ≤ visibleRadius，且在边界内）
            _streamNeeded.Clear();
            for (int dq = -visibleRadius; dq <= visibleRadius; dq++)
            {
                int drMin = Mathf.Max(-visibleRadius, -dq - visibleRadius);
                int drMax = Mathf.Min(visibleRadius, -dq + visibleRadius);
                for (int dr = drMin; dr <= drMax; dr++)
                {
                    var p = new HexPos(focus.Q + dq, focus.R + dr);
                    if (map.Contains(p))
                        _streamNeeded.Add(Pack(p));
                }
            }

            // 移除超出范围的地块 → 归还对象池
            _streamRemove.Clear();
            foreach (var k in _hexVisuals.Keys)
                if (!_streamNeeded.Contains(k))
                    _streamRemove.Add(k);
            foreach (var k in _streamRemove)
                ReleaseTileVisual(k);

            // 新增缺失的地块 → 从对象池取 / 即时生成
            foreach (var k in _streamNeeded)
                if (!_hexVisuals.ContainsKey(k))
                {
                    HexPos.Unkey(k, out int q, out int r);
                    var p = new HexPos(q, r);
                    BuildTileVisual(p, map.GetTile(p));
                }
        }

        /// <summary>计算相机视线落在地面（y=0）的六边形坐标，作为裁剪中心。</summary>
        private HexPos CameraGroundFocus()
        {
            Vector3 camPos = _cam.transform.position;
            Vector3 fwd = _cam.transform.forward;
            if (fwd.y >= -0.0001f)
                fwd = Vector3.down;
            float t = fwd.y < 0f ? -camPos.y / fwd.y : 0f;
            if (t < 0f) t = 0f;
            return HexGeometry.FromWorld(camPos + fwd * t);
        }

        /// <summary>生成单个地块（基础地形块 + 装饰块，直接取自对象池），登记到 _hexVisuals 以便高亮/回收。</summary>
        private void BuildTileVisual(HexPos p, HexTile t)
        {
            long k = Pack(p);
            if (_hexVisuals.ContainsKey(k))
                return;

            var world = HexGeometry.ToWorld(p, 0f); // 地图全平，Y 恒为 0

            var (baseKey, rotY) = ChooseBaseTile(p, t);
            var baseGo = AcquireBlock(baseKey, world);
            baseGo.transform.rotation = rotY != 0
                ? Quaternion.Euler(0f, rotY, 0f) // 按朝向旋转对齐
                : Quaternion.identity;

            string decoKey = DecorationKey(t, p);
            GameObject deco = null;
            if (decoKey != null)
            {
                var decoPos = world;
                bool isCloud = decoKey.StartsWith("cloud");
                if (isCloud)
                    decoPos += new Vector3(0f, CloudHeight, 0f); // 云漂浮在空中
                deco = AcquireBlock(decoKey, decoPos);
                deco.transform.rotation = isCloud
                    ? Quaternion.identity
                    : Quaternion.Euler(0f, (TileHash(p) % 6) * 60f, 0f); // 确定性随机朝向
            }

            _hexVisuals[k] = new HexVisual
            {
                Base = baseGo,
                BaseKey = baseKey,
                Deco = deco,
                DecoKey = decoKey,
            };
        }

        /// <summary>回收地块：基础/装饰块全部归还对象池。</summary>
        private void ReleaseTileVisual(long k)
        {
            if (!_hexVisuals.TryGetValue(k, out var visual))
                return;
            ReleaseBlock(visual.BaseKey, visual.Base);
            if (!string.IsNullOrEmpty(visual.DecoKey))
                ReleaseBlock(visual.DecoKey, visual.Deco);
            _hexVisuals.Remove(k);
        }

        private void RefreshHexTile(HexPos p)
        {
            long k = Pack(p);
            if (!_hexVisuals.ContainsKey(k))
                return; // 未在流式范围内；数据已更新，下次流式生成时读取最新地块
            ReleaseTileVisual(k);
            BuildTileVisual(p, _boot.Game.HexMap.GetTile(p));
        }

        /// <summary>高亮/取消高亮某六边形地块（着色其基础/装饰块的所有渲染器）。</summary>
        public void HighlightHex(HexPos p, Color tint, bool on)
        {
            if (!_hexVisuals.TryGetValue(Pack(p), out var visual))
                return;
            ApplyTint(visual.Base, tint, on);
            ApplyTint(visual.Deco, tint, on);
        }

        private static void ApplyTint(GameObject go, Color tint, bool on)
        {
            if (go == null)
                return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (on)
                {
                    var mpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", tint);
                    r.SetPropertyBlock(mpb);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }

        /// <summary>模型块三级分类：world →（地块 | 装饰）→ 实际预制体实例。</summary>
        private void EnsureHierarchy()
        {
            if (_worldRoot != null)
                return;
            _worldRoot = new GameObject("world").transform;
            _tileRoot = new GameObject("地块").transform;
            _tileRoot.SetParent(_worldRoot, false);
            _decoRoot = new GameObject("装饰").transform;
            _decoRoot.SetParent(_worldRoot, false);
        }

        /// <summary>地块（hex_* 底块）归「地块」，其余（树/石/山/云/水草等）归「装饰」。</summary>
        private static bool IsTileBlock(string key) => key.StartsWith("hex");

        /// <summary>对象池注册表（Awake 装配；防御性惰性兜底，避免生命周期顺序问题）。</summary>
        private GameObjectPoolRegistry BlockPools
            => _blockPools ?? (_blockPools = new GameObjectPoolRegistry(CreateBlock));

        /// <summary>从对象池取地形块（按 key 分池；缺资源回退为扁平彩色六边形）。</summary>
        private GameObject AcquireBlock(string key, Vector3 world)
        {
            EnsureHierarchy();
            var parent = IsTileBlock(key) ? _tileRoot : _decoRoot;
            var pool = BlockPools.GetPool(key, parent, ClearBlockHighlight, poolKeepPerKey);
            return pool.Get(world, Quaternion.identity);
        }

        /// <summary>把地形块归还对象池（隐藏、复位父级并清除高亮；超出空闲上限自动销毁）。</summary>
        private void ReleaseBlock(string key, GameObject block)
        {
            if (block == null)
                return;
            BlockPools.GetPool(key).Release(block);
        }

        /// <summary>清除地块高亮（选中/悬停）残留的材质属性块，避免复用时带色。</summary>
        private static void ClearBlockHighlight(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(null);
        }

        /// <summary>按 key 创建地形块实例（预制体缺失时回退扁平彩色六边形），供对象池工厂使用。</summary>
        private GameObject CreateBlock(string key)
        {
            var parent = IsTileBlock(key) ? _tileRoot : _decoRoot;
            var prefab = SectAssets.LoadTerrainBlock(key);
            if (prefab != null)
            {
                var go = Instantiate(prefab, parent);
                go.name = "Block_" + key;
                return go;
            }

            // 回退：扁平彩色六边形
            var flat = CreateFlatHex(Vector3.zero, FallbackColor(key));
            flat.transform.SetParent(parent, false);
            return flat;
        }

        private GameObject CreateFlatHex(Vector3 world, Color color)
        {
            EnsureHexMesh();
            var go = new GameObject("FlatHex");
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _hexMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mr.sharedMaterial = new Material(shader) { color = color };
            go.transform.position = world;
            return go;
        }

        private void EnsureHexMesh()
        {
            if (_hexMesh != null)
                return;
            var verts = new List<Vector3> { Vector3.zero };
            for (int i = 0; i < 6; i++)
            {
                float angle = 60f * i - 30f;
                verts.Add(new Vector3(HexGeometry.Size * Mathf.Cos(angle * Mathf.Deg2Rad), 0f, HexGeometry.Size * Mathf.Sin(angle * Mathf.Deg2Rad)));
            }
            var tris = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                int a = 0, b = i + 1, c = (i + 1) % 6 + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
            _hexMesh = new Mesh { name = "UnitHex" };
            _hexMesh.SetVertices(verts);
            _hexMesh.SetTriangles(tris, 0);
            _hexMesh.RecalculateBounds();
        }

        private static Color FallbackColor(string key)
        {
            if (key.StartsWith("hex_river") || key == "hex_water") return new Color(0.2f, 0.46f, 0.85f);
            if (key.StartsWith("hex_road")) return new Color(0.75f, 0.7f, 0.55f);
            if (key.StartsWith("hex_coast")) return new Color(0.62f, 0.72f, 0.5f);
            if (key.StartsWith("hex_grass")) return new Color(0.36f, 0.62f, 0.35f);
            switch (key)
            {
                case "rock": return new Color(0.46f, 0.46f, 0.5f);
                case "vein": return new Color(0.38f, 0.3f, 0.45f);
                case "mountain_A": return new Color(0.5f, 0.5f, 0.52f);
                case "trees_A_small": return new Color(0.18f, 0.45f, 0.23f);
                case "wildPlant": return new Color(0.3f, 0.74f, 0.32f);
                case "ruin": return new Color(0.56f, 0.46f, 0.33f);
                default: return new Color(0.36f, 0.62f, 0.35f);
            }
        }

        // ---- 建筑同步 ----

        private void SyncBuildings()
        {
            var g = _boot.Game;
            var tagPool = g.World.GetPool<BuildingTag>();
            var typePool = g.World.GetPool<BuildingType>();
            var levelPool = g.World.GetPool<BuildingLevel>();
            var posPool = g.World.GetPool<HexPos>();
            var constrPool = g.World.GetPool<ConstructionProgress>();

            for (int i = 0; i < tagPool.Count; i++)
            {
                int e = tagPool.GetEntity(i);
                string key = typePool.Get(e).Key;
                var pos = posPool.Has(e) ? posPool.Get(e) : default;

                if (!_buildingVisuals.TryGetValue(key, out var go))
                {
                    var prefab = SectAssets.LoadBuilding(key);
                    if (prefab != null)
                    {
                        go = Instantiate(prefab);
                        go.name = "Building_" + key;
                        _prefabBuildings.Add(key);
                    }
                    else
                    {
                        go = CreateColoredPrimitive(PrimitiveType.Cube, "Building_" + key, new Vector3(1.4f, 1.4f, 1.4f), BuildingColor(key));
                    }
                    _buildingVisuals[key] = go;
                }

                bool building = constrPool.Has(e) && constrPool.Get(e).Building;
                float progress = 0f;
                if (building)
                {
                    var c = constrPool.Get(e);
                    progress = c.Duration > 0f ? Mathf.Clamp01(c.Progress / c.Duration) : 0f;
                }

                var world = HexGeometry.ToWorld(pos, 0f); // 地图全平，建筑不随海拔抬升

                if (building)
                    UpdateConstructionBar(e, world + new Vector3(0f, 1.7f, 0f), progress);
                else
                    RemoveConstructionBar(e);

                if (_prefabBuildings.Contains(key))
                {
                    go.transform.position = world;
                    continue;
                }

                if (building)
                {
                    go.transform.localScale = new Vector3(1.4f, 0.6f, 1.4f);
                    go.transform.position = world + new Vector3(0f, 0.3f, 0f);
                    SetColor(go, new Color(0.6f, 0.55f, 0.5f));
                }
                else
                {
                    int level = levelPool.Get(e).Level;
                    float h = 1.1f + level * 0.15f;
                    go.transform.localScale = new Vector3(1.4f, h, 1.4f);
                    go.transform.position = world + new Vector3(0f, h * 0.5f, 0f);
                    SetColor(go, BuildingColor(key));
                }
            }
        }

        // ---- 弟子同步 ----

        private void SyncDisciples()
        {
            var g = _boot.Game;
            var potPool = g.World.GetPool<PotentialLevel>();

            for (int i = 0; i < g.DiscipleCount; i++)
            {
                int e = g.GetDisciple(i);
                if (!_discipleVisuals.TryGetValue(e, out var go))
                {
                    var prefab = SectAssets.LoadDisciple();
                    if (prefab != null)
                    {
                        go = Instantiate(prefab);
                        go.name = "Disciple_" + e;
                        go.transform.position = HexGeometry.ToWorld(new HexPos((i % 7) - 3, (i / 7) - 1), 0f);
                        _prefabDisciples.Add(e);
                    }
                    else
                    {
                        int tier = potPool.Has(e) ? potPool.Get(e).Tier : 0;
                        go = CreateColoredPrimitive(PrimitiveType.Capsule, "Disciple_" + e, new Vector3(0.5f, 1f, 0.5f), PotentialColor(tier));
                        go.transform.position = HexGeometry.ToWorld(new HexPos((i % 7) - 3, (i / 7) - 1), 0.5f);
                    }
                    _discipleVisuals[e] = go;
                }

                var agent = go.GetComponent<NavMeshAgent>();
                if (agent == null)
                {
                    agent = go.AddComponent<NavMeshAgent>();
                    agent.radius = 0.35f;
                    agent.speed = 2f;
                    agent.acceleration = 8f;
                    agent.baseOffset = _prefabDisciples.Contains(e) ? 0f : 0.5f;
                }

                if (agent.isOnNavMesh && (!agent.hasPath || agent.remainingDistance < 0.5f))
                    agent.SetDestination(NewWanderTarget());

                var statePool = g.World.GetPool<BehaviorState>();
                int state = statePool.Has(e) ? statePool.Get(e).State : 0;
                UpdateStatusBubble(e, go, state);
            }
        }

        private Vector3 NewWanderTarget()
        {
            var p = new HexPos(Random.Range(-5, 6), Random.Range(-5, 6));
            return HexGeometry.ToWorld(p, 0f);
        }

        // ---- 主角（掌门） ----

        private void SyncHero()
        {
            var g = _boot.Game;
            var heroPool = g.World.GetPool<HeroTag>();
            if (heroPool.Count == 0)
            {
                if (_heroVisual != null)
                {
                    Destroy(_heroVisual);
                    _heroVisual = null;
                }
                return;
            }

            if (_heroVisual == null)
            {
                var prefab = SectAssets.LoadMaster();
                if (prefab != null)
                {
                    _heroVisual = Instantiate(prefab);
                    _heroVisual.name = "Hero";
                    _heroVisual.transform.position = HexGeometry.ToWorld(new HexPos(0, 0), 0f);
                }
                else
                {
                    _heroVisual = CreateColoredPrimitive(PrimitiveType.Capsule, "Hero", new Vector3(0.55f, 1.1f, 0.55f), new Color(1f, 0.85f, 0.3f));
                    _heroVisual.transform.position = HexGeometry.ToWorld(new HexPos(0, 0), 0.55f);
                }
            }

            var agent = _heroVisual.GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                agent = _heroVisual.AddComponent<NavMeshAgent>();
                agent.radius = 0.35f;
                agent.speed = 2.5f;
                agent.acceleration = 8f;
                agent.baseOffset = 0.55f;
            }
            if (agent.isOnNavMesh && (!agent.hasPath || agent.remainingDistance < 0.5f))
                agent.SetDestination(NewWanderTarget());
        }

        // ---- 施工进度条 ----

        private void UpdateConstructionBar(int buildingEntity, Vector3 pos, float progress)
        {
            if (!_constructionBars.TryGetValue(buildingEntity, out var bar) || bar == null)
            {
                bar = CreateProgressBar();
                _constructionBars[buildingEntity] = bar;
            }
            bar.transform.position = pos;
            var fill = bar.transform.Find("Fill");
            if (fill != null)
            {
                float p = Mathf.Clamp01(progress);
                fill.localScale = new Vector3(1.6f * p, 0.06f, 0.06f);
                fill.localPosition = new Vector3(-0.8f + 0.8f * p, 0.015f, 0f);
            }
        }

        private void RemoveConstructionBar(int buildingEntity)
        {
            if (_constructionBars.TryGetValue(buildingEntity, out var bar) && bar != null)
                Destroy(bar);
            _constructionBars.Remove(buildingEntity);
        }

        private static GameObject CreateProgressBar()
        {
            var root = new GameObject("ConstructionBar");

            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name = "Bg";
            bg.transform.SetParent(root.transform, false);
            bg.transform.localScale = new Vector3(1.6f, 0.08f, 0.08f);
            SetUniqueColor(bg, new Color(0.12f, 0.12f, 0.16f));
            var bgCol = bg.GetComponent<Collider>();
            if (bgCol != null) Destroy(bgCol);

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "Fill";
            fill.transform.SetParent(root.transform, false);
            fill.transform.localScale = new Vector3(0f, 0.06f, 0.06f);
            fill.transform.localPosition = new Vector3(-0.8f, 0.015f, 0f);
            SetUniqueColor(fill, new Color(0.4f, 0.95f, 0.45f));
            var fillCol = fill.GetComponent<Collider>();
            if (fillCol != null) Destroy(fillCol);

            return root;
        }

        // ---- 弟子状态气泡 ----

        private void UpdateStatusBubble(int discipleEntity, GameObject disciple, int state)
        {
            if (!_statusBubbleRenderers.TryGetValue(discipleEntity, out var renderer) || renderer == null)
            {
                var bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bubble.name = "Status_" + discipleEntity;
                bubble.transform.localScale = Vector3.one * 0.26f;
                var col = bubble.GetComponent<Collider>();
                if (col != null) Destroy(col);

                renderer = bubble.GetComponent<Renderer>();
                if (_statusBubbleMaterial == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    _statusBubbleMaterial = new Material(shader);
                }
                renderer.sharedMaterial = _statusBubbleMaterial; // 共享材质，用 MPB 区分颜色
                _statusBubbles[discipleEntity] = bubble;
                _statusBubbleRenderers[discipleEntity] = renderer;
            }

            var bubbleGo = _statusBubbles[discipleEntity];
            bubbleGo.transform.position = disciple.transform.position + new Vector3(0f, 1.2f, 0f);
            Color c;
            switch (state)
            {
                case 1: c = new Color(1f, 0.8f, 0.2f); break;
                case 2: c = new Color(0.4f, 0.6f, 1f); break;
                default: c = new Color(0.35f, 0.9f, 0.45f); break;
            }
            var mpb = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, c);
            renderer.SetPropertyBlock(mpb);
        }

        // ---- 工具 ----

        private static GameObject CreateColoredPrimitive(PrimitiveType type, string name, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var mat = new Material(shader);
                mat.color = color;
                r.sharedMaterial = mat;
            }
            return go;
        }

        private static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null)
                r.sharedMaterial.color = color;
        }

        private static void SetUniqueColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null)
                return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = color;
            r.sharedMaterial = mat;
        }

        private Color BuildingColor(string key)
        {
            string type = _boot.Game.Config.Buildings.TryGetValue(key, out var info) ? info.Type : "";
            switch (type)
            {
                case "core": return new Color(0.85f, 0.3f, 0.3f);
                case "cultivation": return new Color(0.6f, 0.3f, 0.85f);
                case "production": return new Color(0.3f, 0.7f, 0.35f);
                case "gathering": return new Color(0.5f, 0.5f, 0.55f);
                case "defense": return new Color(0.75f, 0.2f, 0.2f);
                case "living": return new Color(1f, 0.6f, 0.2f);
                case "logistics": return new Color(0.9f, 0.8f, 0.3f);
                case "foreign": return new Color(0.2f, 0.7f, 0.75f);
                default: return new Color(0.5f, 0.5f, 0.55f);
            }
        }

        private static Color PotentialColor(int tier)
        {
            switch (tier)
            {
                case 1: return new Color(0.3f, 0.5f, 1f);
                case 2: return new Color(0.6f, 0.3f, 1f);
                case 3: return new Color(1f, 0.8f, 0.2f);
                case 4: return new Color(1f, 0.3f, 0.3f);
                case 5: return new Color(1f, 0.6f, 0.1f);
                default: return new Color(0.3f, 0.8f, 0.4f);
            }
        }
    }
}

