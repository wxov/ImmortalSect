using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ImmortalSect.EditorTools.HotUpdate
{
    /// <summary>
    /// HybridCLR 代码热更构建（菜单：ImmortalSect/热更/2. 编译热更 DLL + 生成配置）：
    /// 1) 调用 hybridclr 编辑器命令编译热更程序集（反射，兼容不同版本命令名）；
    /// 2) 拷贝 ImmortalSect.HotUpdate.dll → StreamingAssets/ImmortalSect.HotUpdate.dll.bytes；
    /// 3) 拷贝 AOT 补充元数据 → StreamingAssets/aot-metadata/；
    /// 4) 生成 StreamingAssets/hot_update.json（版本 + md5 + 远程地址）。
    /// 运行前请确认：Build Settings → IL2CPP；Player Settings → Managed Stripping 按 HybridCLR 文档设置；
    /// 打包请用 HybridCLR 的 Build 命令（会执行 GenerateAll + AOT 补偿）。
    /// </summary>
    public static class HybridCLRBuild
    {
        private const string HotUpdateDll = "ImmortalSect.HotUpdate.dll";

        /// <summary>上次编译的诊断信息（程序集扫描结果），失败弹窗里展示用。</summary>
        public static string LastDiagnostic { get; private set; } = "";

        [MenuItem("ImmortalSect/热更/2. 编译热更 DLL + 生成配置", false, 501)]
        public static void BuildHotUpdate()
        {
            try
            {
                EnsureHotUpdateAssemblies(); // 自动把 ImmortalSect.HotUpdate 写入 HybridCLR 热更程序集列表（免手动找 UI）

                if (!CompileHotUpdateDll())
                {
                    EditorUtility.DisplayDialog("HybridCLR 不可用",
                        "未找到 HybridCLR 编辑器程序集。\n\n诊断：" + LastDiagnostic + "\n\n" +
                        "请按以下步骤安装（openupm 上的版本过旧，不支持 Unity 6）：\n" +
                        "1. Package Manager → + → Add package from git URL：\n" +
                        "   https://gitee.com/focus-creative-games/hybridclr_unity.git\n" +
                        "   （或 GitHub：https://github.com/focus-creative-games/hybridclr_unity.git）\n" +
                        "   装完等 Unity 编译完、菜单栏出现 HybridCLR 菜单；\n" +
                        "2. 运行 HybridCLR → Installer 完成初始化；\n" +
                        "3. 重跑本菜单（热更程序集列表已自动配置，无需手动找）。\n\n" +
                        "若已安装仍失败，请把本弹窗里的诊断信息发我。", "好");
                    return;
                }

                CopyHotUpdateDll();
                CopyAotMetadata();
                GenerateUpdateConfig();

                EditorUtility.DisplayDialog("热更包生成完成",
                    "已生成：\n" +
                    "  Assets/StreamingAssets/ImmortalSect.HotUpdate.dll.bytes\n" +
                    "  Assets/StreamingAssets/aot-metadata/*.bytes\n" +
                    "  Assets/StreamingAssets/hot_update.json\n\n" +
                    "把 StreamingAssets 内容部署到远程热更服务器即可。", "好");
            }
            catch (Exception e)
            {
                Debug.LogError("[HybridCLR] 构建失败：" + e);
            }
        }

        /// <summary>
        /// 反射调用 hybridclr 编辑器命令编译热更 DLL：
        /// 先列出 AppDomain 里已加载的 HybridCLR 相关程序集（Type.GetType 只找已加载程序集），
        /// 再按「新版 PrebuildCommand.GenerateAll → 旧版 CompileDllCommand.CompileDll(target)」顺序尝试。
        /// </summary>
        private static bool CompileHotUpdateDll()
        {
            var hybridAssemblies = new List<Assembly>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var name = asm.GetName().Name;
                if (name != null && name.IndexOf("hybrid", StringComparison.OrdinalIgnoreCase) >= 0)
                    hybridAssemblies.Add(asm);
            }
            LastDiagnostic = hybridAssemblies.Count == 0
                ? "未在已加载程序集中发现名称含 hybrid 的程序集（包未安装，或装完后未等编译完成）"
                : string.Join(", ", hybridAssemblies.Select(a => a.GetName().Name));
            Debug.Log("[HybridCLR] 已加载的 HybridCLR 相关程序集：" + LastDiagnostic);

            foreach (var asm in hybridAssemblies)
            {
                Type[] types;
                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                }

                // 收集含静态 GenerateAll / CompileDll 的候选命令类（不写死类名/命名空间，兼容不同版本重构）
                var candidates = new List<Type>();
                foreach (var type in types)
                {
                    if (type == null || !type.IsClass || type.IsAbstract)
                        continue;
                    // 注意：GetMethod(name) 遇重载会抛 AmbiguousMatchException，改用 GetMethods
                    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static);
                    if (methods.Any(m => m.Name == "GenerateAll") || methods.Any(m => m.Name == "CompileDll"))
                        candidates.Add(type);
                }
                Debug.Log("[HybridCLR] 候选命令类：" +
                    (candidates.Count == 0 ? "无" : string.Join(", ", candidates.Select(t => t.FullName))));

                foreach (var type in candidates)
                {
                    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static);

                    // 新版：GenerateAll（优先无参重载，其次单 BuildTarget 参数重载）
                    var generate = PickOverload(methods, "GenerateAll");
                    if (generate != null)
                    {
                        try
                        {
                            generate.Invoke(null, BuildArgs(generate));
                            Debug.Log("[HybridCLR] 热更 DLL 编译完成（" + type.FullName + ".GenerateAll）");
                            return true;
                        }
                        catch (Exception e)
                        {
                            LastDiagnostic += " · " + type.Name + ".GenerateAll 调用失败：" + (e.InnerException ?? e).Message;
                            Debug.LogError("[HybridCLR] GenerateAll 调用失败：" + e);
                            return false;
                        }
                    }

                    // 旧版：CompileDll（优先单 BuildTarget 参数重载，其次无参）
                    var compile = PickOverload(methods, "CompileDll");
                    if (compile == null)
                        continue;
                    try
                    {
                        compile.Invoke(null, BuildArgs(compile));
                        Debug.Log("[HybridCLR] 热更 DLL 编译完成（" + type.FullName + ".CompileDll）");
                        return true;
                    }
                    catch (Exception e)
                    {
                        LastDiagnostic += " · " + type.Name + ".CompileDll 调用失败：" + (e.InnerException ?? e).Message;
                        Debug.LogError("[HybridCLR] CompileDll 调用失败：" + e);
                        return false;
                    }
                }
            }

            LastDiagnostic += " · 已扫描但未找到可调用的命令类";
            TryWarnHotUpdateAssemblies();
            return false;
        }

        /// <summary>从重载中选方法：无参优先，其次单 BuildTarget 参数。</summary>
        private static MethodInfo PickOverload(MethodInfo[] methods, string name)
        {
            MethodInfo parameterless = null;
            MethodInfo withTarget = null;
            foreach (var m in methods)
            {
                if (m.Name != name)
                    continue;
                var ps = m.GetParameters();
                if (ps.Length == 0)
                    parameterless = m;
                else if (ps.Length == 1 && ps[0].ParameterType == typeof(BuildTarget))
                    withTarget = m;
            }
            return parameterless ?? withTarget;
        }

        /// <summary>按方法参数个数构造调用参数（单参数 = BuildTarget）。</summary>
        private static object[] BuildArgs(MethodInfo method)
            => method.GetParameters().Length == 1 ? new object[] { EditorUserBuildSettings.activeBuildTarget } : null;

        /// <summary>
        /// 确保 HybridCLR/Settings 的「热更程序集列表」包含 ImmortalSect.HotUpdate（反射自动配置，免手动找 UI）。
        /// 该列表决定哪些程序集被编译成热更 DLL（并排除出主包 AOT），不同版本的设置窗口位置/叫法不同，这里统一处理。
        /// </summary>
        private static void EnsureHotUpdateAssemblies()
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var name = asm.GetName().Name;
                    if (name == null || name.IndexOf("HybridCLR", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    var settingsType = Type.GetType("HybridCLR.Editor.Settings.HybridCLRSettings, " + name);
                    if (settingsType == null)
                        continue;
                    var instance = settingsType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                    if (instance == null)
                        continue;
                    var prop = settingsType.GetProperty("hotUpdateAssemblies");
                    if (prop == null || !(prop.GetValue(instance) is System.Collections.IList list))
                        continue;

                    bool contains = false;
                    foreach (var item in list)
                        if (string.Equals(item as string, "ImmortalSect.HotUpdate"))
                            contains = true;
                    if (!contains)
                    {
                        list.Add("ImmortalSect.HotUpdate");
                        if (instance is UnityEngine.Object obj)
                        {
                            EditorUtility.SetDirty(obj);
                            AssetDatabase.SaveAssets();
                        }
                        Debug.Log("[HybridCLR] 已自动把 ImmortalSect.HotUpdate 加入热更程序集列表并保存");
                    }
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HybridCLR] 自动配置热更程序集列表失败（可忽略，若 HybridCLR 已装请到其 Settings 窗口手动添加）：" + e.Message);
            }
        }

        /// <summary>读取 HybridCLR/Settings 的热更程序集列表，缺失时给出提醒（尽力而为）。</summary>
        private static void TryWarnHotUpdateAssemblies()
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var name = asm.GetName().Name;
                    if (name == null || name.IndexOf("hybrid", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    var settingsType = Type.GetType("HybridCLR.Editor.Settings.HybridCLRSettings, " + name);
                    if (settingsType == null)
                        continue;
                    var instance = settingsType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                    var list = settingsType.GetProperty("hotUpdateAssemblies")?.GetValue(instance) as System.Collections.IList;
                    if (list == null)
                        continue;
                    bool contains = false;
                    foreach (var item in list)
                        if (string.Equals(item as string, "ImmortalSect.HotUpdate"))
                            contains = true;
                    if (!contains)
                        Debug.LogWarning("[HybridCLR] 热更程序集列表未包含 ImmortalSect.HotUpdate，请到 HybridCLR → Settings 添加。");
                    return;
                }
            }
            catch
            {
                // 诊断失败不影响主流程
            }
        }

        private static void CopyHotUpdateDll()
        {
            string target = EditorUserBuildSettings.activeBuildTarget.ToString();
            string dll = FindHotUpdateDll(target);
            if (dll == null)
                throw new FileNotFoundException(
                    "未找到编译产物 HybridCLRData/HotUpdateDlls/" + target + "/" + HotUpdateDll +
                    "。请确认 HybridCLR/Settings 的热更程序集列表包含 ImmortalSect.HotUpdate。");

            string streaming = Path.Combine(Application.dataPath, "StreamingAssets");
            Directory.CreateDirectory(streaming);
            File.Copy(dll, Path.Combine(streaming, HotUpdateDll + ".bytes"), true);
            Debug.Log("[HybridCLR] 已拷贝热更 DLL → StreamingAssets/" + HotUpdateDll + ".bytes");
        }

        private static string FindHotUpdateDll(string target)
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            // 兼容不同版本输出目录：新版 git 包输出到 Library/HybridCLR/...，旧版输出到 HybridCLRData/...
            var roots = new[]
            {
                Path.Combine(project, "Library", "HybridCLR", "HotUpdateDlls", target),
                Path.Combine(project, "HybridCLRData", "HotUpdateDlls", target),
            };
            foreach (var root in roots)
            {
                foreach (var ext in new[] { "", ".bytes" })
                {
                    var path = Path.Combine(root, HotUpdateDll + ext);
                    if (File.Exists(path))
                        return path;
                }
            }
            return null;
        }

        private static void CopyAotMetadata()
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            string target = EditorUserBuildSettings.activeBuildTarget.ToString();
            // 兼容不同版本输出目录（新版 git 包输出到 Library/HybridCLR/...）
            var sourceDirs = new[]
            {
                Path.Combine(project, "Library", "HybridCLR", "AssembliesPostIl2CppStrip", target),
                Path.Combine(project, "HybridCLRData", "AssembliesPostIl2CppStrip", target),
            };
            string sourceDir = sourceDirs.FirstOrDefault(Directory.Exists);
            if (sourceDir == null)
            {
                Debug.LogWarning("[HybridCLR] 未找到 AOT 补充元数据目录（" + string.Join(" / ", sourceDirs) +
                    "），跳过拷贝（首次 IL2CPP 构建后生成）。");
                return;
            }

            string targetDir = Path.Combine(Application.dataPath, "StreamingAssets", "aot-metadata");
            Directory.CreateDirectory(targetDir);
            foreach (var file in Directory.GetFiles(sourceDir, "*.bytes"))
                File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), true);
            Debug.Log("[HybridCLR] 已拷贝 AOT 补充元数据 → StreamingAssets/aot-metadata/");
        }

        private static void GenerateUpdateConfig()
        {
            string streaming = Path.Combine(Application.dataPath, "StreamingAssets");
            Directory.CreateDirectory(streaming);

            string dll = Path.Combine(streaming, HotUpdateDll + ".bytes");
            string md5 = File.Exists(dll) ? Md5(dll) : "0";
            string version = ReadHotUpdateVersion();

            var json = new StringBuilder();
            json.AppendLine("{");
            json.AppendLine("  \"version\": \"" + version + "\",");
            json.AppendLine("  \"resourceVersion\": \"1\",");
            json.AppendLine("  \"remoteUrl\": \"http://127.0.0.1:8000/\",");
            json.AppendLine("  \"enableStartupCheck\": true,");
            json.AppendLine("  \"downloadKeys\": [\"hotupdate\"],");
            json.AppendLine("  \"hotUpdate\": { \"dll\": \"" + HotUpdateDll + ".bytes\", \"md5\": \"" + md5 + "\" }");
            json.AppendLine("}");

            File.WriteAllText(Path.Combine(streaming, "hot_update.json"), json.ToString(), Encoding.UTF8);
            Debug.Log("[HybridCLR] 已生成热更配置 StreamingAssets/hot_update.json（版本 " + version + "，md5 " + md5 + "）");
        }

        private static string ReadHotUpdateVersion()
        {
            string file = Path.Combine(Application.dataPath, "Scripts", "HotUpdate", "GameMain.cs");
            if (!File.Exists(file))
                return "1.0.0";
            var text = File.ReadAllText(file);
            foreach (var token in new[] { "Version => \"", "Version = \"" })
            {
                int i = text.IndexOf(token);
                if (i < 0)
                    continue;
                int a = text.IndexOf('"', i + token.Length - 1);
                int b = text.IndexOf('"', a + 1);
                return b > a ? text.Substring(a + 1, b - a - 1) : "1.0.0";
            }
            return "1.0.0";
        }

        private static string Md5(string path)
        {
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(path))
            {
                var hash = md5.ComputeHash(stream);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (var b in hash)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
