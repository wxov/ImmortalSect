using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ImmortalSect.EditorTools.Art
{
    /// <summary>
    /// 美术资源一键导入器：把外部下载的模型/动画/UI 图片/字体，按约定拷进项目并设置好导入参数。
    ///
    /// 目录约定（与运行时 SectAssets 保持一致，放对即自动生效；已迁入 Addressables）：
    ///   Assets/Addressables/Art/Buildings/<key>.prefab      建筑（<key>_model.fbx 为原始模型）
    ///   Assets/Addressables/Art/Characters/<key>.prefab     角色（disciple/master/beast）
    ///   Assets/Addressables/Art/Terrain/<key>.prefab        地形（rock/water/vein/wildPlant/ruin/land）
    ///   Assets/Addressables/Art/Props/<key>.prefab          道具
    ///   Assets/Art/UI/Sprites/*.png                      UI 九宫格精灵
    ///   Assets/Art/UI/Fonts/*.ttf                        字体
    ///
    /// 入口：菜单 ImmortalSect/美术资源/…
    /// </summary>
    internal static class ArtImporter
    {
        internal const string ArtRoot = "Assets/Addressables/Art";

        // 建筑 key 与 Data/Config/Building.json 一致
        internal static readonly string[] BuildingKeys =
        {
            "daDian", "lingQuan", "shanMen", "zhangMenDongFu", "lianGongFang", "cangJingGe",
            "lingTian", "yaoPu", "lianQiFang", "danFang", "zhenTai", "fuShi", "shouLan",
            "kuangDong", "huShanDaZhen", "diZiJuSuo", "cangKu", "yiShiTang",
        };

        internal static readonly string[] CharacterKeys = { "disciple", "master", "beast" };
        internal static readonly string[] TerrainKeys = { "rock", "water", "vein", "wildPlant", "ruin", "land" };

        private static readonly string[] ModelExts = { ".fbx", ".obj", ".gltf", ".glb" };
        private static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".tga" };
        private static readonly string[] FontExts = { ".ttf", ".otf" };

        // ModelImporterAnimationType 枚举值（None=0, Legacy=1, Generic=2, Humanoid=3），
        // 用数值强转避免个别 Unity 版本枚举成员命名差异。
        private const ModelImporterAnimationType AnimGeneric = (ModelImporterAnimationType)2;
        private const ModelImporterAnimationType AnimHumanoid = (ModelImporterAnimationType)3;

        // ---------------- 菜单入口 ----------------

        [MenuItem("ImmortalSect/美术资源/一键导入（自动归类）", false, 200)]
        public static void AutoImportMenu()
        {
            string src = EditorUtility.OpenFolderPanel("选择资源源文件夹（可含 Buildings/Characters/Terrain/Props/UI/Fonts 子目录）", "", "");
            if (string.IsNullOrEmpty(src))
                return;
            int count = AutoImport(src);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 个资源到\n" + ArtRoot + " / Assets/Art/UI", "好");
        }

        [MenuItem("ImmortalSect/美术资源/导入 UI 图片（九宫格）", false, 201)]
        public static void ImportUIMenu()
        {
            string src = EditorUtility.OpenFolderPanel("选择 UI 图片源文件夹", "", "");
            if (string.IsNullOrEmpty(src))
                return;
            int count = ImportUI(src, 16);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 张 UI 精灵到 Assets/Art/UI/Sprites", "好");
        }

        [MenuItem("ImmortalSect/美术资源/导入字体", false, 202)]
        public static void ImportFontMenu()
        {
            string src = EditorUtility.OpenFolderPanel("选择字体源文件夹", "", "");
            if (string.IsNullOrEmpty(src))
                return;
            int count = ImportFonts(src);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 个字体到 Assets/Art/UI/Fonts", "好");
        }

        [MenuItem("ImmortalSect/美术资源/按映射表导入建筑…", false, 203)]
        public static void ImportBuildingMappingMenu()
        {
            string path = EditorUtility.OpenFilePanel("选择建筑映射表（key=模型）", "", "txt");
            if (string.IsNullOrEmpty(path))
                return;
            int count = ImportFromMapping(path, "Buildings");
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 座建筑到\n" + ArtRoot + "/Buildings", "好");
        }

        [MenuItem("ImmortalSect/美术资源/按映射表导入角色…", false, 204)]
        public static void ImportCharacterMappingMenu()
        {
            string path = EditorUtility.OpenFilePanel("选择角色映射表（key=模型）", "", "txt");
            if (string.IsNullOrEmpty(path))
                return;
            int count = ImportFromMapping(path, "Characters");
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 个角色到\n" + ArtRoot + "/Characters", "好");
        }

        [MenuItem("ImmortalSect/美术资源/按映射表导入地形…", false, 205)]
        public static void ImportTerrainMappingMenu()
        {
            string path = EditorUtility.OpenFilePanel("选择地形映射表（key=模型）", "", "txt");
            if (string.IsNullOrEmpty(path))
                return;
            int count = ImportFromMapping(path, "Terrain");
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("导入完成", "已导入 " + count + " 个地形到\n" + ArtRoot + "/Terrain", "好");
        }

        /// <summary>读取「key=模型路径」映射表（路径相对映射表所在目录），逐条导入。返回导入数。</summary>
        public static int ImportFromMapping(string mappingPath, string category)
        {
            if (!File.Exists(mappingPath))
            {
                Debug.LogError("[ArtImporter] 找不到映射表：" + mappingPath);
                return 0;
            }

            string baseDir = Path.GetDirectoryName(mappingPath);
            int count = 0;
            foreach (var raw in File.ReadAllLines(mappingPath))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("//"))
                    continue;
                int eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;
                string key = line.Substring(0, eq).Trim();
                string modelRel = line.Substring(eq + 1).Trim();
                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(modelRel))
                    continue;

                string modelAbs = Path.GetFullPath(Path.Combine(baseDir, modelRel.Replace('/', Path.DirectorySeparatorChar)));
                if (!File.Exists(modelAbs))
                {
                    Debug.LogWarning("[ArtImporter] 模型不存在，跳过：" + modelAbs);
                    continue;
                }
                ImportModelTo(modelAbs, category, key, category == "Characters"); // 角色用 Humanoid 骨骼
                count++;
            }
            return count;
        }

        [MenuItem("ImmortalSect/美术资源/修复选中资源导入设置", false, 210)]
        public static void FixSelectedMenu()
        {
            int fixedCount = 0;
            foreach (var guid in Selection.assetGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path == null)
                    continue;
                var importer = AssetImporter.GetAtPath(path);
                if (importer is ModelImporter)
                {
                    ApplyModelSettings(path, path.Contains("Characters"));
                    fixedCount++;
                }
                else if (importer is TextureImporter)
                {
                    ApplySpriteSettings(path, 16);
                    fixedCount++;
                }
                else if (importer is TrueTypeFontImporter)
                {
                    ApplyFontSettings(path);
                    fixedCount++;
                }
            }
            EditorUtility.DisplayDialog("修复完成", "已修复 " + fixedCount + " 个选中资源", "好");
        }

        [MenuItem("ImmortalSect/美术资源/为选中模型生成 Prefab", false, 211)]
        public static void GeneratePrefabsMenu()
        {
            int count = 0;
            foreach (var guid in Selection.assetGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter))
                    continue;
                string dir = Path.GetDirectoryName(path);
                string key = SanitizeName(Path.GetFileNameWithoutExtension(path));
                if (key.EndsWith("_model", StringComparison.Ordinal))
                    key = key.Substring(0, key.Length - "_model".Length);
                CreatePrefabFromModel(path, dir + "/" + key + ".prefab", key, dir);
                count++;
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("完成", "已为 " + count + " 个模型生成 Prefab", "好");
        }

        // ---------------- 自动归类导入 ----------------

        /// <summary>
        /// 自动导入：优先识别源目录下的 Buildings/Characters/Terrain/Props/UI/Fonts 子目录；
        /// 否则平铺目录按扩展名导入。模型以「文件名」作为 key，prefab 名 = 文件名。
        /// </summary>
        public static int AutoImport(string src)
        {
            int count = 0;

            bool hasCategoryFolders = false;
            foreach (var s in new[] { "Buildings", "Characters", "Terrain", "Props" })
                if (Directory.Exists(Path.Combine(src, s))) { hasCategoryFolders = true; break; }

            if (hasCategoryFolders)
            {
                count += ImportModelsFromDir(src, "Buildings");
                count += ImportModelsFromDir(src, "Characters");
                count += ImportModelsFromDir(src, "Terrain");
                count += ImportModelsFromDir(src, "Props");
                string uiDir = Path.Combine(src, "UI");
                if (Directory.Exists(uiDir)) count += ImportUI(uiDir, 16);
                string fontDir = Path.Combine(src, "Fonts");
                if (Directory.Exists(fontDir)) count += ImportFonts(fontDir);
            }
            else
            {
                foreach (var f in Directory.GetFiles(src))
                {
                    if (IsModelFile(f))
                    {
                        ImportModelTo(f, "Props", SanitizeName(Path.GetFileNameWithoutExtension(f)), false);
                        count++;
                    }
                }
            }
            return count;
        }

        private static int ImportModelsFromDir(string srcRoot, string category)
        {
            string dir = Path.Combine(srcRoot, category);
            if (!Directory.Exists(dir))
                return 0;
            int count = 0;
            foreach (var f in Directory.GetFiles(dir))
            {
                if (!IsModelFile(f))
                    continue;
                string key = SanitizeName(Path.GetFileNameWithoutExtension(f));
                ImportModelTo(f, category, key, category == "Characters");
                count++;
            }
            return count;
        }

        // ---------------- 模型导入 ----------------

        /// <summary>把单个模型文件拷进项目、设好导入参数、生成 Prefab。返回 prefab 路径（失败 null）。</summary>
        internal static string ImportModelTo(string srcPath, string category, string targetKey, bool humanoid)
        {
            string key = SanitizeName(targetKey);
            if (string.IsNullOrEmpty(key))
                return null;

            string ext = Path.GetExtension(srcPath).ToLowerInvariant();
            // 每个资源一个文件夹：Art/<category>/<key>/
            string folder = ArtRoot + "/" + category + "/" + key;
            EnsureFolder(folder);

            // 原始模型名加 _model 后缀，避免与 <key>.prefab 在 Resources.Load 时重名
            string modelRel = folder + "/" + key + "_model" + ext;
            CopyIntoProject(srcPath, modelRel);

            // 检测源目录是否带贴图：带贴图走「提取贴图 + 建 URP 材质」，否则走纯色占位材质
            bool textured = CopyTexturesIntoModelFolder(srcPath, folder);
            if (textured)
            {
                ApplyModelSettingsTextured(modelRel, humanoid);
                ConvertGeneratedMaterials(modelRel, key);
            }
            else
            {
                ApplyModelSettings(modelRel, humanoid);
            }

            string prefabRel = folder + "/" + key + ".prefab";
            CreatePrefabFromModel(modelRel, prefabRel, key, folder);
            return prefabRel;
        }

        internal static void ApplyModelSettings(string assetPath, bool humanoid)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (imp == null)
                return;

            imp.globalScale = 1f;                                  // 1 米 = 1 Unity 单位
            imp.materialImportMode = ModelImporterMaterialImportMode.None; // 不生成标准材质（URP 用自建材质）
            imp.importBlendShapes = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.None;       // 卡通渲染通常不需要切线
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.preserveHierarchy = true;
            imp.importAnimation = true;
            imp.animationType = humanoid ? AnimHumanoid : AnimGeneric;
            imp.resampleCurves = true;
            imp.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            imp.SaveAndReimport();

            // 动画片段循环标记（idle/walk/work/rest/grow 等自动设为循环）
            try
            {
                var clips = imp.clipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    bool changed = false;
                    foreach (var c in clips)
                    {
                        string n = (c.name ?? "").ToLowerInvariant();
                        bool loop = n.Contains("idle") || n.Contains("walk") || n.Contains("run")
                                 || n.Contains("work") || n.Contains("rest") || n.Contains("grow");
                        if (c.loopTime != loop) { c.loopTime = loop; changed = true; }
                    }
                    if (changed)
                    {
                        imp.clipAnimations = clips;
                        imp.SaveAndReimport();
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ArtImporter] 设置动画片段循环失败：" + e.Message);
            }
        }

        /// <summary>带贴图模型的导入设置：让 Unity 生成标准材质，后续再转 URP。</summary>
        private static void ApplyModelSettingsTextured(string assetPath, bool humanoid)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (imp == null)
                return;

            imp.globalScale = 1f;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.External;
            imp.materialName = ModelImporterMaterialName.BasedOnModelNameAndMaterialName; // 避免多模型材质重名
            imp.materialSearch = ModelImporterMaterialSearch.Local;
            imp.importBlendShapes = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.None;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.preserveHierarchy = true;
            imp.importAnimation = true;
            imp.animationType = humanoid ? AnimHumanoid : AnimGeneric;
            imp.resampleCurves = true;
            imp.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            imp.SaveAndReimport();

            // 提取内嵌贴图（glb/部分 fbx），失败仅提示
            try
            {
                string texDir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
                if (!string.IsNullOrEmpty(texDir))
                    imp.ExtractTextures(texDir);
            }
            catch (Exception)
            {
                // 无内嵌贴图，忽略
            }
        }

        /// <summary>把模型源目录里的贴图拷到模型所在目录（供 Unity 外部贴图查找）。返回是否找到贴图。</summary>
        private static bool CopyTexturesIntoModelFolder(string modelSrcPath, string modelDstFolder)
        {
            string srcDir = Path.GetDirectoryName(modelSrcPath);
            if (string.IsNullOrEmpty(srcDir) || !Directory.Exists(srcDir))
                return false;

            // 模型同目录 + 常见贴图子目录
            var candidates = new System.Collections.Generic.List<string>();
            foreach (var f in Directory.GetFiles(srcDir))
                if (IsImageFile(f)) candidates.Add(f);
            foreach (var sub in new[] { "Textures", "textures", "Texture", "Materials", "materials", "Images", "images" })
            {
                string subDir = Path.Combine(srcDir, sub);
                if (!Directory.Exists(subDir)) continue;
                foreach (var f in Directory.GetFiles(subDir))
                    if (IsImageFile(f)) candidates.Add(f);
            }

            if (candidates.Count == 0)
                return false;

            EnsureFolder(modelDstFolder);
            foreach (var f in candidates)
            {
                string name = SanitizeName(Path.GetFileName(f));
                string dstRel = modelDstFolder + "/" + name;
                try { CopyIntoProject(f, dstRel); }
                catch (Exception e) { Debug.LogWarning("[ArtImporter] 拷贝贴图失败 " + f + "：" + e.Message); }
            }
            return true;
        }

        /// <summary>把 Unity 生成的标准材质转成 URP Lit（带贴图）。</summary>
        private static void ConvertGeneratedMaterials(string modelAssetPath, string key)
        {
            string modelDir = Path.GetDirectoryName(modelAssetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(modelDir))
                return;

            string materialsDir = modelDir + "/Materials";
            if (AssetDatabase.IsValidFolder(materialsDir))
            {
                var guids = AssetDatabase.FindAssets("t:Material", new[] { materialsDir });
                foreach (var guid in guids)
                {
                    string matPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (matPath.Contains(key + "_model"))
                        ConvertToUrp(matPath);
                }
            }
        }

        private static void ConvertToUrp(string matPath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
                return;
            var urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null)
                return;

            // 切 shader 前先备份标准材质属性
            Texture albedo = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;

            mat.shader = urp;
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);

                // 检测贴图是否带 alpha 通道 → 自动设为透明表面（草叶/水/栅栏等）
                string texPath = AssetDatabase.GetAssetPath(albedo);
                if (!string.IsNullOrEmpty(texPath) && TextureHasAlpha(texPath))
                    SetUrpTransparent(mat);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            Debug.Log("[ArtImporter] 已转 URP 材质 " + matPath);
        }

        /// <summary>读取贴图源文件判断是否带 alpha 通道（PNG 看 IHDR color type，TGA 看像素深度）。</summary>
        private static bool TextureHasAlpha(string assetPath)
        {
            string ext = Path.GetExtension(assetPath).ToLowerInvariant();
            if (ext != ".png" && ext != ".tga")
                return false; // jpg 无 alpha

            string abs = ToAbsolute(assetPath);
            if (!File.Exists(abs))
                return false;

            try
            {
                using (var fs = File.OpenRead(abs))
                {
                    if (ext == ".png")
                    {
                        var header = new byte[26];
                        if (fs.Read(header, 0, header.Length) < 26)
                            return false;
                        // PNG 签名(8) + IHDR：len(4)+"IHDR"(4)+width(4)+height(4)+bitDepth(1)+colorType(1)
                        byte colorType = header[25];
                        return colorType == 4 || colorType == 6; // 4=灰度+alpha, 6=RGBA
                    }
                    else // .tga
                    {
                        fs.Seek(16, SeekOrigin.Begin); // 像素深度在偏移 16
                        int depth = fs.ReadByte();
                        return depth == 32; // 32 位含 alpha
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ArtImporter] 读取贴图失败 " + assetPath + "：" + e.Message);
                return false;
            }
        }

        /// <summary>把 URP Lit 材质设为透明表面（Alpha Blend）。</summary>
        private static void SetUrpTransparent(Material mat)
        {
            mat.SetFloat("_Surface", 1f); // 1 = Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Debug.Log("[ArtImporter] 检测到 alpha 贴图，已设为透明 " + mat.name);
        }

        private static void CreatePrefabFromModel(string modelAssetPath, string prefabPath, string key, string folder)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelAssetPath);
            if (model == null)
            {
                Debug.LogWarning("[ArtImporter] 无法加载模型：" + modelAssetPath);
                return;
            }

            EnsureFolder(Path.GetDirectoryName(prefabPath));
            var instance = UnityEngine.Object.Instantiate(model);
            instance.name = Path.GetFileNameWithoutExtension(prefabPath);

            // 只给「无材质」的渲染器补一个默认 URP 材质（带贴图模型已有材质，不覆盖）
            var mat = CreateDefaultMaterial(key, folder);
            if (mat != null)
                foreach (var r in instance.GetComponentsInChildren<Renderer>())
                    if (r.sharedMaterial == null)
                        r.sharedMaterial = mat;

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            Debug.Log("[ArtImporter] 已生成 " + prefabPath);
        }

        private static Material CreateDefaultMaterial(string key, string folder)
        {
            EnsureFolder(folder);
            string matPath = folder + "/" + key + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null)
                return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = new Color(0.82f, 0.82f, 0.86f) };
            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }

        // ---------------- UI 图片导入 ----------------

        public static int ImportUI(string sourceDir, int border)
        {
            if (!Directory.Exists(sourceDir))
                return 0;
            const string folder = "Assets/Art/UI/Sprites";
            EnsureFolder(folder);

            int count = 0;
            foreach (var f in Directory.GetFiles(sourceDir))
            {
                if (!IsImageFile(f))
                    continue;
                string name = SanitizeName(Path.GetFileNameWithoutExtension(f));
                string dstRel = folder + "/" + name + Path.GetExtension(f).ToLowerInvariant();
                CopyIntoProject(f, dstRel);
                ApplySpriteSettings(dstRel, border);
                count++;
            }
            return count;
        }

        internal static void ApplySpriteSettings(string assetPath, int border)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
                return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            if (border > 0)
                imp.spriteBorder = new Vector4(border, border, border, border); // 九宫格
            imp.SaveAndReimport();
        }

        // ---------------- 字体导入 ----------------

        public static int ImportFonts(string sourceDir)
        {
            if (!Directory.Exists(sourceDir))
                return 0;
            const string folder = "Assets/Art/UI/Fonts";
            EnsureFolder(folder);

            int count = 0;
            foreach (var f in Directory.GetFiles(sourceDir))
            {
                if (!IsFontFile(f))
                    continue;
                string name = SanitizeName(Path.GetFileNameWithoutExtension(f));
                string dstRel = folder + "/" + name + Path.GetExtension(f).ToLowerInvariant();
                CopyIntoProject(f, dstRel);
                ApplyFontSettings(dstRel);
                count++;
            }
            return count;
        }

        private static void ApplyFontSettings(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TrueTypeFontImporter;
            if (imp == null)
                return;
            imp.includeFontData = true;
            imp.fontRenderingMode = FontRenderingMode.Smooth;
            imp.SaveAndReimport();
        }

        // ---------------- 工具 ----------------

        internal static bool IsModelFile(string path)
            => Array.IndexOf(ModelExts, Path.GetExtension(path).ToLowerInvariant()) >= 0;

        internal static bool IsImageFile(string path)
            => Array.IndexOf(ImageExts, Path.GetExtension(path).ToLowerInvariant()) >= 0;

        internal static bool IsFontFile(string path)
            => Array.IndexOf(FontExts, Path.GetExtension(path).ToLowerInvariant()) >= 0;

        private static void CopyIntoProject(string srcPath, string dstRel)
        {
            EnsureFolder(Path.GetDirectoryName(dstRel));
            string dstAbs = ToAbsolute(dstRel);
            File.Copy(srcPath, dstAbs, true);
            AssetDatabase.ImportAsset(dstRel, ImportAssetOptions.ForceUpdate);
        }

        private static string ToAbsolute(string rel)
        {
            string root = Path.GetDirectoryName(Application.dataPath); // <项目>/Assets → <项目>
            return Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
        }

        private static string SanitizeName(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
            return sb.ToString().Trim();
        }

        internal static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && parent != path)
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(leaf))
                AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
