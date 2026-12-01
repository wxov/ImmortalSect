using System;
using System.Collections.Generic;
using System.IO;
using ImmortalSect.Core.Serialization;

namespace ImmortalSect.Game.Save
{
    /// <summary>存档槽位信息（主菜单「选择存档」卡片展示）。</summary>
    public sealed class SaveSlotInfo
    {
        public bool Exists;
        public string Title = "";   // 青云宗 · 3 星 · 第 12 年
        public string Date = "";    // 保存时间
        public string Meta = "";    // 弟子 N · 灵石 M · 声望 R

        public const string EmptyTitle = "空槽位";
    }

    /// <summary>
    /// 存档槽位工具（纯 C#）：persistentDataPath/save/slot_{n}.json，最多 3 个槽。
    /// 路径目录由调用方传入（Unity 侧传 Application.persistentDataPath/save）。
    /// </summary>
    public static class SaveSlots
    {
        public const int MaxSlots = 3;

        public static string Path(string directory, int slot)
            => System.IO.Path.Combine(directory, $"slot_{slot}.json");

        public static bool HasSave(string directory, int slot)
            => File.Exists(Path(directory, slot));

        /// <summary>读槽位摘要；无存档返回 Exists=false（容错：字段缺失用默认值）。</summary>
        public static SaveSlotInfo Read(string directory, int slot)
        {
            var info = new SaveSlotInfo();
            string path = Path(directory, slot);
            if (!File.Exists(path))
                return info;

            info.Exists = true;
            try
            {
                var data = (Dictionary<string, object>)Json.Parse(File.ReadAllText(path));

                int level = GetInt(data, "sectLevel");
                int reputation = GetInt(data, "reputation");
                int days = GetInt(data, "days", 1);
                int disciples = data.TryGetValue("disciples", out var d) && d is List<object> list ? list.Count : 0;
                int lingShi = 0;
                if (data.TryGetValue("resources", out var r) && r is Dictionary<string, object> res &&
                    res.TryGetValue(GameConfig.ResourceLingShi, out var v))
                    lingShi = Convert.ToInt32(v);

                int year = Math.Max(1, (days - 1) / 360 + 1);
                info.Title = $"青云宗 · {level} 星 · 第 {year} 年";
                info.Date = GetString(data, "savedAt");
                info.Meta = $"弟子 {disciples} · 灵石 {lingShi} · 声望 {reputation}";
            }
            catch
            {
                info.Title = "存档损坏";
            }
            return info;
        }

        private static int GetInt(Dictionary<string, object> data, string key, int fallback = 0)
            => data.TryGetValue(key, out var v) ? Convert.ToInt32(v) : fallback;

        private static string GetString(Dictionary<string, object> data, string key)
            => data.TryGetValue(key, out var v) ? v as string ?? "" : "";
    }
}
