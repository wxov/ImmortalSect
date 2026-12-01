# 13 · 代码热更（HybridCLR）操作手册

> 本文整理 HybridCLR 代码热更的安装、配置、构建、发布、验证全流程与注意事项。
> 资源热更见 `12-资源管理与热更.md`；配置热更见 `配置说明.md` §6；三层协同总览见 `技术架构.md` §11。
> 状态：v1.0 · 更新日期：2026-11-25

---

## 1. 原理与边界

- **HybridCLR = C# AOT（IL2CPP 补丁）**：热更程序集以 DLL 形式部署到 StreamingAssets/服务器，运行时加载执行（性能接近原生）。
- **能热更**：`ImmortalSect.HotUpdate` 程序集内的一切——UI 控制器整层（已迁入）、后续活动/玩法补丁、bug 修复。
- **不能热更**：AOT 程序集（Core/Game/Framework/Presentation/Main 的代码）与原生侧；因此框架层改动仍需发版。
- **硬规则**：
  - 主工程**不得引用**热更程序集（`autoReferenced=false`），AOT 只能经 `IHotUpdateEntry` 接口/反射调用热更代码；热更代码可任意引用 AOT。
  - AOT 契约**只增不改**：`IHotUpdateEntry` 一旦改签名/删成员，旧客户端加载新 DLL 会崩，需随整包发布。
- **iOS 合规**：HybridCLR 为 AOT（非解释/JIT）相对合规，但出海 iOS 仍需评估（条款 3.3.2），业内常见「国内热更 + 海外整包/仅资源热更」。

## 2. 安装与初始化（一次性）

1. Package Manager → `+` → **Add package from git URL**：
   `https://gitee.com/focus-creative-games/hybridclr_unity.git`（或 GitHub 同名仓库）。
   ⚠️ **不要用 openupm**：其上的 `hybridclr_unity` 最新 2.4.2（2023 年），不支持 Unity 6。
2. 等 Unity 编译完成（菜单栏出现 **HybridCLR** 菜单）→ 运行 **HybridCLR → Installer** 完成初始化。
3. HybridCLR → Settings：热更程序集列表加入 `ImmortalSect.HotUpdate`。
   （我们的构建工具会**自动写入**该项并保存，见 §4；找不到 UI 也不影响。）

## 3. 项目内结构

| 位置 | 作用 |
| --- | --- |
| `Assets/Scripts/HotUpdate/` | 热更程序集：`GameMain`（实现 `IHotUpdateEntry`）+ `UI/` 下 18 个控制器目录 |
| `Framework/HotUpdate/IHotUpdateEntry.cs` | AOT 契约接口（`Version/OnGameReady/RegisterControllers/Tick`） |
| `Framework/HotUpdate/HotUpdateHost.cs` | 宿主：Start 回调入口 + 注册控制器，Update 驱动 Tick；编辑器无 DLL 时回退随包编译程序集 |
| `Framework/HotUpdate/HybridCLRLauncher.cs` | 场景加载前：AOT 补充元数据 + 加载 DLL → `HotUpdateHost.Attach` |
| `Editor/HotUpdate/HybridCLRBuild.cs` | 一键构建工具（菜单「ImmortalSect/热更/2」） |

## 4. 操作流程

### 4.1 生成热更包（每次改热更代码后）

菜单「**ImmortalSect/热更/2. 编译热更 DLL + 生成配置**」，工具依次：
1. 自动把 `ImmortalSect.HotUpdate` 写入 HybridCLR 热更程序集列表并保存；
2. 反射调用 hybridclr 编译命令（自适应不同版本的命令类/重载；Console 打印候选命令类）；
3. 从编译输出目录拷贝 DLL：新版 `Library/HybridCLR/HotUpdateDlls/<BuildTarget>/ImmortalSect.HotUpdate.dll`，旧版 `HybridCLRData/...`（工具兼容两者）→ `Assets/StreamingAssets/ImmortalSect.HotUpdate.dll.bytes`；
4. 拷贝 AOT 补充元数据 → `Assets/StreamingAssets/aot-metadata/`；
5. 生成 `Assets/StreamingAssets/hot_update.json`（版本 + DLL md5 + 远程地址 + 下载标签）。

**部署**：`ImmortalSect.HotUpdate.dll.bytes`、`aot-metadata/`、`hot_update.json` 上传热更服务器根目录。

### 4.2 出整包（首次 / 大版本）

1. Player Settings → 脚本后端切 **IL2CPP**（Mono 不支持 HybridCLR）。
2. **必须用 HybridCLR 的 Build 流程出包**（会执行 AOT 补偿，并把热更程序集从主包排除）；不能直接用普通 BuildPipeline。
3. 首次 IL2CPP 构建会生成 AOT 补充元数据（`Library/HybridCLR/AssembliesPostIl2CppStrip/<BuildTarget>`）——**出包后再跑一次菜单 2**，把它们同步进 StreamingAssets（供后续热更/下个整包使用）。
4. 整包与热更包**版本必须一致**：客户端、DLL、catalog 一一对应。

### 4.3 验证

1. **编辑器本地**：直接运行 → 日志「使用随包编译的热更程序集（本地开发模式，无 DLL）」，行为与热更版本一致。
2. **IL2CPP 包 + 热更服务器**：启动日志「热更程序集已加载」+ `[HotUpdate] 游戏就绪 · 热更版本 x.x.x`。
3. **热更生效验证**：改 `HotUpdate/UI` 下代码 → 重跑菜单 2 → 上传新 DLL → 客户端重启 → 新逻辑生效（改 `GameMain.Version` 可肉眼确认版本号变化）。

## 5. 注意事项

| # | 事项 | 说明 |
| --- | --- | --- |
| 1 | openupm 版本过旧 | `hybridclr_unity` 在 openupm 最新 2.4.2（2023），不支持 Unity 6；必须 git URL 安装最新版 |
| 2 | 主工程不得引用热更程序集 | 任何 AOT 代码直接 using `ImmortalSect.HotUpdate` 类型 → 热更程序集被打进主包、热更失效；只能走 `IHotUpdateEntry` |
| 3 | AOT 契约只增不改 | `IHotUpdateEntry` 改签名/删成员 = 旧客户端崩；扩展用新增接口/默认实现 |
| 4 | IL2CPP 必选 | Mono 后端下 HybridCLR 不生效 |
| 5 | 打包走 HybridCLR Build 流程 | 缺 AOT 补偿会运行期报错；普通 BuildPipeline 会把热更程序集打进出主包 |
| 6 | AOT 补充元数据 | 首次 IL2CPP 构建后才生成；缺失时热更代码调 AOT 泛型报 `MissingMetadataException` |
| 7 | 编译输出目录随版本变化 | 新版 `Library/HybridCLR/HotUpdateDlls/`，旧版 `HybridCLRData/`；工具已兼容，排查时两处都看 |
| 8 | 编辑器本地开发回退 | 无 DLL 时 `HotUpdateHost` 用随包编译程序集，保证本地与热更行为一致 |
| 9 | 版本匹配 | DLL/接口对不上会加载失败；紧急回退 = 从服务器删掉 DLL（随包 AOT 仍能跑） |
| 10 | 热更程序集列表 | 缺 `ImmortalSect.HotUpdate` 时编译不出该 DLL；工具自动写入，改动后可在 HybridCLR → Settings 复核 |
| 11 | 增量思维 | 热更适合「改逻辑」；**改框架/加 AOT 依赖要发整包**；数值/文案改动优先用配置热更 |

## 6. 常见问题

| 现象 | 排查 |
| --- | --- |
| 「未找到 HybridCLR 编辑器程序集」 | 弹窗诊断行：包未装/未等编译完；装包走 §2 |
| 编译命令调用失败（Ambiguous match 等） | 工具已自适应版本重载；仍失败把诊断行发开发 |
| 「未找到编译产物 ImmortalSect.HotUpdate.dll」 | 热更程序集列表未包含该程序集；检查 HybridCLR → Settings / 重跑菜单自动写入 |
| 运行期「热更程序集已加载」但逻辑没变 | 服务器 DLL 未更新；客户端缓存；确认版本号变化 |
| `MissingMetadataException` | AOT 元数据缺失；出包后重跑菜单 2 同步 `aot-metadata/` |
| 编辑器一切正常、IL2CPP 包黑屏/报错 | 检查是否走 HybridCLR Build 流程 + Stripping 设置按官方文档 |
