using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ImmortalSect.EditorTools.Art
{
    /// <summary>
    /// 模型映射导入窗口：把源文件夹里的模型逐个映射到「建筑/角色/地形」的 key，再一键导入。
    /// 适用于下载的模型文件名与项目 key 不一致（如 AncientTemple.fbx → daDian）的场景。
    /// </summary>
    public sealed class ArtMappingWindow : EditorWindow
    {
        private static readonly string[] Categories = { "Buildings", "Characters", "Terrain" };

        private static readonly Dictionary<string, string[]> CategoryKeys = new Dictionary<string, string[]>
        {
            ["Buildings"] = ArtImporter.BuildingKeys,
            ["Characters"] = ArtImporter.CharacterKeys,
            ["Terrain"] = ArtImporter.TerrainKeys,
        };

        private string _sourceDir = "";
        private int _category;
        private readonly List<string> _files = new List<string>();
        private readonly List<int> _keyIndex = new List<int>(); // -1 = 跳过
        private Vector2 _scroll;

        [MenuItem("ImmortalSect/美术资源/模型映射导入（建筑/角色/地形）…", false, 205)]
        public static void Open()
        {
            var w = GetWindow<ArtMappingWindow>("模型映射导入");
            w.minSize = new Vector2(560, 440);
            w.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("源文件夹", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            _sourceDir = EditorGUILayout.TextField(_sourceDir);
            if (GUILayout.Button("选择…", GUILayout.Width(64)))
            {
                string s = EditorUtility.OpenFolderPanel("选择模型源文件夹", _sourceDir, "");
                if (!string.IsNullOrEmpty(s))
                {
                    _sourceDir = s;
                    Scan();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            _category = EditorGUILayout.Popup("目标类别", _category, Categories);
            if (GUILayout.Button("重新扫描", GUILayout.Width(88)))
                Scan();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("模型 → 目标 key（第一项「跳过」= 不导入）", EditorStyles.miniLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.Height(280));
            var keys = CategoryKeys[Categories[_category]];
            var popupOptions = SkipAndKeys(keys);
            for (int i = 0; i < _files.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(Path.GetFileName(_files[i]), GUILayout.Width(240));
                int newSel = EditorGUILayout.Popup(_keyIndex[i] + 1, popupOptions, GUILayout.Width(220));
                _keyIndex[i] = newSel - 1;
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(6);
            EditorGUI.BeginDisabledGroup(_files.Count == 0);
            if (GUILayout.Button("导入", GUILayout.Height(30)))
                DoImport();
            EditorGUI.EndDisabledGroup();
        }

        private static string[] SkipAndKeys(string[] keys)
        {
            var list = new List<string> { "跳过" };
            list.AddRange(keys);
            return list.ToArray();
        }

        private void Scan()
        {
            _files.Clear();
            _keyIndex.Clear();
            if (string.IsNullOrEmpty(_sourceDir) || !Directory.Exists(_sourceDir))
                return;

            foreach (var f in Directory.GetFiles(_sourceDir))
            {
                if (ArtImporter.IsModelFile(f))
                {
                    _files.Add(f);
                    _keyIndex.Add(-1);
                }
            }
            _files.Sort();
        }

        private void DoImport()
        {
            string category = Categories[_category];
            var keys = CategoryKeys[category];
            bool humanoid = category == "Characters";
            int count = 0;
            for (int i = 0; i < _files.Count; i++)
            {
                int ki = _keyIndex[i];
                if (ki < 0 || ki >= keys.Length)
                    continue;
                ArtImporter.ImportModelTo(_files[i], category, keys[ki], humanoid);
                count++;
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 个模型到\n" + ArtImporter.ArtRoot + "/" + category, "好");
        }
    }
}
