using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImmortalSect.Core.Config;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Hfsm;
using ImmortalSect.Core.Pool;
using ImmortalSect.Core.Serialization;
using ImmortalSect.Gen.Config;
using ImmortalSect.Game;
using ImmortalSect.Game.Combat;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Save;
using ImmortalSect.Game.World;

namespace ImmortalSect.UnitTests
{
    /// <summary>
    /// 轻量单测（零外部框架依赖）：验证 ECS、核心系统与配置加载。
    /// 运行：dotnet run --project Tests/UnitTests
    /// </summary>
    public static class Program
    {
        private static int _failures;
        private static int _passed;

        public static int Main()
        {
            Run("EcsPool 增删查", TestEcsPool);
            Run("EcsWorld 实体回收", TestWorldRecycle);
            Run("EcsPool 扩容(100)", TestEcsPoolResize);
            Run("招收生成弟子", TestRecruit);
            Run("主线任务链闭环", TestQuestChain);
            Run("JSON 解析", TestJson);
            Run("配置加载(Data/Config)", TestConfigLoad);
            Run("多语言 key 规则", TestLocalizationKeys);
            Run("多语言加载映射(zhCN)", TestLocalizationZhCn);
            Run("多语言切换(zhTW/enUS)", TestLocalizationSwitch);
            Run("多语言回退", TestLocalizationFallback);
            Run("导出规则(英文/#/key)", TestConfigExportRules);
            Run("建筑与招收解锁", TestBuilding);
            Run("存档/读档往返", TestSaveLoad);
            Run("存档版本迁移(v1→v2)", TestSaveMigration);
            Run("新游戏参数(资质/难度映射)", TestNewGameOptions);
            Run("存档槽位(摘要/槽位路径)", TestSaveSlots);
            Run("新档(种子/难度/主角灵根)", TestNewGameSeedAndHero);
            Run("ConfigManager 热更", TestConfigManager);
            Run("Bootstrap 装配", TestBootstrap);
            Run("弟子修炼/寿元", TestRealm);
            Run("新手引导", TestGuide);
            Run("生产链(草药→丹药)", TestProductionChain);
            Run("战斗(五行克制+自动结算)", TestCombat);
            Run("多波次魔潮", TestMagicTide);
            Run("世界地图(节点探索)", TestWorldMap);
            Run("世界地图探索战斗", TestExpedition);
            Run("工作订单(优先级+施工)", TestWorkOrder);
            Run("工作订单工地坐标", TestWorkOrderPosition);
            Run("建筑升级", TestBuildingUpgrade);
            Run("建筑重复建造/升级前置", TestBuildDuplicate);
            Run("建筑工位容量", TestBuildingCapacity);
            Run("宗门六边形地图生成", TestHexMapGenerate);
            Run("六边形沃土开垦灵田", TestHexFertile);
            Run("随机事件", TestEvent);
            Run("声望", TestReputation);
            Run("战力评估", TestCombatPower);
            Run("宗门等级", TestSectLevel);
            Run("主角(Hero)", TestHero);
            Run("御兽(灵兽成长)", TestBeast);
            Run("HFSM 事件冒泡(子优先)", TestHfsmEvent);
            Run("HFSM 条件转换", TestHfsmCondition);
            Run("HFSM 转换路径(公共祖先)", TestHfsmTransitionPath);
            Run("对象池(复用/重置/预热/上限)", TestObjectPool);
            Run("对象池注册表(按key分池)", TestPoolRegistry);
            Run("配置二进制往返(JSON↔bin)", TestConfigBinary);
            Run("配置库(按需加载/patch热更)", TestConfigDatabase);
            Run("生成代码访问器(类型安全)", TestGeneratedConfig);

            Console.WriteLine();
            Console.WriteLine(_failures == 0
                ? $"[PASS] 全部 {_passed} 项通过"
                : $"[FAIL] {_failures} 项失败 / {_passed} 项通过");
            return _failures == 0 ? 0 : 1;
        }

        private static string FindConfigDir()
        {
            var dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                var candidate = Path.Combine(dir, "Data", "Config");
                if (Directory.Exists(candidate))
                    return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine("..", "..", "Data", "Config");
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"  [OK] {name}");
            }
            catch (Exception e)
            {
                _failures++;
                Console.WriteLine($"  [X] {name}: {e.Message}");
                if (Environment.GetEnvironmentVariable("SHOW_STACK") == "1")
                    Console.WriteLine(e);
            }
        }

        private static void Eq(object expected, object actual)
        {
            if (!Equals(expected, actual))
                throw new Exception($"期望 {expected}，实际 {actual}");
        }

        private static void True(bool cond, string msg = "")
        {
            if (!cond)
                throw new Exception(msg.Length > 0 ? msg : "条件不成立");
        }

        // ---- 测试 ----
        private static void TestEcsPool()
        {
            var world = new EcsWorld();
            var pool = world.GetPool<int>();
            int a = world.NewEntity();
            int b = world.NewEntity();
            pool.Add(a) = 10;
            pool.Add(b) = 20;
            True(pool.Has(a) && pool.Has(b), "Has 失败");
            Eq(10, pool.Get(a));
            Eq(20, pool.Get(b));
            Eq(2, pool.Count);
            pool.Del(a);
            True(!pool.Has(a) && pool.Has(b), "Del 失败");
            Eq(1, pool.Count);
        }

        private static void TestWorldRecycle()
        {
            var world = new EcsWorld();
            int a = world.NewEntity();
            int b = world.NewEntity();
            Eq(1, a);
            Eq(2, b);
            world.DelEntity(a);
            int c = world.NewEntity();
            Eq(1, c); // 回收复用
        }

        private static void TestEcsPoolResize()
        {
            var world = new EcsWorld();
            var pool = world.GetPool<int>();
            for (int i = 1; i <= 100; i++)
            {
                int e = world.NewEntity();
                pool.Add(e) = e * 10;
            }
            Eq(100, pool.Count);
            for (int i = 1; i <= 100; i++)
                Eq(i * 10, pool.Get(i));

            pool.Del(50); // 触发 swap-remove
            Eq(99, pool.Count);
            True(!pool.Has(50), "删除后应不存在");
            True(pool.Has(1) && pool.Has(100), "删除不应影响其他实体");
            Eq(1000, pool.Get(100));
        }

        private static void TestRecruit()
        {
            var game = new GameState();
            game.Start();
            game.RecruitWave(3);
            Eq(3, game.DiscipleCount);
            var attrPool = game.World.GetPool<AttributeSet>();
            for (int i = 0; i < game.DiscipleCount; i++)
                True(attrPool.Has(game.GetDisciple(i)), "弟子缺少属性");
        }

        private static void TestQuestChain()
        {
            var game = new GameState();
            game.Start();

            // 建大殿 → main_01（修复大殿）完成，+100（与建造成本 100 抵消）
            True(game.Build(GameConfig.BuildingDaDian), "建造大殿失败");
            for (int i = 0; i < 3; i++) game.Tick(1f);
            Eq(1, game.GetBuildingLevel(GameConfig.BuildingDaDian));
            Eq(game.Config.InitialLingShi, game.LingShi);

            // 建灵田（生产前置，成本 20）
            True(game.Build(GameConfig.BuildingLingTian), "建造灵田失败");
            for (int i = 0; i < 1; i++) game.Tick(1f);
            Eq(1, game.GetBuildingLevel(GameConfig.BuildingLingTian));

            // 招 2 弟子 + 生产 10 灵植 → main_02（收获灵植）完成，+30
            game.RecruitWave(2);
            for (int i = 0; i < game.DiscipleCount; i++)
            {
                int d = game.GetDisciple(i);
                game.AssignProfession(d, GameConfig.ProfessionPlant);
                game.StartProduction(d, GameConfig.RecipeLingZhi);
            }
            int ticks = 0;
            while (game.LingZhi < game.Config.QuestTargetLingZhi && ticks < 1000)
            {
                game.Tick(1f);
                ticks++;
            }
            True(game.LingZhi >= game.Config.QuestTargetLingZhi, "未达到生产目标");
            // 主线「收获灵植」奖励 +30（随机事件可能额外加灵石，故用 >= 判断）
            True(game.LingShi >= game.Config.InitialLingShi - 20 + game.Config.QuestRewardLingShi, "任务奖励应到账");
        }

        private static void TestJson()
        {
            var obj = (Dictionary<string, object>)Json.Parse(
                "{\"id\":1001,\"names\":[\"a\",\"b\"],\"data\":[[1,\"x\"],[2,\"y\"]]}");
            Eq(1001L, obj["id"]);
            Eq(2, ((List<object>)obj["data"]).Count);
        }

        private static void TestConfigLoad()
        {
            string dir = FindConfigDir();
            var tables = ConfigRepository.LoadDirectory(dir);
            True(tables.Count >= 11, $"表数量 {tables.Count} < 11");
            var config = GameConfigData.From(tables);
            Eq(3, config.RecruitWaveCount);
            True(config.Quests.Count >= 6, $"任务数 {config.Quests.Count} < 6");
            True(config.Buildings.ContainsKey(GameConfig.BuildingDaDian), "缺大殿配置");
        }

        private static void TestLocalizationKeys()
        {
            Eq("4001_Building_name_40010001", LocalizationKeys.For("Building", 4001, "name", 40010001));
            Eq("global_ui_confirm_0001", LocalizationKeys.Global("ui_confirm", 1));
            True(LocalizationKeys.IsGlobal("global_ui_confirm_0001"), "IsGlobal 失败");
            True(!LocalizationKeys.IsGlobal("4001_Building_name_40010001"), "表内 key 不应判为通用 key");

            True(LocalizationKeys.TryParse("4001_Building_name_40010001",
                out int tableId, out string tableKey, out string field, out int dataId), "key 解析失败");
            Eq(4001, tableId);
            Eq("Building", tableKey);
            Eq("name", field);
            Eq(40010001, dataId);

            True(!LocalizationKeys.TryParse("global_ui_confirm_0001", out _, out _, out _, out _),
                "通用 key 不应解析为表内 key");
            True(!LocalizationKeys.TryParse("4001_Building_name", out _, out _, out _, out _),
                "缺段 key 不应解析成功");
        }

        private static void TestLocalizationZhCn()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            var config = GameConfigData.From(tables); // 默认 zhCN
            Eq(GameConfig.LanguageZhCn, config.Localization.Language);
            Eq("大殿", config.Buildings[GameConfig.BuildingDaDian].Name);
            // 配置表字段本身即多语言 key（导出数据不含中文）
            Eq("4001_Building_name_40010001", tables["Building"].Find(40010001).GetString("name"));
            // 建筑说明列标记 # 不导出
            Eq(-1, Array.IndexOf(tables["Building"].Names, "desc"));
            Eq("掌门洞府", config.Buildings["zhangMenDongFu"].Name);
            Eq("金丹", config.Realms[3].Name);
            Eq("灵力", config.Attributes["lingLi"].Name);
            Eq("灵石", config.Resources["lingShi"].Name);
            Eq("修复大殿", config.Quests[0].Desc);
            Eq("确定", config.Localization.Get("global_ui_confirm_0001"));
            Eq("主线", config.Localization.GetEnum("taskType", "main"));
            True(config.Localization.Count >= 97, $"多语言条目 {config.Localization.Count} < 97");
            True(tables["Localization"].UsesStringKey, "多语言表应以字符串 key 为主键");
            True(tables["Localization"].Find("global_ui_confirm_0001") != null, "字符串主键查找失败");
        }

        private static void TestLocalizationSwitch()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            var en = GameConfigData.From(tables, GameConfig.LanguageEnUs);
            Eq(GameConfig.LanguageEnUs, en.Localization.Language);
            Eq("Great Hall", en.Buildings[GameConfig.BuildingDaDian].Name);
            Eq("Spirit Field", en.Buildings[GameConfig.BuildingLingTian].Name);
            Eq("Spirit Stone", en.Resources["lingShi"].Name);
            Eq("Confirm", en.Localization.Get("global_ui_confirm_0001"));
            Eq("Main", en.Localization.GetEnum("taskType", "main"));
            Eq("Sect Seat", en.Localization.GetEnum("worldMapType", "sect"));
            // 逻辑/枚举字段不参与本地化（系统按英文 code 比较）
            Eq("production", en.Buildings[GameConfig.BuildingLingTian].Type);
            Eq("reclaim", en.Buildings[GameConfig.BuildingLingTian].Verb);

            var tw = GameConfigData.From(tables, GameConfig.LanguageZhTw);
            Eq("靈田", tw.Buildings[GameConfig.BuildingLingTian].Name);
            Eq("練氣", tw.Realms[1].Name);
        }

        private static void TestLocalizationFallback()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            var unknown = GameConfigData.From(tables, "frFR"); // 未支持的语言
            Eq(GameConfig.LanguageZhCn, unknown.Localization.Language);
            Eq("大殿", unknown.Buildings[GameConfig.BuildingDaDian].Name);

            var config = GameConfigData.From(tables, GameConfig.LanguageEnUs);
            Eq("未知文本", config.Localization.Resolve("global_not_exist_9999", "未知文本"));
            Eq("global_not_exist_9999", config.Localization.Resolve("global_not_exist_9999", null));
            True(config.Localization.MissingKeys.Contains("global_not_exist_9999"), "缺失 key 未记录");
            True(!config.Localization.Has("global_not_exist_9999"), "Has 应为 false");
            Eq("源文本", config.Localization.Resolve(null, "源文本"));

            // 旧配置（无 9901 多语言表）仍可加载，展示字段原样保留 key
            var noLocalization = new Dictionary<string, ConfigTable>(tables);
            noLocalization.Remove("Localization");
            var legacy = GameConfigData.From(noLocalization);
            Eq("4001_Building_name_40010001", legacy.Buildings[GameConfig.BuildingDaDian].Name);
            Eq(0, legacy.Localization.Count);
        }

        private static void TestConfigExportRules()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            True(Array.IndexOf(tables["Global"].Names, "desc") < 0, "Global.desc 应标记 # 不导出");
            True(Array.IndexOf(tables["Localization"].Names, "remark") < 0, "Localization.remark 应标记 # 不导出");
            True(Array.IndexOf(tables["Building"].Names, "desc") < 0, "Building.desc 应标记 # 不导出");
            True(Array.IndexOf(tables["Event"].Names, "desc") < 0, "Event.desc 应标记 # 不导出");

            var building = tables["Building"];
            foreach (var row in building.Rows)
            {
                int id = row.GetInt("id");
                Eq(LocalizationKeys.For("Building", 4001, "name", id), row.GetString("name"));
            }

            // Task.desc 是任务文案（展示文本），仍然导出为 key
            var task = tables["Task"];
            foreach (var row in task.Rows)
            {
                int id = row.GetInt("id");
                Eq(LocalizationKeys.For("Task", 6001, "desc", id), row.GetString("desc"));
            }

            // 除多语言表外，导出数据必须全英文
            foreach (var pair in tables)
            {
                if (pair.Key == "Localization")
                    continue;
                foreach (var row in pair.Value.Rows)
                    foreach (var value in row.Values)
                        CheckEnglish(pair.Key, value);
            }
        }

        private static void CheckEnglish(string table, object value)
        {
            if (value is string s)
            {
                foreach (char c in s)
                    if (c >= '\u4E00' && c <= '\u9FFF')
                        throw new Exception($"{table} 导出数据含中文：{s}");
            }
            else if (value is List<object> list)
            {
                foreach (var item in list)
                    CheckEnglish(table, item);
            }
        }

        private static void TestBuilding()
        {
            var game = new GameState();
            game.Start();
            True(!game.CanRecruit, "初始不应可招收");
            True(!game.RecruitWave(), "未解锁时招收应失败");

            var daDian = game.Config.Buildings[GameConfig.BuildingDaDian];
            var shanMen = game.Config.Buildings[GameConfig.BuildingShanMen];

            Eq(game.Config.InitialLingShi, game.LingShi);
            True(game.Build(GameConfig.BuildingDaDian), "建造大殿失败");
            Eq(game.Config.InitialLingShi - daDian.CostLingShi, game.LingShi);

            for (int i = 0; i < daDian.BuildTime; i++) game.Tick(1f);
            Eq(1, game.GetBuildingLevel(GameConfig.BuildingDaDian));

            True(game.Build(GameConfig.BuildingShanMen), "建造山门失败");
            for (int i = 0; i < shanMen.BuildTime; i++) game.Tick(1f);
            Eq(1, game.GetBuildingLevel(GameConfig.BuildingShanMen));

            True(game.CanRecruit, "建成后应可招收");
            True(game.RecruitWave(), "招收应成功");
            Eq(game.Config.RecruitWaveCount + 2, game.DiscipleCount);
        }

        private static void TestSaveMigration()
        {
            // 模拟 v1 旧档（无 days/savedAt/hero 字段，无主角）
            var v1 = new Dictionary<string, object>
            {
                ["version"] = 1,
                ["sectLevel"] = 3,
                ["reputation"] = 120,
                ["resources"] = new Dictionary<string, int> { ["lingShi"] = 500, ["lingZhi"] = 7 },
                ["disciples"] = new List<object>
                {
                    new Dictionary<string, object>
                    {
                        ["lingLi"] = 40, ["lingGen"] = 50, ["hunLi"] = 45, ["genGu"] = 55,
                        ["wuXing"] = 60, ["tiPo"] = 50, ["jiYuan"] = 48,
                        ["profession"] = "zhongZhi", ["potential"] = 2,
                        ["realmId"] = 1, ["layer"] = 3, ["cultivation"] = 12.5f,
                        ["lifespan"] = 300, ["state"] = 1, ["energy"] = 80, ["energyMax"] = 100,
                        ["prodRecipe"] = "", ["prodProgress"] = 0f, ["prodDuration"] = 0f,
                    },
                },
                ["buildings"] = new List<object>
                {
                    new Dictionary<string, object> { ["key"] = "daDian", ["level"] = 2, ["q"] = 0, ["r"] = 0 },
                },
                ["beasts"] = new List<object>
                {
                    new Dictionary<string, object> { ["level"] = 3, ["growth"] = 25f },
                },
            };
            string json = Json.Write(v1);

            var game = new GameState();
            game.Start();
            SaveSystem.Deserialize(game, json);

            // GameState.SectLevel 由已建成建筑数量推导（存的是宗门状态字段，此处校验 1 栋建筑）
            Eq(1, game.SectLevel);
            Eq(120, game.Reputation);
            Eq(500, game.GetResource("lingShi"));
            Eq(7, game.GetResource("lingZhi"));
            Eq(1, game.DiscipleCount);
            Eq(2, game.GetBuildingLevel(GameConfig.BuildingDaDian));
            Eq(1, game.BeastCount);
            Eq(0, game.HeroCount); // v1 无主角：由调用方 SpawnHero 兜底
            game.SpawnHero();
            Eq(1, game.HeroCount);

            // 再存一次 → v2 且含主角，可往返
            string v2Json = SaveSystem.Serialize(game);
            var game2 = new GameState();
            game2.Start();
            SaveSystem.Deserialize(game2, v2Json);
            Eq(1, game2.HeroCount);
            True(game2.World.GetPool<HeroOrigin>().Has(game2.World.GetPool<HeroTag>().GetEntity(0)), "v2 主角含出身");
        }

        private static void TestSaveLoad()
        {
            var game = new GameState();            game.Start();
            game.RecruitWave(2);
            game.Build(GameConfig.BuildingDaDian);
            game.Build(GameConfig.BuildingLingTian);
            for (int i = 0; i < 3; i++) game.Tick(1f); // 建成大殿(3)+灵田(1)
            game.AssignProfession(game.GetDisciple(0), GameConfig.ProfessionPlant);
            game.StartProduction(game.GetDisciple(0), GameConfig.RecipeLingZhi);
            game.TameBeast(); // 驯养 1 灵兽
            for (int i = 0; i < 3; i++) game.Tick(1f); // 产出 3 灵植

            string json = SaveSystem.Serialize(game);

            var game2 = new GameState();
            game2.Start();
            SaveSystem.Deserialize(game2, json);

            Eq(game.LingShi, game2.LingShi);
            Eq(game.LingZhi, game2.LingZhi);
            Eq(game.DiscipleCount, game2.DiscipleCount);
            Eq(game.GetBuildingLevel(GameConfig.BuildingDaDian), game2.GetBuildingLevel(GameConfig.BuildingDaDian));
            Eq(game.BeastCount, game2.BeastCount);
        }

        private static void TestConfigManager()
        {
            string srcDir = FindConfigDir();
            string tmpDir = Path.Combine(Path.GetTempPath(), "ImmortalSect_ConfigTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmpDir);
            foreach (var f in Directory.GetFiles(srcDir, "*.json"))
                File.Copy(f, Path.Combine(tmpDir, Path.GetFileName(f)));

            try
            {
                var mgr = new ConfigManager(tmpDir);
                var c1 = mgr.Load();
                Eq(3, c1.RecruitWaveCount);

                // 改配置后热更
                SetGlobalValue(Path.Combine(tmpDir, "Global.json"), "recruitWaveCount", "7");
                var c2 = mgr.Reload();
                Eq(7, c2.RecruitWaveCount);

                // 切换语言：重载配置并按新语言映射文本
                var c3 = mgr.SetLanguage(GameConfig.LanguageEnUs);
                Eq(GameConfig.LanguageEnUs, mgr.Language);
                Eq("Great Hall", c3.Buildings[GameConfig.BuildingDaDian].Name);
                Eq(7, c3.RecruitWaveCount);
            }
            finally
            {
                Directory.Delete(tmpDir, true);
            }
        }

        private static void SetGlobalValue(string path, string key, string value)
        {
            var root = (Dictionary<string, object>)Json.Parse(File.ReadAllText(path));
            foreach (var rowObj in (List<object>)root["data"])
            {
                var row = (List<object>)rowObj;
                if ((string)row[1] == key)
                {
                    row[2] = value;
                    break;
                }
            }
            File.WriteAllText(path, Json.Write(root));
        }

        private static void TestBootstrap()
        {
            var game = Bootstrap.CreateGame(FindConfigDir());
            Eq(0, game.DiscipleCount);
            True(!game.CanRecruit, "开局未建大殿/山门，不可招收");
            True(game.GetResource(GameConfig.ResourceLingShi) >= 0, "资源库存应初始化");
        }

        private static void TestRealm()
        {
            var game = new GameState();
            game.Start();
            game.RecruitWave(1);
            int d = game.GetDisciple(0);
            var realmPool = game.World.GetPool<Realm>();

            // 修炼 3 天：20/天 × 3 = 60
            for (int i = 0; i < 3; i++) game.Tick(1f);
            Eq(60f, realmPool.Get(d).Cultivation);

            // 缩短寿元到 3 天 → 再推进 3 天坐化
            game.World.GetPool<Lifespan>().Get(d).Days = 3;
            for (int i = 0; i < 3; i++) game.Tick(1f);
            Eq(0, game.DiscipleCount);
        }

        private static void TestGuide()
        {
            var game = new GameState();
            game.Start();
            Eq(1, game.GuideStep);

            // 1. 建大殿 → 2
            game.Build(GameConfig.BuildingDaDian);
            for (int i = 0; i < 3; i++) game.Tick(1f);
            Eq(2, game.GuideStep);

            // 建灵田（生产前置）
            game.Build(GameConfig.BuildingLingTian);
            for (int i = 0; i < 1; i++) game.Tick(1f);

            // 2. 招收 → 3
            game.RecruitWave(1);
            Eq(3, game.GuideStep);

            // 3. 分派 → 4
            game.AssignProfession(game.GetDisciple(0), GameConfig.ProfessionPlant);
            Eq(4, game.GuideStep);

            // 4. 首次生产 → 5
            game.StartProduction(game.GetDisciple(0), GameConfig.RecipeLingZhi);
            game.Tick(1f);
            Eq(5, game.GuideStep);

            // 5. 完成任务（收获 10 灵植）→ 6
            while (game.LingZhi < game.Config.QuestTargetLingZhi)
                game.Tick(1f);
            Eq(6, game.GuideStep);
        }

        private static void TestProductionChain()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            var config = GameConfigData.From(tables);
            var game = new GameState(config);
            game.Start();

            game.RecruitWave(2);
            game.Build("lingTian");   // 种植→灵田
            game.Build("danFang");    // 炼丹→丹房
            for (int i = 0; i < 3; i++) game.Tick(1f); // 建灵田(1)+丹房(3)

            int d0 = game.GetDisciple(0);
            int d1 = game.GetDisciple(1);
            game.AssignProfession(d0, "zhongZhi");   // 种植
            game.AssignProfession(d1, "lianDan");    // 炼丹
            game.StartProduction(d0, "zhongZhi_caoYao");    // 种植→草药
            game.StartProduction(d1, "lianDan_xiuLianDan"); // 炼丹→丹药

            for (int i = 0; i < 40; i++) game.Tick(1f);

            True(game.GetResource("caoYao") >= 0, "草药资源应存在");
            True(game.GetResource("danYao") >= 1, $"丹药应产出，实际 {game.GetResource("danYao")}");
        }

        private static void TestCombat()
        {
            var cfg = GameConfigData.Defaults().Combat;

            // 金克木：双方属性相同，金方应胜（金攻木 1.4x，木攻金 0.7x）
            var jin = new CombatUnit { Name = "金", Attack = 10, Defense = 0, Hp = 50, Speed = 10, Element = "metal" };
            var mu = new CombatUnit { Name = "木", Attack = 10, Defense = 0, Hp = 50, Speed = 10, Element = "wood" };
            var r1 = CombatResolver.Resolve(new List<CombatUnit> { jin }, new List<CombatUnit> { mu }, cfg);
            True(r1.AllyWin, "金克木，金方应获胜");

            // 强者胜
            var strong = new CombatUnit { Name = "强者", Attack = 50, Defense = 10, Hp = 100, Speed = 20, Element = "metal" };
            var weak = new CombatUnit { Name = "弱者", Attack = 5, Defense = 0, Hp = 20, Speed = 5, Element = "wood" };
            var r2 = CombatResolver.Resolve(new List<CombatUnit> { strong }, new List<CombatUnit> { weak }, cfg);
            True(r2.AllyWin, "强者应获胜");

            // 布阵：前排坦克承伤，后排输出受保护
            var front = new CombatUnit { Name = "前排", Attack = 5, Defense = 0, Hp = 100, Speed = 10, Element = "metal", Formation = 0 };
            var back = new CombatUnit { Name = "后排", Attack = 20, Defense = 0, Hp = 10, Speed = 10, Element = "fire", Formation = 2 };
            var enemy = new CombatUnit { Name = "敌", Attack = 15, Defense = 0, Hp = 50, Speed = 5, Element = "wood", Formation = 0 };
            var r3 = CombatResolver.Resolve(new List<CombatUnit> { front, back }, new List<CombatUnit> { enemy }, cfg);
            True(r3.AllyWin, "我方应获胜");
            True(!r3.Log.Any(l => l.Contains("敌→后排")), "后排不应被攻击（前排优先承伤）");
        }

        private static void TestMagicTide()
        {
            var cfg = GameConfigData.Defaults().Combat;
            var defender = new CombatUnit { Name = "主角", Attack = 20, Defense = 5, Hp = 100, MaxHp = 100, Speed = 10, Element = "metal", Formation = 0 };
            var waves = new List<List<CombatUnit>>
            {
                new List<CombatUnit> { new CombatUnit { Name = "魔1", Attack = 10, Defense = 0, Hp = 30, MaxHp = 30, Speed = 5, Element = "wood", Formation = 0 } },
                new List<CombatUnit> { new CombatUnit { Name = "魔2", Attack = 15, Defense = 0, Hp = 40, MaxHp = 40, Speed = 6, Element = "wood", Formation = 0 } },
                new List<CombatUnit> { new CombatUnit { Name = "魔3", Attack = 20, Defense = 0, Hp = 50, MaxHp = 50, Speed = 7, Element = "wood", Formation = 0 } },
            };
            var r = MagicTideResolver.Resolve(new List<CombatUnit> { defender }, waves, cfg);
            True(r.Survived, "应守住 3 波魔潮");
            Eq(3, r.WavesCleared);

            // 弱者守不住
            var weak = new CombatUnit { Name = "弱者", Attack = 5, Defense = 0, Hp = 20, MaxHp = 20, Speed = 5, Element = "metal", Formation = 0 };
            var r2 = MagicTideResolver.Resolve(new List<CombatUnit> { weak }, waves, cfg);
            True(!r2.Survived, "弱者不应守住");
        }

        private static void TestWorldMap()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            var config = GameConfigData.From(tables);
            var map = new WorldMap(config);

            True(map.IsExplored("sect"), "原点应已探索");
            True(map.Explore("city", 0, 0), "city 应可探索");
            True(map.IsExplored("city"), "city 应已探索");

            True(!map.Explore("secret_01", 1, 0), "market 未探索，secret_01 不可达");
            True(map.Explore("market", 0, 0), "market 应可探索");
            True(!map.Explore("secret_01", 0, 0), "境界不足，secret_01 不可探索");
            True(map.Explore("secret_01", 1, 0), "secret_01 应可探索");
            True(map.Explore("blessed_01", 2, 50), "blessed_01 应可探索（境界2+声望50）");
            True(map.Explore("magic_frontier", 3, 50), "magic_frontier 应可探索（境界3）");
        }

        private static void TestExpedition()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            var config = GameConfigData.From(tables);
            var game = new GameState(config);
            game.Start();
            game.SpawnHero();
            game.RecruitWave(2);
            int before = game.LingShi;

            True(game.ExploreNode("city"), "city 探索失败");
            True(game.ExploreNode("market"), "market 探索失败");
            True(game.ExploreNode("secret_01"), "秘境探索失败");
            True(game.Map.IsExplored("secret_01"), "秘境应已探索");
            True(game.LingShi > before, "探索秘境应有灵石奖励");
        }

        private static void TestWorkOrder()
        {
            var game = new GameState();
            game.Start();
            game.RecruitWave(2);

            game.AddOrder("建造", "daDian", 2, 3f);
            game.AddOrder("采集", "kuang", 1, 2f);

            for (int i = 0; i < 5; i++) game.Tick(1f);

            Eq(2, game.CompletedOrders);
            Eq(0, game.PendingOrders);

            // 优先级：1 名弟子时，高优先订单先完成
            var g2 = new GameState();
            g2.Start();
            g2.RecruitWave(1);
            g2.AddOrder("建造", "low", 1, 1f);
            g2.AddOrder("建造", "high", 5, 1f);
            for (int i = 0; i < 3; i++) g2.Tick(1f);
            Eq("high", g2.CompletedOrderTargets[0]);
        }

        private static void TestWorkOrderPosition()
        {
            var game = new GameState();
            game.Start();
            game.RecruitWave(1);
            int d = game.GetDisciple(0);

            var pos = new HexPos(5, 7);
            game.AddOrder("建造", "test", 3, 3f, pos);
            game.Tick(1f); // 首次 tick 分派空闲弟子

            True(game.TryGetDiscipleWorkTarget(d, out var assigned), "弟子应被分配到工地");
            Eq(pos.Q, assigned.Q);
            Eq(pos.R, assigned.R);
        }

        private static void TestBuildingUpgrade()
        {
            var game = new GameState();
            game.Start();

            game.Build(GameConfig.BuildingDaDian);
            for (int i = 0; i < 3; i++) game.Tick(1f);
            Eq(1, game.GetBuildingLevel(GameConfig.BuildingDaDian));

            True(game.Upgrade(GameConfig.BuildingDaDian), "升级大殿失败");
            for (int i = 0; i < 4; i++) game.Tick(1f); // 升级耗时 = 3 + 1
            Eq(2, game.GetBuildingLevel(GameConfig.BuildingDaDian));
        }

        private static void TestBuildDuplicate()
        {
            var game = new GameState();
            game.Start();
            True(game.Build(GameConfig.BuildingDaDian), "首次建造应成功");
            True(!game.Build(GameConfig.BuildingDaDian), "重复建造应失败");
            True(!game.Upgrade(GameConfig.BuildingShanMen), "未建成的山门不可升级");
        }

        private static void TestEvent()
        {
            var game = new GameState();
            game.Start();
            int before = game.LingShi;
            for (int i = 0; i < 20; i++) game.Tick(1f);
            True(game.EventsTriggered > 0, "应有随机事件触发");
            True(game.LingShi > before, "事件应带来资源变化（天降机缘 +50 灵石）");
        }

        private static void TestReputation()
        {
            var game = new GameState();
            game.Start();
            Eq(0, game.Reputation);

            // 建大殿 → +5（建造）+10（主线「修复大殿」完成）
            game.Build(GameConfig.BuildingDaDian);
            for (int i = 0; i < 3; i++) game.Tick(1f);
            True(game.Reputation >= 15, $"声望应随建造/任务增长，实际 {game.Reputation}");
        }

        private static void TestCombatPower()
        {
            var game = new GameState();
            game.Start();
            Eq(0, game.SectCombatPower);

            game.RecruitWave(2); // 2 弟子（练气1层）= 2 × (10 + 2) = 24
            Eq(24, game.SectCombatPower);

            game.TameBeast(); // 1 灵兽 Lv1 = 10
            Eq(34, game.SectCombatPower);
        }

        private static void TestSectLevel()
        {
            var game = new GameState();
            game.Start();
            Eq(0, game.SectLevel);
            game.Build(GameConfig.BuildingDaDian);
            game.Build(GameConfig.BuildingShanMen);
            game.Build(GameConfig.BuildingLingTian);
            for (int i = 0; i < 3; i++) game.Tick(1f);
            Eq(3, game.SectLevel); // 3 座已建成建筑
        }

        private static void TestHero()
        {
            var game = new GameState();
            game.Start();
            Eq(0, game.SectCombatPower);

            game.SpawnHero(); // 主角 练气1层 = 20 + 2 = 22
            Eq(22, game.SectCombatPower);

            game.SpawnHero(); // 主角唯一，第二次无效
            Eq(1, game.HeroCount);
        }

        private static void TestBeast()
        {
            var game = new GameState();
            game.Start();
            game.TameBeast();
            game.TameBeast();
            Eq(2, game.BeastCount);

            // 成长 10/天 → 10 天后两只灵兽都升到 Lv2 → 战力 2×2×10 = 40
            for (int i = 0; i < 10; i++) game.Tick(1f);
            Eq(40, game.SectCombatPower);
        }

        private static void TestBuildingCapacity()
        {
            var game = new GameState();
            game.Start();

            game.Build(GameConfig.BuildingLingTian); // 灵田：每级容量 1
            for (int i = 0; i < 1; i++) game.Tick(1f); // 建成
            Eq(1, game.GetBuildingCapacity(GameConfig.BuildingLingTian));

            game.RecruitWave(2);
            True(game.CanAssignProfession(GameConfig.ProfessionPlant), "未分派应可分派");
            game.AssignProfession(game.GetDisciple(0), GameConfig.ProfessionPlant);
            True(!game.CanAssignProfession(GameConfig.ProfessionPlant), "满员后应不可再分派");
        }

        private static void TestHexMapGenerate()
        {
            var game = new GameState();
            game.Start();
            var hex = game.HexMap;
            True(hex.Count > 0, "六边形地图应有地块");

            // 同种子同地图
            var g2 = new GameState();
            g2.Start();
            Eq(hex.Count, g2.HexMap.Count);

            // 大殿遗址是废墟
            var site = hex.FindRuinSite(GameConfig.BuildingDaDian);
            Eq((byte)HexTerrain.Ruin, hex.GetTile(site).Terrain);

            // 应有湖泊/沃土（地图全平，无河流）
            bool hasFertile = false, hasLake = false;
            foreach (var p in hex.AllPositions())
            {
                var t = hex.GetTile(p);
                if ((HexTerrain)t.Terrain == HexTerrain.Fertile) hasFertile = true;
                if ((HexTerrain)t.Terrain == HexTerrain.Lake) hasLake = true;
            }
            True(hasFertile, "应有沃土");
            True(hasLake, "应有湖泊");
        }

        private static void TestHexFertile()
        {
            var game = new GameState();
            game.Start();

            HexPos fertile = default, land = default;
            bool f = false, l = false;
            foreach (var p in game.HexMap.AllPositions())
            {
                var t = game.HexMap.GetTile(p);
                if (!f && (HexTerrain)t.Terrain == HexTerrain.Fertile && t.BuildingEntity == 0) { fertile = p; f = true; }
                if (!l && (HexTerrain)t.Terrain == HexTerrain.Land && t.Reclaimed && t.BuildingEntity == 0) { land = p; l = true; }
                if (f && l) break;
            }
            True(f, "应存在沃土");
            True(l, "应存在可建普通土地");

            True(game.BuildHexAt(GameConfig.BuildingLingTian, fertile), "沃土应可开垦灵田");
            True(!game.BuildHexAt(GameConfig.BuildingLingTian, land), "普通土地不可开垦灵田（需沃土）");
        }

        // ---------------- HFSM（层级状态机） ----------------

        private sealed class FsmCtx
        {
            public readonly List<string> Log = new List<string>();
            public bool SwitchBack;
        }

        private class LogState : HfsmState<FsmCtx>
        {
            private readonly string _tag;
            public LogState(string name, string tag) : base(name) { _tag = tag; }
            protected override void OnEnter(FsmCtx ctx) => ctx.Log.Add("+" + _tag);
            protected override void OnExit(FsmCtx ctx) => ctx.Log.Add("-" + _tag);
        }

        private sealed class CombatRoot : LogState
        {
            public readonly LogState Attack = new LogState("attack", "attack");
            public readonly LogState Evade = new LogState("evade", "evade");

            public CombatRoot() : base("combat", "combat")
            {
                AddChild(Attack);
                AddChild(Evade);
            }
        }

        private static void TestHfsmEvent()
        {
            var ctx = new FsmCtx();
            var idle = new LogState("idle", "idle");
            var combat = new CombatRoot();
            var run = new LogState("run", "run");

            // 共享转换放父层：idle 是根（事件 1 进战斗）；combat 处理其所有子状态共用的出口/事件
            idle.AddTransition(1, combat);
            combat.AddTransition(2, idle);        // 任意战斗子状态收到 2 → 回 idle
            combat.AddTransition(4, run);         // 任意战斗子状态收到 4 → 追击
            combat.Attack.AddTransition(3, combat.Evade); // 子状态细节：attack 里 3 → 闪避（覆盖父层）

            var fsm = new HfsmMachine<FsmCtx>(ctx);
            fsm.Start(idle);
            Eq("idle", fsm.Active.Name);

            True(fsm.Trigger(1), "根状态应处理事件 1");
            Eq("attack", fsm.Active.Name); // combat 的默认子状态

            True(fsm.Trigger(3), "attack 自身应处理事件 3（子优先）");
            Eq("evade", fsm.Active.Name);

            True(fsm.Trigger(4), "evade 未处理，应由父状态 combat 处理（冒泡）");
            Eq("run", fsm.Active.Name);

            fsm.TransitionTo(combat);
            Eq("attack", fsm.Active.Name); // 显式回 combat → 默认子状态

            True(fsm.Trigger(2), "attack 未处理，应由父状态 combat 处理（共享出口）");
            Eq("idle", fsm.Active.Name);
            True(!fsm.Trigger(9), "无人处理的事件应返回 false");
        }

        private static void TestHfsmCondition()
        {
            var ctx = new FsmCtx();
            var idle = new LogState("idle", "idle");
            var combat = new CombatRoot();
            idle.AddTransition(c => true, combat);                 // 条件转换：idle 立即进战斗
            combat.Evade.AddTransition(c => !c.SwitchBack, combat.Attack); // evade 中条件满足 → 回攻击

            var fsm = new HfsmMachine<FsmCtx>(ctx);
            fsm.Start(idle);
            Eq("idle", fsm.Active.Name);

            fsm.Update(0.1f);
            Eq("attack", fsm.Active.Name); // 条件转换：idle → combat → attack

            fsm.TransitionTo(combat.Evade);
            Eq("evade", fsm.Active.Name);

            fsm.Update(0.1f);
            Eq("attack", fsm.Active.Name); // evade 条件转换回 attack
        }

        private static void TestHfsmTransitionPath()
        {
            var ctx = new FsmCtx();
            var combat = new CombatRoot();
            var fsm = new HfsmMachine<FsmCtx>(ctx);
            fsm.Start(combat);
            ctx.Log.Clear();

            // 兄弟状态切换：只退出 attack、进入 evade，父状态 combat 保持激活（HFSM 核心价值）
            fsm.TransitionTo(combat.Evade);
            Eq("-attack", ctx.Log[0]);
            Eq("+evade", ctx.Log[1]);
            Eq(2, ctx.Log.Count);

            fsm.TransitionTo(combat.Attack);
            Eq("-evade", ctx.Log[2]);
            Eq("+attack", ctx.Log[3]);

            // 自转换：重启当前叶子
            fsm.TransitionTo(combat.Attack);
            Eq("-attack", ctx.Log[4]);
            Eq("+attack", ctx.Log[5]);

            // 停止：叶子到根逐层退出
            fsm.Stop();
            Eq("-attack", ctx.Log[6]);
            Eq("-combat", ctx.Log[7]);
        }

        // ---------------- 对象池（Core/Pool） ----------------

        private sealed class PoolItem : IPoolable
        {
            public int Value;
            public bool ResetCalled;
            public void Reset() { ResetCalled = true; Value = 0; }
        }

        private static void TestObjectPool()
        {
            int created = 0;
            var pool = new ObjectPool<PoolItem>(() => { created++; return new PoolItem { Value = 42 }; });

            var a = pool.Get();
            Eq(0, pool.FreeCount);
            a.Value = 7;
            pool.Release(a);
            Eq(1, pool.FreeCount);
            True(a.ResetCalled, "归还应重置（IPoolable.Reset）");
            Eq(0, a.Value);

            var b = pool.Get();
            True(ReferenceEquals(a, b), "应复用同一实例");
            Eq(1, created);

            var c = pool.Get(); // 不足则扩容 new
            Eq(2, created);
            pool.Release(c);
            Eq(1, pool.FreeCount); // 仅 c 空闲（a/b 仍在外）

            // 重置回调（IPoolable 与回调都执行）
            bool callback = false;
            var pool2 = new ObjectPool<PoolItem>(() => new PoolItem(), x => callback = true);
            var item = pool2.Get();
            pool2.Release(item);
            True(item.ResetCalled, "IPoolable.Reset 应执行");
            True(callback, "reset 回调应执行");

            // 预热受上限约束；Release 超上限丢弃；收缩/清空
            var pool3 = new ObjectPool<PoolItem>(() => new PoolItem(), null, maxCapacity: 2);
            pool3.Prewarm(5);
            Eq(2, pool3.FreeCount);
            var x = pool3.Get();
            pool3.Release(x);
            Eq(2, pool3.FreeCount);
            var y = pool3.Get();
            pool3.Release(y);
            Eq(2, pool3.FreeCount); // 超上限的归还被丢弃
            pool3.Trim(1);
            Eq(1, pool3.FreeCount);
            pool3.Clear();
            Eq(0, pool3.FreeCount);
        }

        private static void TestPoolRegistry()
        {
            var registry = new PoolRegistry<string, PoolItem>(key => () => new PoolItem { Value = key.Length });

            var a = registry.Get("aa");
            Eq(2, a.Value);
            var b = registry.Get("bbb");
            Eq(3, b.Value);

            registry.Release("aa", a);
            registry.Release("bbb", b);
            Eq(1, registry.GetPool("aa").FreeCount);
            Eq(1, registry.GetPool("bbb").FreeCount);

            var a2 = registry.Get("aa"); // 分池隔离：aa 的池只放回 aa 的实例
            True(ReferenceEquals(a, a2), "同 key 应复用同一实例");
            Eq(0, a2.Value); // Release 时已重置状态

            registry.ClearAll();
            Eq(0, registry.GetPool("aa").FreeCount);
            Eq(0, registry.GetPool("bbb").FreeCount);
        }

        // ---------------- 配置（Core/Config） ----------------

        private static void TestConfigBinary()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            True(tables.ContainsKey("Building"), "应加载 Building 表");
            var jsonTable = tables["Building"];

            var tmp = Path.Combine(Path.GetTempPath(), "ImmortalSect_Bin_" + Guid.NewGuid().ToString("N") + ".bin");
            try
            {
                // JSON → 二进制 → 读回，结构一致
                ConfigBinary.Write(jsonTable, tmp);
                var binTable = ConfigBinary.Read(tmp);

                Eq(jsonTable.Id, binTable.Id);
                Eq(jsonTable.Key, binTable.Key);
                Eq(jsonTable.Names.Length, binTable.Names.Length);
                Eq(jsonTable.Rows.Count, binTable.Rows.Count);
                for (int i = 0; i < binTable.Names.Length; i++)
                    Eq(jsonTable.Names[i], binTable.Names[i]);

                // 强类型字段往返一致
                var rj = jsonTable.Rows[0];
                var rb = binTable.Rows[0];
                Eq(rj.GetInt("id"), rb.GetInt("id"));
                Eq(rj.GetString("key"), rb.GetString("key"));
                Eq(rj.GetString("name"), rb.GetString("name"));
                Eq(rj.GetString("verb"), rb.GetString("verb"));
                Eq(rj.GetInt("costLingShi"), rb.GetInt("costLingShi"));
                Eq(rj.GetInt("buildTime"), rb.GetInt("buildTime"));

                // 数组字段（WorldMap.links）往返一致
                var worldJson = tables["WorldMap"];
                ConfigBinary.Write(worldJson, tmp);
                var worldBin = ConfigBinary.Read(tmp);
                var linksJson = worldJson.Rows[0].GetStringArray("links");
                var linksBin = worldBin.Rows[0].GetStringArray("links");
                Eq(linksJson.Length, linksBin.Length);
                for (int i = 0; i < linksJson.Length; i++)
                    Eq(linksJson[i], linksBin[i]);

                // 跨语言一致性：直接读 Python 导出器写出的 .bin，与 JSON 表结构一致
                var exportedBin = Path.Combine(FindConfigDir(), "Building.bin");
                if (File.Exists(exportedBin))
                {
                    var pyBin = ConfigBinary.Read(exportedBin);
                    Eq(jsonTable.Id, pyBin.Id);
                    Eq(jsonTable.Key, pyBin.Key);
                    Eq(jsonTable.Rows.Count, pyBin.Rows.Count);
                    Eq(jsonTable.Rows[0].GetString("name"), pyBin.Rows[0].GetString("name"));
                    Eq(jsonTable.Rows[0].GetString("verb"), pyBin.Rows[0].GetString("verb"));
                    Eq(jsonTable.Rows[0].GetInt("costLingShi"), pyBin.Rows[0].GetInt("costLingShi"));
                    Eq(jsonTable.Rows[0].GetInt("capacityPerLevel"), pyBin.Rows[0].GetInt("capacityPerLevel"));
                }
            }
            finally
            {
                File.Delete(tmp);
            }
        }

        private static void TestConfigDatabase()
        {
            string baseDir = Path.Combine(Path.GetTempPath(), "ImmortalSect_CfgBase_" + Guid.NewGuid().ToString("N"));
            string patchDir = Path.Combine(Path.GetTempPath(), "ImmortalSect_CfgPatch_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(baseDir);
            Directory.CreateDirectory(patchDir);
            try
            {
                // 底包：A.json（value=1）；patch：A.bin（value=2）+ 仅 patch 的 B.bin（value=7）
                File.WriteAllText(Path.Combine(baseDir, "A.json"), TableJson("A", 1));
                ConfigBinary.Write(ConfigRepository.LoadFromJson(TableJson("A", 2)), Path.Combine(patchDir, "A.bin"));
                ConfigBinary.Write(ConfigRepository.LoadFromJson(TableJson("B", 7)), Path.Combine(patchDir, "B.bin"));

                var db = new ConfigDatabase(patchDir, baseDir);
                Eq(2, db.DirectoryCount);

                var a = db.Load("A"); // patch 优先（.bin）
                True(a != null, "A 应可加载");
                Eq(2, a.Rows[0].GetInt("value"));

                var b = db.Load("B"); // 仅 patch 有的表，二进制按需加载
                True(b != null, "B 应可加载");
                Eq(7, b.Rows[0].GetInt("value"));

                // 缓存 + 热更失效回退
                File.Delete(Path.Combine(patchDir, "A.bin"));
                Eq(2, db.Load("A").Rows[0].GetInt("value")); // 命中缓存
                db.Invalidate("A");
                Eq(1, db.Load("A").Rows[0].GetInt("value")); // 失效后回退底包 json

                True(db.Load("NotExist") == null, "不存在的表返回 null");
                Eq(2, db.CachedCount);
            }
            finally
            {
                Directory.Delete(baseDir, true);
                Directory.Delete(patchDir, true);
            }
        }

        private static string TableJson(string key, int value)
            => "{\"id\":1001,\"key\":\"" + key + "\",\"names\":[\"id\",\"value\",\"tags\"],\"types\":[\"int\",\"int\",\"array<int>\"],\"data\":[[1," + value + ",[1,2]]]}";

        // ---------------- 主菜单（新游戏/存档槽位） ----------------

        private static void TestNewGameOptions()
        {
            Eq(90, NewGameOptions.QualityRange(NewGameOptions.QualityHeaven).min);
            Eq(40, NewGameOptions.QualityRange(NewGameOptions.QualityMixed).min);
            Eq(1f, NewGameOptions.DifficultyEventScale(NewGameOptions.DifficultyNormal));
            True(Math.Abs(0.8f - NewGameOptions.DifficultyEventScale(NewGameOptions.DifficultyHard)) < 0.001f, "困难事件间隔 0.8");
            True(Math.Abs(0.6f - NewGameOptions.DifficultyEventScale(NewGameOptions.DifficultyHell)) < 0.001f, "地狱事件间隔 0.6");
            Eq(200, NewGameOptions.DifficultyInitialLingShi(NewGameOptions.DifficultyNormal));
            Eq(150, NewGameOptions.DifficultyInitialLingShi(NewGameOptions.DifficultyHard));
            Eq(100, NewGameOptions.DifficultyInitialLingShi(NewGameOptions.DifficultyHell));
            Eq("金", NewGameOptions.ElementLabel(NewGameOptions.ElementMetal));
            Eq("天灵根", NewGameOptions.QualityLabel(NewGameOptions.QualityHeaven));
            Eq("地狱", NewGameOptions.DifficultyLabel(NewGameOptions.DifficultyHell));
            Eq(5, NewGameOptions.Elements.Length);
            Eq(3, NewGameOptions.Difficulties.Length);
        }

        private static void TestSaveSlots()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ImmortalSect_Slots_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                True(!SaveSlots.HasSave(dir, 1), "空槽位");
                True(!SaveSlots.Read(dir, 1).Exists, "空槽摘要 Exists=false");

                var game = new GameState();
                game.Start();
                game.SpawnHero();
                SaveSystem.Save(game, SaveSlots.Path(dir, 2));

                True(SaveSlots.HasSave(dir, 2), "槽 2 已保存");
                var info = SaveSlots.Read(dir, 2);
                True(info.Exists, "槽 2 摘要存在");
                True(info.Title.Contains("星"), "标题含星级：" + info.Title);
                True(info.Meta.Contains("弟子"), "概要含弟子：" + info.Meta);
                True(!string.IsNullOrEmpty(info.Date), "含保存时间");

                File.Delete(SaveSlots.Path(dir, 2));
                True(!SaveSlots.HasSave(dir, 2), "删除后不存在");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        private static void TestNewGameSeedAndHero()
        {
            var game = new GameState(GameConfigData.Defaults(), 777);
            game.Start();
            Eq(777, game.Seed);
            Eq(NewGameOptions.DifficultyNormal, game.Difficulty);

            var options = new NewGameOptions
            {
                Seed = 777,
                Element = NewGameOptions.ElementWater,
                Quality = NewGameOptions.QualityHeaven,
                Identity = NewGameOptions.IdentityClan,
                Difficulty = NewGameOptions.DifficultyHard,
            };
            game.ApplyNewGameOptions(options);

            Eq(NewGameOptions.DifficultyHard, game.Difficulty);
            Eq(150, game.LingShi); // 困难初始灵石
            True(game.HeroCount > 0, "主角已创建");

            var heroPool = game.World.GetPool<HeroTag>();
            var originPool = game.World.GetPool<HeroOrigin>();
            var attrPool = game.World.GetPool<AttributeSet>();
            int e = heroPool.GetEntity(0);
            True(originPool.Has(e), "主角有出身");
            Eq(NewGameOptions.ElementWater, originPool.Get(e).Element);
            Eq(NewGameOptions.QualityHeaven, originPool.Get(e).Quality);
            var a = attrPool.Get(e);
            True(a.LingLi >= 90 && a.LingLi <= 100, "天灵根属性区间：" + a.LingLi);
        }

        private static void TestGeneratedConfig()
        {
            var tables = ConfigRepository.LoadDirectory(FindConfigDir());
            True(tables.ContainsKey("Building"), "应加载 Building 表");

            var list = BuildingTable.Load(tables["Building"]);
            True(list.Count > 0, "生成访问器应能加载记录");
            True(list[0].CostLingShi >= 0, "强类型字段可用（编译期类型安全）");

            var byId = BuildingTable.ByKey(tables["Building"]);
            Eq(list.Count, byId.Count);
            True(byId.ContainsKey(list[0].Id), "按主键索引应可查");
        }
    }
}
