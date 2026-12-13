using System;
using System.Collections.Generic;

namespace InFalsusMods
{
    internal static partial class ChartText
    {
        // ─────────────────────────────────────────────────────────────── 위치·템포

        private struct Pos
        {
            public bool IsMs;
            public double Ms;
            public int Measure;
            public double Beat;

            public static Pos Parse(string s)
            {
                if (s.StartsWith("@", StringComparison.Ordinal)) return new Pos { IsMs = true, Ms = D(s.Substring(1)) };
                int colon = s.IndexOf(':');
                if (colon <= 0) throw new FormatException($"위치는 '마디:박' 또는 '@ms': '{s}'");
                var p = new Pos { Measure = I(s.Substring(0, colon)), Beat = Num(s.Substring(colon + 1)) };
                if (p.Measure < 1) throw new FormatException($"마디는 1부터: '{s}'");
                if (p.Beat < 1) throw new FormatException($"박은 1부터: '{s}'");
                return p;
            }
        }

        private static bool IsPosition(string s) => s.StartsWith("@", StringComparison.Ordinal) || s.IndexOf(':') > 0;

        private sealed class TempoChange
        {
            public Pos At;
            public double Bpm;
            public float? Beats;
            public double AbsBeat;
        }

        /// <summary>
        /// 마디:박 → 절대 박 → ms. 박자(한 마디 박 수)는 마디 첫 박에서만 바뀌고, BPM 은 아무 박에서나 바뀐다.
        /// ms(b) = offset + Σ 구간 길이(박) × 60000 / BPM.
        /// </summary>
        private sealed class TempoMap
        {
            public double Offset;
            public bool HasInitial;
            private double _bpm0;
            private float _beats0 = 4;
            private readonly List<TempoChange> _changes = new();
            private readonly List<(int measure, float beats)> _meters = new();
            private readonly List<(double beat, double bpm)> _points = new();

            public IReadOnlyList<TempoChange> Changes => _changes;

            public void SetInitial(double bpm, float beats)
            {
                if (bpm <= 0) throw new FormatException("BPM 은 0보다 커야 함");
                if (beats <= 0) throw new FormatException("박자는 0보다 커야 함");
                _bpm0 = bpm;
                _beats0 = beats;
                HasInitial = true;
            }

            public void AddChange(Pos at, double bpm, float? beats)
            {
                if (bpm <= 0) throw new FormatException("BPM 은 0보다 커야 함");
                if (at.IsMs) throw new FormatException("BPM 변경 위치는 '마디:박' 으로 (@ms 불가)");
                if (beats.HasValue)
                {
                    if (beats.Value <= 0) throw new FormatException("박자는 0보다 커야 함");
                    if (at.Beat != 1) throw new FormatException("박자 변경은 마디 첫 박(마디:1)에서만");
                }
                _changes.Add(new TempoChange { At = at, Bpm = bpm, Beats = beats });
            }

            public void Resolve()
            {
                if (!HasInitial) throw new FormatException("처음 BPM ('bpm <값>') 이 없음");

                // 박자 변경은 마디 번호로 정해지므로 먼저
                foreach (var c in _changes)
                {
                    if (c.Beats.HasValue) _meters.Add((c.At.Measure, c.Beats.Value));
                }
                _meters.Sort((a, b) => a.measure.CompareTo(b.measure));

                // BPM 변경 위치를 절대 박으로
                _points.Add((0, _bpm0));
                foreach (var c in _changes)
                {
                    c.AbsBeat = AbsBeatOf(c.At.Measure, c.At.Beat);
                    _points.Add((c.AbsBeat, c.Bpm));
                }
                _points.Sort((a, b) => a.beat.CompareTo(b.beat));
            }

            public float MeterAt(int measure)
            {
                float m = _beats0;
                foreach (var (mm, beats) in _meters) if (mm <= measure) m = beats;
                return m;
            }

            public float MeterAtBeat(double absBeat)
            {
                int measure = 1;
                double b = 0;
                while (true)
                {
                    float m = MeterAt(measure);
                    if (m <= 0) throw new FormatException($"마디 {measure} 의 박자가 0 이하임: {m}");
                    if (b + m > absBeat + 1e-9) return m;
                    b += m;
                    measure++;
                }
            }

            private double AbsBeatOf(int measure, double beat)
            {
                double b = 0;
                for (int m = 1; m < measure; m++) b += MeterAt(m);
                float meter = MeterAt(measure);
                if (beat > meter + 1 - 1e-9) throw new FormatException($"{measure}마디는 {meter}박인데 {beat}박을 가리킴");
                return b + (beat - 1);
            }

            public double AbsBeat(Pos p) => p.IsMs ? BeatAtMs(p.Ms) : AbsBeatOf(p.Measure, p.Beat);

            public double MsAt(double absBeat)
            {
                double ms = Offset, beat = 0, bpm = _bpm0;
                if (absBeat < 0) return Offset + absBeat * 60000.0 / _bpm0;
                foreach (var (pb, pbpm) in _points)
                {
                    if (pb <= beat) { bpm = pbpm; continue; }
                    if (pb >= absBeat) break;
                    ms += (pb - beat) * 60000.0 / bpm;
                    beat = pb;
                    bpm = pbpm;
                }
                return ms + (absBeat - beat) * 60000.0 / bpm;
            }

            public double BeatAtMs(double ms)
            {
                if (ms < Offset) return (ms - Offset) * _bpm0 / 60000.0;
                double t = Offset, beat = 0, bpm = _bpm0;
                foreach (var (pb, pbpm) in _points)
                {
                    if (pb <= beat) { bpm = pbpm; continue; }
                    double segEnd = t + (pb - beat) * 60000.0 / bpm;
                    if (segEnd >= ms) break;
                    t = segEnd;
                    beat = pb;
                    bpm = pbpm;
                }
                return beat + (ms - t) * bpm / 60000.0;
            }
        }

        private static int Ms(TempoMap tempo, double absBeat) => (int)Math.Round(tempo.MsAt(absBeat), MidpointRounding.AwayFromZero);
    }
}
