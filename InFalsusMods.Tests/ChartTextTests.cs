using System;
using System.Collections.Generic;
using Xunit;

namespace InFalsusMods.Tests
{
    public class ChartTextTests
    {
        [Theory]
        [InlineData("0")]
        [InlineData("-4")]
        [InlineData("-0.5")]
        public void TempoChange_NonPositiveBeats_ThrowsFormatException(string beats)
        {
            var lines = new[]
            {
                "bpm 120 4",
                $"bpm 2:1 140 {beats}",
                "tap 2:1 1"
            };

            var ex = Assert.Throws<FormatException>(() => ChartText.Parse(lines, "test.txt"));
            Assert.Contains("박자는 0보다 커야 함", ex.Message);
        }

        [Fact]
        public void TempoChange_ValidMeter_ComputesMeterAtBeatWithoutLoop()
        {
            var lines = new[]
            {
                "bpm 120 4",
                "bpm 2:1 150 3",
                "tap 3:1 2"
            };

            var chart = ChartText.Parse(lines, "test.txt");

            Assert.Single(chart.Events);
            Assert.Equal(2000, chart.Events[0].UD_);
            Assert.Equal(150.0, chart.Events[0].PayloadDouble, 6);
            Assert.Equal(3f, chart.Events[0].PayloadFloat);
            // Measure 1 = 4 beats (2000ms), Measure 2 = 3 beats (1200ms at 150bpm) -> 3:1 = 3200ms
            Assert.Single(chart.Notes);
            Assert.Equal(3200, chart.Notes[0].Start);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1/4")]
        [InlineData("-0.25")]
        public void Sky_NonPositiveStartWidth_ThrowsFormatException(string width)
        {
            var lines = new[]
            {
                "bpm 120 4",
                $"sky 1:1 1 0.5 0.5 {width}"
            };

            var ex = Assert.Throws<FormatException>(() => ChartText.Parse(lines, "test.txt"));
            Assert.Contains("스카이 폭은 0보다 커야 함", ex.Message);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1/4")]
        [InlineData("-0.1")]
        public void Sky_NonPositiveEndWidth_ThrowsFormatException(string endWidth)
        {
            var lines = new[]
            {
                "bpm 120 4",
                $"sky 1:1 1 0.5 0.5 1/4 w2={endWidth}"
            };

            var ex = Assert.Throws<FormatException>(() => ChartText.Parse(lines, "test.txt"));
            Assert.Contains("스카이 끝 폭(w2)은 0보다 커야 함", ex.Message);
        }

        [Fact]
        public void Sky_PositiveWidths_SucceedsAndLinks()
        {
            var lines = new[]
            {
                "bpm 120 4",
                "sky 1:1 1 0.25 0.75 1/4 w2=1/2",
                "sky 1:2 1 0.75 0.25 1/2"
            };

            var chart = ChartText.Parse(lines, "test.txt");

            Assert.Equal(2, chart.Notes.Count);
            Assert.Equal(chart.Notes[0].Group, chart.Notes[1].Group);
            Assert.Equal(0.25, chart.Notes[0].StartW.Value, 6);
            Assert.Equal(0.5, chart.Notes[0].EndW.Value, 6);
        }

        [Fact]
        public void StableSort_PreservesRelativeOrderForEqualKeys()
        {
            var items = new List<(int key, string tag)>
            {
                (200, "b1"),
                (100, "a1"),
                (200, "b2"),
                (100, "a2"),
                (200, "b3"),
            };

            ChartText.StableSort(items, (x, y) => x.key.CompareTo(y.key));

            Assert.Equal(new[] { "a1", "a2", "b1", "b2", "b3" },
                items.ConvertAll(i => i.tag));
        }
    }
}
