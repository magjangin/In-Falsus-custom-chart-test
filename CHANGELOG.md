# Changelog

모든 주요 변경 사항을 기록합니다. 이 프로젝트는 현재 **Pre-alpha WIP (`0.1.0-alpha`)** 단계입니다.

## [0.1.0-alpha] - 2026-11-30

### 상태 및 빌드 기준
- **코드 / RVA 기준선:** Steam Build `25416896` (In Falsus 1.0.4b)
- **설치본 상태:** Steam Build `26151514` 업데이트 이후 `MelonLoader\Il2CppAssemblies\` 미재생성 상태로, 모드 DLL(`InFalsusMods.dll`) 로컬 빌드는 보류 중입니다.
- **버전 표기 정리:** `InFalsusMod` (`MelonInfo`) 및 `AssemblyInfo.cs` 버전을 `0.1.0-alpha` / `0.1.0.0`으로 정렬.

### 수정 및 안정화 (Update Resilience & Bug Fixes)
- **Unity 파괴 오브젝트 판정:** `JacketInjector.Postfix_irA`에서 `__0 is null` 대신 Unity 오버로드 `__0 == null` 사용.
- **네이티브 훅 포인터 가드:** `ResultGuard.Init`에서 `*(IntPtr*)methodInfo` 역참조 전 `methodInfo == IntPtr.Zero` 검사 추가.
- **Harmony / 모듈 틱 격리:** `InFalsusMod`에서 일괄 `PatchAll` 대신 패치 클래스별 `try/catch` 격리 등록, `OnUpdate()` 내 각 `Tick`/`Update` 호출을 `SafeTick`으로 개별 격리하여 단일 모듈의 JIT/런타임 오류가 전체 모드를 중단시키지 않도록 개선.
- **`ChartText` 입력 검증:** `TempoMap.AddChange`에서 `beats <= 0` 거부(`MeterAtBeat` 무한 루프 방지), `sky`의 `StartW <= 0` 및 `w2 <= 0` 검증 추가.
- **`BmsChart` 파서 보완:**
  - `IsMusic`에서 `.wav` 파일명에 `bgm` / `song` 포함 시 BGM으로 인식하도록 확장.
  - 0ms 이하 홀드(`holdEnd <= holdStart`) 건너뛰기 및 경고 추가.
  - BGM 시작 이전(`ms < 0`) BPM 변경 이벤트를 `0ms`로 안전 클램프 및 경고.
  - 불안정 `List.Sort` 대신 `ChartText.StableSort` 적용.
- **`AudioInjector` 동기화 및 핸들 수명 관리:**
  - `Prefix_QCA` 재생바 분모를 `SyncEndTime`과 동일한 `Math.Max(_hwaLengthMs, ChartInjector.LastInjectedEndMs)`로 통일.
  - `_ourSounds` 추적을 최대 16개 FIFO 캡 및 `GameScene` 이탈 시 초기화해 FMOD 네이티브 핸들 재사용 오탐 감소.
  - `TargetAssetId` 기본값을 `-1`(비활성)로 변경하여 `NewSongInjector` 미등록/실패 시 원곡(`5610`)을 가로채지 않도록 방어.
- **`NoteListDumper` 라벨 수정:** `_CA._RD` (`"Left Outer"`) 추가 및 `_CA._sD`를 `"Right Outer"`로 수정.
- **`SignatureDumper` 수정:** 반복 `Dump()` 호출 시 `AppDomain.AssemblyResolve` 구독 해제(`finally`), 정적 프로퍼티에 `static` 수식어 출력, 어셈블리 간 파일명(대소문자 포함) 충돌 시 덮어쓰기 방지.

### 성능 최적화 (Performance)
- **`SceneRefs` 탐색 최적화:** `OnSceneLoaded`에서 `ResolveSceneName` 호출 전에 `Refresh(..., forceRetry: true)` 실행, 활성 `GameScene` 플레이 중에는 60프레임마다 `FindObjectOfType` 재탐색을 수행하지 않도록 변경.
- **무거운 디버그 덤퍼/프로브 기본 비활성화:** `NoteListDumper.Enabled`, `SongListDumper.Enabled`, `ChartInjector.DumpLoadedCharts`, `ChartInjector.DumpAllCharts`, `NewSongProbe.Enabled`, `FmodProbe.Enabled`, `VideoInjector.DebugCapture`, `JacketHook.DebugLogs`를 기본 `false`로 전환.
- **씬 이탈 정리:** `VideoInjector.OnPrepared`에서 `w <= 0 || h <= 0` 가드 및 `Shutdown()` 내 `_mat` 해제 추가, `JacketHook` / `BgmHook`의 `GameScene` 이탈 시 상태 무조건 초기화.

### 테스트 및 정리 (Tests & Cleanup)
- **`InFalsusMods.Tests` 추가 (`net8.0` xUnit):** 게임 비의존 순수 로직(`ChartText.cs`, `BmsChart.cs`) 및 `SignatureDumper` 단위 테스트 구축.
- 미사용 `scratch/` 디렉터리, 죽은 헬퍼(`Len<T>`), 불필요한 `harmony` 파라미터 및 미사용 `using` 정리, `.gitignore` 보강.
