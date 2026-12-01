using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ImmortalSect.Core.Serialization;
using ImmortalSect.Game.Components;

namespace ImmortalSect.Game.Save
{
    /// <summary>
    /// 存档系统：GameState ECS 状态 ↔ <see cref="SaveData"/> DTO ↔ JSON。
    /// 版本化：旧档按 version 经 <see cref="Migrate"/> 逐版本迁移后再填充，保证跨版本可读。
    /// JSON 字段名保持与历史 v1 一致（sectLevel/reputation/resources/disciples/buildings/beasts/…），
    /// v2 新增 days/savedAt/hero。
    /// </summary>
    public static class SaveSystem
    {
        // ---------------- 公共 API ----------------

        public static string Serialize(GameState game)
            => Json.Write(ToDictionary(Extract(game)));

        public static void Deserialize(GameState game, string json)
        {
            var data = (Dictionary<string, object>)Json.Parse(json);
            Migrate(data);
            Apply(game, FromDictionary(data));
        }

        public static void Save(GameState game, string path)
            => File.WriteAllText(path, Serialize(game));

        public static void Load(GameState game, string path)
            => Deserialize(game, File.ReadAllText(path));

        // ---------------- 版本迁移 ----------------

        /// <summary>把旧版存档字典逐版本迁移到当前版本（就地修改；幂等）。</summary>
        public static void Migrate(Dictionary<string, object> data)
        {
            int version = data.TryGetValue("version", out var v) ? Convert.ToInt32(v) : 1;
            while (version < SaveData.CurrentVersion)
            {
                switch (version)
                {
                    case 1:
                        // v1 → v2：主角字段 + days/savedAt 默认值（老档无主角，读取后由调用方 SpawnHero 兜底）
                        if (!data.ContainsKey("days"))
                            data["days"] = 1;
                        if (!data.ContainsKey("savedAt"))
                            data["savedAt"] = "";
                        if (!data.ContainsKey("hero"))
                            data["hero"] = null;
                        version = 2;
                        break;
                    default:
                        version++;
                        break;
                }
            }
            data["version"] = SaveData.CurrentVersion;
        }

        // ---------------- ECS → DTO ----------------

        public static SaveData Extract(GameState game)
        {
            var data = new SaveData();
            var sect = game.World.GetPool<SectState>().Get(game.SectEntity);
            data.SectLevel = sect.SectLevel;
            data.Reputation = sect.Reputation;
            data.Resources = new Dictionary<string, int>(sect.Resources ?? new Dictionary<string, int>());
            data.Days = game.Time.TotalDays;
            data.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            var tagPool = game.World.GetPool<DiscipleTag>();
            var attrPool = game.World.GetPool<AttributeSet>();
            var profPool = game.World.GetPool<AssignedProfession>();
            var potPool = game.World.GetPool<PotentialLevel>();
            var realmPool = game.World.GetPool<Realm>();
            var lifePool = game.World.GetPool<Lifespan>();
            var statePool = game.World.GetPool<BehaviorState>();
            var energyPool = game.World.GetPool<Energy>();
            var prodPool = game.World.GetPool<ProductionProgress>();
            for (int i = 0; i < tagPool.Count; i++)
            {
                int e = tagPool.GetEntity(i);
                var a = attrPool.Get(e);
                var realm = realmPool.Get(e);
                var life = lifePool.Get(e);
                data.Disciples.Add(new DiscipleDto
                {
                    LingLi = a.LingLi, LingGen = a.LingGen, HunLi = a.HunLi,
                    GenGu = a.GenGu, WuXing = a.WuXing, TiPo = a.TiPo, JiYuan = a.JiYuan,
                    Profession = profPool.Get(e).Key,
                    Potential = potPool.Get(e).Tier,
                    RealmId = realm.RealmId,
                    Layer = realm.Layer,
                    Cultivation = realm.Cultivation,
                    Lifespan = life.Days,
                    State = statePool.Get(e).State,
                    Energy = energyPool.Get(e).Current,
                    EnergyMax = energyPool.Get(e).Max,
                    ProdRecipe = prodPool.Has(e) ? prodPool.Get(e).RecipeId : "",
                    ProdProgress = prodPool.Has(e) ? prodPool.Get(e).Progress : 0f,
                    ProdDuration = prodPool.Has(e) ? prodPool.Get(e).Duration : 0f,
                });
            }

            var bTagPool = game.World.GetPool<BuildingTag>();
            var bTypePool = game.World.GetPool<BuildingType>();
            var bLevelPool = game.World.GetPool<BuildingLevel>();
            var bPosPool = game.World.GetPool<HexPos>();
            for (int i = 0; i < bTagPool.Count; i++)
            {
                int e = bTagPool.GetEntity(i);
                var pos = bPosPool.Has(e) ? bPosPool.Get(e) : new HexPos(int.MinValue, int.MinValue);
                data.Buildings.Add(new BuildingDto
                {
                    Key = bTypePool.Get(e).Key,
                    Level = bLevelPool.Get(e).Level,
                    Q = pos.Q,
                    R = pos.R,
                });
            }

            var beastPool = game.World.GetPool<BeastTag>();
            var beastLevelPool = game.World.GetPool<BeastLevel>();
            var beastGrowthPool = game.World.GetPool<BeastGrowth>();
            for (int i = 0; i < beastPool.Count; i++)
            {
                int e = beastPool.GetEntity(i);
                data.Beasts.Add(new BeastDto
                {
                    Level = beastLevelPool.Get(e).Level,
                    Growth = beastGrowthPool.Get(e).Progress,
                });
            }

            var heroPool = game.World.GetPool<HeroTag>();
            var originPool = game.World.GetPool<HeroOrigin>();
            if (heroPool.Count > 0)
            {
                int e = heroPool.GetEntity(0);
                var a = attrPool.Get(e);
                var realm = realmPool.Get(e);
                var life = lifePool.Has(e) ? lifePool.Get(e) : new Lifespan();
                var origin = originPool.Has(e) ? originPool.Get(e) : new HeroOrigin();
                data.Hero = new HeroDto
                {
                    Element = origin.Element,
                    Quality = origin.Quality,
                    Identity = origin.Identity,
                    LingLi = a.LingLi, LingGen = a.LingGen, HunLi = a.HunLi,
                    GenGu = a.GenGu, WuXing = a.WuXing, TiPo = a.TiPo, JiYuan = a.JiYuan,
                    RealmId = realm.RealmId,
                    Layer = realm.Layer,
                    Cultivation = realm.Cultivation,
                    Lifespan = life.Days,
                };
            }
            return data;
        }

        // ---------------- DTO → ECS ----------------

        public static void Apply(GameState game, SaveData data)
        {
            ref var sect = ref game.World.GetPool<SectState>().Get(game.SectEntity);
            sect.SectLevel = data.SectLevel;
            sect.Reputation = data.Reputation;
            sect.Resources = new Dictionary<string, int>(data.Resources);

            if (data.Days > 1)
                game.Time.SetTotalDays(data.Days);

            // 清空现有弟子 / 建筑 / 灵兽 / 主角实体
            var tagPool = game.World.GetPool<DiscipleTag>();
            for (int i = tagPool.Count - 1; i >= 0; i--)
                game.World.DelEntity(tagPool.GetEntity(i));
            var bTagPool = game.World.GetPool<BuildingTag>();
            for (int i = bTagPool.Count - 1; i >= 0; i--)
                game.World.DelEntity(bTagPool.GetEntity(i));
            var beastTagPool = game.World.GetPool<BeastTag>();
            for (int i = beastTagPool.Count - 1; i >= 0; i--)
                game.World.DelEntity(beastTagPool.GetEntity(i));

            // 重建弟子
            var attrPool = game.World.GetPool<AttributeSet>();
            var profPool = game.World.GetPool<AssignedProfession>();
            var potPool = game.World.GetPool<PotentialLevel>();
            var realmPool = game.World.GetPool<Realm>();
            var lifePool = game.World.GetPool<Lifespan>();
            var statePool = game.World.GetPool<BehaviorState>();
            var energyPool = game.World.GetPool<Energy>();
            var prodPool = game.World.GetPool<ProductionProgress>();
            foreach (var d in data.Disciples)
            {
                int e = game.World.NewEntity();
                tagPool.Add(e);
                attrPool.Add(e) = new AttributeSet
                {
                    LingLi = d.LingLi, LingGen = d.LingGen, HunLi = d.HunLi,
                    GenGu = d.GenGu, WuXing = d.WuXing, TiPo = d.TiPo, JiYuan = d.JiYuan,
                };
                profPool.Add(e) = new AssignedProfession { Key = d.Profession };
                potPool.Add(e) = new PotentialLevel { Tier = d.Potential };
                realmPool.Add(e) = new Realm { RealmId = d.RealmId, Layer = d.Layer, Cultivation = d.Cultivation };
                lifePool.Add(e) = new Lifespan { Days = d.Lifespan, Max = d.Lifespan };
                statePool.Add(e) = new BehaviorState { State = d.State };
                energyPool.Add(e) = new Energy { Current = d.Energy, Max = d.EnergyMax };
                if (!string.IsNullOrEmpty(d.ProdRecipe))
                    prodPool.Add(e) = new ProductionProgress { RecipeId = d.ProdRecipe, Progress = d.ProdProgress, Duration = d.ProdDuration };
            }

            // 重建建筑
            var bTypePool = game.World.GetPool<BuildingType>();
            var bLevelPool = game.World.GetPool<BuildingLevel>();
            var bPosPool = game.World.GetPool<HexPos>();
            var bCapPool = game.World.GetPool<Capacity>();
            foreach (var b in data.Buildings)
            {
                int e = game.World.NewEntity();
                bTagPool.Add(e);
                bTypePool.Add(e) = new BuildingType { Key = b.Key };
                bLevelPool.Add(e) = new BuildingLevel { Level = b.Level };
                if (b.Q != int.MinValue && b.R != int.MinValue)
                {
                    var pos = new HexPos(b.Q, b.R);
                    if (game.HexMap.Contains(pos))
                    {
                        bPosPool.Add(e) = pos;
                        game.HexMap.ClaimTile(pos, e);
                    }
                }
                int cap = 0;
                if (game.Config.Buildings.TryGetValue(b.Key, out var info))
                    cap = info.CapacityPerLevel * b.Level;
                bCapPool.Add(e) = new Capacity { Max = cap };
            }

            // 重建灵兽
            var beastLevelPool = game.World.GetPool<BeastLevel>();
            var beastGrowthPool = game.World.GetPool<BeastGrowth>();
            foreach (var b in data.Beasts)
            {
                int e = game.World.NewEntity();
                beastTagPool.Add(e);
                beastLevelPool.Add(e) = new BeastLevel { Level = b.Level };
                beastGrowthPool.Add(e) = new BeastGrowth { Progress = b.Growth };
            }

            // 重建主角（v2 存档；旧档无主角由调用方 SpawnHero 兜底）
            if (data.Hero != null)
            {
                var heroPool = game.World.GetPool<HeroTag>();
                for (int i = heroPool.Count - 1; i >= 0; i--)
                    game.World.DelEntity(heroPool.GetEntity(i));
                int e = game.World.NewEntity();
                heroPool.Add(e);
                game.World.GetPool<HeroOrigin>().Add(e) = new HeroOrigin
                {
                    Element = data.Hero.Element,
                    Quality = data.Hero.Quality,
                    Identity = data.Hero.Identity,
                };
                attrPool.Add(e) = new AttributeSet
                {
                    LingLi = data.Hero.LingLi, LingGen = data.Hero.LingGen, HunLi = data.Hero.HunLi,
                    GenGu = data.Hero.GenGu, WuXing = data.Hero.WuXing, TiPo = data.Hero.TiPo, JiYuan = data.Hero.JiYuan,
                };
                realmPool.Add(e) = new Realm { RealmId = data.Hero.RealmId, Layer = data.Hero.Layer, Cultivation = data.Hero.Cultivation };
                lifePool.Add(e) = new Lifespan { Days = data.Hero.Lifespan, Max = data.Hero.Lifespan };
            }
        }

        // ---------------- DTO ↔ 字典（配合 Core.Json 的原语/字典序列化） ----------------

        public static Dictionary<string, object> ToDictionary(SaveData data)
        {
            var result = new Dictionary<string, object>
            {
                ["version"] = data.Version,
                ["sectLevel"] = data.SectLevel,
                ["reputation"] = data.Reputation,
                ["resources"] = data.Resources,
                ["days"] = data.Days,
                ["savedAt"] = data.SavedAt,
            };

            var disciples = new List<object>();
            foreach (var d in data.Disciples)
            {
                disciples.Add(new Dictionary<string, object>
                {
                    ["lingLi"] = d.LingLi, ["lingGen"] = d.LingGen, ["hunLi"] = d.HunLi,
                    ["genGu"] = d.GenGu, ["wuXing"] = d.WuXing, ["tiPo"] = d.TiPo, ["jiYuan"] = d.JiYuan,
                    ["profession"] = d.Profession,
                    ["potential"] = d.Potential,
                    ["realmId"] = d.RealmId, ["layer"] = d.Layer, ["cultivation"] = d.Cultivation,
                    ["lifespan"] = d.Lifespan,
                    ["state"] = d.State,
                    ["energy"] = d.Energy, ["energyMax"] = d.EnergyMax,
                    ["prodRecipe"] = d.ProdRecipe, ["prodProgress"] = d.ProdProgress, ["prodDuration"] = d.ProdDuration,
                });
            }
            result["disciples"] = disciples;

            var buildings = new List<object>();
            foreach (var b in data.Buildings)
                buildings.Add(new Dictionary<string, object>
                {
                    ["key"] = b.Key, ["level"] = b.Level, ["q"] = b.Q, ["r"] = b.R,
                });
            result["buildings"] = buildings;

            var beasts = new List<object>();
            foreach (var b in data.Beasts)
                beasts.Add(new Dictionary<string, object> { ["level"] = b.Level, ["growth"] = b.Growth });
            result["beasts"] = beasts;

            if (data.Hero != null)
            {
                result["hero"] = new Dictionary<string, object>
                {
                    ["element"] = data.Hero.Element, ["quality"] = data.Hero.Quality, ["identity"] = data.Hero.Identity,
                    ["lingLi"] = data.Hero.LingLi, ["lingGen"] = data.Hero.LingGen, ["hunLi"] = data.Hero.HunLi,
                    ["genGu"] = data.Hero.GenGu, ["wuXing"] = data.Hero.WuXing, ["tiPo"] = data.Hero.TiPo, ["jiYuan"] = data.Hero.JiYuan,
                    ["realmId"] = data.Hero.RealmId, ["layer"] = data.Hero.Layer, ["cultivation"] = data.Hero.Cultivation,
                    ["lifespan"] = data.Hero.Lifespan,
                };
            }
            else
            {
                result["hero"] = null;
            }
            return result;
        }

        public static SaveData FromDictionary(Dictionary<string, object> data)
        {
            var result = new SaveData
            {
                Version = data.TryGetValue("version", out var v) ? Convert.ToInt32(v) : 1,
                SectLevel = GetInt(data, "sectLevel"),
                Reputation = GetInt(data, "reputation"),
                Days = GetInt(data, "days", 1),
                SavedAt = GetString(data, "savedAt"),
            };
            if (data.TryGetValue("resources", out var r) && r is Dictionary<string, object> res)
            {
                result.Resources = new Dictionary<string, int>();
                foreach (var kv in res)
                    result.Resources[kv.Key] = Convert.ToInt32(kv.Value);
            }

            if (data.TryGetValue("disciples", out var dObj) && dObj is List<object> dList)
            {
                foreach (var item in dList)
                {
                    var m = (Dictionary<string, object>)item;
                    result.Disciples.Add(new DiscipleDto
                    {
                        LingLi = GetInt(m, "lingLi"), LingGen = GetInt(m, "lingGen"), HunLi = GetInt(m, "hunLi"),
                        GenGu = GetInt(m, "genGu"), WuXing = GetInt(m, "wuXing"), TiPo = GetInt(m, "tiPo"), JiYuan = GetInt(m, "jiYuan"),
                        Profession = GetString(m, "profession"),
                        Potential = GetInt(m, "potential"),
                        RealmId = GetInt(m, "realmId"), Layer = GetInt(m, "layer"),
                        Cultivation = GetFloat(m, "cultivation"),
                        Lifespan = GetInt(m, "lifespan"),
                        State = GetInt(m, "state"),
                        Energy = GetInt(m, "energy"), EnergyMax = GetInt(m, "energyMax"),
                        ProdRecipe = GetString(m, "prodRecipe"),
                        ProdProgress = GetFloat(m, "prodProgress"),
                        ProdDuration = GetFloat(m, "prodDuration"),
                    });
                }
            }

            if (data.TryGetValue("buildings", out var bObj) && bObj is List<object> bList)
            {
                foreach (var item in bList)
                {
                    var m = (Dictionary<string, object>)item;
                    result.Buildings.Add(new BuildingDto
                    {
                        Key = GetString(m, "key"),
                        Level = GetInt(m, "level"),
                        Q = GetInt(m, "q", int.MinValue),
                        R = GetInt(m, "r", int.MinValue),
                    });
                }
            }

            if (data.TryGetValue("beasts", out var beastObj) && beastObj is List<object> beastList)
            {
                foreach (var item in beastList)
                {
                    var m = (Dictionary<string, object>)item;
                    result.Beasts.Add(new BeastDto { Level = GetInt(m, "level"), Growth = GetFloat(m, "growth") });
                }
            }

            if (data.TryGetValue("hero", out var hObj) && hObj is Dictionary<string, object> h)
            {
                result.Hero = new HeroDto
                {
                    Element = GetString(h, "element", "metal"),
                    Quality = GetString(h, "quality", "single"),
                    Identity = GetString(h, "identity", "loose"),
                    LingLi = GetInt(h, "lingLi"), LingGen = GetInt(h, "lingGen"), HunLi = GetInt(h, "hunLi"),
                    GenGu = GetInt(h, "genGu"), WuXing = GetInt(h, "wuXing"), TiPo = GetInt(h, "tiPo"), JiYuan = GetInt(h, "jiYuan"),
                    RealmId = GetInt(h, "realmId", 1), Layer = GetInt(h, "layer", 1),
                    Cultivation = GetFloat(h, "cultivation"),
                    Lifespan = GetInt(h, "lifespan"),
                };
            }
            return result;
        }

        private static int GetInt(Dictionary<string, object> data, string key, int fallback = 0)
            => data.TryGetValue(key, out var v) && v != null ? Convert.ToInt32(v) : fallback;

        private static float GetFloat(Dictionary<string, object> data, string key, float fallback = 0f)
            => data.TryGetValue(key, out var v) && v != null
                ? Convert.ToSingle(v, CultureInfo.InvariantCulture)
                : fallback;

        private static string GetString(Dictionary<string, object> data, string key, string fallback = "")
            => data.TryGetValue(key, out var v) && v is string s ? s : fallback;
    }
}
