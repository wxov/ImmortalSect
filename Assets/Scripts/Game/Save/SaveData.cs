using System.Collections.Generic;

namespace ImmortalSect.Game.Save
{
    /// <summary>
    /// 存档 DTO（纯数据快照，ECS 状态 ↔ JSON 的中间层）：
    /// 版本化结构，旧档经 SaveSystem.Migrate 逐版本迁移后填充。
    /// v1 = 宗门/弟子/建筑/灵兽；v2 = + 主角（出身/属性/境界/寿元）+ days/savedAt。
    /// </summary>
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        public int Version = CurrentVersion;
        public int SectLevel;
        public int Reputation;
        public Dictionary<string, int> Resources = new Dictionary<string, int>();
        public int Days = 1;
        public string SavedAt = "";

        public List<DiscipleDto> Disciples = new List<DiscipleDto>();
        public List<BuildingDto> Buildings = new List<BuildingDto>();
        public List<BeastDto> Beasts = new List<BeastDto>();

        /// <summary>主角（v2 起；空 = 未创建/旧档默认）。</summary>
        public HeroDto Hero;
    }

    public sealed class DiscipleDto
    {
        public int LingLi, LingGen, HunLi, GenGu, WuXing, TiPo, JiYuan;
        public string Profession = "";
        public int Potential;
        public int RealmId, Layer;
        public float Cultivation;
        public int Lifespan;
        public int State;
        public int Energy, EnergyMax;
        public string ProdRecipe = "";
        public float ProdProgress, ProdDuration;
    }

    public sealed class BuildingDto
    {
        public string Key = "";
        public int Level;
        public int Q = int.MinValue;
        public int R = int.MinValue;
    }

    public sealed class BeastDto
    {
        public int Level;
        public float Growth;
    }

    public sealed class HeroDto
    {
        public string Element = "metal";
        public string Quality = "single";
        public string Identity = "loose";
        public int LingLi, LingGen, HunLi, GenGu, WuXing, TiPo, JiYuan;
        public int RealmId = 1, Layer = 1;
        public float Cultivation;
        public int Lifespan;
    }
}
