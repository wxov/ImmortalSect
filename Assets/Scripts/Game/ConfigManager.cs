using ImmortalSect.Core.Config;
using ImmortalSect.Game.Config;

namespace ImmortalSect.Game
{
    /// <summary>
    /// 配置管理器：按目录优先级加载配置（热更 patch 目录 &gt; 随包目录；每目录内 .bin 优先于 .json），
    /// 缓存 GameConfigData；支持热更（Reload 重读 / Invalidate 单表失效 / LoadTable 按需加载）。
    /// 进入游戏时按语言加载：加载期即把多语言文本映射进配置数据。
    /// </summary>
    public sealed class ConfigManager
    {
        private readonly string _configDir;
        private string _patchDir; // 热更 patch 目录（AssetBundle 下载解压后设置）
        private ConfigDatabase _database;
        private GameConfigData _current;

        public ConfigManager(string configDir, string language = null)
        {
            _configDir = configDir;
            Language = string.IsNullOrEmpty(language) ? GameConfig.DefaultLanguage : language;
        }

        /// <summary>当前语言（zhCN / zhTW / enUS，见多语言表语言列）。</summary>
        public string Language { get; private set; }

        /// <summary>设置热更 patch 目录（优先级高于随包目录）；下次 Load/Reload 生效。</summary>
        public void SetPatchDirectory(string directory) => _patchDir = directory;

        private ConfigDatabase EnsureDatabase()
            => _database ?? (_database = new ConfigDatabase(_patchDir, _configDir));

        public GameConfigData Load()
        {
            _database = new ConfigDatabase(_patchDir, _configDir);
            _current = GameConfigData.From(_database.LoadAll(), Language);
            Language = _current.Localization.Language;
            return _current;
        }

        /// <summary>热更：重新读取配置目录并刷新缓存（patch 目录优先）。</summary>
        public GameConfigData Reload() => Load();

        /// <summary>
        /// 切换语言并重新加载配置（文本在加载期映射，故必须重载）。
        /// 调用方需刷新表现层 / 重建 GameState（运行期系统持有旧配置引用）。
        /// </summary>
        public GameConfigData SetLanguage(string language)
        {
            Language = string.IsNullOrEmpty(language) ? GameConfig.DefaultLanguage : language;
            return Load();
        }

        public GameConfigData Current => _current;

        /// <summary>多语言表（未加载时为 null）。</summary>
        public LocalizationConfig Localization => _current?.Localization;

        /// <summary>按需加载单表（带缓存，patch 优先；供强类型访问器/生成代码使用）。</summary>
        public ConfigTable LoadTable(string key) => EnsureDatabase().Load(key);

        /// <summary>热更某张表后失效缓存（下次访问重读）。</summary>
        public void Invalidate(string key) => _database?.Invalidate(key);
    }
}
