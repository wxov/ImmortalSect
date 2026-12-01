using System;
using UnityEngine;

namespace ImmortalSect.Framework.HotUpdate
{
    /// <summary>
    /// 热更宿主（AOT，挂常驻根，Main 装配）：
    /// 保存 HybridCLRLauncher 加载的热更入口，在 Start（GameBoot/UIManager 等全部 Awake 完成后）
    /// 回调 OnGameReady + 注册 UI 控制器，并在 Update 驱动热更侧 Tick。
    /// 加载优先级：HybridCLR 加载的 DLL 入口 &gt; 随包编译的程序集（编辑器/本地开发，无 DLL 也能跑）。
    /// </summary>
    public sealed class HotUpdateHost : MonoBehaviour
    {
        public static IHotUpdateEntry Entry { get; private set; }

        /// <summary>是否已加载热更程序集。</summary>
        public static bool Loaded => Entry != null;

        /// <summary>HybridCLRLauncher 加载热更 DLL 后调用（BeforeSceneLoad，早于 Main.Awake）。</summary>
        public static void Attach(IHotUpdateEntry entry)
        {
            Entry = entry;
            Debug.Log("[HybridCLR] 热更入口已挂载 · 版本 " + entry?.Version);
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (Entry == null)
                TryLoadInProcessEntry();

            if (Entry == null)
            {
                Debug.Log("[HotUpdate] 未找到热更入口（IL2CPP 构建 + HybridCLR 流程下由 DLL 提供）");
                return;
            }
            Entry.OnGameReady(GameBoot.Instance);
            Entry.RegisterControllers(gameObject);
        }

        private void Update()
        {
            Entry?.Tick(Time.deltaTime);
        }

        /// <summary>
        /// 编辑器/本地开发回退：热更程序集已随包编译（Unity 编译所有 asmdef），
        /// 无 DLL 时反射直接取入口，保证本地运行与热更行为一致（同版本代码）。
        /// </summary>
        private static void TryLoadInProcessEntry()
        {
            try
            {
                var type = Type.GetType("ImmortalSect.HotUpdate.GameMain, ImmortalSect.HotUpdate");
                if (type != null && Activator.CreateInstance(type) is IHotUpdateEntry entry)
                {
                    Entry = entry;
                    Debug.Log("[HotUpdate] 使用随包编译的热更程序集（本地开发模式，无 DLL）");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HotUpdate] 加载随包热更程序集失败：" + e.Message);
            }
        }
    }
}
