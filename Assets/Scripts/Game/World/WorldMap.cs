using System.Collections.Generic;
using ImmortalSect.Game.Config;

namespace ImmortalSect.Game.World
{
    /// <summary>
    /// 世界地图（节点式）：节点图 + 迷雾探索。宗门驻地（原点）默认已探索；
    /// 只有「与已探索节点相邻 + 满足境界/声望门槛」的节点才可探索。
    /// </summary>
    public sealed class WorldMap
    {
        private readonly GameConfigData _config;
        private readonly HashSet<string> _explored = new HashSet<string>();

        public WorldMap(GameConfigData config)
        {
            _config = config;
            foreach (var n in config.WorldNodes.Values)
                if (n.Type == "sect")
                    _explored.Add(n.Key);
        }

        public bool IsExplored(string key) => _explored.Contains(key);

        /// <summary>尝试探索节点（要求满足境界/声望门槛，且与已探索节点相邻）。成功返回 true。</summary>
        public bool Explore(string key, int heroRealm, int reputation)
        {
            if (IsExplored(key))
                return true;
            if (!_config.WorldNodes.TryGetValue(key, out var node))
                return false;
            if (heroRealm < node.RequireRealm)
                return false;
            if (reputation < node.RequireReputation)
                return false;

            bool adjacent = node.Type == "sect";
            foreach (var link in node.Links)
                if (IsExplored(link)) { adjacent = true; break; }
            if (!adjacent)
                return false;

            _explored.Add(key);
            return true;
        }
    }
}
