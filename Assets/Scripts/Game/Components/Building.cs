namespace ImmortalSect.Game.Components
{
    public struct BuildingTag { }

    /// <summary>建筑键（对应建筑表 key，如 daDian/shanMen/lingTian）。</summary>
    public struct BuildingType { public string Key; }

    /// <summary>建筑等级：0=未建，1+=已建（升级在 M2）。</summary>
    public struct BuildingLevel { public int Level; }

    /// <summary>施工进度（Building=true 表示建造中）。</summary>
    public struct ConstructionProgress { public float Progress; public float Duration; public bool Building; }
}
