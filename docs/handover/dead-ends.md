# 시도했다가 실패한 것들 (Dead Ends)

코드 주석과 기존 문서에서 실패·크래시·금지 관련 문장을 그대로 옮겼다(파일:줄). 같은 방법을 다시 시도하기 전에 해당 위치를 읽을 것.

- `README.md:5` — 난독화(Obfuz)가 적용된 IL2CPP 런타임 환경에서 크래시 위험이 있는 파서 후킹 대신, **로드 완료된 런타임 자료구조를 직접 조작하는 무후킹 주입 경로를 개척**하여 커스텀 차트 및 전체 시스템 모딩을 실측 검증했습니다.
- `README.md:36` — 크래시 위험이 있는 `_qCA`(byref 구조체) 대신 안전한 `_QCA(float)`(재생바 진행도) 기반 무장 트리거.
- `docs\01-차트-포맷과-에셋.md:118` — `_Gab` 은 `ReadOnlySpan<byte>` 인자 때문에 후킹하면 크래시합니다
- `docs\01-차트-포맷과-에셋.md:245` — UI 슬롯 개수를 가정하지 말 것
- `docs\01-차트-포맷과-에셋.md:298` — `LoadImage` 는 인터롭 래퍼로 부르면 `MissingMethodException` 이 납니다 — [04번 문서](../04-후킹-함정과-성능.md) 6장.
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
