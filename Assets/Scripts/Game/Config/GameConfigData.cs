using System.Collections.Generic;
using ImmortalSect.Core.Config;

namespace ImmortalSect.Game.Config
{
    public sealed class BuildingInfo
    {
        public string Key;
        public string Name;             // 多语言 key 或默认文本（加载期映射为译文）
        public string Type;             // core/cultivation/production/gathering/defense/living/logistics/foreign
        public string Verb;             // repair/build/clear/reclaim
        public string Profession;       // 绑定职业 key（可为空）
        public int CostLingShi;
        public int BuildTime;
        public int CapacityPerLevel;
        public string Unlock;
        public string Desc;
    }

    public sealed class QuestInfo
    {
        public string Key;
        public string Type;         // main / daily / periodic / event / world
        public int ObjectiveType;   // 0=资源数量 1=招收人数 2=建筑等级
        public string TargetId;
        public int TargetCount;
        public int RewardLingShi;
        public string Desc;
    }

    public sealed class ProfessionInfo
    {
        public string Key;
        public string Name;
        public int UnlockLevel;
        public string Building;
        public string Desc;
    }

    public sealed class RecipeInfo
    {
        public string Key;
        public string Profession;
        public Dictionary<string, int> Input = new Dictionary<string, int>();
        public Dictionary<string, int> Output = new Dictionary<string, int>();
        public int Time;
        public string Desc;
    }

    public sealed class RealmInfo
    {
        public int Order;
        public string Key;
        public string Name;
        public int Layers;
        public float BreakthroughBase;
        public int LifespanBonus;
        public string Desc;
    }

    public sealed class AttributeInfo
    {
        public string Key;
        public string Name;
        public string Desc;
    }

    public sealed class ResourceInfo
    {
        public string Key;
        public string Name;
        public string Type;         // currency/material/consumable/product
        public string Desc;
    }


    /// <summary>战斗参数：五行克制关系（element → counter）与倍率。</summary>
    public sealed class CombatConfig
    {
        public Dictionary<string, string> Counter = new Dictionary<string, string>();
        public Dictionary<string, float> Bonus = new Dictionary<string, float>();
        public float CounteredBonus = 0.7f;
    }

    public sealed class WorldNodeInfo
    {
        public string Key;
        public string Type;         // sect/city/market/secretRealm/blessedLand/demonRealm/dangerousLand/faction
        public int Tier;
        public List<string> Links = new List<string>();
        public int RequireRealm;
        public int RequireReputation;
        public string Desc;
    }

    public sealed class EventInfo
    {
        public string Key;
        public string Name;
        public string Type;         // encounter/beastRaid/visitor
        public int Weight;
        public Dictionary<string, int> Effects = new Dictionary<string, int>(); // 资源 → 增量（可为负）
        public string TipText;
        public string Desc;
    }

    /// <summary>
    /// 运行期配置。默认取 GameConfig 常量；有配置仓库时用 Data/Config 覆盖（数据驱动）。
    /// 加载时即把多语言 key 映射为当前语言文本（进入游戏前完成，运行期不再查表）。
    /// </summary>
    public sealed class GameConfigData
    {
        public int InitialLingShi = 200;
        public int RecruitWaveCount = 3;
        public int InitialLifespanDays = 360;
        public float CultivationPerDay = 20f;
        public int EventIntervalDays = 5;
        public int BuildingReputationReward = 5;
        public int QuestReputationReward = 10;
        public int QuestTargetLingZhi = 10;
        public int QuestRewardLingShi = 30;
        public int PowerPerRealm = 10;
        public int PowerPerLayer = 2;
        public int PowerPerHeroRealm = 20;
        public int PowerPerBeastLevel = 10;
        public int PowerPerArray = 50;
        public float BeastGrowthPerDay = 10f;
        public string ResourceLingZhi = GameConfig.ResourceLingZhi;
        public string ProfessionPlant = GameConfig.ProfessionPlant;
        public Dictionary<string, BuildingInfo> Buildings = new Dictionary<string, BuildingInfo>();
        public Dictionary<string, ProfessionInfo> Professions = new Dictionary<string, ProfessionInfo>();
        public Dictionary<string, RecipeInfo> Recipes = new Dictionary<string, RecipeInfo>();
        public Dictionary<int, RealmInfo> Realms = new Dictionary<int, RealmInfo>();
        public Dictionary<string, AttributeInfo> Attributes = new Dictionary<string, AttributeInfo>();
        public Dictionary<string, ResourceInfo> Resources = new Dictionary<string, ResourceInfo>();
        public CombatConfig Combat = new CombatConfig();
        public Dictionary<string, WorldNodeInfo> WorldNodes = new Dictionary<string, WorldNodeInfo>();
        public List<EventInfo> Events = new List<EventInfo>();
        public List<QuestInfo> Quests = new List<QuestInfo>();
        /// <summary>多语言表（9901）；无配置时为空表，ResolveKey 原样返回字段值。</summary>
        public LocalizationConfig Localization { get; private set; } = new LocalizationConfig();

        public static GameConfigData Defaults()
        {
            var d = new GameConfigData();
            d.Buildings[GameConfig.BuildingDaDian] = new BuildingInfo { Key = GameConfig.BuildingDaDian, Name = "大殿", Type = "core", Verb = "repair", CostLingShi = 100, BuildTime = 3, CapacityPerLevel = 0, Unlock = "initial", Desc = "宗门等级/招收/议事" };
            d.Buildings[GameConfig.BuildingShanMen] = new BuildingInfo { Key = GameConfig.BuildingShanMen, Name = "山门", Type = "core", Verb = "repair", CostLingShi = 50, BuildTime = 2, CapacityPerLevel = 0, Unlock = "initial", Desc = "招收解锁前置" };
            d.Buildings[GameConfig.BuildingLingTian] = new BuildingInfo { Key = GameConfig.BuildingLingTian, Name = "灵田", Type = "production", Verb = "reclaim", Profession = "zhongZhi", CostLingShi = 20, BuildTime = 1, CapacityPerLevel = 1, Unlock = "initial", Desc = "种植灵植" };
            d.Buildings[GameConfig.BuildingDanFang] = new BuildingInfo { Key = GameConfig.BuildingDanFang, Name = "丹房", Type = "production", Verb = "build", Profession = "lianDan", CostLingShi = 120, BuildTime = 3, CapacityPerLevel = 1, Unlock = "unlockAlchemy", Desc = "炼丹" };
            d.Professions[GameConfig.ProfessionPlant] = new ProfessionInfo { Key = GameConfig.ProfessionPlant, Name = "种植", UnlockLevel = 0, Building = "lingTian" };
            d.Recipes[GameConfig.RecipeLingZhi] = new RecipeInfo { Key = GameConfig.RecipeLingZhi, Profession = GameConfig.ProfessionPlant, Time = 1 };
            d.Recipes[GameConfig.RecipeLingZhi].Output[GameConfig.ResourceLingZhi] = 1;
            d.Realms[1] = new RealmInfo { Order = 1, Key = "lianQi", Name = "练气", Layers = 9, BreakthroughBase = 0.95f, LifespanBonus = 0 };
            d.Combat.Counter["metal"] = "wood"; d.Combat.Bonus["metal"] = 1.4f;
            d.Combat.Counter["wood"] = "earth"; d.Combat.Bonus["wood"] = 1.4f;
            d.Combat.Counter["earth"] = "water"; d.Combat.Bonus["earth"] = 1.4f;
            d.Combat.Counter["water"] = "fire"; d.Combat.Bonus["water"] = 1.4f;
            d.Combat.Counter["fire"] = "metal"; d.Combat.Bonus["fire"] = 1.4f;
            d.WorldNodes["sect"] = new WorldNodeInfo { Key = "sect", Type = "sect", Tier = 0, Links = new List<string> { "city" }, RequireRealm = 0, RequireReputation = 0 };
            d.WorldNodes["city"] = new WorldNodeInfo { Key = "city", Type = "city", Tier = 0, Links = new List<string> { "sect", "market" }, RequireRealm = 0, RequireReputation = 0 };
            d.WorldNodes["market"] = new WorldNodeInfo { Key = "market", Type = "market", Tier = 0, Links = new List<string> { "city" }, RequireRealm = 0, RequireReputation = 0 };
            d.Events.Add(new EventInfo { Key = "qiyu_jieyuan", Name = "天降机缘", Type = "encounter", Weight = 1, Effects = { ["lingShi"] = 50 } });
            d.Quests.Add(new QuestInfo { Key = "main_01", Type = "main", ObjectiveType = 2, TargetId = GameConfig.BuildingDaDian, TargetCount = 1, RewardLingShi = 100, Desc = "修复大殿" });
            d.Quests.Add(new QuestInfo { Key = "main_02", Type = "main", ObjectiveType = 0, TargetId = GameConfig.ResourceLingZhi, TargetCount = d.QuestTargetLingZhi, RewardLingShi = d.QuestRewardLingShi, Desc = "收获灵植" });
            return d;
        }

        public static GameConfigData From(Dictionary<string, ConfigTable> tables, string language = null)
        {
            var d = Defaults();

            // 1) 先建多语言表（后续所有展示文本都从它取译文）
            if (tables.TryGetValue("Localization", out var localization))
                d.Localization = LocalizationConfig.FromTable(localization, language ?? GameConfig.DefaultLanguage);
            else
                d.Localization.SetLanguage(language ?? GameConfig.DefaultLanguage);

            if (tables.TryGetValue("Global", out var global))
            {
                d.InitialLingShi = GetGlobalInt(global, "initialLingShi", d.InitialLingShi);
                d.RecruitWaveCount = GetGlobalInt(global, "recruitWaveCount", d.RecruitWaveCount);
                d.InitialLifespanDays = GetGlobalInt(global, "initialLifespanDays", d.InitialLifespanDays);
                d.CultivationPerDay = GetGlobalFloat(global, "cultivationPerDay", d.CultivationPerDay);
                d.EventIntervalDays = GetGlobalInt(global, "eventIntervalDays", d.EventIntervalDays);
                d.BuildingReputationReward = GetGlobalInt(global, "buildingReputationReward", d.BuildingReputationReward);
                d.QuestReputationReward = GetGlobalInt(global, "questReputationReward", d.QuestReputationReward);
                d.QuestTargetLingZhi = GetGlobalInt(global, "questTargetLingZhi", d.QuestTargetLingZhi);
                d.QuestRewardLingShi = GetGlobalInt(global, "questRewardLingShi", d.QuestRewardLingShi);
                d.PowerPerRealm = GetGlobalInt(global, "powerPerRealm", d.PowerPerRealm);
                d.PowerPerLayer = GetGlobalInt(global, "powerPerLayer", d.PowerPerLayer);
                d.PowerPerHeroRealm = GetGlobalInt(global, "powerPerHeroRealm", d.PowerPerHeroRealm);
                d.PowerPerBeastLevel = GetGlobalInt(global, "powerPerBeastLevel", d.PowerPerBeastLevel);
                d.PowerPerArray = GetGlobalInt(global, "powerPerArray", d.PowerPerArray);
                d.BeastGrowthPerDay = GetGlobalFloat(global, "beastGrowthPerDay", d.BeastGrowthPerDay);
                d.Combat.CounteredBonus = GetGlobalFloat(global, "counteredBonus", 0.7f);
            }

            if (tables.TryGetValue("Building", out var building))
            {
                d.Buildings.Clear();
                foreach (var r in building.Rows)
                {
                    var info = new BuildingInfo
                    {
                        Key = r.GetString("key"),
                        Name = r.GetString("name"),
                        Type = r.GetString("type"),
                        Verb = r.GetString("verb"),
                        Profession = r.GetString("profession"),
                        CostLingShi = r.GetInt("costLingShi"),
                        BuildTime = r.GetInt("buildTime"),
                        CapacityPerLevel = r.GetInt("capacityPerLevel"),
                        Unlock = r.GetString("unlock"),
                        Desc = r.GetString("desc"),
                    };
                    d.Buildings[info.Key] = info;
                }
            }

            if (tables.TryGetValue("Profession", out var profession))
            {
                d.Professions.Clear();
                foreach (var r in profession.Rows)
                {
                    var info = new ProfessionInfo
                    {
                        Key = r.GetString("key"),
                        Name = r.GetString("name"),
                        UnlockLevel = r.GetInt("unlockLevel"),
                        Building = r.GetString("building"),
                        Desc = r.GetString("desc"),
                    };
                    d.Professions[info.Key] = info;
                }
            }

            if (tables.TryGetValue("Recipe", out var recipe))
            {
                d.Recipes.Clear();
                foreach (var r in recipe.Rows)
                {
                    var info = new RecipeInfo
                    {
                        Key = r.GetString("key"),
                        Profession = r.GetString("profession"),
                        Input = ParseCost(r.GetString("input")),
                        Output = ParseCost(r.GetString("output")),
                        Time = r.GetInt("time"),
                        Desc = r.GetString("desc"),
                    };
                    d.Recipes[info.Key] = info;
                }
            }

            if (tables.TryGetValue("Realm", out var realm))
            {
                d.Realms.Clear();
                foreach (var r in realm.Rows)
                {
                    var info = new RealmInfo
                    {
                        Order = r.GetInt("order"),
                        Key = r.GetString("key"),
                        Name = r.GetString("name"),
                        Layers = r.GetInt("layers"),
                        BreakthroughBase = r.GetFloat("breakthroughBase"),
                        LifespanBonus = r.GetInt("lifespanBonus"),
                        Desc = r.GetString("desc"),
                    };
                    d.Realms[info.Order] = info;
                }
            }

            if (tables.TryGetValue("Attribute", out var attribute))
            {
                d.Attributes.Clear();
                foreach (var r in attribute.Rows)
                {
                    var info = new AttributeInfo
                    {
                        Key = r.GetString("key"),
                        Name = r.GetString("name"),
                        Desc = r.GetString("desc"),
                    };
                    d.Attributes[info.Key] = info;
                }
            }

            if (tables.TryGetValue("Resource", out var resource))
            {
                d.Resources.Clear();
                foreach (var r in resource.Rows)
                {
                    var info = new ResourceInfo
                    {
                        Key = r.GetString("key"),
                        Name = r.GetString("name"),
                        Type = r.GetString("type"),
                        Desc = r.GetString("desc"),
                    };
                    d.Resources[info.Key] = info;
                }
            }

            if (tables.TryGetValue("Combat", out var combat))
            {
                d.Combat.Counter.Clear();
                d.Combat.Bonus.Clear();
                foreach (var r in combat.Rows)
                {
                    string el = r.GetString("element");
                    d.Combat.Counter[el] = r.GetString("counter");
                    d.Combat.Bonus[el] = r.GetFloat("bonus");
                }
            }

            if (tables.TryGetValue("WorldMap", out var worldMap))
            {
                d.WorldNodes.Clear();
                foreach (var r in worldMap.Rows)
                {
                    var info = new WorldNodeInfo
                    {
                        Key = r.GetString("key"),
                        Type = r.GetString("type"),
                        Tier = r.GetInt("tier"),
                        Links = new List<string>(r.GetStringArray("links")),
                        RequireRealm = r.GetInt("requireRealm"),
                        RequireReputation = r.GetInt("requireReputation"),
                        Desc = r.GetString("desc"),
                    };
                    d.WorldNodes[info.Key] = info;
                }
            }

            if (tables.TryGetValue("Event", out var evt))
            {
                d.Events.Clear();
                foreach (var r in evt.Rows)
                {
                    d.Events.Add(new EventInfo
                    {
                        Key = r.GetString("key"),
                        Name = r.GetString("name"),
                        Type = r.GetString("type"),
                        Weight = r.GetInt("weight"),
                        Effects = ParseCost(r.GetString("effect")),
                        TipText = r.GetString("tipText"),
                        Desc = r.GetString("desc"),
                    });
                }
            }

            if (tables.TryGetValue("Task", out var task))
            {
                d.Quests.Clear();
                foreach (var r in task.Rows)
                {
                    d.Quests.Add(new QuestInfo
                    {
                        Key = r.GetString("key"),
                        Type = r.GetString("type"),
                        ObjectiveType = r.GetInt("objectiveType"),
                        TargetId = r.GetString("targetId") ?? string.Empty,
                        TargetCount = r.GetInt("targetCount"),
                        RewardLingShi = r.GetInt("rewardLingShi"),
                        Desc = r.GetString("desc"),
                    });
                }
            }

            // 2) 加载期一次性把多语言映射进配置数据（运行期直接用文本，不再查表）
            d.LocalizeAll();
            return d;
        }

        /// <summary>
        /// 把展示字段里的多语言 key 解析为当前语言文本（字段本身即 key，无需额外 key 列）。
        /// 逻辑字段（Type / Verb / Profession 等英文枚举）不参与映射。
        /// </summary>
        private void LocalizeAll()
        {
            foreach (var info in Buildings.Values)
            {
                info.Name = Localization.ResolveKey(info.Name);
                info.Desc = Localization.ResolveKey(info.Desc);
            }
            foreach (var info in Professions.Values)
            {
                info.Name = Localization.ResolveKey(info.Name);
                info.Desc = Localization.ResolveKey(info.Desc);
            }
            foreach (var info in Recipes.Values)
                info.Desc = Localization.ResolveKey(info.Desc);
            foreach (var info in Realms.Values)
            {
                info.Name = Localization.ResolveKey(info.Name);
                info.Desc = Localization.ResolveKey(info.Desc);
            }
            foreach (var info in Attributes.Values)
            {
                info.Name = Localization.ResolveKey(info.Name);
                info.Desc = Localization.ResolveKey(info.Desc);
            }
            foreach (var info in Resources.Values)
            {
                info.Name = Localization.ResolveKey(info.Name);
                info.Desc = Localization.ResolveKey(info.Desc);
            }
            foreach (var node in WorldNodes.Values)
                node.Desc = Localization.ResolveKey(node.Desc);
            foreach (var evt in Events)
            {
                evt.Name = Localization.ResolveKey(evt.Name);
                evt.TipText = Localization.ResolveKey(evt.TipText);
                evt.Desc = Localization.ResolveKey(evt.Desc);
            }
            foreach (var quest in Quests)
                quest.Desc = Localization.ResolveKey(quest.Desc);
        }

        private static int GetGlobalInt(ConfigTable global, string key, int fallback)
        {
            foreach (var r in global.Rows)
                if (r.GetString("key") == key)
                    return int.Parse(r.GetString("value"));
            return fallback;
        }

        private static float GetGlobalFloat(ConfigTable global, string key, float fallback)
        {
            foreach (var r in global.Rows)
                if (r.GetString("key") == key)
                    return float.Parse(r.GetString("value"), System.Globalization.CultureInfo.InvariantCulture);
            return fallback;
        }

        /// <summary>解析 "key:数量,key:数量" 为资源字典。</summary>
        private static Dictionary<string, int> ParseCost(string s)
        {
            var result = new Dictionary<string, int>();
            if (string.IsNullOrEmpty(s)) return result;
            foreach (var part in s.Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length == 2 && int.TryParse(kv[1].Trim(), out var n))
                    result[kv[0].Trim()] = n;
            }
            return result;
        }
    }
}
