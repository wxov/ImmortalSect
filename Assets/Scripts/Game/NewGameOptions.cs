using System;

namespace ImmortalSect.Game
{
    /// <summary>
    /// 新游戏开局参数（主菜单「新游戏设置」收集）：地图种子 / 灵根五行 / 资质 / 身份 / 难度。
    /// 纯 C#（Game 层），数值映射集中在此，供 UI 与单测复用。
    /// </summary>
    public sealed class NewGameOptions
    {
        public int Seed = GameConfig.GridSeed;
        public string Element = ElementWater;    // 灵根五行（metal/wood/water/fire/earth）
        public string Quality = QualitySingle;   // 资质（heaven/single/double/triple/mixed）
        public string Identity = IdentityLoose;  // 身份（loose/clan/descendant）
        public string Difficulty = DifficultyNormal;

        // ---- 键 ----
        public const string ElementMetal = "metal";
        public const string ElementWood = "wood";
        public const string ElementWater = "water";
        public const string ElementFire = "fire";
        public const string ElementEarth = "earth";
        public static readonly string[] Elements = { ElementMetal, ElementWood, ElementWater, ElementFire, ElementEarth };

        public const string QualityHeaven = "heaven";   // 天灵根
        public const string QualitySingle = "single";   // 单灵根
        public const string QualityDouble = "double";   // 双灵根
        public const string QualityTriple = "triple";   // 三灵根
        public const string QualityMixed = "mixed";     // 杂灵根
        public static readonly string[] Qualities = { QualityHeaven, QualitySingle, QualityDouble, QualityTriple, QualityMixed };

        public const string IdentityLoose = "loose";        // 散修
        public const string IdentityClan = "clan";          // 世家子弟
        public const string IdentityDescendant = "descendant"; // 门阀遗孤

        public const string DifficultyNormal = "normal"; // 普通
        public const string DifficultyHard = "hard";     // 困难
        public const string DifficultyHell = "hell";     // 地狱
        public static readonly string[] Difficulties = { DifficultyNormal, DifficultyHard, DifficultyHell };

        // ---- 显示文案（中文标签，供 UI 下拉/文本使用）----
        public static string ElementLabel(string element)
        {
            switch (element)
            {
                case ElementMetal: return "金";
                case ElementWood: return "木";
                case ElementWater: return "水";
                case ElementFire: return "火";
                case ElementEarth: return "土";
                default: return "水";
            }
        }

        public static string QualityLabel(string quality)
        {
            switch (quality)
            {
                case QualityHeaven: return "天灵根";
                case QualitySingle: return "单灵根";
                case QualityDouble: return "双灵根";
                case QualityTriple: return "三灵根";
                default: return "杂灵根";
            }
        }

        public static string IdentityLabel(string identity)
        {
            switch (identity)
            {
                case IdentityClan: return "世家子弟";
                case IdentityDescendant: return "门阀遗孤";
                default: return "散修";
            }
        }

        public static string DifficultyLabel(string difficulty)
        {
            switch (difficulty)
            {
                case DifficultyHard: return "困难";
                case DifficultyHell: return "地狱";
                default: return "普通";
            }
        }

        // ---- 数值映射 ----

        /// <summary>资质 → 属性基准区间 [min, max)。</summary>
        public static (int min, int max) QualityRange(string quality)
        {
            switch (quality)
            {
                case QualityHeaven: return (90, 101);
                case QualitySingle: return (78, 96);
                case QualityDouble: return (66, 86);
                case QualityTriple: return (54, 74);
                default: return (40, 60);
            }
        }

        /// <summary>难度 → 事件间隔缩放（普通 1.0 / 困难 0.8 / 地狱 0.6）。</summary>
        public static float DifficultyEventScale(string difficulty)
        {
            if (difficulty == DifficultyHard) return 0.8f;
            if (difficulty == DifficultyHell) return 0.6f;
            return 1f;
        }

        /// <summary>难度 → 初始灵石（普通 200 / 困难 150 / 地狱 100）。</summary>
        public static int DifficultyInitialLingShi(string difficulty)
        {
            if (difficulty == DifficultyHard) return 150;
            if (difficulty == DifficultyHell) return 100;
            return GameConfig.InitialLingShi;
        }

        /// <summary>随机一个种子（8 位正数）。</summary>
        public static int RandomSeed()
        {
            var rng = new Random();
            return rng.Next(10000000, 100000000);
        }
    }
}
