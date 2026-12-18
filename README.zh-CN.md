[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# In Falsus Custom Chart & Modding Framework

这是专用于 **In Falsus**（开发商：lowiro / Arcaea 开发商）的、基于 MelonLoader 的自制谱面运行时注入及模组制作项目。（**Pre-alpha WIP `0.1.0-alpha`**，更新日志：[CHANGELOG.md](CHANGELOG.md)）

> **构建基准说明：** 代码、RVA（`0x537680`）和混淆符号的基准为 Steam Build **25416896 (1.0.4b)**。当前游戏安装版本已更新到 Build **26151514**，在 `MelonLoader\Il2CppAssemblies\` 重新生成完成之前，模组 DLL 的本地构建暂停。

在应用了混淆（Obfuz）的 IL2CPP 运行时环境中，本项目没有采用有崩溃风险的解析器 Hook，而是结合了**对加载完成后的运行时数据结构的操作与谱面加载器的原生 Hook（`NativeHook`）**，实现了自制谱面、音频、封面、BGA 以及整个系统的模组化。

---

## 🌟 主要功能与实测成果

### 1. 自制谱面注入（`ChartInjector`、`BmsChart`）★
- **谱面加载器原生 Hook：** 在读取谱面文件的 `_s._VA` 上挂接 MelonLoader 的 `NativeHook`，整体替换解析器输出（音符与事件列表）。加载器（`_Ib`）会重新计算判定轨道、判定窗口乃至曲目结束时间。
- **新曲 hwa custom 专用：** `hwa/hwa0.bms` ~ `hwa3.bms`（按难度区分）。谱面使用自研 BMS 编辑器编写，音符种类通过 WAV 文件名区分 — 目前只有下方（单键·长按）的骨架，天空音符仍在设计中（[06 号文档](docs-zh-CN/06-커스텀-채보-작성.md)）。
- **拦截成绩记录（`ResultGuard`）：** 新曲的结果不会写入存档。
- **283 张原曲谱面的文本转储：** 对音符字段的含义进行了全面调查与整理（[02 号文档](docs-zh-CN/02-런타임-차트-주입.md) 第 9 章）。
- 早期实验（2026-09-10）：直接修改已加载的运行时结构（`LogicalNotePlayer._ve`），实现音符替换与轨道移动，并查明了渲染（`_Ce`/`_de`）与判定轨道（`_He`/`_ie`）的分离。

### 2. 解读动态轨道变形机制（`lane(ms, mask, flag)`）
- 通过全面调查 634 张谱面，**完全解读了游戏中轨道实时关闭、在 4 键 ↔ 3 键之间切换的机制**：
  - `lane(ms, 1, 1)`：最左侧 1 号轨道（`A` 键）关闭 → **切换为 `S, D, F` 3 键模式**
  - `lane(ms, 4, 1)`：最右侧 4 号轨道（`F` 键）关闭 → **切换为 `A, S, D` 3 键模式**
  - `lane(ms, mask, 0)`：重新启用该轨道 → 恢复 `A, S, D, F` 4 键模式
  - 运行时：`LogicalNotePlayer._ve._zC : Memory<_eA>` 事件缓冲区与 `Track` 渲染器联动。

### 3. 全角色及技能完全解锁（`CharacterUnlocker`）
- 通过 Harmony Prefix 拦截 `CharacterSelectLayer._KI`（是否已解锁）与 `_LI`（是否已选择），使所有角色始终可选。
- 强制移除下方 5 个槽位的 `storyDisabledWidgets`（"???"）遮罩，并启用立绘。
- 为角色专属技能及 7 种通用技能注入最高等级（Lv.5）。

### 4. 剧情快进常驻启用（`StorySkipUnlocker`）
- 强制设置 `StoryScene._gS.IsStoryAllowFastForward = true`，使所有剧情段落都可立即快进/跳过。

### 5. 精确音频与封面检测系统（`BgmHook`、`JacketHook`）
- 自动解读并缓存 `StreamingAssetsMapping` 的 GUID ↔ 逻辑文件名（`.wav`/`.spc` 等共 10,346 个）。
- 曲目音频是由 lowiro 原生层（`ifapp_fmod_native`）解密的加密文件，因此无法通过替换文件加入（2026-09-23 实测）— 见 [03 号文档](docs-zh-CN/03-판정-오디오-세이브.md) 第 2 章。
- 不使用有崩溃风险的 `_qCA`（byref 结构体），而改用基于安全的 `_QCA(float)`（播放进度条进度）的启动触发器。
- 查明了精确的音频播放时钟（`_Dg._miA` - 前导段为负值的时钟）以及谱面结束时间常量（`_xe` 系列）。

### 6. 独立的 IL2CPP 骨架提取工具（`SignatureDumper`）
- 离线使用 `System.Reflection` 对 MelonLoader 生成的 `Il2CppAssemblies` 进行静态分析，并生成 C# 骨架源码。
- 自动解决 Windows 文件系统不区分大小写导致的冲突（重复时添加 `__2` 后缀，恢复了 437 个丢失的类型）。

---

## 📚 详细技术文档（`docs/`）

项目的详细研究与实测结果整理在 `docs/` 目录中：

| 文档 | 内容 |
|---|---|
| **[01. 谱面格式与资源](docs-zh-CN/01-차트-포맷과-에셋.md)** | 文本编写格式、`.spc` 二进制、4 键/3 键 `lane` 机制、StreamingAssets 映射 |
| **[02. 运行时谱面注入 ★](docs-zh-CN/02-런타임-차트-주입.md)** | **自制谱面的核心。** 直接修改运行时数据结构以及渲染/判定的分离 |
| **[06. 自制谱面 — BMS ★](docs-zh-CN/06-커스텀-채보-작성.md)** | 用 BMS 编写 hwa 谱面的方法及后续步骤 |
| **[03. 判定 · 音频 · 存档](docs-zh-CN/03-판정-오디오-세이브.md)** | 判定窗口操作、精确播放时钟、MemoryPack 存档、剧情 |
| **[04. Hook 陷阱与性能](docs-zh-CN/04-후킹-함정과-성능.md)** | 防止 `byref` 值类型跳板导致的崩溃、转储存根陷阱、掉帧优化 |
| **[05. 角色 · 技能解锁与架构](docs-zh-CN/05-캐릭터-스킬-해금과-아키텍처.md)** | 角色选择层、解锁 Hook、技能操作结构 |

---

## 🛠️ 开发环境

```yaml
游戏: In Falsus (lowiro) — 代码/RVA 基准 Build 25416896 (1.0.4b) / 安装版 Build 26151514
运行时: Unity 6000.3.9f1 (IL2CPP x64)
模组加载器: MelonLoader 0.7.3 Open-Beta (net6.0)
互操作: Il2CppInterop 1.5.1-ci.845
目标框架: net6.0 (模组) / net8.0 (测试·SignatureDumper)
混淆工具: Obfuz (Il2CppObfuz.Runtime.dll)
```

---

## 🚀 构建与应用方法

### 1. 前提条件
- .NET 6.0 SDK / .NET 8.0 SDK
- 已安装 MelonLoader 0.7.3 Open-Beta 的 In Falsus 游戏客户端（需要已生成 `MelonLoader\Il2CppAssemblies\`）

### 2. 构建模组（需要游戏程序集）
```bash
dotnet build "In Falsus mods/In Falsus mods.csproj" -c Release
```
*（默认设置下，构建出的 DLL 会自动复制到游戏安装路径 `H:\steam\steamapps\common\In Falsus\Mods`。）*

### 3. 纯逻辑测试（无需安装游戏即可运行）
```bash
dotnet test InFalsusMods.Tests/InFalsusMods.Tests.csproj -c Release
```

### 4. 反编译签名转储（可选）
```bash
dotnet run --project SignatureDumper/SignatureDumper.csproj -c Release
```

---

## 👤 Author

* **화영왕 (Hwa-young-wang)** - Lead Modder / Admin
