using System.Linq;
using Xunit;

namespace InFalsusMods.Tests
{
    public class BmsChartTests
    {
        [Theory]
        [InlineData("bgm.wav")]
        [InlineData("SONG_Main.WAV")]
        [InlineData("music.wav")]
        [InlineData("audio/01_bgm.wav")]
        public void Parse_WavBgmOrSongFile_IsDetectedAsBgmOffset(string wavFileName)
        {
            // BPM 120 -> 1 measure (4/4) = 2.0s = 2000ms
            var lines = new[]
            {
                "#BPM 120",
                $"#WAV01 {wavFileName}",
                "#WAV02 kick.wav",
                "#00101:01",
                "#00211:02"
            };

            var result = BmsChart.Parse(lines, "test.bms");

            Assert.Equal(2000.0, result.BgmOffsetMs, 6);
            Assert.Single(result.Chart.Notes);
            Assert.Equal(2000, result.Chart.Notes[0].Start);
            Assert.DoesNotContain(result.Warnings, w => w.Contains("01 채널에 음원"));
        }

        [Theory]
        [InlineData("kick.wav")]
        [InlineData("bgm/snare.wav")]
        public void Parse_NonBgmWavInChannel01_IsNotDetectedAsBgm(string wavFileName)
        {
            var lines = new[]
            {
                "#BPM 120",
                $"#WAV01 {wavFileName}",
                "#00101:01"
            };

            var result = BmsChart.Parse(lines, "test.bms");

            Assert.Equal(0.0, result.BgmOffsetMs, 6);
            Assert.Contains(result.Warnings, w => w.Contains("01 채널에 음원"));
        }

        [Fact]
        public void Parse_ZeroLengthHold_IsSkippedWithWarning()
        {
            // At huge BPM, two subdivisions within the same ms round to identical ms (0ms hold).
            var lines = new[]
            {
                "#BPM 6000000",
                "#WAV01 bgm.ogg",
                "#WAV02 hold_start.wav",
                "#WAV03 hold_end.wav",
                "#00001:01",
                "#00111:0203"
            };

            var result = BmsChart.Parse(lines, "test.bms");

            Assert.Equal(0, result.Holds);
            Assert.Empty(result.Chart.Notes);
            Assert.Contains(result.Warnings, w => w.Contains("길이 0ms 이하 홀드"));
        }

        [Fact]
        public void Parse_PreBgmBpmChangeEvent_IsClampedToZeroWithWarning()
        {
            var lines = new[]
            {
                "#BPM 120",
                "#BPM01 150",
                "#WAV01 bgm.ogg",
                "#00008:01",
                "#00101:01",
                "#00211:01"
            };

            var result = BmsChart.Parse(lines, "test.bms");

            Assert.Single(result.Chart.Events);
            Assert.Equal(0, result.Chart.Events[0].UD_);
            Assert.Contains(result.Warnings, w => w.Contains("음원 시작(BGM)보다 앞선 BPM 변경 이벤트"));
        }

        [Fact]
        public void Parse_SimultaneousNotesAcrossLanes_PreserveSortedLaneOrderStably()
        {
            // byLane iterates lanes 0,1,2,3,4 in ascending order.
            // With stable sort on Start, equal-timestamp notes must stay in lane 0..4 order.
            var lines = new[]
            {
                "#BPM 120",
                "#WAV01 bgm.ogg",
                "#WAV02 tap.wav",
                "#00001:01",
                "#00114:02",
                "#00113:02",
                "#00112:02",
                "#00111:02",
                "#00116:02"
            };

            var result = BmsChart.Parse(lines, "test.bms");

            Assert.Equal(5, result.Chart.Notes.Count);
            Assert.Equal(new[] { 0, 1, 2, 3, 4 }, result.Chart.Notes.Select(n => n.HE).ToArray());
        }
    }
}
