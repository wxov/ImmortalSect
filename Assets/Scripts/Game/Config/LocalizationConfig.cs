using System;
using System.Collections.Generic;
using ImmortalSect.Core.Config;

namespace ImmortalSect.Game.Config
{
    /// <summary>
    /// 多语言 key 规则（与 Excel 配置表 / 导出脚本约定一致）：
    ///   表内文本：{表id}_{表名}_{表字段名}_{数据id}，如 4001_Building_name_40010001
    ///   通用文本：global_{有意义的英文}_{4位序号}，如 global_ui_confirm_0001
    /// </summary>
    public static class LocalizationKeys
    {
        public const string GlobalPrefix = "global_";

        /// <summary>生成表内文本 key（导出/校验/测试用；运行期只读配置里的 key）。</summary>
        public static string For(string tableKey, int tableId, string field, int dataId)
            => tableId + "_" + tableKey + "_" + field + "_" + dataId;

        /// <summary>生成通用文本 key。</summary>
        public static string Global(string meaning, int id)
            => GlobalPrefix + meaning + "_" + id.ToString("D4");

        public static bool IsGlobal(string key)
            => !string.IsNullOrEmpty(key) && key.StartsWith(GlobalPrefix, StringComparison.Ordinal);

        /// <summary>解析表内 key；非法或通用 key 返回 false。</summary>
        public static bool TryParse(string key, out int tableId, out string tableKey, out string field, out int dataId)
        {
            tableId = 0;
            tableKey = null;
            field = null;
            dataId = 0;
            if (string.IsNullOrEmpty(key) || IsGlobal(key))
                return false;

            string[] parts = key.Split('_');
            if (parts.Length != 4)
                return false;
            if (!int.TryParse(parts[0], out tableId) || tableId <= 0)
                return false;
            if (parts[1].Length == 0 || parts[2].Length == 0)
                return false;
            if (!int.TryParse(parts[3], out dataId) || dataId <= 0)
                return false;

            tableKey = parts[1];
            field = parts[2];
            return true;
        }
    }

    /// <summary>一条多语言文本：key + 各语言译文。</summary>
    public sealed class LocalizedEntry
    {
        private readonly Dictionary<string, string> _values;

        internal LocalizedEntry(string key, Dictionary<string, string> values)
        {
            Key = key;
            _values = values;
        }

        public string Key { get; }

        public string Get(string language)
            => language != null && _values.TryGetValue(language, out var text) ? text : null;

        public int LanguageCount => _values.Count;
    }

    /// <summary>
    /// 多语言表（9901 Localization）的运行时模型。
    /// 加载时一次性建字典，之后 O(1) 查询；缺失语言按「当前语言 → 默认语言(zhCN) → 其它语言」回退。
    /// </summary>
    public sealed class LocalizationConfig
    {
        public const string KeyField = "key";
        public const string RemarkField = "remark";

        private readonly Dictionary<string, LocalizedEntry> _entries =
            new Dictionary<string, LocalizedEntry>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _enumKeys =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> _languages = new List<string>();
        private readonly HashSet<string> _missing = new HashSet<string>(StringComparer.Ordinal);

        private const string EnumKeyPrefix = "global_enum_";

        /// <summary>当前语言（始终是 Languages 中的一项；无多语言表时为默认语言）。</summary>
        public string Language { get; private set; } = GameConfig.DefaultLanguage;

        /// <summary>多语言表声明的语言列（不含 key / remark），顺序即列顺序。</summary>
        public IReadOnlyList<string> Languages => _languages;

        public int Count => _entries.Count;

        /// <summary>查询过程中记录到的缺失 key（诊断用；切换语言/重新加载后重置）。</summary>
        public IReadOnlyCollection<string> MissingKeys => _missing;

        public bool Has(string key)
            => !string.IsNullOrEmpty(key) && _entries.ContainsKey(key);

        /// <summary>是否形如多语言 key（用于避免把默认配置的中文当成缺失 key）。</summary>
        private static bool LooksLikeKey(string key)
            => LocalizationKeys.IsGlobal(key)
               || LocalizationKeys.TryParse(key, out _, out _, out _, out _);

        /// <summary>按当前语言取文本；语言缺译时回退默认语言与现代语言。未命中返回 null。</summary>
        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            if (!_entries.TryGetValue(key, out var entry))
            {
                if (LooksLikeKey(key))
                    _missing.Add(key);
                return null;
            }

            string text = entry.Get(Language);
            if (string.IsNullOrEmpty(text))
                text = entry.Get(GameConfig.DefaultLanguage);
            if (string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < _languages.Count; i++)
                {
                    text = entry.Get(_languages[i]);
                    if (!string.IsNullOrEmpty(text)) break;
                }
            }

            if (string.IsNullOrEmpty(text) && LooksLikeKey(key))
                _missing.Add(key);
            return text;
        }

        /// <summary>解析展示字段：字段值本身就是多语言 key；命中返回译文，未命中原样返回。</summary>
        public string ResolveKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                return key;
            string text = Get(key);
            return string.IsNullOrEmpty(text) ? key : text;
        }

        /// <summary>
        /// 取展示用枚举文案：配置里存英文 code（如 <c>main</c>），
        /// 多语言表用 <c>global_enum_{domain}_{value}_{4位序号}</c> 存显示文本。
        /// 未配置时回退 fallback（默认 code 本身）。
        /// </summary>
        public string GetEnum(string domain, string value, string fallback = null)
        {
            if (!string.IsNullOrEmpty(domain) && !string.IsNullOrEmpty(value)
                && _enumKeys.TryGetValue(domain + "_" + value, out var key))
            {
                string text = Get(key);
                if (!string.IsNullOrEmpty(text))
                    return text;
            }
            return fallback ?? value;
        }

        /// <summary>
        /// 解析配置字段文本：多语言表命中 → 译文；否则回退 Excel 源文本；再否则回退 key。
        /// 这样多语言表缺失/缺译时游戏仍可运行（显示中文源文本）。
        /// </summary>
        public string Resolve(string key, string sourceText)
        {
            string text = Get(key);
            if (!string.IsNullOrEmpty(text))
                return text;
            if (!string.IsNullOrEmpty(sourceText))
                return sourceText;
            return key ?? string.Empty;
        }

        /// <summary>切换语言；未知语言回退默认语言（zhCN），再回退表内第一种语言。</summary>
        public void SetLanguage(string language)
        {
            _missing.Clear();
            if (!string.IsNullOrEmpty(language) && _languages.Contains(language))
            {
                Language = language;
                return;
            }

            Language = _languages.Contains(GameConfig.DefaultLanguage)
                ? GameConfig.DefaultLanguage
                : (_languages.Count > 0 ? _languages[0] : GameConfig.DefaultLanguage);
        }

        /// <summary>从 9901 多语言表构建；表缺失或格式不符时返回空配置（不影响游戏运行）。</summary>
        public static LocalizationConfig FromTable(ConfigTable table, string language = null)
        {
            var config = new LocalizationConfig();

            if (table != null && table.Names != null && table.Names.Length > 0
                && table.Names[0] == KeyField)
            {
                for (int i = 1; i < table.Names.Length; i++)
                {
                    if (table.Names[i] != RemarkField)
                        config._languages.Add(table.Names[i]);
                }

                foreach (var row in table.Rows)
                {
                    string key = row.GetString(KeyField);
                    if (string.IsNullOrEmpty(key))
                        continue;

                    var values = new Dictionary<string, string>(StringComparer.Ordinal);
                    for (int i = 0; i < config._languages.Count; i++)
                    {
                        string lang = config._languages[i];
                        string text = row.GetString(lang);
                        if (!string.IsNullOrEmpty(text))
                            values[lang] = text;
                    }
                    config._entries[key] = new LocalizedEntry(key, values);
                }

                // 建立 global_enum_{domain}_{value}_{seq} 的展示文案索引
                foreach (var key in config._entries.Keys)
                    config.RegisterEnumKey(key);
            }

            config.SetLanguage(language);
            return config;
        }

        private void RegisterEnumKey(string key)
        {
            if (!key.StartsWith(EnumKeyPrefix, StringComparison.Ordinal))
                return;

            string rest = key.Substring(EnumKeyPrefix.Length);
            int last = rest.LastIndexOf('_');
            if (last <= 0)
                return;

            string idPart = rest.Substring(last + 1);
            if (idPart.Length != 4 || !int.TryParse(idPart, out _))
                return;

            string pair = rest.Substring(0, last);
            if (!_enumKeys.ContainsKey(pair))
                _enumKeys[pair] = key;
        }
    }
}
