# 버전, 런타임 환경 및 빌드·배포 안내

> 기준일: 2026-11-15 작성 / 2026-12-09 Build `26151514` 포팅 및 실기 기동 검증 반영 (`0.1.0-alpha` Pre-alpha WIP).
> **"실측"** 표시는 디스크(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)에서 직접 읽은 값이며, **"미확인"**은 다음 세션 인게임 검증 대상이다.

## 1. 프로젝트 메타데이터 & Git 원격

- **개요:** In Falsus(Il2Cpp, lowiro) 커스텀 차트 런타임 주입 + 모딩 프레임워크. 난독화(Obfuz)된 Il2Cpp에서 파서 후킹 대신 로드 완료된 런타임 자료구조 및 차트 로더(`_s._VA` NativeHook)를 조작하는 경로를 사용.
- **git 원격:**
  - `origin`: `https://github.com/magjangin/In-Falsus-custom-chart-test.git`
  - `local`: `H:\local-repos\In Falsus mods.git`
- **최근 커밋 (기준 시점):**
  - `17f6708 docs: 프로젝트 인수인계 문서(AGENTS.md, CLAUDE.md) 추가`
  - `a65eea8 Add GitHub Sponsors funding configuration`
  - `a91df31 docs: Record the chart loader hook, note fields and BMS next steps`
  - `1583ec7 feat: Add a BMS chart parser skeleton for hwa charts`
  - `7b86bc6 feat: Keep new song results out of the save`

## 2. 게임 버전 및 고정 여부

| 게임 | 설치 경로 | AppID | 코드/RVA 기준 Build ID | 현재 설치본 Steam Build ID (실측) | AutoUpdateBehavior | .acf 읽기 전용 |
| --- | --- | --- | --- | --- | --- | --- |
| In Falsus | `H:\steam\steamapps\common\In Falsus` | 3971950 | **26151514** | **26151514** (`Il2CppAssemblies` 144개 생성·실기 기동 검증 완료) | 0 | 아니오 |

- **버전 동기화 상태 (2026-12-09):** Build `26151514`용 `MelonLoader\Il2CppAssemblies\`(144개) 재생성 및 `SignatureDumper` 재덤프(1,859개 타입) 완료. `GameScene._IK` → `GameScene._bl`, `_s._VA` RVA `0x537680` → `0x535EF0` 갱신 후 Release 빌드·단위 테스트(23/23)·실기 기동(Harmony 6/6, NativeHook 2/2, `NewSongInjector` 7단계 정상, 오류 0) 검증 완료.
- **고정 여부:** 고정 안 됨 — `AutoUpdateBehavior`가 `0`(항상 자동 업데이트)이고 `.acf`가 읽기 전용이 아니면 스팀이 게임을 업데이트할 수 있다. 업데이트되면 Build ID를 먼저 비교하고, `Il2CppAssemblies` 재생성 후 `SignatureDumper`로 재덤프할 것.
- **DepotDownloader 다운그레이드:** 이 폴더에서 다운그레이드 기록은 찾지 못했다(**미확인**). 버전을 고정하려면 DepotDownloader로 기준 Build ID의 매니페스트를 받아 두고, `.acf`를 읽기 전용으로 바꿔 업데이트를 막는다.

## 3. 런타임 백엔드 및 디컴파일/프로젝트 구성

- **게임 런타임:** Unity / **Il2Cpp** / Unity `6000.3.9f1` / x64 (실측)
  - 설치된 MelonLoader: `0.7.3.0 (net6)` (실측)
  - 현재 `Mods/` 내용: `InFalsusMods.dll`
- **솔루션:** `In Falsus mods.slnx`
  - 모드 프로젝트 `In Falsus mods\In Falsus mods.csproj`: `net6.0` (SDK 스타일)
  - 순수 로직 테스트 프로젝트 `InFalsusMods.Tests\InFalsusMods.Tests.csproj`: `net8.0` xUnit (`ChartText.cs`, `BmsChart.cs`, `SignatureDumper` 검증)
  - 보조 프로젝트: `Decompiled_Audio\Il2CppGame.Audio.csproj`, `SignatureDumper\SignatureDumper.csproj` (`net472;net8.0`)
- **디컴파일/덤프 자료 폴더:** `Decompiled/`, `Decompiled_Audio/`, `Decompiled_Full/`, `SignatureDumper/`

## 4. 빌드·테스트 명령 및 배포·릴리스 규칙

- **순수 로직 테스트 (게임 비의존, `ChartText`·`BmsChart`·`SignatureDumper`):**
  ```powershell
  dotnet test InFalsusMods.Tests\InFalsusMods.Tests.csproj -c Release
  ```
- **시그니처 덤퍼 빌드:**
  ```powershell
  dotnet build SignatureDumper\SignatureDumper.csproj -c Release
  ```
- **모드 DLL 빌드 (`MelonLoader\Il2CppAssemblies\` 필요 — Build `26151514` 재생성 후 실행):**
  ```powershell
  dotnet build "In Falsus mods\In Falsus mods.csproj" -c Release
  ```
  - 빌드 후 자동 복사: `H:\steam\steamapps\common\In Falsus\Mods`
  - 게임 경로 속성: `H:\steam\steamapps\common\In Falsus` (`-p:GameDir=...`로 덮어쓰기 가능)
- **배포 위치:** `H:\steam\steamapps\common\In Falsus\Mods\`
- **GitHub 릴리스 배포 규칙 (2026-12-01 사용자 지시):**
  - GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올린다. zip으로 묶어 올리지 않는다.
  - 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부한다.

## 5. 다음 작업자 체크리스트

- 작업 전 Build ID(`25416896` 기준)와 현재 설치본 `.acf`의 `buildid`를 비교한다. 다르면 훅 대상 시그니처부터 다시 확인한다.
- 인게임 동작을 확인하면 `hooks-and-rationale.md` 및 `dead-ends.md`의 **미확인** 항목을 실제 내용으로 바꾼다.
