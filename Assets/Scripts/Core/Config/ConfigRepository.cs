using System;
using System.Collections.Generic;
using System.IO;
using ImmortalSect.Core.Serialization;

namespace ImmortalSect.Core.Config
{
    /// <summary>从 Data/Config/*.json（导出产物）加载配置表。</summary>
    public static class ConfigRepository
    {
        /// <summary>加载目录下全部 *.json 配置表（跳过 _ 前缀元文件）。</summary>
        public static Dictionary<string, ConfigTable> LoadDirectory(string directory)
        {
            var result = new Dictionary<string, ConfigTable>();
            foreach (var file in Directory.GetFiles(directory, "*.json"))
            {
                if (Path.GetFileName(file).StartsWith("_"))
                    continue;
                var table = LoadFile(file);
                result[table.Key] = table;
            }
            return result;
        }

        public static ConfigTable LoadFile(string path)
            => LoadFromJson(File.ReadAllText(path));

        /// <summary>从 JSON 文本解析配置表（names/types 表头解析为强类型列定义）。</summary>
        public static ConfigTable LoadFromJson(string json)
        {
            var root = (Dictionary<string, object>)Json.Parse(json);

            var names = (List<object>)root["names"];
            var table = new ConfigTable
            {
                Id = Convert.ToInt32(root["id"]),
                Key = (string)root["key"],
                Names = ToStrings(names),
            };

            // 表头类型（int/float/string/bool/array<int>…）→ 强类型列定义
            var types = root.TryGetValue("types", out var typeObj) && typeObj is List<object> typeList
                ? ToStrings(typeList)
                : null;
            table.Columns = ConfigSchema.Parse(table.Names, types ?? Array.Empty<string>());

            foreach (var rowObj in (List<object>)root["data"])
            {
                var values = (List<object>)rowObj;
                var arr = new object[values.Count];
                for (int i = 0; i < values.Count; i++)
                    arr[i] = values[i];
                table.Rows.Add(new ConfigRow(table.Columns, arr));
            }
            return table;
        }

        private static string[] ToStrings(List<object> list)
        {
            var result = new string[list.Count];
            for (int i = 0; i < list.Count; i++)
                result[i] = (string)list[i];
            return result;
        }
    }
}
