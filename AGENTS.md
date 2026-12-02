# In Falsus mods — AGENTS.md

In Falsus(lowiro, Unity `6000.3.9f1` x64 / IL2CPP + Obfuz, MelonLoader `0.7.3.0 (net6)`) 커스텀 차트 런타임 주입 및 모딩 프레임워크(`0.1.0-alpha`). Obfuz 파서 후킹 대신 로드된 런타임 구조와 차트 로더(`_s._VA` NativeHook)를 조작한다.

- **핵심 환경:** AppID `3971950` / 경로 `H:\steam\steamapps\common\In Falsus` / 코드 RVA 기준 Build **`25416896` (1.0.4b)** / 설치본 Build **`26151514`** (`Il2CppAssemblies` 재생성 대기, `AutoUpdateBehavior=0`, `.acf` 비읽기전용).

## 필수 불변 규칙 (Always-On Invariants)

1. **버전 불일치 중 DLL 빌드·릴리스 금지:** 오프셋/RVA(`ChartInjector.ExpectedVaRva = 0x537680`)는 Build `25416896` 기준이다. 작업 전 `.acf` `buildid`를 확인하고, `26151514`용 `Il2CppAssemblies` 재생성 및 `SignatureDumper` 재덤프·시그니처 검증 전까지 모드 DLL 빌드·릴리스·태그 생성을 하지 않는다.
2. **크래시 유발 시그니처 후킹 금지:** `_Gab`(`ReadOnlySpan<byte>`) 및 `SongInfoContainer._qCA(ref SongInfo, ...)`(`byref` 구조체, `AccessViolationException`)는 후킹하지 않는다. `_s._VA(string)` NativeHook, `_QCA(float)` 등 안전 시그니처를 쓰고 Harmony 패치는 클래스별 `try/catch`로 격리한다(`PatchAll` 혼합 금지).
3. **IL2CPP Interop / FMOD / 세이브 제약:** `LoadImage` 인터롭 직접 호출 금지(`MissingMethodException`), FMOD는 `Channel.stop` 스트리핑으로 `Sound` 해제로 정지한다. 새 곡 결과는 `GameResultsV4.TryUpdate` NativeHook으로 세이브를 막고 `AudioInjector`는 10344만 가로챈다.
4. **차트·에셋 주의:** 난이도 플래그(`Minimal=1/Evolved=2/Ultimate=4/Forbidden=8`)는 인덱스가 아니다. `_vaOriginal` C++ 예외 전파 방지를 위해 존재하는 차트 이름만 넘기고, 캐릭터 ID 90+ 및 UI 슬롯 개수 가정을 피한다.
5. **GitHub 릴리스 규칙 (2026-12-01):** 빌드된 `.dll` 파일 자체를 개별 에셋으로 첨부한다(zip 압축 금지).

## 빌드·테스트·배포 명령

```powershell
dotnet test InFalsusMods.Tests\InFalsusMods.Tests.csproj -c Release   # 순수 로직 테스트 (게임 비의존)
dotnet build SignatureDumper\SignatureDumper.csproj -c Release        # 시그니처 덤퍼 (net472;net8.0)
dotnet build "In Falsus mods\In Falsus mods.csproj" -c Release        # 모드 DLL (Il2CppAssemblies 필요)
```

- 솔루션: `In Falsus mods.slnx` / 배포 경로: `H:\steam\steamapps\common\In Falsus\Mods\` (`-p:GameDir=...` 덮어쓰기 가능).

## 문서 라우팅 테이블

| 작업 영역 | 문서 | 포함 내용 |
| --- | --- | --- |
| 버전·환경·빌드·릴리스 | [docs/handover/version-and-environment.md](docs/handover/version-and-environment.md) | Git 원격·커밋, Build ID, 프로젝트·디컴파일 경로, 체크리스트 |
| 훅 시그니처·설계 의도 | [docs/handover/hooks-and-rationale.md](docs/handover/hooks-and-rationale.md) | MelonInfo, Harmony/NativeHook 전체 대상, Rationale(`파일:줄`) |
| 실패 이력 (Dead Ends) | [docs/handover/dead-ends.md](docs/handover/dead-ends.md) | 크래시·예외·금지 방법론 18건 원문 및 위치 참조 |
| 프로젝트 개요 | [README.md](README.md) | 프로젝트 소개 및 `hwa` 커스텀 곡 파이프라인 개요 |
| 기술 문서 인덱스 | [docs/README.md](docs/README.md) | 기존 기술 문서(`01`~`06`) 전체 안내 |
| 차트 포맷·에셋 | [docs/01-차트-포맷과-에셋.md](docs/01-차트-포맷과-에셋.md) | `.spc` 델타+비트패킹, 난이도 플래그, 자켓/UI/음원 |
| 런타임 차트 주입 | [docs/02-런타임-차트-주입.md](docs/02-런타임-차트-주입.md) | `LogicalNotePlayer` 구조 및 `_VA` 주입 흐름 |
| 판정·오디오·세이브 | [docs/03-판정-오디오-세이브.md](docs/03-판정-오디오-세이브.md) | 판정, FMOD 오디오 교체, 세이브 차단 |
| 후킹 함정·성능 | [docs/04-후킹-함정과-성능.md](docs/04-후킹-함정과-성능.md) | IL2CPP 안전 시그니처, `LoadImage` 우회 |
| 캐릭터·스킬·아키텍처 | [docs/05-캐릭터-스킬-해금과-아키텍처.md](docs/05-캐릭터-스킬-해금과-아키텍처.md) | 캐릭터 해금(`_KI`/`_LI`), `_Ffb`, 전체 구조 |
| 커스텀 채보 작성 | [docs/06-커스텀-채보-작성.md](docs/06-커스텀-채보-작성.md) | `hwa0.bms`~`hwa3.bms` 규격 및 WAV 매핑 |
