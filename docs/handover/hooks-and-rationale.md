# 핵심 훅 시그니처와 설계 의도 (Rationale)

## 1. 핵심 훅 시그니처 및 주입 파이프라인

- **Melon 특성:**
  - `[assembly: MelonGame("lowiro", "infalsus")]` (`"lowiro", "infalsus"`)
  - `[assembly: MelonInfo(typeof(InFalsusMods.InFalsusMod), "InFalsusMods", "0.1.0-alpha", "화영왕")]`
- **Harmony 대상 (클래스별 `try/catch` 격리 등록):**
  - `Manual: typeof(AudioInjector), nameof(Prefix_NGA)` → `typeof(_IF), nameof(_IF._NGA)`
  - `Manual: typeof(AudioInjector), nameof(Prefix_QCA)` → `typeof(SongInfoContainer), nameof(SongInfoContainer._QCA)`
  - `Manual: typeof(JacketInjector), nameof(Postfix_irA)` → `typeof(Constrained2D), nameof(Constrained2D._irA)`
  - `[HarmonyPatch]` (격리 패치):
    - `typeof(CharacterSelectLayer), nameof(CharacterSelectLayer._KI)` (`CharacterUnlocker`)
    - `typeof(CharacterSelectLayer), nameof(CharacterSelectLayer._LI)` (`CharacterUnlocker`)
    - `typeof(GameScene), nameof(GameScene._bl)` (`BgmHook`, 1.0.4b에서는 `_IK`)
    - `typeof(SongSelectScene), nameof(SongSelectScene._co)` (`BgmHook`)
    - `typeof(_Dg), nameof(_Dg._KiA)` (`BgmHook`)
    - `typeof(SongInfoContainer), nameof(SongInfoContainer._QCA)` (`JacketHook`)
- **NativeHook 대상 (`MelonLoader.NativeUtils`):**
  - `ChartInjector`: `Il2Cpp_b._s._VA(string)` (Build `26151514` RVA `0x535EF0`; 1.0.4b `0x537680`) — 차트 파서 출력(`_R`) 교체
  - `ResultGuard`: `Il2Cppifapp.Game.Data.GameResultsV4.TryUpdate` — `byref SongInfo` 우회 및 새 곡 점수 세이브 기록 차단

## 2. 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(파일:줄).

- `README.md:13` — 새 곡 hwa custom 전용:** `hwa/hwa0.bms` ~ `hwa3.bms` (난이도별). 채보는 자체 BMS 에디터로 쓰고 노트 종류는 WAV 파일 이름으로 가립니다 — 지금은 하단(단노트·홀드) 뼈대, 스카이는 설계 중 ([06번 문서](../06-커스텀-채보-작성.md)).
- `README.md:16` — 초기 실험(2026-09-10): 로드된 런타임 구조(`LogicalNotePlayer._ve`)를 직접 고쳐 노트 치환·레인 이동, 렌더링(`_Ce`/`_de`)과 판정 레인(`_He`/`_ie`) 분리 규명.
- `README.md:23` — 런타임: `LogicalNotePlayer._ve._zC : Memory<_eA>` 이벤트 버퍼와 `Track` 렌더러 연동.
- `docs\01-차트-포맷과-에셋.md:84` — 런타임 구현: `LogicalNotePlayer._ve._zC : Memory<_eA>` 이벤트 버퍼에 적재되어, `Track` 렌더러가 해당 시간에 `visualLaneDisableMarkerPrefab` / `visualLaneEnableMarkerPrefab` 마커를 띄우고 `keyPressedIndicators` 및 레인 판정을 실시간 온/오프함.
- `docs\01-차트-포맷과-에셋.md:112` — `DecodeNotes`가 `noteCount` + `initialState`를 받고, 주변에 델타 디코드로 보이는 헬퍼
- `docs\01-차트-포맷과-에셋.md:114` — 암호화가 아니라 델타+비트패킹 압축**입니다. 초기 상태를 곡 ID로 시드하기 때문에 파일마다
- `docs\01-차트-포맷과-에셋.md:195` — (Minimal=1 / Evolved=2 / Ultimate=4 / Forbidden=8 — **플래그 값이지 인덱스가 아니므로 주의**).
- `docs\01-차트-포맷과-에셋.md:197` — 이 규칙이 런타임에도 그대로 유효합니다. `LogicalNotePlayer._Ve` 가 `alamode0.spc` 를 돌려주고,
- `In Falsus mods\AudioInjector.cs:16` — 커스텀 음원 B 경로 3단계 — 게임이 alamode 음원 대신 hwa/music.ogg 를 "자기 Sound" 로 알고 틀게 만든다.
- `In Falsus mods\AudioInjector.cs:22` — 대신 돌려준다. 인자가 int·enum 뿐이라 docs/04 기준 안전한 시그니처다. 게임은 곡 음원을 로드할 때마다
- `In Falsus mods\AudioInjector.cs:33` — 목적을 달성하면 false 로 끌 것
- `In Falsus mods\AudioInjector.cs:186` — 곡 종료(결과 화면)는 음원 길이(_Dg._jiA)가 아니라 LogicalNotePlayer._xe 계열(원래는 마지막 노트 끝, ms)을 따른다.
- `In Falsus mods\AudioInjector.cs:220` — 곡 시작 때 GameScene·LogicalNotePlayer·_T·_Dg 에서 원래 길이와 같은 숫자 필드를 값으로 찾아봤지만 0개였다.
- `In Falsus mods\AudioInjector.cs:221` — 그래서 게임이 넘기는 진행률 대신 "재생 위치(_miA, 초) ÷ 음원 길이" 를 직접 넣는다.
- `In Falsus mods\BgmHook.cs:266` — 게임이 씬 시작 시 실제 곡 BGM(_Cg)을 넘겨받는 핵심 메서드입니다.
- `In Falsus mods\ChartInjector.cs:20` — GameScene._qk → _Qk(이름, _R) → LogicalNotePlayer._Ib(이름, long, 튜플, sourceText, 미러)
- `In Falsus mods\ChartInjector.cs:25` — - _Gab 은 디코더 시드를 **파일 이름**으로 만든다(_Z._Ab(name, noteCount, 1)). 새 곡 차트 'hwa0.spc' 는 원곡 파일 별칭이라
- `In Falsus mods\ChartInjector.cs:230` — LogicalNotePlayer 가 이 차트를 들고 남아 있으면 고친 채보가 안 들어가므로 이름을 비워 다시 계산하게 한다.
