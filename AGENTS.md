# In Falsus mods — 인수인계 문서 (AGENTS.md)

> 작성일 2026-11-15. 폴더의 코드·프로젝트 파일·기존 문서와 실제 게임 설치 폴더(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)를 읽어 정리했다.
> 이 문서 작성 시점에 인게임 재검증은 하지 않았다. **"실측"** 표시는 디스크에서 직접 읽은 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 0. 프로젝트 개요

- **무엇인가:** In Falsus(Il2Cpp, lowiro) 커스텀 차트 런타임 주입 + 모딩 프레임워크. 난독화(Obfuz)된 Il2Cpp에서 파서 후킹 대신 로드 완료된 런타임 자료구조를 직접 조작하는 무후킹 주입 경로를 사용. 상세는 `README.md`와 `docs/01~05`.
- **종류:** 게임 모드
- **최근 수정일(파일 기준):** 2026-11-05
- **git 원격:** `H:\local-repos\In`
- **최근 커밋:**
  - `a65eea8 Add GitHub Sponsors funding configuration`
  - `a91df31 docs: Record the chart loader hook, note fields and BMS next steps`
  - `1583ec7 feat: Add a BMS chart parser skeleton for hwa charts`
  - `7b86bc6 feat: Keep new song results out of the save`
  - `37b67ba feat: Replace hwa charts through a native hook on the chart loader`
- **먼저 읽을 기존 문서:**
  - [README.md](README.md)
  - [docs\01-차트-포맷과-에셋.md](docs/01-차트-포맷과-에셋.md)
  - [docs\02-런타임-차트-주입.md](docs/02-런타임-차트-주입.md)
  - [docs\03-판정-오디오-세이브.md](docs/03-판정-오디오-세이브.md)
  - [docs\04-후킹-함정과-성능.md](docs/04-후킹-함정과-성능.md)
  - [docs\05-캐릭터-스킬-해금과-아키텍처.md](docs/05-캐릭터-스킬-해금과-아키텍처.md)
  - [docs\06-커스텀-채보-작성.md](docs/06-커스텀-채보-작성.md)
  - [docs\README.md](docs/README.md)

## 1. 게임 버전 및 고정 여부

| 게임 | 설치 경로 | AppID | Steam Build ID (실측) | AutoUpdateBehavior | .acf 읽기 전용 |
| --- | --- | --- | --- | --- | --- |
| In Falsus | `H:\steam\steamapps\common\In Falsus` | 3971950 | **26151514** | 0 | 아니오 |

- **고정 여부:** 고정 안 됨 — `AutoUpdateBehavior`가 `0`(항상 자동 업데이트)이고 `.acf`가 읽기 전용이 아니면 스팀이 게임을 업데이트할 수 있다. 업데이트되면 위 Build ID와 달라지므로 먼저 Build ID를 비교할 것.
- **DepotDownloader 다운그레이드:** 이 폴더에서 다운그레이드 기록은 찾지 못했다(**미확인**). 버전을 고정하려면 DepotDownloader로 위 Build ID의 매니페스트를 받아 두고, `.acf`를 읽기 전용으로 바꿔 업데이트를 막는다.

## 2. 런타임 백엔드 및 디컴파일 경로

- **In Falsus:** Unity / **Il2Cpp** / Unity `6000.3.9f1` / x64 (실측)
  - 설치된 MelonLoader: `0.7.3.0 (net6)` (실측)
  - 현재 `Mods/` 내용: `InFalsusMods.dll`
- 모드/앱 프로젝트 `In Falsus mods\In Falsus mods.csproj` 타깃 프레임워크: `net6.0` (SDK 스타일)
- **이 폴더 안의 디컴파일/덤프 자료:** `Decompiled/`, `Decompiled_Audio/`, `Decompiled_Full/`, `SignatureDumper/`, `scratch/`
- 보조 프로젝트(디컴파일본·덤퍼): `Decompiled_Audio\Il2CppGame.Audio.csproj`, `SignatureDumper\SignatureDumper.csproj`

## 3. 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(파일:줄).

- `README.md:13` — 새 곡 hwa custom 전용:** `hwa/hwa0.bms` ~ `hwa3.bms` (난이도별). 채보는 자체 BMS 에디터로 쓰고 노트 종류는 WAV 파일 이름으로 가립니다 — 지금은 하단(단노트·홀드) 뼈대, 스카이는 설계 중 ([06번 문서](docs/06-커스텀-채보-작성.md)).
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

## 4. 핵심 훅 시그니처와 주입 파이프라인

- **Melon 특성:**
  - `"lowiro", "infalsus"`
  - `typeof(InFalsusMods.InFalsusMod), "InFalsusMods", "1.0.0", "화영왕"`
- **Harmony 대상(소스에서 수집):**
  - `Manual: typeof(AudioInjector), nameof(Prefix_NGA))`
  - `Manual: typeof(AudioInjector), nameof(Prefix_QCA))`
  - `Manual: typeof(Constrained2D), nameof(Constrained2D._irA))`
  - `Manual: typeof(JacketInjector), nameof(Postfix_irA))`
  - `Manual: typeof(SongInfoContainer), nameof(SongInfoContainer._QCA))`
  - `Manual: typeof(_IF), nameof(_IF._NGA))`
  - `typeof(CharacterSelectLayer), nameof(CharacterSelectLayer._KI)`
  - `typeof(CharacterSelectLayer), nameof(CharacterSelectLayer._LI)`
  - `typeof(GameScene), nameof(GameScene._IK)`
  - `typeof(SongInfoContainer), nameof(SongInfoContainer._QCA)`
  - `typeof(SongSelectScene), nameof(SongSelectScene._co)`
  - `typeof(_Dg), nameof(_Dg._KiA)`

## 5. 시도했다가 실패한 것들 (Dead Ends)

코드 주석과 기존 문서에서 실패·크래시·금지 관련 문장을 그대로 옮겼다(파일:줄). 같은 방법을 다시 시도하기 전에 해당 위치를 읽을 것.

- `README.md:5` — 난독화(Obfuz)가 적용된 IL2CPP 런타임 환경에서 크래시 위험이 있는 파서 후킹 대신, **로드 완료된 런타임 자료구조를 직접 조작하는 무후킹 주입 경로를 개척**하여 커스텀 차트 및 전체 시스템 모딩을 실측 검증했습니다.
- `README.md:36` — 크래시 위험이 있는 `_qCA`(byref 구조체) 대신 안전한 `_QCA(float)`(재생바 진행도) 기반 무장 트리거.
- `docs\01-차트-포맷과-에셋.md:118` — `_Gab` 은 `ReadOnlySpan<byte>` 인자 때문에 후킹하면 크래시합니다
- `docs\01-차트-포맷과-에셋.md:245` — UI 슬롯 개수를 가정하지 말 것
- `docs\01-차트-포맷과-에셋.md:298` — `LoadImage` 는 인터롭 래퍼로 부르면 `MissingMethodException` 이 납니다 — [04번 문서](04-후킹-함정과-성능.md) 6장.
- `docs\01-차트-포맷과-에셋.md:347` — 실패한 방법 — `CameraFarPlane`
- `docs\01-차트-포맷과-에셋.md:386` — BitArray 를 안 늘려도 됨) 또는 90 이상(`_Ffb` 를 늘려야 함 — 튜토리얼 판정에 `_Ffb.Get(id)` 를 쓰면 범위 밖 예외).
- `docs\01-차트-포맷과-에셋.md:415` — AudioInjector 는 5610 대신 10344 만 가로채므로 원곡 음원은 그대로이고, 가로채기가 실패해도 hwa 에서 원곡 음원이 나올 뿐입니다.
- `In Falsus mods\AudioInjector.cs:59` — PatchAll 에 섞으면 이 패치가 실패할 때 뒤따르는 다른 패치까지 같이 빠진다 — 따로 건다.
- `In Falsus mods\CharacterUnlocker.cs:88` — UI 갱신 중 예외는 안전하게 무시
- `In Falsus mods\ChartInjector.cs:28` — 받으므로 이 문제가 없다. _VA 는 (반환 버퍼, 문자열, MethodInfo*) 뿐이다.
- `In Falsus mods\ChartInjector.cs:30` — 주의: 원본(_vaOriginal) 안에서 IL2CPP 예외가 나면 이 관리 코드 프레임을 C++ 예외가 지나가게 된다 — 존재하는 차트 이름만 넘길 것.
- `In Falsus mods\FmodProbe.cs:16` — 1.0.4b 래퍼에는 Channel.stop 이 스트리핑돼 없지만, Sound 를 해제하면 그 소리를 틀던 채널도 멈춘다.
- `In Falsus mods\JacketHook.cs:49` — ★ SongInfoContainer._qCA(ref SongInfo, ChartDifficultyFlag, _Jh) 는 절대 후킹하지 말 것.
- `In Falsus mods\JacketHook.cs:53` — 전에 Il2CppObjectPool.Get -> il2cpp_object_get_class 에서 AccessViolationException 이
- `In Falsus mods\JacketHook.cs:80` — 감지 중 예외는 무시하여 게임 플레이 영향 방지
- `In Falsus mods\JacketHook.cs:295` — 폴백: 후킹이 실패했거나 어떤 이유로 postfix 가 오지 않은 경우.
- `In Falsus mods\JacketHook.cs:457` — 3) 난이도 텍스트 — [0] 만 보면 안 된다.

## 6. 빌드 명령 및 배포 경로

- 솔루션: `In Falsus mods.slnx`
- `In Falsus mods\In Falsus mods.csproj`:
  ```powershell
  dotnet build "In Falsus mods\In Falsus mods.csproj" -c Release
  ```
  - 빌드 후 자동 복사: `H:\steam\steamapps\common\In Falsus\Mods`
  - 게임 경로 속성: `H:\steam\steamapps\common\In Falsus` (`-p:` 로 덮어쓸 수 있으면 다른 설치 경로로 빌드 가능)
- 배포 위치: `H:\steam\steamapps\common\In Falsus\Mods\`

## 7. 다음 작업자에게

- 작업 전 1절의 Build ID와 현재 설치본 `.acf`의 `buildid`를 비교한다. 다르면 훅 대상 시그니처부터 다시 확인한다.
- 인게임 동작을 확인하면 3·5절의 **미확인** 항목을 실제 내용으로 바꾼다.
