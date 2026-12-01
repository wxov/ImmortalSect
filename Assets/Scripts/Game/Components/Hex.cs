using System;

namespace ImmortalSect.Game.Components
{
    /// <summary>六边形地块地形（宗门小世界 + 世界大世界共用）。</summary>
    public enum HexTerrain : byte
    {
        Fertile = 0,   // 沃土（可开垦灵田/药圃）
        Land = 1,      // 普通土地（可建）
        Rock = 2,      // 山地/岩石（可挖掘）
        Vein = 3,      // 矿脉（可挖掘产矿石）
        River = 4,     // 河流（不可建）
        WildPlant = 5, // 野生灵植（可采集/开垦）
        Ruin = 6,      // 废墟（可清理/修复）
        Road = 7,      // 道路（通行/连接）
        Forest = 8,    // 森林（可采集木材）
        RiverCrossing = 9, // 道路与河流交叉（不可建）
        Lake = 10,     // 湖泊（不可建，湖心/岸边另算）
        None = 255,    // 越界/无效地块（哨兵）
    }

    /// <summary>六边形轴向坐标（q, r，尖顶朝上）。</summary>
    public struct HexPos
    {
        public int Q;
        public int R;

        public HexPos(int q, int r) { Q = q; R = r; }

        public static bool operator ==(HexPos a, HexPos b) => a.Q == b.Q && a.R == b.R;
        public static bool operator !=(HexPos a, HexPos b) => !(a == b);
        public override bool Equals(object obj) => obj is HexPos p && p == this;
        public override int GetHashCode() => (Q * 397) ^ R;
        public override string ToString() => $"({Q},{R})";

        /// <summary>六个邻居方向（轴向，尖顶）。</summary>
        public static readonly HexPos[] Directions =
        {
            new HexPos(1, 0), new HexPos(1, -1), new HexPos(0, -1),
            new HexPos(-1, 0), new HexPos(-1, 1), new HexPos(0, 1),
        };

        public HexPos Neighbor(int dir) => new HexPos(Q + Directions[dir].Q, R + Directions[dir].R);

        /// <summary>轴向距离（六边形格数）。</summary>
        public int DistanceTo(HexPos o)
        {
            int dq = Q - o.Q;
            int dr = R - o.R;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
        }

        /// <summary>把六边形坐标打包为 64 位键（高 32 位 Q，低 32 位 R），供字典使用。</summary>
        public static long Key(int q, int r) => ((long)q << 32) ^ (uint)r;

        /// <summary>从 64 位键解出六边形坐标。</summary>
        public static void Unkey(long key, out int q, out int r)
        {
            q = (int)(key >> 32);
            r = (int)(uint)key;
        }
    }

    /// <summary>六边形地块数据（地图全平：无海拔/高低差字段，Y 恒为 0）。</summary>
    public struct HexTile
    {
        public byte Terrain;        // HexTerrain
        public bool Reclaimed;      // 已平整（可建）
        public bool Buildable;      // 可建
        public int BuildingEntity;  // 占据的建筑实体 id（0=无）
    }
}
