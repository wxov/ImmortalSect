using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ImmortalSect.Framework.HotUpdate
{
    /// <summary>
    /// HybridCLR 代码热更启动器：在场景加载前
    /// 1) 加载 AOT 补充元数据（HybridCLR.RuntimeApi，反射调用——包缺失时自动跳过）；
    /// 2) 加载热更程序集（StreamingAssets/ImmortalSect.HotUpdate.dll.bytes）并执行入口 GameMain.Run()。
    /// 全程反射 + 容错：未安装 hybridclr 包 / 未生成热更 DLL 时静默跳过，不影响本地开发。
    /// </summary>
    public static class HybridCLRLauncher
    {
        public const string HotUpdateAssemblyName = "ImmortalSect.HotUpdate";
        public const string HotUpdateDllFile = "ImmortalSect.HotUpdate.dll.bytes";
        public const string AotMetadataDir = "aot-metadata";

        private static bool _launched;

        public static bool HotUpdateLoaded { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Launch()
        {
            if (_launched)
                return;
            _launched = true;

            try
            {
                LoadAotMetadata();
                LoadHotUpdateAssembly();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[HybridCLR] 代码热更加载失败（本地开发可忽略，需 IL2CPP + 已生成热更 DLL）：{e.Message}");
            }
        }

        /// <summary>加载 AOT 补充元数据（interpreter 模式解释 AOT 泛型时必需）。</summary>
        private static void LoadAotMetadata()
        {
            var runtimeApi = Type.GetType("HybridCLR.RuntimeApi, HybridCLR.Runtime");
            if (runtimeApi == null)
                return; // 未安装 hybridclr 运行时包

            var modeType = Type.GetType("HybridCLR.HomologousImageMode, HybridCLR.Runtime");
            if (modeType == null)
                return;
            object superSet = Enum.Parse(modeType, "SuperSet");
            var loadMethod = runtimeApi.GetMethod("LoadMetadataForAOTAssembly",
                BindingFlags.Public | BindingFlags.Static);

            string dir = Path.Combine(Application.streamingAssetsPath, AotMetadataDir);
            if (!Directory.Exists(dir))
                return;

            foreach (var file in Directory.GetFiles(dir, "*.bytes"))
                loadMethod?.Invoke(null, new[] { File.ReadAllBytes(file), superSet });
        }

        /// <summary>加载热更程序集：创建入口实例（实现 AOT 契约 IHotUpdateEntry）并交给 HotUpdateHost 驱动。</summary>
        private static void LoadHotUpdateAssembly()
        {
#if UNITY_EDITOR
            // 编辑器模式：程序集随包编译，由 HotUpdateHost 直接取（避免与随包程序集重复加载）
            return;
#else
            string path = Path.Combine(Application.streamingAssetsPath, HotUpdateDllFile);
            if (!File.Exists(path))
                return;

            var assembly = Assembly.Load(File.ReadAllBytes(path));
            var entryType = assembly.GetType("ImmortalSect.HotUpdate.GameMain");
            if (entryType == null)
            {
                Debug.LogWarning("[HybridCLR] 热更程序集缺少入口 ImmortalSect.HotUpdate.GameMain");
                return;
            }

            var entry = Activator.CreateInstance(entryType) as IHotUpdateEntry;
            if (entry == null)
            {
                Debug.LogWarning("[HybridCLR] 热更入口未实现 IHotUpdateEntry（AOT 契约，见 Framework/HotUpdate/IHotUpdateEntry.cs）");
                return;
            }

            HotUpdateHost.Attach(entry);
            HotUpdateLoaded = true;
            Debug.Log("[HybridCLR] 热更程序集已加载：" + assembly.GetName().Version);
#endif
        }
    }
}
