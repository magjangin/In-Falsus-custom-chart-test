using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Il2Cpp;
using Il2CppFastText;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.SongSelect;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2Cppifapp.Game.UI.Common;

namespace InFalsusMods
{
    /// <summary>
    /// 곡 목록(SongSelectScene), 로딩씬(SongTransitionLayer), 플레이 씬(GameScene)의
    /// 커버/자켓, 곡 제목, 재생바(Progress Bar) 오브젝트 상태를 감지하고 로깅합니다.
    ///
    /// 플레이 씬 덤프는 프레임 카운트로 추측하지 않고 재생바 갱신(_QCA) 후킹으로 무장(arm)한 뒤,
    /// 비동기로 도착하는 자켓 텍스처와 차트 메타데이터가 준비될 때까지 기다렸다가 출력합니다.
    /// (곡 정보 주입 메서드 _qCA 는 byref 값 타입 인자 때문에 후킹하면 프로세스가 죽는다 — Init 주석 참고)
    /// </summary>
    internal static partial class JacketHook
    {
        /// <summary>
        /// 자켓/차트 로드를 기다리는 최대 폴링 횟수. 초과하면 미완료 상태임을 명시하고 덤프한다.
        /// Tick 은 NoteListDumper.DetectorIntervalFrames(10프레임)마다 불리므로 60폴링 ≈ 600프레임이다.
        /// </summary>
        private const int AssetWaitTimeoutPolls = 60;

        private static MelonLogger.Instance _logger;
        private static int _lastSelectedSongId = -1;
        private static ChartDifficultyFlag _lastDifficulty = ChartDifficultyFlag.None;
        private static bool _transitionActive = false;

        // 플레이 씬 덤프 상태
        private static bool _dumpArmed;
        private static bool _dumpDone;
        private static bool _armedByHook;
        private static int _armedPolls;
        private static SongInfoContainer _pendingContainer;

        public static void Init(MelonLogger.Instance logger)
        {
            _logger = logger;

            // ★ SongInfoContainer._qCA(ref SongInfo, ChartDifficultyFlag, _Jh) 는 절대 후킹하지 말 것.
            //
            // SongInfo 는 ValueType(구조체)이라 첫 인자가 byref 값 타입이다. Il2CppInterop 1.5.1 이
            // 만드는 il2cpp->managed 트램펄린이 이 인자 슬롯을 제대로 잡지 못해서, postfix 에 도달하기도
            // 전에 Il2CppObjectPool.Get -> il2cpp_object_get_class 에서 AccessViolationException 이
            // 터지고 프로세스가 즉사한다 (2026-09-10 실측 — 후킹 등록은 성공하고 곡 진입 순간 죽음).
            //
            // 대신 시그니처가 void(float) 라 안전한 _QCA(재생바) 후킹을 무장 트리거로 쓴다.
            // 그마저 안 오면 IsSongInfoPopulated UI 폴링 폴백으로 넘어간다.
            // 난이도는 _qCA 인자 대신 LogicalNotePlayer 가 물고 있는 차트 ID 로 역산한다.
            logger.Msg("[JacketHook] 커버/자켓 및 플레이 씬 UI 감지 모듈 초기화 완료 (_QCA 재생바 트리거)");
        }

        /// <summary>
        /// 매 프레임 호출되어 곡 선택 상태, 로딩씬 트랜지션, 플레이 씬 UI를 실시간으로 감지합니다.
        /// </summary>
        public static void Tick(MelonLogger.Instance logger)
        {
            try
            {
                // 1. 곡 목록 화면 (SongSelectScene) 감지
                DetectSongSelectScene(logger);

                // 2. 로딩 씬 / 트랜지션 레이어 (SongTransitionLayer) 감지
                DetectLoadingScene(logger);

                // 3. 플레이 씬 (GameScene) 및 SongInfoContainer 감지
                DetectGameScene(logger);
            }
            catch
            {
                // 감지 중 예외는 무시하여 게임 플레이 영향 방지
            }
        }

        private static void DetectSongSelectScene(MelonLogger.Instance logger)
        {
            var scene = SceneRefs.SongSelect;
            if (scene != null)
            {
                int songId = scene._sr.Value;
                var diff = scene._Sr;

                if (songId > 0 && (songId != _lastSelectedSongId || diff != _lastDifficulty))
                {
                    _lastSelectedSongId = songId;
                    _lastDifficulty = diff;

                    string title = GetSongTitle(scene, songId);
                    logger.Msg("══════════════════════════════════════════════════════════════════════════");
                    logger.Msg($"[JacketHook][곡 목록] 선택 곡: '{title}' (Id: {songId}, 난이도: {diff})");

                    // 1. LargeSongCard 자켓 정보
                    var card = scene.largeSongCard;
                    if (card != null)
                    {
                        var jackets = card.jackets;
                        if (jackets != null && jackets.Length > 0)
                        {
                            for (int i = 0; i < jackets.Length; i++)
                            {
                                var j = jackets[i];
                                if (j != null)
                                {
                                    var mat = j._H;
                                    string matName = mat != null ? mat.name : "null";
                                    string texName = mat != null && mat.mainTexture != null ? mat.mainTexture.name : "null";
                                    string texDim = mat != null && mat.mainTexture != null ? $" ({mat.mainTexture.width}x{mat.mainTexture.height})" : "";
                                    logger.Msg($"  ├ [선택 카드 자켓] jacket[{i}]: {j.name} (머티리얼: {matName}, 텍스처: {texName}{texDim})");
                                }
                            }
                        }

                        // 아티스트 표시
                        if (card.artistNames != null && card.artistNames.Length > 0)
                        {
                            for (int i = 0; i < card.artistNames.Length; i++)
                            {
                                var an = card.artistNames[i];
                                if (an != null)
                                {
                                    string artist = SafeGetText(an);
                                    if (!string.IsNullOrEmpty(artist))
                                    {
                                        logger.Msg($"  ├ [아티스트 UI] artistNames[{i}]: '{artist}'");
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    // 2. Backing Jacket (배경 큰 자켓)
                    if (scene.backingJacket != null)
                    {
                        var mat = scene.backingJacketMaterial ?? scene.backingJacket._H;
                        string matName = mat != null ? mat.name : "null";
                        string texName = mat != null && mat.mainTexture != null ? mat.mainTexture.name : "null";
                        string texDim = mat != null && mat.mainTexture != null ? $" ({mat.mainTexture.width}x{mat.mainTexture.height})" : "";
                        logger.Msg($"  ├ [배경 큰 자켓] backingJacket: {scene.backingJacket.name} (머티리얼: {matName}, 텍스처: {texName}{texDim})");
                    }

                    // 3. 곡 메타데이터 (SongInfo / ChartInfo) 상세 정보 출력
                    DumpSongSelectMetadata(scene, songId, diff, logger);

                    logger.Msg("══════════════════════════════════════════════════════════════════════════");
                }
            }
            else
            {
                _lastSelectedSongId = -1;
                _lastDifficulty = ChartDifficultyFlag.None;
            }
        }

        private static void DumpSongSelectMetadata(SongSelectScene scene, int songId, ChartDifficultyFlag diff, MelonLogger.Instance logger)
        {
            try
            {
                var allSongs = scene.dataAccess?.SongData?.allSongInfo;
                if (allSongs == null) return;

                for (int i = 0; i < allSongs.Length; i++)
                {
                    var s = allSongs[i];
                    if (s == null || s.Id.Value != songId) continue;

                    logger.Msg($"  ├ [곡 메타데이터] BaseName: '{s.BaseName}', 캐릭터: {s.CharacterIdentifier}");
                    if (s.PreviewStartSeconds > 0f || s.PreviewEndSeconds > 0f)
                    {
                        logger.Msg($"  ├ [프리뷰 구간] {s.PreviewStartSeconds:0.##}s ~ {s.PreviewEndSeconds:0.##}s");
                    }

                    var charts = s.ChartInfos;
                    if (charts != null)
                    {
                        for (int c = 0; c < charts.Length; c++)
                        {
                            var ci = charts[c];
                            if (ci == null) continue;
                            if (diff != ChartDifficultyFlag.None && ci.Difficulty != diff) continue;

                            logger.Msg($"  └ [선택 난이도 차트] {ci.Difficulty} (Rating: {ci.Rating}) | 채보: '{ci.DisplayChartDesigner}', 자켓: '{ci.DisplayJacketDesigner}' (Id: {ci.Id})");
                            return;
                        }
                    }
                    return;
                }
            }
            catch { }
        }

        private static void DetectLoadingScene(MelonLogger.Instance logger)
        {
            // 게임 초기 부팅 화면이거나 허브일 때는 실제 곡 로딩 전환이 아니므로 무시
            if (string.Equals(SceneRefs.CurrentSceneName, "CoreScene", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(SceneRefs.CurrentSceneName, "CharacterSelectScene", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(SceneRefs.CurrentSceneName, "HubScene", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(SceneRefs.CurrentSceneName, "Unknown", StringComparison.OrdinalIgnoreCase))
            {
                _transitionActive = false;
                return;
            }

            var trans = SceneRefs.Transition;
            if (trans != null && trans.gameObject.activeInHierarchy)
            {
                var mat = trans.jacketTargetMaterial ?? trans.jacket?._H;
                var tex = mat?.mainTexture;

                // 곡 정보가 주입되어 자켓 텍스처가 채워진 경우에만 실제 곡 전환 로딩으로 판정
                if (tex == null)
                {
                    return;
                }

                if (!_transitionActive)
                {
                    _transitionActive = true;
                    logger.Msg("──────────────────────────────────────────────────────────────────────────");
                    logger.Msg("[JacketHook][로딩씬] SongTransitionLayer 진입 (곡 시작 전환)");

                    if (trans.jacket != null)
                    {
                        string matName = mat != null ? mat.name : "null";
                        string texName = tex.name;
                        string texDim = $" ({tex.width}x{tex.height})";
                        logger.Msg($"  ├ jacket 컴포넌트: {trans.jacket.name} (머티리얼: {matName}, 텍스처: {texName}{texDim})");
                    }
                    if (trans.jacketTargetMaterial != null)
                    {
                        logger.Msg($"  ├ jacketTargetMaterial: {trans.jacketTargetMaterial.name}");
                    }
                    if (trans.backgroundJacket != null)
                    {
                        logger.Msg($"  └ backgroundJacket: {trans.backgroundJacket.name}");
                    }
                    logger.Msg("──────────────────────────────────────────────────────────────────────────");
                }
            }
            else
            {
                _transitionActive = false;
            }
        }

        /// <summary>
        /// 재생바 갱신(_QCA) 후킹에서 호출되는 무장(arm) 트리거.
        /// 플레이 씬이 실제로 돌기 시작한 시점이라 곡 정보 주입과 거의 동시이고,
        /// 시그니처가 void(float) 뿐이라 트램펄린이 안전하다.
        /// 자켓 텍스처(Addressable)와 차트는 아직 비동기 로드 중이므로 덤프는 예약만 해 둔다.
        /// </summary>
        public static void ArmFromProgress(SongInfoContainer container)
        {
            if (_dumpArmed || _dumpDone) return;

            try
            {
                _pendingContainer = container;
                _dumpArmed = true;
                _armedByHook = true;
                _armedPolls = 0;

                _logger?.Msg("[JacketHook][플레이 씬] 재생바 갱신 감지 (_QCA) — 곡 정보/자켓/차트 로드 대기 중…");
            }
            catch { }
        }

        private static void DetectGameScene(MelonLogger.Instance logger)
        {
            var gameScene = SceneRefs.GameScene;
            if (gameScene == null)
            {
                // 플레이 씬을 벗어나면 무조건 무장/진행도 로그 상태를 초기화한다
                ResetPendingDump();
                return;
            }

            // Unity 오브젝트는 파괴돼도 C# 참조가 null 이 아니라 ?? 가 통하지 않는다.
            // 반드시 == null (UnityEngine.Object 오버로드)로 판정해 파괴된 컨테이너를 걸러낸다.
            var infoContainer = _pendingContainer != null ? _pendingContainer : gameScene.songInfoContainer;
            if (infoContainer == null || !infoContainer.gameObject.activeInHierarchy) return;

            if (_dumpDone) return;

            // 폴백: 후킹이 실패했거나 어떤 이유로 postfix 가 오지 않은 경우.
            // 그림자/본체 텍스트가 모두 같은 값이 되어야 실제 주입 완료로 간주한다.
            if (!_dumpArmed && IsSongInfoPopulated(infoContainer))
            {
                _dumpArmed = true;
                _armedByHook = false;
                _armedPolls = 0;

                logger.Msg("[JacketHook][플레이 씬] 곡 정보 주입 감지 (UI 폴링 폴백) — 자켓/차트 로드 대기 중…");
            }

            if (!_dumpArmed) return;

            _armedPolls++;

            bool jacketReady = IsJacketReady(infoContainer);
            bool chartReady = IsChartReady();
            bool timedOut = _armedPolls > AssetWaitTimeoutPolls;

            if ((jacketReady && chartReady) || timedOut)
            {
                _dumpDone = true;
                LogSongInfoContainerDetails(infoContainer, logger, jacketReady, chartReady, timedOut);
            }
        }

        private static void ResetPendingDump()
        {
            _dumpArmed = false;
            _dumpDone = false;
            _armedByHook = false;
            _armedPolls = 0;
            _pendingContainer = null;
        }

        #region Harmony Patches

        /// <summary>
        /// [후킹] 플레이 씬에서 재생바 진행도가 갱신되는 시점 (0.0f ~ 1.0f)
        /// </summary>
        [HarmonyPatch(typeof(SongInfoContainer), nameof(SongInfoContainer._QCA))]
        private static class Patch_SongInfoContainer_Progress
        {
            [HarmonyPostfix]
            public static void Postfix(SongInfoContainer __instance)
            {
                try
                {
                    // _qCA 를 못 쓰므로 이 후킹이 플레이 씬 덤프의 무장 트리거를 겸한다.
                    ArmFromProgress(__instance);
                }
                catch { }
            }
        }

        #endregion
    }
}
