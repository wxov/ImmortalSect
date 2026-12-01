using ImmortalSect.Framework;
using ImmortalSect.Framework.Audio;
using ImmortalSect.Framework.HotUpdate;
using ImmortalSect.Framework.Input;
using ImmortalSect.Framework.Resource;
using ImmortalSect.Framework.UI;
using ImmortalSect.Presentation.Scene;
using UnityEngine;

namespace ImmortalSect
{
	/// <summary>
	/// 入口（挂到常驻根）：装配 AOT 逻辑（GameBoot/UI 管理器/资源/热更宿主/3D 场景表现）。
	/// UI 面板控制器已迁入热更程序集（ImmortalSect.HotUpdate），由 HotUpdateHost 经 IHotUpdateEntry 注册。
	/// </summary>
	public sealed class Main : MonoBehaviour
	{
		private void Awake()
		{
			DontDestroyOnLoad(gameObject);

			AddIfMissing<GameBoot>();
			AddIfMissing<UIManager>();
			AddIfMissing<UIControllerHost>(); // UI 控制器宿主：面板控制器均为纯 C# 类，不再逐个挂载

			// 资源与热更（Addressables + HybridCLR）
			AddIfMissing<ResourceManager>();
			AddIfMissing<UpdateManager>();
			AddIfMissing<HotUpdateHost>(); // 热更入口宿主：装配热更侧 UI 控制器

			// 音频 / 输入
			AddIfMissing<AudioManager>();
			AddIfMissing<InputManager>();

			// 3D 场景表现
			AddIfMissing<SectView>();
			AddIfMissing<SectInput>();
		}

		private void AddIfMissing<T>() where T : Component
		{
			if (gameObject.GetComponent<T>() == null)
				gameObject.AddComponent<T>();
		}
	}

	/// <summary>自动启动：场景加载后若无 Main 则创建常驻 Boot 对象。</summary>
	public static class AutoBoot
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Bootstrap()
		{
			if (Object.FindFirstObjectByType<Main>() == null)
			{
				var go = new GameObject("[Boot]");
				go.AddComponent<Main>();
			}
		}
	}
}
