using UnityEngine;
using ImmortalSect.Framework;

namespace ImmortalSect.Framework.HotUpdate
{
    /// <summary>
    /// AOT ↔ 热更程序集（ImmortalSect.HotUpdate）的桥接契约：
    /// 热更 DLL 的入口类实现本接口，HybridCLRLauncher 加载后交给 HotUpdateHost 驱动。
    /// 规则：主工程不直接引用热更程序集（autoReferenced=false）；热更代码可任意引用 AOT（本接口即 AOT 侧契约）。
    /// </summary>
    public interface IHotUpdateEntry
    {
        /// <summary>热更代码版本（验证热更是否生效用）。</summary>
        string Version { get; }

        /// <summary>GameBoot 初始化完成后回调（热更侧初始化 / 活动挂接点）。</summary>
        void OnGameReady(GameBoot boot);

        /// <summary>向常驻根注册 UI 控制器（等价于原 Main.AddIfMissing 的 UI 部分）。</summary>
        void RegisterControllers(GameObject root);

        /// <summary>热更侧帧更新（HotUpdateHost.Update 驱动；无逻辑可为空）。</summary>
        void Tick(float deltaTime);
    }
}
