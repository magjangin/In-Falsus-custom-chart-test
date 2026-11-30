using System;
using System.Collections.Generic;
using HarmonyLib;
using MelonLoader;

[assembly: MelonInfo(typeof(InFalsusMods.InFalsusMod), "InFalsusMods", "0.1.0-alpha", "화영왕")]
[assembly: MelonGame("lowiro", "infalsus")]

namespace InFalsusMods
{
    /// <summary>
    /// In Falsus 모드 전체의 라이프사이클을 총괄하는 메인 MelonMod 클래스입니다.
    /// </summary>
    public class InFalsusMod : MelonMod
    {
        private const int PollIntervalFrames = 30;
        private const int DetectorIntervalFrames = 10;

        private int _frames;
        private readonly HashSet<string> _failedTicks = new();

        public override void OnInitializeMelon()
        {
            // 1. hwa 전용 디렉터리 초기화
            HwaPaths.Init(LoggerInstance);

            // 2. Harmony 패치 클래스별 격리 등록 (한 클래스 실패가 다른 패치를 막지 않게 함)
            ApplyIsolatedHarmonyPatches();

            // 3. 서브시스템 초기화 (개별 격리)
            SafeInit("JacketHook", () => JacketHook.Init(LoggerInstance));
            SafeInit("BgmHook", () => BgmHook.Init(LoggerInstance));
            SafeInit("AudioInjector", () => AudioInjector.Init(HarmonyInstance, LoggerInstance));
            SafeInit("JacketInjector", () => JacketInjector.Init(HarmonyInstance, LoggerInstance));
            SafeInit("VideoInjector", () => VideoInjector.Init(LoggerInstance));
            SafeInit("ChartInjector", () => ChartInjector.Init(LoggerInstance));
            SafeInit("ResultGuard", () => ResultGuard.Init(LoggerInstance));
            SafeInit("NewSongInjector", () => NewSongInjector.Init(LoggerInstance));   // 위 둘에 새 곡을 등록하므로 뒤에
        }

        private void ApplyIsolatedHarmonyPatches()
        {
            int ok = 0, fail = 0;
            foreach (var type in AccessTools.GetTypesFromAssembly(typeof(InFalsusMod).Assembly))
            {
                if (!Attribute.IsDefined(type, typeof(HarmonyPatch), inherit: false)) continue;

                try
                {
                    HarmonyInstance.CreateClassProcessor(type).Patch();
                    ok++;
                }
                catch (Exception ex)
                {
                    fail++;
                    LoggerInstance.Error($"[InFalsusMod] Harmony 패치 실패 ({type.FullName}): {ex}");
                }
            }
            LoggerInstance.Msg($"[InFalsusMod] Harmony 패치 격리 등록 완료 (성공 {ok}개, 실패 {fail}개)");
        }

        private void SafeInit(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"[InFalsusMod] {name}.Init 실패: {ex}");
            }
        }

        private void SafeTick(string name, Action action)
        {
            if (_failedTicks.Contains(name)) return;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _failedTicks.Add(name);
                LoggerInstance.Error($"[InFalsusMod] {name} 오류 — 이후 호출 중단: {ex}");
            }
        }

        public override void OnUpdate()
        {
            _frames++;

            // 매 프레임: 영상 시계를 게임 재생 위치에 맞춘다 (영상이 없으면 즉시 반환)
            SafeTick("VideoInjector.Update", VideoInjector.Update);

            // 10프레임 주기(약 6Hz): 상태 감지 및 인게임 차트/스토리/오디오/UI 틱
            if (_frames % DetectorIntervalFrames == 0)
            {
                SafeTick("SceneRefs.Refresh", () => SceneRefs.Refresh(LoggerInstance));
                SafeTick("NewSongInjector.Tick", () => NewSongInjector.Tick(LoggerInstance));   // 곡 데이터를 쓰는 다른 틱보다 먼저
                SafeTick("ChartInjector.Tick", () => ChartInjector.Tick(LoggerInstance));
                SafeTick("NoteListDumper.Tick", () => NoteListDumper.Tick(LoggerInstance));
                SafeTick("StorySkipUnlocker.Tick", () => StorySkipUnlocker.Tick(LoggerInstance));
                SafeTick("CharacterUnlocker.Tick", () => CharacterUnlocker.Tick(LoggerInstance));
                SafeTick("JacketHook.Tick", () => JacketHook.Tick(LoggerInstance));
                SafeTick("BgmHook.Tick", () => BgmHook.Tick(LoggerInstance));
                SafeTick("AudioInjector.Tick", () => AudioInjector.Tick(LoggerInstance));
                SafeTick("JacketInjector.Tick", () => JacketInjector.Tick(LoggerInstance));
                SafeTick("VideoInjector.Tick", () => VideoInjector.Tick(LoggerInstance));
                SafeTick("FmodProbe.Tick", () => FmodProbe.Tick(LoggerInstance));
            }

            // 30프레임 주기(약 2Hz): 무거운 폴링 (곡 목록 덤프)
            if (_frames % PollIntervalFrames == 0)
            {
                SafeTick("SongListDumper.Tick", () => SongListDumper.Tick(LoggerInstance));
                SafeTick("NewSongProbe.Tick", () => NewSongProbe.Tick(LoggerInstance));
            }
        }

        public override void OnApplicationQuit()
        {
            // 플레이 중 종료 시 영상 디코더가 Unity 종료를 붙잡지 않게 먼저 끊는다
            VideoInjector.Shutdown();
            NewSongInjector.Shutdown();   // 세이브에 새 곡 흔적(마지막 선택 곡)을 남기지 않는다
        }

        /// <summary>
        /// MelonLoader의 씬 로드 이벤트 진입점
        /// </summary>
        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            SceneRefs.OnSceneLoaded(buildIndex, sceneName, LoggerInstance);
        }

        /// <summary>
        /// MelonLoader의 씬 초기화 완료 이벤트 진입점
        /// </summary>
        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            SceneRefs.Refresh(LoggerInstance, forceRetry: true);
        }
    }
}
