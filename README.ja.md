[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# In Falsus Custom Chart & Modding Framework

**In Falsus**（開発：lowiro / Arcaea の開発元）専用の、MelonLoader ベースのカスタム譜面ランタイム注入および MOD 制作プロジェクトです。（**Pre-alpha WIP `0.1.0-alpha`**、変更履歴：[CHANGELOG.md](CHANGELOG.md)）

> **ビルド基準についての案内：** コード・RVA（`0x537680`）・難読化シンボルの基準は Steam Build **25416896 (1.0.4b)** です。現在のゲームのインストール版は Build **26151514** に更新されており、`MelonLoader\Il2CppAssemblies\` の再生成が完了するまで、MOD DLL のローカルビルドは保留しています。

難読化（Obfuz）が適用された IL2CPP ランタイム環境で、クラッシュの危険があるパーサーのフックの代わりに、**ロード完了後のランタイムデータ構造の操作と、譜面ローダーのネイティブフック（`NativeHook`）**を組み合わせて、カスタム譜面・音源・ジャケット・BGA およびシステム全体の MOD 化を実現しました。

---

## 🌟 主な機能と実測成果

### 1. カスタム譜面の注入（`ChartInjector`、`BmsChart`）★
- **譜面ローダーのネイティブフック：** 譜面ファイルを読み込む `_s._VA` に MelonLoader の `NativeHook` を仕掛け、パーサーの出力（ノーツ・イベントリスト）を丸ごと差し替えます。ローダー（`_Ib`）が判定レーン・判定ウィンドウ・楽曲の終了時刻まで再計算します。
- **新曲 hwa custom 専用：** `hwa/hwa0.bms` ～ `hwa3.bms`（難易度別）。譜面は自作の BMS エディタで書き、ノーツの種類は WAV ファイル名で区別します — 現在は下段（単ノーツ・ホールド）の骨組みのみで、スカイは設計中です（[06 番ドキュメント](docs-ja/06-커스텀-채보-작성.md)）。
- **スコア記録のブロック（`ResultGuard`）：** 新曲の結果はセーブに残しません。
- **原曲譜面 283 個のテキストダンプ：** ノーツフィールドの意味を全件調査して整理しました（[02 番ドキュメント](docs-ja/02-런타임-차트-주입.md) 第9章）。
- 初期実験（2026-09-10）：ロード済みのランタイム構造（`LogicalNotePlayer._ve`）を直接書き換えてノーツの置換・レーン移動を行い、描画（`_Ce`/`_de`）と判定レーン（`_He`/`_ie`）の分離を解明しました。

### 2. 動的レーン変形ギミックの解読（`lane(ms, mask, flag)`）
- 634 個の譜面を全件調査し、ゲーム内で**レーンがリアルタイムに閉じて 4 キー ↔ 3 キーに切り替わる仕組みを完全に解読**しました：
  - `lane(ms, 1, 1)`：一番左の 1 番レーン（`A` キー）が閉じる → **`S, D, F` の 3 キーモードに切り替え**
  - `lane(ms, 4, 1)`：一番右の 4 番レーン（`F` キー）が閉じる → **`A, S, D` の 3 キーモードに切り替え**
  - `lane(ms, mask, 0)`：該当レーンを再有効化 → `A, S, D, F` の 4 キーモードに復帰
  - ランタイム：`LogicalNotePlayer._ve._zC : Memory<_eA>` イベントバッファと `Track` レンダラーが連動。

### 3. 全キャラクターとスキルの完全解放（`CharacterUnlocker`）
- `CharacterSelectLayer._KI`（解放済みかどうか）と `_LI`（選択済みかどうか）を Harmony Prefix で横取りし、すべてのキャラクターを常に選択可能にします。
- 下段 5 スロットの `storyDisabledWidgets`（"???"）マスクを強制的に除去し、肖像画を有効化します。
- キャラクター固有スキルと共通スキル 7 種に最大レベル（Lv.5）を注入します。

### 4. ストーリー早送りを常時有効化（`StorySkipUnlocker`）
- `StoryScene._gS.IsStoryAllowFastForward = true` を強制適用し、すべてのストーリー区間を即座に早送り／スキップできるようにします。

### 5. 精密なオーディオ＆ジャケット検出システム（`BgmHook`、`JacketHook`）
- `StreamingAssetsMapping` の GUID ↔ 論理ファイル名（`.wav`/`.spc` など 10,346 個）を自動解読してキャッシュします。
- 楽曲の音源は lowiro のネイティブレイヤー（`ifapp_fmod_native`）が復号する暗号化ファイルのため、ファイルの差し替えでは追加できません（2026-09-23 実測）— [03 番ドキュメント](docs-ja/03-판정-오디오-세이브.md) 第2章。
- クラッシュの危険がある `_qCA`（byref 構造体）の代わりに、安全な `_QCA(float)`（再生バーの進行度）ベースの起動トリガーを使用します。
- 精密なオーディオ再生クロック（`_Dg._miA` - リードインの負のクロック）と譜面終了時刻の定数（`_xe` 系）を解明しました。

### 6. 独立した IL2CPP スケルトン抽出ツール（`SignatureDumper`）
- MelonLoader が生成した `Il2CppAssemblies` をオフラインで `System.Reflection` により静的解析し、C# のスケルトンソースを生成します。
- Windows ファイルシステムが大文字・小文字を区別しないことによる衝突を自動で解決します（重複時に `__2` の接尾辞を付けることで、失われていた 437 個の型を復元）。

---

## 📚 詳細な技術ドキュメント（`docs/`）

プロジェクトの詳細な研究と実測結果は `docs/` ディレクトリにまとめています：

| ドキュメント | 内容 |
|---|---|
| **[01. 譜面フォーマットとアセット](docs-ja/01-차트-포맷과-에셋.md)** | テキスト記述フォーマット、`.spc` バイナリ、4 キー/3 キーの `lane` ギミック、StreamingAssets のマッピング |
| **[02. ランタイム譜面注入 ★](docs-ja/02-런타임-차트-주입.md)** | **カスタム譜面の核心。** ランタイムデータ構造の直接変更と描画／判定の分離 |
| **[06. カスタム譜面 — BMS ★](docs-ja/06-커스텀-채보-작성.md)** | hwa の譜面を BMS で書く方法と次のステップ |
| **[03. 判定・オーディオ・セーブ](docs-ja/03-판정-오디오-세이브.md)** | 判定ウィンドウの操作、精密な再生クロック、MemoryPack セーブ、ストーリー |
| **[04. フックの落とし穴とパフォーマンス](docs-ja/04-후킹-함정과-성능.md)** | `byref` 値型のトランポリンによるクラッシュの防止、ダンプスタブの落とし穴、フレーム落ちの最適化 |
| **[05. キャラクター・スキル解放とアーキテクチャ](docs-ja/05-캐릭터-스킬-해금과-아키텍처.md)** | キャラクター選択レイヤー、解放フック、スキル操作の構造 |

---

## 🛠️ 開発環境

```yaml
ゲーム: In Falsus (lowiro) — コード/RVA 基準 Build 25416896 (1.0.4b) / インストール版 Build 26151514
ランタイム: Unity 6000.3.9f1 (IL2CPP x64)
MOD ローダー: MelonLoader 0.7.3 Open-Beta (net6.0)
インターロップ: Il2CppInterop 1.5.1-ci.845
ターゲットフレームワーク: net6.0 (MOD) / net8.0 (テスト・SignatureDumper)
難読化ツール: Obfuz (Il2CppObfuz.Runtime.dll)
```

---

## 🚀 ビルドと適用方法

### 1. 前提条件
- .NET 6.0 SDK / .NET 8.0 SDK
- MelonLoader 0.7.3 Open-Beta がインストールされた In Falsus のゲームクライアント（`MelonLoader\Il2CppAssemblies\` の生成が必要）

### 2. MOD のビルド（ゲームのアセンブリが必要）
```bash
dotnet build "In Falsus mods/In Falsus mods.csproj" -c Release
```
*（デフォルト設定では、ビルドされた DLL がゲームのインストールパス `H:\steam\steamapps\common\In Falsus\Mods` に自動でコピーされます。）*

### 3. 純粋ロジックのテスト（ゲームをインストールしなくても実行可能）
```bash
dotnet test InFalsusMods.Tests/InFalsusMods.Tests.csproj -c Release
```

### 4. 逆コンパイル用シグネチャダンプ（任意）
```bash
dotnet run --project SignatureDumper/SignatureDumper.csproj -c Release
```

---

## 👤 Author

* **화영왕 (Hwa-young-wang)** - Lead Modder / Admin
