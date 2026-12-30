# Moniqi.Practice（塔塔露帮手）国服自维护分支开发与交接指南 (`my-cn-adapt`)

本文件记录了 `my-cn-adapt` 分支的所有定制改动、新电脑一键复现环境的方法、编译/测试命令、后续国服橙月（卫月）更新适配流程，以及继续开发时必须遵守的设计铁律与踩坑备忘。

---

## 1. 仓库与分支约定

| 项 | 值 | 说明 |
|---|---|---|
| Fork 仓库 (`origin`) | `https://github.com/ayumocha/Moniqi.Practice.git` | 你的个人 Fork，日常开发均推送至此 |
| 上游仓库 (`upstream`) | `https://github.com/florence130/Moniqi.Practice.git` | 原作者仓库，仅用于拉取官方更新 |
| `main` 分支 | 与 `upstream/main` 保持完全一致 | **切勿直接在 `main` 上提交定制改动** |
| `my-cn-adapt` 分支 | 当前主开发分支 | 包含全部国服适配、绝妖星鸟野一套、切片单练、教学系统与 UI 重构 |

> **说明**：`Builds/` 下的编译产物（`tataruhelper.dll`、`MoniqiConsole.exe`）已被 `.gitignore` 忽略，不提交进 Git 仓库；换新电脑后按第 3 节命令 10 秒即可重新编出最新产物。

---

## 2. 换新电脑如何快速恢复开发环境

### 2.1 前置依赖
1. **Git**（建议同时安装并登录 GitHub CLI `gh auth login`）
2. **.NET 10 SDK**（用于编译 `AnoMech` / `tataruhelper.dll` 与 `MoniqiConsole.exe`）
3. **国服 XIVLauncherCN（橙月/卫月）**：至少启动过一次游戏，确保本地存在卫月 Hooks 目录：
   ```text
   %APPDATA%\XIVLauncherCN\addon\Hooks\<最新版本号>
   ```
   （当前适配目标为 `26-12-30-01`）

### 2.2 克隆与配置双远程（PowerShell）
```powershell
git clone -b my-cn-adapt https://github.com/ayumocha/Moniqi.Practice.git F:\FF14\Moniqi.Practice
cd F:\FF14\Moniqi.Practice

# 配置上游仓库，便于以后同步原作者更新
git remote add upstream https://github.com/florence130/Moniqi.Practice.git
git fetch --all --prune
git branch -vv
```

---

## 3. 编译、测试与游戏内加载命令（复制即用）

### 3.1 编译卫月插件 `tataruhelper.dll`
将 `26-12-30-01` 替换为你本机 `%APPDATA%\XIVLauncherCN\addon\Hooks\` 下的最新目录名：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass `
  -File "F:\FF14\Moniqi.Practice\Native\build.ps1" `
  -DalamudPath "$env:APPDATA\XIVLauncherCN\addon\Hooks\26-12-30-01"
```
输出文件位置：
```text
F:\FF14\Moniqi.Practice\Builds\NativeRuntimeCandidate\single-path-candidate\tataruhelper.dll
```

### 3.2 编译本地控制台 `MoniqiConsole.exe`（用于宝宝椅 U7b 语音播报等）
```powershell
powershell -NoProfile -ExecutionPolicy Bypass `
  -File "F:\FF14\Moniqi.Practice\Tools\build-practice-console.ps1"
```
输出文件位置：
```text
F:\FF14\Moniqi.Practice\Builds\PracticeConsole\MoniqiConsole.exe
```

### 3.3 运行自动化测试（每次改动后必跑）
> **注意**：跑 `dotnet test` 前必须先 source `Tools/Use-ProjectCache.ps1`，并传入 `-p:Use_DalamudPackager=false` 与本机 `DalamudLibPath`（末尾带 `/`）。

```powershell
. "F:\FF14\Moniqi.Practice\Tools\Use-ProjectCache.ps1"

# 1. 绝妖星全 5 阶段 + 全部 15 个切片 + 零外挂/零剧透校验 + 国服版本绑定校验
dotnet test "F:\FF14\Moniqi.Practice\Native\Runtime\tests\AnoMech.Tests\AnoMech.Tests.csproj" `
  -p:Use_DalamudPackager=false `
  "-p:DalamudLibPath=$env:APPDATA\XIVLauncherCN\addon\Hooks\26-12-30-01/" `
  --filter "FullyQualifiedName~UmadBirdPfFullTests|FullyQualifiedName~CnBuildBindingTests" `
  --logger "console;verbosity=normal"

# 2. 手操 GCD 预输入队列 & 角色移动到位测试
dotnet test "F:\FF14\Moniqi.Practice\Native\Runtime\tests\AnoMech.Tests\AnoMech.Tests.csproj" `
  -p:Use_DalamudPackager=false `
  "-p:DalamudLibPath=$env:APPDATA\XIVLauncherCN\addon\Hooks\26-12-30-01/" `
  --filter "FullyQualifiedName~ManualJobSequenceTests|FullyQualifiedName~PlayerMovementArrivalTests" `
  --logger "console;verbosity=normal"
```

### 3.4 在卫月中加载本地开发插件
1. 游戏内输入 `/xlsettings` → **实验性** → **开发插件位置**。
2. 添加路径：`F:\FF14\Moniqi.Practice\Builds\NativeRuntimeCandidate\single-path-candidate`（或其下的 `tataruhelper.dll`）。
3. 输入 `/xlplugins` → **开发插件** 栏启用（或重新编译后点**重新加载**即可热更新，无需重启游戏；如被文件占用先禁用插件再覆盖编译）。

---

## 4. 后续国服卫月更新导致 `[MQ-P105]` 时的适配流程

当国服橙月更新（如发布 `26-xx-xx-xx`）后插件提示 `MQ-P105 尚未核对本次卫月更新`：

1. **检查新版本核心 DLL 版本与签名兼容性**：
   比较 `%APPDATA%\XIVLauncherCN\addon\Hooks\<新版本>` 与上一已验证版本中的 `Dalamud.dll`、`FFXIVClientStructs.dll`、`Lumina.dll`、`Lumina.Excel.dll` 及 SHA256。
2. **确认安全兼容后更新绑定配置**：
   - 编辑 `Native/Runtime/AnoMech/Cn/cn-client-build.json`：把旧的 `Soil` 移入 `CompatibleSoil`，填入新版本的 `Version`、文件 SHA256 及官方 GitHub Release 的 `ArchiveAssetId` / `ArchiveSha256`（也可先运行仓库自带工具 `Tools/New-FrameworkReview.ps1` 或检查 `CnBuildBindingTests.cs` 的字段要求）。
   - 如 `FFXIVClientStructs` 发生破坏性变更，再逐一检查 `Native/Runtime/AnoMech/Core/Native/Implementations/` 下的 Hook。
3. **验证与编译**：
   - 更新并跑通 `CnBuildBindingTests`（特别是 `PluginHostMemberReferencesResolveBeforeStartingPractice`）。
   - 用新路径执行 `Native/build.ps1` 重新产出 `tataruhelper.dll`。

---

## 5. 当前 `my-cn-adapt` 分支全部改动总览

### 5.1 国服橙月（Soil）版本适配
- 适配国服卫月 **`26-12-29-01`** 与 **`26-12-30-01`**（Dalamud `15.0.5.0` / `FFXIVClientStructs 7.58.1.9870`），保留旧版本在 `CompatibleSoil`，`CnBuildBindingTests` 全部通过。

### 5.2 手操体验、战斗底层与模拟器核心修复
- **手操 GCD 预输入与响应优化**（`ManualActionQueue.cs`、`LocalPlayerInputHooks.cs`、`SourceRecastMirror.cs`、`CombatSyncedJob.cs` 等）：修复单人本内 GCD 快转完时提前按键不入队/卡手、以及打着打着按键无响应的问题。
- **无敌练习模式保留机制击退与强制位移**（`UmadActions.cs`、`SimCharacter.cs`、`PlayerMotion.cs`）：开启 `无敌` 时不再吞掉 1 神像连线击退、1/2/3 传毒击退、P2 转场与 P3 真空波等必要位移。
- **消除入场多阶段地板重叠闪烁（Z-Fighting）**（`UmadZone.cs`、`MapController.cs`）：补齐入场阶段地面特效覆盖。
- **教学定格时钟冻结 & AI 托管状态同步**（`Game.cs`、`Plugin.cs`、`ClientBridgeWindow.cs`）：支持 `F9` / 失误瞬间彻底冻结战斗时间轴，并与主面板 `AI 托管` 状态双向同步。
- **修复多处 AI 托管失误**：修复 P2 第 4 轮分身目标竞态（`95.51s → 95.65s`），以及 P1/P3/P4 AI 托管本地玩家时自动施法打断面向导致真空波/石化眼翻车的问题（`SimPlayer.PrepareAiFacing`）。

### 5.3 PracticeConsole 绝妖星（U7b）宝宝椅联动
- `Tools/PracticeConsole/` 与 `RaidbossLog.cs` 补齐绝妖星（U7b `v1.0.7`）日志事件输出与攻略设置页，可直连本机 `MoniqiConsole.exe` 实现 ACT 宝宝椅原生语音播报。

### 5.4 绝妖星（Umad）100% 国服野队·鸟野一套 + P1–P5 全阶段 15 切片单练
- **鸟野一套全 5 阶段校准**（`UmadP1~P5FullAi.cs` / `Scenario.cs` / `State.cs`）：对齐 MMW 飞书野队攻略（P1 1像TH左/2像MT组北1外2内/3像方逆全固定；P2 2222混优闲固1238/异三角T逆人群顺；P3 一运夜音/二运一人一根线 HDT/踩塔 NoCCHH；P4 鸳鸯锅看无之泛滥/水雷ABCD/人前人后石化眼；P5 魔击A43/洪水2穿1/交响曲正八方/三星顺找异逆找双/最终4点顺时针）。
- **分支点名训练器**（`UmadPracticeDirector.cs`）：支持 `智能轮换(推荐)` / `纯随机` / `手动指定` 与全 5 阶段分支覆盖追踪、种子锁定。
- **P1–P5 全部 15 个切片单练**（3 秒直入跳过前置与 5 秒倒计时，支持 `循环单练` 与 0 失误连胜统计）：
  - **P1**：`①连线冰火` / `②激光1毒` / `③2像黑泥` / `④3像16箭`
  - **P2**：`①遗弃末世8塔` / `②单翼异三角双翼`
  - **P3**：`①一运夜音` / `②真空波麻将` / `③二运黑洞踩塔`
  - **P4**：`①三连真假冰雷` / `②鸳鸯锅水雷眼`
  - **P5**：`①洪水交响曲1` / `②三星踩塔` / `③地火交响曲2` / `④最终遗弃末世`

### 5.5 零外挂「视线锚点 + 通用判法」教学 & 现代化 UI 重构
- **三模式严格隔离**（`MechanicTeaching.cs`、`UmadTeaching.cs`）：
  - **`纯净实战`（默认）**：手操期间零绘图、零横幅、零剧透，仅在失误或按 `F9` 定格时展示 3D 红/绿案发现场。
  - **`看点教学`（可选）**：手操依然零地面 AOE/安全点/答案剧透，改为提供 **100% 与本把随机点名无关** 的 `看 / 解` 两行提示，并按真实机制来源锚定：
    - `WorldPoint`（场北神像光球/眼睛、下神像、场边巨型凯夫卡、东北新生艾克斯迪司、西北卡奥斯、场北地火起点）：视野内给中立金色 `[看这]` 准星，视野外给屏幕边缘方向箭头（如 `↑抬头` / `↑→右上`）引导转视角；
    - `SelfStatus`：卡片锚定在中下方靠近状态栏/角色处；
    - `ArenaEdge` / `Boss`：顶部不同色条区分。
  - **`AI 示范`（看录像）**：AI 托管时完整渲染 3D 判定区与 8 人站位，切回手操立即清零全部绘图。
- **现代化 UI 重构**（`MechanicTeachingOverlay.cs`）：
  - **`副本教练` 主面板**：3 标签页（`练习` / `复盘 (N)` / `点名 · 设置`）+ 3 步直觉操作流，默认停靠在 `塔塔露帮手` 正下方且不遮挡聊天框，支持自由拖动与缩放。
  - **`攻略手账`（参考图鉴）**：左栏竖排章节目录 + 右栏左侧色条卡片，**完全支持自由拖动位置与拉伸缩放**（`460×300` ~ `1360×960`）。
  - **`3D 案发现场定格`**：带标题栏且支持自由拖动/缩放与滚轮细读原理文字，底部 3 等宽操作按钮（`继续 F9` / `重来这一波` / `换AI演这把`）。
  - **全部错因中文化**：`MechanicTeaching.LocalizeCause` 将箭头/岩石/黑泥/易伤等原始英文判定报错全部转译为可执行中文原因。

---

## 6. 继续开发必读注意事项（重要防踩坑！）

1. **零外挂红线（绝对不可破坏）**：
   - `TeachingMode.ReviewOnly`（纯净实战）与 `TeachingMode.WatchCue`（看点教学）在手操期间，`ReadOverlay` 与 `MechanicTeachingOverlay.Draw` **绝不可输出**任何 `Visuals`、`HasPoint`、`Facing`、`Callouts`、`Headline` 或泄露本把随机分支的文字。
   - 任何新增或修改的 `TeachingWatchGuide` 都必须能通过 `AllStagesManualWatchGuidesAreZeroCheatAndPullInvariant`（对立点名种子下文本完全一致）。
2. **国服卫月 ImGui 缺字红线**：
   - 国服 Dalamud 字体不包含彩色 Emoji 与大量特殊 Unicode 符号（如 `⏸ ✕ ⚠ ▶ ◀ ↺ ↻ ⚙ ➡ ⬅ ☠ ★ ⚡ ⚪ ⚫`），写出后游戏内会全部显示成 `=`。
   - 仅允许使用实测安全的符号：`✓`、`×`、`→`、`↑`、`↓`、`←`、`·`、`▲`、`▾`、`①②③④`、`[]`、`【】`、`<<`、`>>`、`|`。
   - 测试里已内置 `forbiddenGlyphs` 校验，新增文案请继续遵守。
3. **ImGui 自动换行与窗口布局坑**：
   - `ImGui.PushTextWrapPos(float wrapLocalPosX)` 的参数是**窗口局部 X 坐标**（如 `ImGui.GetCursorPosX() + availW - padRight`），绝不可传 `GetCursorScreenPos().X`（会导致窗口坐标被叠加两次、文字永不换行并右侧溢出）。
   - 不要在 `AlwaysAutoResize` 窗口内部使用 `BeginChild(..., new Vector2(-1, 0))`（`Y=0` 会撑满最大高度留下大块空白）；卡片容器统一复用 `DrawAccentCard`（基于 `ChannelsSplit(2)`）。
   - 需要细读内容的窗口（攻略手账、案发现场定格等）保持可自由拖拽与缩放（使用 `ImGuiCond.FirstUseEver`，避免 `AlwaysAutoResize` / `NoResize` / `NoMove`）。
4. **切片时间偏移与跨段隔离**：
   - 新增或微调任何切片时，务必同步检查：① `Scenario.At` / `Tick`（特别是用 `elapsed` 判定窗口的逻辑须补 `+ DrillShift`）；② `PlanDefense` 与动态 `defensePlan`；③ `Ai` 的 `Move` 与 `arrivalTime`；④ 前序阶段是否有残留技能（如 P5 的 `魔击`、P3 的 `ThunderIII`）跨界落入切片起手，必要时按段跳过或精确预挂剩余倒计时状态。
   - 所有切片改动后务必跑通 `AllP2ToP5DrillSlicesCompleteCleanly` 与 `P1DrillSliceCompletesCleanlyAndEmits3DVisuals`。
5. **同步原作者上游更新的推荐方式**：
   ```powershell
   git fetch upstream
   git checkout main
   git merge --ff-only upstream/main
   git push origin main

   git checkout my-cn-adapt
   # 推荐 merge 保留清晰历史（如熟悉冲突处理也可 rebase）
   git merge main
   # 跑通测试与 build.ps1 后再推回 origin
   git push origin my-cn-adapt
   ```
6. **避免误杀运行中的 `MoniqiConsole.exe`**：
   - 如需重新编译 `MoniqiConsole.exe`，先手动关闭桌面托盘里正在运行的塔塔露控制台程序，以免 EXE 文件被占用导致编译失败。
