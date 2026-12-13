using System;
using System.Collections.Generic;
using System.Globalization;

namespace InFalsusMods
{
    internal static partial class ChartText
    {
        // ─────────────────────────────────────────────────────────────── 도우미

        private static void Guard(string file, Line l, Action body)
        {
            try
            {
                body();
            }
            catch (Exception ex) when (ex is FormatException || ex is OverflowException || ex is ArgumentException)
            {
                string where = l != null ? $"{file}:{l.No}" : file;
                string what = l != null ? $" — '{l.Raw}'" : "";
                throw new FormatException($"{where}: {ex.Message}{what}", ex);
            }
        }

        private static void Need(string[] tok, int n)
        {
            if (tok.Length < n) throw new FormatException($"인자가 {n - 1}개 필요한데 {tok.Length - 1}개");
        }

        private static (string key, string value) KeyValue(string s)
        {
            int eq = s.IndexOf('=');
            if (eq <= 0) throw new FormatException($"'키=값' 이 아님: '{s}'");
            return (s.Substring(0, eq), s.Substring(eq + 1));
        }

        /// <summary>'2' → (2, 1), '1-3' → (1, 3). 0·5 는 바깥 레인이라 한 칸만.</summary>
        private static (int lane, int width) Lane(string s)
        {
            int dash = s.IndexOf('-');
            if (dash < 0)
            {
                int lane = I(s);
                if (lane < 0 || lane > 5) throw new FormatException($"레인은 0~5: '{s}'");
                return (lane, 1);
            }
            int a = I(s.Substring(0, dash)), b = I(s.Substring(dash + 1));
            if (a < 1 || b > 4 || a > b) throw new FormatException($"넓은 노트는 1~4 안에서 '시작-끝': '{s}'");
            return (a, b - a + 1);
        }

        /// <summary>'1.5' · '3/2' · '1+1/3' → 수. 박·길이용.</summary>
        private static double Num(string s)
        {
            double sum = 0;
            foreach (var part in s.Split('+'))
            {
                if (part.Length == 0) throw new FormatException($"수가 아님: '{s}'");
                int slash = part.IndexOf('/');
                if (slash < 0) sum += D(part);
                else
                {
                    double den = D(part.Substring(slash + 1));
                    if (den == 0) throw new FormatException($"분모 0: '{s}'");
                    sum += D(part.Substring(0, slash)) / den;
                }
            }
            return sum;
        }

        /// <summary>가로 좌표·폭: '6/12' 는 그대로, '0.5' 같은 소수는 가장 작은 분모(≤ 64)로 — 안 되면 /1000.</summary>
        private static Coord Frac(string s)
        {
            if (s.IndexOf('/') > 0) return C(s);
            double v = D(s);
            for (int den = 1; den <= 64; den++)
            {
                double num = v * den;
                if (Math.Abs(num - Math.Round(num)) < 1e-9) return new Coord((int)Math.Round(num), den);
            }
            return new Coord((int)Math.Round(v * 1000), 1000);
        }

        internal static void StableSort<T>(List<T> list, Comparison<T> cmp)
        {
            var indexed = new List<(T item, int i)>(list.Count);
            for (int i = 0; i < list.Count; i++) indexed.Add((list[i], i));
            indexed.Sort((a, b) => { int c = cmp(a.item, b.item); return c != 0 ? c : a.i.CompareTo(b.i); });
            for (int i = 0; i < list.Count; i++) list[i] = indexed[i].item;
        }

        private static int I(string s) => int.Parse(s, NumberStyles.Integer, Inv);
        private static long L(string s) => long.Parse(s, NumberStyles.Integer, Inv);
        private static float F(string s) => float.Parse(s, NumberStyles.Float, Inv);
        private static double D(string s) => double.Parse(s, NumberStyles.Float, Inv);

        private static Coord C(string s)
        {
            int slash = s.IndexOf('/');
            if (slash <= 0) throw new FormatException($"좌표는 '분자/분모': '{s}'");
            var c = new Coord(I(s.Substring(0, slash)), I(s.Substring(slash + 1)));
            if (c.Den == 0) throw new FormatException($"분모 0: '{s}'");
            return c;
        }

        private static void Hex(string s, byte[] dst)
        {
            if (s.Length != dst.Length * 2) throw new FormatException($"hex 는 {dst.Length * 2}자리여야 함: '{s}'");
            for (int i = 0; i < dst.Length; i++) dst[i] = byte.Parse(s.Substring(i * 2, 2), NumberStyles.HexNumber, Inv);
        }
    }
}
