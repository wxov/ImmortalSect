using System;
using System.Collections.Generic;
using System.IO;
using ImmortalSect.Core.Config;
using ImmortalSect.Game;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Systems;

namespace ImmortalSect.Simulation
{
    /// <summary>
    /// 核心闭环模拟：开荒 → 建造 → 招收 → 分派 → 生产 → 任务。读取 Data/Config/*.json 配置（数据驱动）。
    /// 运行：dotnet run --project Tests/Simulation [配置目录]
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "dump-hex")
            {
                DumpHexCoast();
                return 0;
            }

            string configDir = args.Length > 0 ? args[0] : FindConfigDir();
            var tables = ConfigRepository.LoadDirectory(configDir);
            var config = GameConfigData.From(tables);
            Console.WriteLine($"[配置] 加载 {tables.Count} 张表，招收人数 = {config.RecruitWaveCount}，任务数 = {config.Quests.Count}");

            var game = new GameState(config);
            game.Start();

            // 1) 开荒：建大殿 + 山门，解锁招收
            Console.WriteLine($"[开荒] 初始灵石 = {game.LingShi}");
            game.Build(GameConfig.BuildingDaDian);
            game.Build(GameConfig.BuildingShanMen);
            game.Build(GameConfig.BuildingLingTian); // 生产前置
            int buildTicks = 0;
            while (!game.CanRecruit && buildTicks < 100)
            {
                game.Tick(1f);
                buildTicks++;
            }
            Console.WriteLine($"[开荒] 推进 {buildTicks} 天，大殿/山门建成，剩余灵石 = {game.LingShi}，可招收 = {game.CanRecruit}");

            // 2) 招收
            game.RecruitWave();
            Console.WriteLine($"[招收] 弟子数 = {game.DiscipleCount}");

            // 3) 分派 2 名弟子去种植并开始生产
            int assigned = 0;
            for (int i = 0; i < game.DiscipleCount && assigned < 2; i++)
            {
                int d = game.GetDisciple(i);
                game.AssignProfession(d, config.ProfessionPlant);
                game.StartProduction(d, GameConfig.RecipeLingZhi);
                assigned++;
            }
            Console.WriteLine($"[分派] {assigned} 名弟子去种植并开始生产");

            // 4) 推进时间直到任务完成
            int ticks = 0;
            while (game.LingZhi < game.Config.QuestTargetLingZhi && ticks < 1000)
            {
                game.Tick(1f);
                ticks++;
            }
            Console.WriteLine($"[生产] 推进 {ticks} 天，灵植 = {game.LingZhi}，灵石 = {game.LingShi}");

            bool ok = game.LingZhi >= game.Config.QuestTargetLingZhi;
            Console.WriteLine(ok
                ? "[PASS] 开荒→建造→招收→分派→生产→任务 全流程跑通"
                : "[FAIL] 未达成目标");
            return ok ? 0 : 1;
        }

        // ---- 六边形海岸朝向诊断：与 SectView.CoastTile 完全一致，输出每个海岸地块的掩码/变体/旋转 ----

        private static readonly Dictionary<int, string> CoastTileByMask = new Dictionary<int, string>
        {
            [16] = "hex_coast_A", [48] = "hex_coast_B", [56] = "hex_coast_C", [60] = "hex_coast_D",
        };

        private static int CoastMask(HexMapSystem map, HexPos p, HexTerrain feature)
        {
            int mask = 0;
            for (int d = 0; d < 6; d++)
                if ((HexTerrain)map.GetTile(p.Neighbor(d)).Terrain == feature)
                    mask |= 1 << d;
            return mask;
        }

        private static int RotateMask(int mask, int steps)
        {
            int result = 0;
            for (int d = 0; d < 6; d++)
                if ((mask & (1 << d)) != 0)
                    result |= 1 << (((d + steps) % 6 + 6) % 6);
            return result;
        }

        private static (string key, int rotY) CoastTile(int waterMask)
        {
            for (int rot = 0; rot < 6; rot++)
                foreach (var kv in CoastTileByMask)
                    if (RotateMask(kv.Key, rot) == waterMask)
                        return (kv.Value, rot * 60); // 与 SectView 一致：正向平移匹配
            return (null, 0);
        }

        private static void DumpHexCoast()
        {
            var game = new GameState(); // 构造函数内已用固定种子生成 HexMap

            Console.WriteLine("== 六边形海岸地块（种子固定） ==");
            Console.WriteLine("格式：Hex(q,r) 水域掩码 -> 变体 旋转");
            foreach (var p in game.HexMap.AllPositions())
            {
                var t = game.HexMap.GetTile(p);
                var terrain = (HexTerrain)t.Terrain;
                if (terrain != HexTerrain.Land && terrain != HexTerrain.Fertile)
                    continue;

                int water = CoastMask(game.HexMap, p, HexTerrain.River);
                if (water == 0)
                    continue;

                var coast = CoastTile(water);
                Console.WriteLine($"Hex_{p} water={water} -> {coast.key} rot={coast.rotY}");
            }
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
    }
}
