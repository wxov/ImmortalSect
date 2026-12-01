namespace ImmortalSect.Game
{
    /// <summary>
    /// 启动装配：加载配置（含多语言映射）→ 创建 GameState → 启动。
    /// Unity 侧由 MonoBehaviour Boot 调用（传入 StreamingAssets/persistentDataPath 下的配置目录）。
    /// </summary>
    public static class Bootstrap
    {
        /// <param name="configDir">配置目录（Data/Config 的运行时拷贝）。</param>
        /// <param name="language">语言（zhCN/zhTW/enUS）；为空取默认语言。</param>
        /// <param name="patchDir">热更 patch 目录（优先级高于 configDir；可空 = 不启用配置热更）。</param>
        /// <param name="seed">地图种子（默认 GameConfig.GridSeed）。</param>
        public static GameState CreateGame(string configDir, string language = null, string patchDir = null, int seed = GameConfig.GridSeed)
        {
            var manager = new ConfigManager(configDir, language);
            if (!string.IsNullOrEmpty(patchDir))
                manager.SetPatchDirectory(patchDir);
            var config = manager.Load();
            var game = new GameState(config, seed);
            game.Start();
            return game;
        }
    }
}
