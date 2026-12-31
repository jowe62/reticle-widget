using System;

namespace ReticleWidget
{
    public enum Shape { Dot, Cross, CrossDot, Tee, Ring, RingDot, Diagonal, Chevron }

    public sealed class ReticleStyle
    {
        public Shape Shape = Shape.CrossDot;
        public int Color = 0x00FF66, Size = 8, Thickness = 2, Gap = 4, Outline = 1, Opacity = 100;
    }

    /// <summary>Ritar reticlen till premultiplicerad BGRA. Jämn sida, så mitten hamnar på skärmens mitt.</summary>
    public static class ReticleRenderer
    {
        const double Diagonal = 0.70710678;

        public static int Side(ReticleStyle s) => 2 * (s.Size + s.Gap + s.Thickness + s.Outline + 3);

        public static byte[] Render(ReticleStyle s)
        {
            int n = Side(s);
            // Udda bredd flyttas en halv pixel för skarpa kanter.
            double c = n / 2.0 + ((s.Shape == Shape.Dot ? s.Size : s.Thickness) % 2 == 1 ? 0.5 : 0);
            var px = new byte[n * n * 4];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int fill = 0, all = 0;
                    for (int i = 0; i < 16; i++)
                    {
                        double sx = x + (i % 4 + .5) / 4 - c, sy = y + (i / 4 + .5) / 4 - c;
                        if (Inside(s, sx, sy, 0)) fill++;
                        if (Inside(s, sx, sy, s.Outline)) all++;
                    }
                    double op = s.Opacity / 100.0, f = fill / 16.0 * op;
                    int p = (y * n + x) * 4;
                    px[p] = (byte)((s.Color & 255) * f + .5);
                    px[p + 1] = (byte)((s.Color >> 8 & 255) * f + .5);
                    px[p + 2] = (byte)((s.Color >> 16 & 255) * f + .5);
                    px[p + 3] = (byte)(all / 16.0 * op * 255 + .5);
                }
            return px;
        }

        static bool Box(double x, double y, double x0, double y0, double x1, double y1, double g) =>
            x >= x0 - g && x <= x1 + g && y >= y0 - g && y <= y1 + g;

        static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

        static double SegmentDistance(double x, double y, double a, double b)
        {
            double d = b - a, t = Math.Max(0, Math.Min(1, ((x - a) * d + (y - a) * d) / (2 * d * d)));
            return Hypot(x - a - t * d, y - a - t * d);
        }

        static bool Inside(ReticleStyle s, double x, double y, double g)
        {
            double h = s.Thickness / 2.0, a = s.Gap + h, b = a + s.Size, r = Hypot(x, y);
            bool dot = r <= h + 1 + g;
            bool sides = Box(x, y, a, -h, b, h, g) || Box(x, y, -b, -h, -a, h, g);
            bool down = Box(x, y, -h, a, h, b, g), up = Box(x, y, -h, -b, h, -a, g);
            bool ring = Math.Abs(r - s.Gap - s.Size) <= h + g;
            switch (s.Shape)
            {
                case Shape.Dot: return r <= s.Size / 2.0 + g;
                case Shape.Cross: return sides || up || down;
                case Shape.CrossDot: return sides || up || down || dot;
                case Shape.Tee: return sides || down;
                case Shape.Ring: return ring;
                case Shape.RingDot: return ring || dot;
                case Shape.Diagonal: return SegmentDistance(Math.Abs(x), Math.Abs(y), a * Diagonal, b * Diagonal) <= h + g;
                case Shape.Chevron: return SegmentDistance(Math.Abs(x), y, 0, s.Size * Diagonal + 1) <= h + g;
                default: throw new ArgumentOutOfRangeException(nameof(s.Shape));
            }
        }
    }
}
