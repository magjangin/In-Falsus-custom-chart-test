[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文档为韩语原版的翻译。

# In Falsus 模组开发文档

目标：`H:\steam\steamapps\common\In Falsus` · lowiro（Arcaea 开发商） · 最终实测 2026-09-10

## 文档列表

| 文档 | 内容 |
|---|---|
| **[01. 谱面格式与资源](01-차트-포맷과-에셋.zh-CN.md)** | 文本编写格式、`.spc` 二进制、StreamingAssets 映射、封面替换、背景视频（BGA）、新曲槽位调查 |
| **[02. 运行时谱面注入 ★](02-런타임-차트-주입.zh-CN.md)** | **自制谱面的核心。** 音符替换与轨道操作、解析器输出替换（`_VA` 原生 Hook）与音符字段含义 |
| **[03. 判定 · 音频 · 存档](03-판정-오디오-세이브.zh-CN.md)** | 判定窗口操作、播放时钟、存档数据、剧情 |
| **[04. Hook 陷阱与性能](04-후킹-함정과-성능.zh-CN.md)** | 诱发崩溃的 Hook 模式、转储存根的谎言、掉帧、互操作包装器陷阱 |
| **[05. 角色 · 技能解锁与架构](05-캐릭터-스킬-해금과-아키텍처.zh-CN.md)** | 角色选择层、解锁 Hook、技能操作、模组架构 |
| **[06. 自制谱面 — BMS ★](06-커스텀-채보-작성.zh-CN.md)** | 用 BMS 编写 hwa 谱面 — 目前可用的（骨架）、已定事项、下一步待思考事项 |

## 0. 结论 — 难度比想象中低

由于加了 Obfuz 混淆，乍一看很难，**但真正想动的部分几乎全都敞开着。**
只有曲目音频需要多绕一层（lowiro 原生层）。

| 领域 | 状态 | 难度 |
|---|---|---|
| **曲目音频** | `sam/` 为按文件加密，文件替换**失败**。在游戏 FMOD 中通过 `ignoresetfilesystem` 打开明文 OGG 并 Hook `_IF._NGA` 嵌入，已**确认生效**（直至进度条与结算界面） | **中等** — [03 号](03-판정-오디오-세이브.zh-CN.md) 第 2 章 |
| 存档数据 | 明文 MemoryPack | 简单 |
| 剧情脚本 | 明文 DSL，`Game.NovelEngine` 混淆 0% | 简单 |
| 数据结构体（卡牌/曲目/遭遇） | 字段名 100% 保留 | 简单 |
| **判定参数** | 判定窗口为可写的 `public static double` | **简单** |
| **角色/技能解锁** | Hook `_KI` + 禁用 UI 遮罩，已**确认生效** | **简单** |
| **自制谱面** | 通过谱面加载器 `_VA` 原生 Hook 替换解析器输出 — 文本谱面已**游戏内确认生效**（2026-09-24） | **中等** |
| UI / 场景类 | 序列化字段保留，仅内部状态混淆 | 中等 |
| 重写 `.spc` 二进制 | 需要增量+位打包编码器 | 困难（且无需） |

关键在于 **Obfuz 采用白名单机制**。Unity 必须绑定到预制体的 `[SerializeField]` 字段以及 MemoryPack 序列化的成员无法改名因而原样保留，仅纯内部逻辑被混淆成了 `_Qe`、`_gb` 之类的名称。**而且混淆名称背后的值与结构在运行时可以直接读写。**

### 初版中的错误（留档）

| 初版主张 | 实际情况 |
|---|---|
| “谱面是明文所以自制谱面很容易” | 646 个明文文件是在映射中注册为 0 个的**构建残留**。游戏只读取 `.spc` 二进制 |
| “自制谱面正解是 Hook `_Gab` 解析器” | 该 Hook 会**崩溃**。直接修改运行时数据结构才是正解 |
| “判定引擎操作很难” | 判定窗口是**可写的 static 字段**。无需 Hook |
| “修改 `_Ue`（逻辑音符列表）即可” | 游戏读取的是加载时转换好的**另一套结构**。毫无效果 |
| “曲目音频是明文 `.ogg`，替换文件即可” | 游戏打开的曲目音源是加密的 **`<slug>.wav`**。以 1.0.4b 为准 `sam/` 中明文 OGG 为 0 个。替换测试失败 |
| “`_Cg._A` 是原生 `FMOD::Sound*`” | `_A` 为 Channel 句柄（推测）。真正的 Sound* 是 **`_Cg._B`** = `_IF._ctA[AssetId]` |
| “`_VUA` 是音频长度（采样）” | 同一首曲目每次运行值都不同 — 不是长度 |

## 1. 环境

```
开发商        lowiro
运行时        IL2CPP x64
Unity         6000.3.9f1
MelonLoader   0.7.3 Open-Beta (net6)
Il2CppInterop 1.5.1-ci.845
Cpp2IL        2022.1.0-pre-release.21
序列化        MemoryPack
混淆          Obfuz (Il2CppObfuz.Runtime.dll)
资源          Addressables + StreamingAssets 直接映射
```

因未在 MelonLoader RemoteAPI 登记，该游戏的 `ObfuscationRegex`/`MappingURL` 全为 null。
即 MelonLoader 本身无反混淆支持，直接使用 Il2CppInterop 生成的名称。

## 2. 程序集结构

**`Assembly-CSharp.dll` 是 8KB 的空壳（2 个类型）。** 只转储这里什么也得不到。

```
Il2CppGame.dll               991 类型   场景/UI/玩法
Il2CppGame.Data.dll          375 类型   数据结构体·存档
Il2CppGame.NovelEngine.dll   152 类型   剧情引擎
Il2CppGame.UI.Common.dll      93 类型
Il2CppGame.Character.dll      67 类型
Il2CppGame.Audio.dll          67 类型
其他 Common / Common.Rendering / Input / NativeTime / Str / Gramma / __Generated
```

命名空间为 `ifapp.Game.*` → 转储文件夹为 `Decompiled/Il2Cppifapp/Game/...`。

| 文件夹 | 内容 | 类型数 |
|---|---|---:|
| `Decompiled/` | 仅游戏代码 | 1,828 |
| `Decompiled_Full/` | 上述 + Unity + BCL + 第三方 | 19,898 |

### 转储工具

```bash
"H:/source/repos/In Falsus mods/SignatureDumper/bin/Release/net8.0/SignatureDumper.exe"
```

加上 `--all` 会将含 Unity/BCL 在内的全部内容转储至 `Decompiled_Full/`。

**修复了因 Windows 不区分大小写导致 `_fA`/`_FA` 等类型互相覆盖的 Bug**（重复时加 `__2` 后缀）。
仅在此游戏中就救回了 437 个类型（1,369 → 1,828）。因此像 `_Dg` 在 `_Dg__2.cs`、`_IA` 在 `_IA__2.cs` 那样，**要找的类型可能在别的文件里**，请用 `grep -rn "class _Dg"` 确认。

转储存根只有签名没有方法体。（早期 `SignatureDumper` 遗漏了属性的 `static` 修饰符，已于 2026-11-30 补丁恢复，并防止了跨程序集同名覆盖。）
详细注意事项请先查看 [04 号文档](04-후킹-함정과-성능.zh-CN.md)。

若需要方法体，直接反编译互操作程序集更准确：

```bash
ilspycmd "<游戏>/MelonLoader/Il2CppAssemblies/Il2CppGame.dll" \
         -t Il2Cppifapp.Game.LogicalNotePlayer \
         -r "<游戏>/MelonLoader/Il2CppAssemblies"
```

通过 `[CallerCount(n)]` 特性还能知道**游戏内调用点数量**。选择 Hook 目标时，`CallerCount(0)` 意味着游戏不用的死方法，非常实用。

## 3. 混淆实测

以总计 1,369 类型 / 17,416 成员为准（初版转储）：

- 成员名完好：**658 类型 (48.1%)**
- 仅部分混淆：553 类型 (40.4%)
- 全部混淆：158 类型 (11.5%)
- 按成员计混淆率：**43.7%**

| 混淆率 | 命名空间 | 备注 |
|---:|---|---|
| 0.0% | `Game.NovelEngine.*`（1,218 成员） | 剧情引擎整体完好 |
| 0.0% | `Game.Character`、`Game.Animation.System`、`Str`、`Gramma` | |
| 5.9% | `Game.Input` | |
| **11.6%** | **`Game.Data`**（1,551 成员） | 存档/卡牌/曲目数据 — 事实上完好 |
| 32.3% | `Game.Scenes.SongSelect` | |
| 45.2% | `Game.Scenes`（3,895 成员） | |
| 49.5% | `Game.UI.Common` | |
| 57.9% | `Game.UI.Settings` | |
| 85~97% | `Il2Cpp_b` `_d` `_e` `_f` `_G` `_h` `_J` `_k` `_m` `_n` | 连原命名空间都被打碎的内部辅助 |

**无需阅读的文件夹：** `Decompiled/Il2Cpp_*` 中一两个字母的文件夹大半是 Il2CppInterop 生成的泛型 `MethodInfoStore` 缓存。但 `Il2Cpp_b`（谱面数据结构）、`Il2Cpp_n`（解析器）、`Il2Cpp_J`（音频）、`Il2Cpp_K`（判定事件）是**真实游戏逻辑**，属例外。

## 4. 游戏更新历史

| 日期 | buildid | 状态 / 影响 |
|---|---|---|
| 2026-09-10 13:33 | `25207111` | **混淆名称无变化。** 1,828 个转储文件中仅 `Il2Cpp_J/_lF.cs` 1 个变更（从 FMOD ChannelGroup 辅助删除 2 个 static 方法 `_DhA`/`_ehA`） |
| 2026-09-19 ~ 09-20 | `25416896`（游戏 1.0.4b，**代码/RVA 基准线**） | **混淆名称有变更** — `GameScene._dK` 消失导致 `BgmHook` 补丁失败，改为同签名 `GameScene._IK(_Cg)` — 已确认 Hook 生效（`SongSelectScene._co` 存活）。`Game.Audio` 侧 `_IF._ZSA`·`_IF._ctA`·`_Cg`·`_zf._uFA` 名称不变（ilspycmd 确认）。替换 `ifapp_fmod_native.dll`，`sam/` 12,085 → 10,346（删除全部映射外残留，[01 号](01-차트-포맷과-에셋.zh-CN.md) 第 4 章）。`ChartInjector` 的 `_s._VA` 基准 RVA `0x537680` |
| 2026-11-15 确认 | `26151514`（**当前安装版**） | Steam 自动更新导致安装版本变更。因处于 **MelonLoader `Il2CppAssemblies\` 未重新生成状态**，模组 DLL 本地构建及局内 RVA/符号复查暂候 |

### 游戏必须通过 Steam 启动

直接运行 `infalsus.exe` 时，游戏会为了经由 Steam 重启而主动退出（Player.log `QuitOrThrow called`）。
但在 MelonLoader 环境下该退出会**卡死**（无响应，CPU 0），而 Steam 拉起的第二个实例会弹出 `Another instance is already running` 对话框（窗口标题 `Fatal error`）。极易误诊为模组或资源问题。
通过 `steam://rungameid/3971950` 或 Steam 库启动则一切正常（2026-09-23 对照实验确认）。

### 更新后步骤

1. 运行一次 MelonLoader → 自动重新生成 `Il2CppAssemblies`（日志出现 `Assembly is up to date` 即已完成）
2. **先备份之前的 `Decompiled/`**
3. 重新运行 `SignatureDumper.exe`
4. 用 `diff -rq <备份> Decompiled` 仅查看变更点

若不做第 2 步备份就执行第 3 步，将无从得知发生了什么偏移。正是靠这一流程，才在 1 分钟内推翻了“更新把模组搞坏了”的误诊 — 变化的只有 1 个文件，真正原因是 [Hook 崩溃](04-후킹-함정과-성능.zh-CN.md)。
