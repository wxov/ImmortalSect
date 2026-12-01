using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Config
{
    /// <summary>配置字段类型（与导出工具表头第 3 行声明一致；二进制格式按此字节序存储）。</summary>
    public enum ConfigType : byte
    {
        Int = 1,
        Float = 2,
        String = 3,
        Bool = 4,
        IntArray = 5,
        FloatArray = 6,
        StringArray = 7,
    }

    /// <summary>配置字段定义：字段名 + 表头声明类型（导出时生成，运行期类型安全校验的依据）。</summary>
    public sealed class ConfigColumn
    {
        public ConfigColumn(string name, ConfigType type)
        {
            Name = name;
            Type = type;
        }

        public string Name { get; }
        public ConfigType Type { get; }

        public bool IsArray => Type >= ConfigType.IntArray;

        public override string ToString() => Name + ":" + Type;
    }

    /// <summary>配置表 Schema 工具：把导出器表头类型串解析为强类型列定义。</summary>
    public static class ConfigSchema
    {
        /// <summary>多语言表等以字符串列为主键的表（首列 key，无 int id）。</summary>
        public const string StringKeyField = "key";

        /// <summary>表头类型串 → 强类型。未知类型按 string 兜底。</summary>
        public static ConfigType ParseType(string type)
        {
            switch ((type ?? "string").Trim().ToLowerInvariant())
            {
                case "int": return ConfigType.Int;
                case "float": return ConfigType.Float;
                case "bool": return ConfigType.Bool;
                case "string": return ConfigType.String;
                case "array<int>": case "int[]": return ConfigType.IntArray;
                case "array<float>": case "float[]": return ConfigType.FloatArray;
                case "array": case "array<string>": case "string[]": return ConfigType.StringArray;
                default: return ConfigType.String;
            }
        }

        /// <summary>按字段名 + 类型串生成列定义（导出产物 names/types 的运行时解析）。</summary>
        public static ConfigColumn[] Parse(IReadOnlyList<string> names, IReadOnlyList<string> types)
        {
            var columns = new ConfigColumn[names.Count];
            for (int i = 0; i < names.Count; i++)
                columns[i] = new ConfigColumn(names[i], ParseType(i < types.Count ? types[i] : null));
            return columns;
        }
    }
}
