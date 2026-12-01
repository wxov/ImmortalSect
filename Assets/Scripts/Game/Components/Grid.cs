using System;

namespace ImmortalSect.Game.Components
{
    /// <summary>宗门场景地块地形类型（1 米 = 1 地块）。</summary>
    [Obsolete("方形网格已废弃，改用六边形 HexTerrain / HexMapSystem。")]
    public enum TerrainType : byte
    {
        Land = 0,      // 土地（可开垦/可建）
        Rock = 1,      // 山体/岩石（可挖掘，不可建）
        Water = 2,     // 水域/灵泉（不可建，灵泉是宗门命脉）
        Vein = 3,      // 矿脉（可挖掘，产出矿石）
        WildPlant = 4, // 野生灵植（可采集 / 开垦为灵田）
        Ruin = 5,      // 废墟遗迹（可清理 / 修复）
    }

    /// <summary>网格地块：地形 + 开垦状态 + 可建状态 + 占位建筑。</summary>
    [Obsolete("方形网格已废弃，改用六边形 HexTile / HexMapSystem。")]
    public struct GridTile
    {
        public byte Terrain;        // TerrainType
        public bool Reclaimed;      // 是否已开垦（平整为可建地）
        public bool Buildable;      // 是否可建（开垦后的土地）
        public int BuildingEntity;  // 占据此地块的建筑实体 id（0 = 无）
    }

    /// <summary>网格坐标（X 东西向，Z 南北向）。</summary>
    [Obsolete("方形网格已废弃，改用六边形 HexPos。")]
    public struct GridPos
    {
        public int X;
        public int Z;

        public GridPos(int x, int z) { X = x; Z = z; }

        public static bool operator ==(GridPos a, GridPos b) => a.X == b.X && a.Z == b.Z;
        public static bool operator !=(GridPos a, GridPos b) => !(a == b);
        public override bool Equals(object obj) => obj is GridPos p && p == this;
        public override int GetHashCode() => (X * 397) ^ Z;
    }

    /// <summary>建筑工位容量：已分派弟子数 / 上限。</summary>
    public struct Capacity
    {
        public int Max;
    }
}
