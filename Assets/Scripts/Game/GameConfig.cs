namespace ImmortalSect.Game
{
    /// <summary>
    /// M0 占位配置：核心闭环使用的常量。
    /// M1 起改为由 ConfigManager 从 Data/Config/*.json（Excel 导出）加载，实现数据驱动。
    /// </summary>
    public static class GameConfig
    {
        public const int InitialLingShi = 200;
        public const int RecruitWaveCount = 3;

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

        public const int QuestTargetLingZhi = 10;
        public const int QuestRewardLingShi = 30;

        public const float CultivationPerDay = 20f; // 每日修炼进度
        public const int InitialLifespanDays = 360; // 初始寿元（1 年）
        public const int EventIntervalDays = 5;     // 随机事件触发间隔（天）
        public const int BuildingReputationReward = 5; // 建造完成声望
        public const int QuestReputationReward = 10;   // 任务完成声望
        public const int PowerPerRealm = 10;  // 每境界战力
        public const int PowerPerLayer = 2;   // 每层战力
        public const int PowerPerHeroRealm = 20; // 主角每境界战力（高于弟子）
        public const int PowerPerBeastLevel = 10; // 灵兽每级战力
        public const int PowerPerArray = 50;  // 护山大阵每级战力
        public const float BeastGrowthPerDay = 10f; // 灵兽每日成长
    }
}
