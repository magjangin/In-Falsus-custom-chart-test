using System;
using MelonLoader;
using Il2Cpp;
using Il2CppFastText;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.SongSelect;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2Cppifapp.Game.UI.Common;

namespace InFalsusMods
{
    internal static partial class JacketHook
    {
        /// <summary>
        /// 곡 제목 슬롯(본체 + 그림자)이 전부 동일한 실제 문자열로 채워졌는지 확인한다.
        /// 프리팹 기본값은 슬롯마다 다른 더미('... long name here' / 'Song Name')라 이 조건에서 걸러진다.
        /// </summary>
        private static bool IsSongInfoPopulated(SongInfoContainer info)
        {
            try
            {
                var titles = info.songTitle;
                if (titles == null || titles.Length == 0) return false;

                string first = SafeGetText(titles[0]);
                if (string.IsNullOrEmpty(first)) return false;
                if (first.Equals("Song Name", StringComparison.OrdinalIgnoreCase)) return false;

                for (int i = 1; i < titles.Length; i++)
                {
                    if (!string.Equals(SafeGetText(titles[i]), first, StringComparison.Ordinal)) return false;
                }
                return true;
            }
            catch { return false; }
        }

        /// <summary>자켓 Addressable 이 도착해 머티리얼 텍스처가 기본값(white)에서 교체됐는지 확인한다.</summary>
        private static bool IsJacketReady(SongInfoContainer info)
        {
            try
            {
                var jackets = info.jacket;
                if (jackets == null || jackets.Length == 0) return true; // 자켓 슬롯이 없으면 대기 불필요

                for (int i = 0; i < jackets.Length; i++)
                {
                    var j = jackets[i];
                    if (j == null) continue;

                    var mat = j._H;
                    if (mat == null) return false;

                    var tex = mat.mainTexture;
                    if (tex == null) return false;
                    if (string.IsNullOrEmpty(tex.name) || tex.name.Equals("white", StringComparison.OrdinalIgnoreCase)) return false;
                }
                return true;
            }
            catch { return false; }
        }

        /// <summary>LogicalNotePlayer 에 차트가 실제로 적재됐는지 확인한다.</summary>
        private static bool IsChartReady()
        {
            try
            {
                var np = Il2Cppifapp.Game.LogicalNotePlayer._Qe;
                return np != null && !string.IsNullOrEmpty(np._Ve);
            }
            catch { return false; }
        }

        private static void LogSongInfoContainerDetails(
            SongInfoContainer infoContainer,
            MelonLogger.Instance logger,
            bool jacketReady,
            bool chartReady,
            bool timedOut)
        {
            logger.Msg("══════════════════════════════════════════════════════════════════════════");
            logger.Msg($"[JacketHook][플레이 씬] SongInfoContainer UI 및 커버/재생바 상태 " +
                       $"(트리거: {(_armedByHook ? "_QCA 재생바 후킹" : "UI 폴링")}, 대기 {_armedPolls}폴링)");

            if (timedOut)
            {
                logger.Warning($"  ! 로드 대기 타임아웃({AssetWaitTimeoutPolls}폴링): " +
                               $"자켓 {(jacketReady ? "OK" : "미완료")}, 차트 {(chartReady ? "OK" : "미완료")} — 아래 값은 미완성 상태일 수 있습니다.");
            }

            // 차트/엔진 실제 메타데이터 확인
            long chartSongId = -1;
            string chartId = null;
            try
            {
                var notePlayer = Il2Cppifapp.Game.LogicalNotePlayer._Qe;
                if (notePlayer != null)
                {
                    chartSongId = notePlayer._We;
                    chartId = StripChartExtension(notePlayer._Ve);
                    logger.Msg($"  ├ [현재 차트] 차트 파일: '{notePlayer._Ve}', 차트 BGM: '{notePlayer._we}', ID: {chartSongId}");
                }
            }
            catch { }

            // 곡 데이터(SongInfo / SongChartInfo) 조회
            LogSongDataEntry(infoContainer, chartSongId, chartId, logger);

            // 1) 곡 제목 (FastText)
            if (infoContainer.songTitle != null)
            {
                for (int i = 0; i < infoContainer.songTitle.Length; i++)
                {
                    var st = infoContainer.songTitle[i];
                    if (st != null)
                    {
                        string text = SafeGetText(st);
                        logger.Msg($"  ├ [곡 이름 UI] songTitle[{i}]: '{text}' (Obj: {st.name})");
                    }
                }
            }

            // 2) 아티스트 (FastText)
            if (infoContainer.songArtist != null)
            {
                for (int i = 0; i < infoContainer.songArtist.Length; i++)
                {
                    var sa = infoContainer.songArtist[i];
                    if (sa != null)
                    {
                        string text = SafeGetText(sa);
                        logger.Msg($"  ├ [아티스트 UI] songArtist[{i}]: '{text}' (Obj: {sa.name})");
                    }
                }
            }

            // 3) 난이도 텍스트 — [0] 만 보면 안 된다.
            //    songTitle 처럼 그림자/본체로 나뉘거나 레벨이 자리수별로 쪼개져 있을 수 있어서
            //    (Rating 11 인데 [0] 이 '1' 로 나온 사례) 슬롯을 전부 찍는다.
            LogTextSlots("난이도 이름", infoContainer.difficultyNameText, logger);
            LogTextSlots("난이도 레벨", infoContainer.difficultyLevelText, logger);

            // 4) 커버/자켓 (Constrained2D)
            if (infoContainer.jacket != null)
            {
                for (int i = 0; i < infoContainer.jacket.Length; i++)
                {
                    var j = infoContainer.jacket[i];
                    if (j != null)
                    {
                        var mat = j._H;
                        string matName = mat != null ? mat.name : "null";
                        string texName = mat != null && mat.mainTexture != null ? mat.mainTexture.name : "null";
                        logger.Msg($"  ├ [커버/자켓] jacket[{i}]: {j.name} (머티리얼: {matName}, 텍스처: {texName})");
                    }
                }
            }

            // 5) 재생바 (progressBar & progressIndicator)
            if (infoContainer.progressBar != null)
            {
                var pos = infoContainer.progressBar.transform.position;
                logger.Msg($"  ├ [재생바] progressBar: {infoContainer.progressBar.name} (활성: {infoContainer.progressBar.gameObject.activeInHierarchy}, Pos: {pos})");
            }
            if (infoContainer.progressIndicator != null)
            {
                logger.Msg($"  ├ [인디케이터] progressIndicator: {infoContainer.progressIndicator.name} (활성: {infoContainer.progressIndicator.gameObject.activeInHierarchy})");
            }
            if (infoContainer.progressBarStartPoint != null && infoContainer.progressBarEndPoint != null)
            {
                var startPos = infoContainer.progressBarStartPoint.transform.position;
                var endPos = infoContainer.progressBarEndPoint.transform.position;
                logger.Msg($"  └ [진행바 범위] {infoContainer.progressBarStartPoint.name}({startPos}) ➔ {infoContainer.progressBarEndPoint.name}({endPos})");
            }

            logger.Msg("══════════════════════════════════════════════════════════════════════════");
        }

        /// <summary>SongInfoContainer.dataAccess 로 현재 곡의 SongInfo/SongChartInfo 를 조회해 출력한다.</summary>
        private static void LogSongDataEntry(SongInfoContainer infoContainer, long songId, string chartId, MelonLogger.Instance logger)
        {
            // 조회 키는 차트 ID('alamode0')를 우선한다.
            // LogicalNotePlayer._We(곡 ID)는 이 시점에 -1 로 비어 있는 경우가 있어서(2026-09-10 실측)
            // 그걸 단독 조건으로 걸면 곡/차트 데이터 조회가 통째로 스킵된다.
            bool haveChartId = !string.IsNullOrEmpty(chartId);
            if (!haveChartId && songId <= 0) return;

            try
            {
                var allSongs = infoContainer.dataAccess?.SongData?.allSongInfo;
                if (allSongs == null) return;

                for (int i = 0; i < allSongs.Length; i++)
                {
                    var s = allSongs[i];
                    if (s == null) continue;

                    var charts = s.ChartInfos;

                    bool isMatch = false;
                    if (haveChartId)
                    {
                        for (int c = 0; charts != null && c < charts.Length && !isMatch; c++)
                        {
                            var ci = charts[c];
                            if (ci != null && string.Equals(ci.Id, chartId, StringComparison.OrdinalIgnoreCase)) isMatch = true;
                        }
                    }
                    else
                    {
                        isMatch = s.Id.Value == songId;
                    }

                    if (!isMatch) continue;

                    logger.Msg($"  ├ [곡 데이터] BaseName: '{s.BaseName}' (곡 Id: {s.Id.Value}), 캐릭터: {s.CharacterIdentifier}, " +
                               $"프리뷰: {s.PreviewStartSeconds:0.##}s ~ {s.PreviewEndSeconds:0.##}s");

                    if (charts == null) return;

                    for (int c = 0; c < charts.Length; c++)
                    {
                        var ci = charts[c];
                        if (ci == null) continue;

                        // 차트 ID 를 얻었으면 그 난이도만, 못 얻었으면 전 난이도를 출력한다.
                        if (haveChartId && !string.Equals(ci.Id, chartId, StringComparison.OrdinalIgnoreCase)) continue;

                        // Rating(int)과 LevelSectionIndicator(string)를 이어붙이면 'Lv.11' 이 Rating=11 인지
                        // Rating=1 + 표기 '1' 인지 구분이 안 된다. 반드시 분리해서 남길 것.
                        logger.Msg($"  ├ [차트 데이터] {ci.Difficulty} / Rating: {ci.Rating}, 표기접미: '{ci.LevelSectionIndicator}' " +
                                   $"(Id: '{ci.Id}', 채보: {ci.DisplayChartDesigner}, 자켓: {ci.DisplayJacketDesigner}, 해금: {ci.Available})");
                    }
                    return;
                }

                logger.Warning($"  ! 곡 데이터 조회 실패 — 차트 ID '{chartId}' / 곡 ID {songId} 에 맞는 SongInfo 가 없습니다");
            }
            catch (Exception ex)
            {
                logger.Warning($"  ! 곡 데이터 조회 예외: {ex.Message}");
            }
        }

        /// <summary>FastText 배열의 모든 슬롯을 인덱스와 함께 출력한다.</summary>
        private static void LogTextSlots(string label, Il2CppReferenceArray<FastText> slots, MelonLogger.Instance logger)
        {
            if (slots == null || slots.Length == 0) return;

            for (int i = 0; i < slots.Length; i++)
            {
                var ft = slots[i];
                if (ft == null) continue;

                logger.Msg($"  ├ [{label} UI] [{i}]: '{SafeGetText(ft)}' (Obj: {ft.name})");
            }
        }

        /// <summary>'alamode0.spc' 같은 차트 파일명에서 SongChartInfo.Id('alamode0')를 뽑아낸다.</summary>
        private static string StripChartExtension(string chartFileName)
        {
            if (string.IsNullOrEmpty(chartFileName)) return null;

            int dot = chartFileName.LastIndexOf('.');
            return dot > 0 ? chartFileName.Substring(0, dot) : chartFileName;
        }

        private static string SafeGetText(Constrained2D c2d)
        {
            try
            {
                if (c2d == null) return string.Empty;
                var ft = c2d.GetComponent<FastText>();
                if (ft != null) return SafeGetText(ft);
                return c2d.name ?? string.Empty;
            }
            catch
            {
                return c2d?.name ?? string.Empty;
            }
        }

        private static string SafeGetText(FastText ft)
        {
            try
            {
                if (ft == null) return string.Empty;
                return ft.GetText() ?? string.Empty;
            }
            catch
            {
                return ft?.name ?? string.Empty;
            }
        }

        private static string GetSongTitle(SongSelectScene scene, int songId)
        {
            try
            {
                var allSongs = scene.dataAccess?.SongData?.allSongInfo;
                if (allSongs != null)
                {
                    for (int i = 0; i < allSongs.Length; i++)
                    {
                        var s = allSongs[i];
                        if (s != null && s.Id.Value == songId)
                        {
                            return s.BaseName ?? $"Song_{songId}";
                        }
                    }
                }
            }
            catch { }

            return $"Song_{songId}";
        }
    }
}
