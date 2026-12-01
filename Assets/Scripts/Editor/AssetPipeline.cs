using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace ImmortalSect.EditorTools
{
	/// <summary>
	/// Scenes/Prefabs 资产化（Addressables，资产已迁出 Resources）：
	/// - 菜单 1：把 Assets/Addressables/UI 与 Assets/Addressables/Art 的预制体标记为 Addressable
	///   （address = 相对 Assets/Addressables 的路径，如 "UI/InGame/HUD"、"Art/Terrain/hex_grass"，
	///   与迁移前 Resources 相对路径一致，运行时代码 key 不变）。
	/// - 菜单 2：把 Assets/Scenes 下场景标记为 Addressable（可选：场景热更/附加加载）。
	/// </summary>
	public static class AssetPipeline
	{
		private const string UIGroup = "Prefabs_UI";
		private const string ArtGroup = "Prefabs_Art";
		private const string SceneGroup = "Scenes";

		[MenuItem("ImmortalSect/资源/1. 迁移 Resources 预制体 → Addressables", false, 600)]
		public static void MarkResourcePrefabsAddressable()
		{
			var settings = AddressableAssetSettingsDefaultObject.Settings;
			if (settings == null)
			{
				EditorUtility.DisplayDialog("未初始化 Addressables",
						"请先运行菜单「ImmortalSect/热更/1. 初始化 Addressables 设置」。", "好");
				return;
			}

			int uiCount = MarkFolder("Assets/Addressables/UI", UIGroup, settings);
			int artCount = MarkFolder("Assets/Addressables/Art", ArtGroup, settings);
			EditorUtility.DisplayDialog("迁移完成",
					$"已标记 {uiCount} 个 UI 预制体（{UIGroup} 组）、{artCount} 个美术预制体（{ArtGroup} 组）为 Addressable。\n" +
					"资产仍在原位置；运行时 Addressables 优先、Resources 回退。", "好");
		}

		[MenuItem("ImmortalSect/资源/2. 场景标记 Addressable", false, 601)]
		public static void MarkScenesAddressable()
		{
			var settings = AddressableAssetSettingsDefaultObject.Settings;
			if (settings == null)
			{
				EditorUtility.DisplayDialog("未初始化 Addressables",
						"请先运行菜单「ImmortalSect/热更/1. 初始化 Addressables 设置」。", "好");
				return;
			}

			var group = settings.FindGroup(SceneGroup);
			if (group == null)
				group = settings.CreateGroup(SceneGroup, false, false, true, null);

			int count = 0;
			foreach (var file in Directory.GetFiles("Assets/Scenes", "*.unity", SearchOption.AllDirectories))
			{
				string guid = AssetDatabase.AssetPathToGUID(file.Replace('\\', '/'));
				if (string.IsNullOrEmpty(guid))
					continue;
				var entry = settings.CreateOrMoveEntry(guid, group);
				string address = Path.GetFileNameWithoutExtension(file);
				if (entry.address != address)
				{
					entry.address = address;
					count++;
				}
			}
			EditorUtility.DisplayDialog("场景标记完成", $"已标记 {count} 个场景为 Addressable（{SceneGroup} 组）。", "好");
		}

		private static int MarkFolder(string root, string groupName, AddressableAssetSettings settings)
		{
			if (!Directory.Exists(root))
				return 0;

			// 组不存在则创建，并配置远程构建/加载路径（支持资源热更）
			var group = settings.FindGroup(groupName);
			if (group == null)
			{
				group = settings.CreateGroup(groupName, false, false, true, null);
				var schema = group.AddSchema<BundledAssetGroupSchema>();
				schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
				schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
				Debug.Log($"[AssetPipeline] 已创建 Addressables 组：{groupName}（远程构建/加载路径）");
			}

			int count = 0;
			foreach (var file in Directory.GetFiles(root, "*.prefab", SearchOption.AllDirectories))
			{
				string assetPath = file.Replace('\\', '/');
				string guid = AssetDatabase.AssetPathToGUID(assetPath);
				if (string.IsNullOrEmpty(guid))
					continue;

				// address = 相对 Assets/Addressables 的路径（与迁移前 Resources 相对路径一致，运行时代码 key 不变）
				string relative = assetPath.Substring("Assets/Addressables/".Length);
				string address = relative.Substring(0, relative.Length - ".prefab".Length);
				var entry = settings.CreateOrMoveEntry(guid, group);
				if (entry.address != address)
				{
					entry.address = address;
					count++;
				}
			}
			return count;
		}
	}
}
