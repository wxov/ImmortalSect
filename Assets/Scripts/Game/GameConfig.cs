namespace ImmortalSect.Game
{
    /// <summary>
    /// 结构键与引擎胶水常量（资源 / 建筑 / 职业 / 配方 / 语言 / 地图结构）。
    /// 玩法数值一律走 Data/Config（Excel 导出）；缺配置时的回退默认在 GameConfigData.cs。
    /// </summary>
    public static class GameConfig
    {
        public const string ResourceLingZhi = "lingZhi";
        public const string ResourceLingShi = "lingShi";
        public const string ResourceLingShou = "lingShou"; // 灵兽
        public const string ResourceShiLiao = "shiLiao";  // 石料（挖掘岩石/清理废墟）
        public const string ResourceKuangShi = "kuangShi"; // 矿石（挖掘矿脉）
        public const string ResourceCaoYao = "caoYao";   // 草药（采集/清理野生灵植）
        public const string ProfessionPlant = "zhongZhi"; // 种植
        public const string RecipeLingZhi = "zhongZhi_lingZhi"; // 种植→灵植

        public const int GridSeed = 20261111; // 宗门地图默认种子
        public const int WorldMapRadius = 24; // 世界地图（可玩地形）半径，宗门位于中心

        // ---- 多语言（语言列名与 9901 多语言表一致）----
        public const string LanguageZhCn = "zhCN"; // 简体中文（默认 / 回退语言）
        public const string LanguageZhTw = "zhTW"; // 繁体中文
        public const string LanguageEnUs = "enUS"; // English
        public const string DefaultLanguage = LanguageZhCn;

        public const string BuildingDaDian = "daDian";    // 大殿
        public const string BuildingShanMen = "shanMen";  // 山门
        public const string BuildingLingTian = "lingTian"; // 灵田
        public const string BuildingDanFang = "danFang";   // 丹房
        public const string BuildingHuShanDaZhen = "huShanDaZhen"; // 护山大阵

        public const float ProductionStep = 1f; // 每 tick 推进量
        public const int LingZhiYield = 1;      // 每次产出灵植数
    }
}
