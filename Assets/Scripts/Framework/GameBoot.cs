using UnityEngine;
using ImmortalSect.Game;
using ImmortalSect.Game.Save;

namespace ImmortalSect.Framework
{
    /// <summary>
    /// Unity 启动装配：从 StreamingAssets/data 加载配置 → 创建 GameState → 驱动主循环。
    /// 挂在常驻根（Main）上；配置缺失时回退到默认配置。
    /// 进入游戏时按 _language 加载配置，多语言文本在加载期映射进配置数据。
    /// 配置热更：UpdateManager 下载 patch 后调用 ReloadGame(patchDir) 重建 GameState 应用新配置。
    /// </summary>
    public sealed class GameBoot : MonoBehaviour
    {
        public static GameBoot Instance { get; private set; }

        [Tooltip("语言：zhCN / zhTW / enUS（由设置面板写入后重新进入游戏生效）")]
        [SerializeField] private string _language = GameConfig.DefaultLanguage;

        public GameState Game { get; private set; }

        /// <summary>随包配置目录（编辑器 = 项目 Data/Config；构建包 = StreamingAssets/data）。</summary>
        public string ConfigDir { get; private set; }

        /// <summary>当前生效的热更 patch 目录（配置热更应用后记录；新档/读档沿用）。</summary>
        private string _patchDir;

        /// <summary>存档目录（persistentDataPath/save，槽位见 Game.Save.SaveSlots）。</summary>
        public string SaveDirectory =>
            System.IO.Path.Combine(Application.persistentDataPath, "save");

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ConfigDir = ResolveConfigDir();
            if (ConfigDir != null && System.IO.Directory.Exists(ConfigDir))
            {
                Game = Bootstrap.CreateGame(ConfigDir, _language);
                Debug.Log($"[GameBoot] 已从 {ConfigDir} 加载配置（语言 {_language}）");
            }
            else
            {
                Game = new GameState();
                Game.Start();
                Debug.LogWarning($"[GameBoot] 未找到配置目录，使用默认配置");
            }

            // 放慢游戏节奏：1 天 = 2 秒（默认 1 天/秒过快）
            Game.Time.SecondsPerDay = 2f;

            // 开局创建主角（掌门）
            Game.SpawnHero();
        }

        /// <summary>
        /// 配置热更应用：带 patch 目录重建 GameState（相当于软重启；表现层每帧轮询 Game，自动跟随新实例）。
        /// </summary>
        public GameState ReloadGame(string patchDir = null)
        {
            if (string.IsNullOrEmpty(ConfigDir))
            {
                Debug.LogWarning("[GameBoot] 无随包配置目录，跳过热更应用");
                return null;
            }

            _patchDir = patchDir;
            Game = Bootstrap.CreateGame(ConfigDir, _language, patchDir);
            Game.Time.SecondsPerDay = 2f;
            Game.SpawnHero();
            Debug.Log($"[GameBoot] 配置热更已应用，GameState 已重建（patch：{patchDir ?? "无"}）");
            return Game;
        }

        /// <summary>
        /// 开新档（主菜单「新游戏设置」）：按开局参数重建 GameState——
        /// 种子生成地图，难度决定初始灵石与事件频率，灵根/资质决定主角属性。
        /// </summary>
        public GameState StartNewGame(NewGameOptions options)
        {
            if (string.IsNullOrEmpty(ConfigDir))
                return null;

            options = options ?? new NewGameOptions();
            Game = Bootstrap.CreateGame(ConfigDir, _language, _patchDir, options.Seed);
            Game.ApplyNewGameOptions(options); // 难度 + 主角（含 SpawnHero）
            Game.Time.SecondsPerDay = 2f;
            Debug.Log($"[GameBoot] 新档已开启：种子 {options.Seed} · 难度 {NewGameOptions.DifficultyLabel(options.Difficulty)} · " +
                      $"{NewGameOptions.ElementLabel(options.Element)}灵根 · {NewGameOptions.QualityLabel(options.Quality)}");
            return Game;
        }

        /// <summary>读档：重建 GameState 并应用槽位存档；槽不存在返回 false。</summary>
        public bool LoadGameFromSlot(int slot)
        {
            if (string.IsNullOrEmpty(ConfigDir) || Game == null)
                return false;

            var info = SaveSlots.Read(SaveDirectory, slot);
            if (!info.Exists)
                return false;

            Game = Bootstrap.CreateGame(ConfigDir, _language, _patchDir);
            Game.Time.SecondsPerDay = 2f;
            SaveSystem.Load(Game, SaveSlots.Path(SaveDirectory, slot));
            Game.SpawnHero();
            Debug.Log($"[GameBoot] 已读取存档槽位 {slot}（{info.Title}）");
            return true;
        }

        /// <summary>存档到槽位（持久化到 persistentDataPath/save/slot_{n}.json）。</summary>
        public bool SaveToSlot(int slot)
        {
            if (Game == null)
                return false;
            System.IO.Directory.CreateDirectory(SaveDirectory);
            SaveSystem.Save(Game, SaveSlots.Path(SaveDirectory, slot));
            Debug.Log($"[GameBoot] 已存档到槽位 {slot}");
            return true;
        }

        /// <summary>切换语言并重建 GameState（设置面板用）。</summary>
        public void SetLanguage(string language)
        {
            _language = language;
            ReloadGame(_patchDir);
        }

        /// <summary>
        /// 解析配置目录：编辑器优先读项目 Data/Config（导出数据唯一出处），
        /// 运行时（构建包）读 StreamingAssets/data（由构建脚本从 Data/Config 同步）。
        /// </summary>
        private static string ResolveConfigDir()
        {
#if UNITY_EDITOR
            string projectDir = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(Application.dataPath) ?? string.Empty, "Data", "Config");
            if (System.IO.Directory.Exists(projectDir))
                return projectDir;
#endif
            return System.IO.Path.Combine(Application.streamingAssetsPath, "data");
        }

        private void Update()
        {
            Game?.Tick(Time.deltaTime);
        }
    }
}
