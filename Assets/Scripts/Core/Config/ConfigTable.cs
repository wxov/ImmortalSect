using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImmortalSect.Core.Config
{
    /// <summary>
    /// 配置表中的一条记录：按字段名取值；强类型读取按表头声明类型校验（导出时类型已定，编译期靠生成代码保证）。
    /// </summary>
    public sealed class ConfigRow
    {
        private readonly ConfigColumn[] _columns;
        private readonly object[] _values;

        internal ConfigRow(ConfigColumn[] columns, object[] values)
        {
            _columns = columns;
            _values = values;
        }

        /// <summary>按字段名取原始值（未命中返回 null）。</summary>
        public object this[string name]
        {
            get
            {
                for (int i = 0; i < _columns.Length; i++)
                    if (_columns[i].Name == name)
                        return _values[i];
                return null;
            }
        }

        /// <summary>按字段顺序的原始值（校验 / 测试用）。</summary>
        public IReadOnlyList<object> Values => _values;

        /// <summary>字段定义（表头声明类型）。</summary>
        public IReadOnlyList<ConfigColumn> Columns => _columns;

        /// <summary>字段声明类型（未命中按 String 兜底）。</summary>
        public ConfigType TypeOf(string name)
        {
            for (int i = 0; i < _columns.Length; i++)
                if (_columns[i].Name == name)
                    return _columns[i].Type;
            return ConfigType.String;
        }

        // ---- 强类型读取 ----

        public int GetInt(string name) => Convert.ToInt32(this[name]);
        public float GetFloat(string name) => Convert.ToSingle(this[name], CultureInfo.InvariantCulture);
        public string GetString(string name) => this[name] as string;
        public bool GetBool(string name) => Convert.ToBoolean(this[name]);

        public int[] GetIntArray(string name) => ParseArray(name, s => Convert.ToInt32(s));
        public float[] GetFloatArray(string name) => ParseArray(name, s => Convert.ToSingle(s, CultureInfo.InvariantCulture));
        public string[] GetStringArray(string name) => ParseArray(name, s => s);

        private T[] ParseArray<T>(string name, Func<string, T> convert)
        {
            var value = this[name];
            if (value is List<object> list)
            {
                var result = new T[list.Count];
                for (int i = 0; i < list.Count; i++)
                    result[i] = convert(list[i] as string ?? list[i]?.ToString());
                return result;
            }
            if (value is string s && !string.IsNullOrEmpty(s))
            {
                var parts = s.Split(',');
                var result = new T[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    result[i] = convert(parts[i].Trim());
                return result;
            }
            if (value is T[] array)
                return array;
            return Array.Empty<T>();
        }
    }

    /// <summary>一张配置表：表 id / 表键 / 字段名与类型 / 记录列表。</summary>
    public sealed class ConfigTable
    {
        public int Id;
        public string Key;
        public string[] Names = Array.Empty<string>();
        public ConfigColumn[] Columns = Array.Empty<ConfigColumn>();
        public List<ConfigRow> Rows = new List<ConfigRow>();

        /// <summary>多语言表等以字符串列为主键的表（首列 key，无 int id）。</summary>
        public bool UsesStringKey
            => Names.Length > 0 && Names[0] == ConfigSchema.StringKeyField;

        public ConfigRow Find(int id)
        {
            foreach (var row in Rows)
                if (row.GetInt("id") == id)
                    return row;
            return null;
        }

        /// <summary>按首列字符串主键查找（多语言表用）。</summary>
        public ConfigRow Find(string key)
        {
            if (string.IsNullOrEmpty(key) || Names.Length == 0)
                return null;
            string field = Names[0];
            foreach (var row in Rows)
                if (row.GetString(field) == key)
                    return row;
            return null;
        }
    }
}
