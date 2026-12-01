using System.Collections.Generic;
using UnityEngine;
using ImmortalSect.Framework.Resource;
using ImmortalSect.Game.Components;

namespace ImmortalSect.Presentation.Scene
{
    /// <summary>
    /// 占位美术资源加载器（免费 CC0 占位阶段使用）。
    /// 按约定路径从 Resources 加载 3D 占位模型；找不到返回 null，调用方回退到彩色方块/胶囊。
    ///
    /// 目录约定（放对位置即自动生效，无需改代码；两种结构都支持）：
    ///   Assets/Addressables/Art/Buildings/<key>/<key>.prefab   （每个资源一个文件夹，优先）
    ///   Assets/Addressables/Art/Buildings/<key>.prefab          （平铺，兼容）
    ///   角色 key：disciple / master / beast
    ///   地形 key：rock / water / vein / wildPlant / ruin / land
    /// </summary>
    public static class SectAssets
    {
        private const string Root = "Art/";

        private static readonly Dictionary<string, GameObject> _cache = new Dictionary<string, GameObject>();

        /// <summary>先按「<category>/<key>/<key>」子文件夹加载，回退到「<category>/<key>」平铺；结果缓存。</summary>
        private static GameObject Load(string category, string key)
        {
            string cacheKey = category + "/" + key;
            if (_cache.TryGetValue(cacheKey, out var cached))
                return cached;

            var go = LoadAsset(Root + category + "/" + key + "/" + key);
            if (go == null)
                go = LoadAsset(Root + category + "/" + key);
            if (go != null)
                _cache[cacheKey] = go;
            return go;
        }

        /// <summary>Addressables 优先（address 与 Resources 路径同 key），回退 Resources。</summary>
        private static GameObject LoadAsset(string key)
            => ResourceManager.Instance != null
                ? ResourceManager.Instance.LoadAsset<GameObject>(key)
                : Resources.Load<GameObject>(key);

        public static GameObject LoadBuilding(string buildingKey) => Load("Buildings", buildingKey);
        public static GameObject LoadDisciple() => Load("Characters", "disciple");
        public static GameObject LoadMaster() => Load("Characters", "master");
        public static GameObject LoadBeast() => Load("Characters", "beast");
        public static GameObject LoadProp(string key) => Load("Props", key);

        /// <summary>按 key 加载地形块（如 hex_grass / hex_water / hex_road_A / rock / tree_single_A …）。</summary>
        public static GameObject LoadTerrainBlock(string key) => Load("Terrain", key);
    }
}
