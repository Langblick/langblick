// Eine Sonne, die blendet: Helligkeit und Lichthof werden Punkt fuer Punkt berechnet, am Horizont wird sie rot und klar umrissen
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

static class Gestirn
{
    static readonly Dictionary<int, Bitmap> hof = new Dictionary<int, Bitmap>(); static Bitmap strahl; static readonly object sperre = new object();
    static double Mix(double a, double b, double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return a + (b - a) * t; }
    static Bitmap Punkte(int z, Func<double, double, double[]> f)
    {
        var d = new byte[z * z * 4]; for (int y = 0; y < z; y++) for (int x = 0; x < z; x++) { var c = f(x + 0.5 - z / 2.0, y + 0.5 - z / 2.0); double a = Math.Max(0, Math.Min(1, c[3])); int o = (y * z + x) * 4; for (int k = 0; k < 3; k++) d[o + k] = (byte)(Math.Max(0, Math.Min(255, c[2 - k])) * a); d[o + 3] = (byte)(a * 255); }
        var b = new Bitmap(z, z, PixelFormat.Format32bppPArgb); var l = b.LockBits(new Rectangle(0, 0, z, z), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < z; y++) Marshal.Copy(d, y * z * 4, new IntPtr(l.Scan0.ToInt64() + (long)y * l.Stride), z * 4); b.UnlockBits(l); return b;
    }
    // hoch: 0 = am Horizont, 1 = hoch am Himmel. Die Scheibe hat 50 Punkte Radius, das Bild 760 Kantenlaenge
    static Bitmap Hof(int s)
    {
        double k = s / 10.0; return Punkte(760, delegate(double x, double y)
        {
            double r = Math.Sqrt(x * x + y * y), R = Mix(56, 44, k), ab = Math.Max(0, r - R), rand = Math.Max(0, 1 - r / 380); double scheibe = Math.Max(0, Math.Min(1, (R + Mix(1.2, 5, k) - r) / Mix(2.4, 12, k))); scheibe = scheibe * scheibe * (3 - 2 * scheibe);
            double schein = (Mix(0.50, 0.80, k) * Math.Exp(-ab / Mix(26, 17, k)) + Mix(0.34, 0.30, k) * Math.Exp(-ab / 62) + 0.17 * Math.Exp(-ab / 150)) * Math.Min(1, rand * 2.2); double nah = Math.Exp(-ab / 34);
            // Scheibe innen, naher Schein, weiter Schein
            double mitte = 1 - 0.35 * Math.Pow(Math.Min(1, r / R), 3); double[] i = { 255, Mix(Mix(120, 196, mitte), 254, k), Mix(Mix(40, 110, mitte), 244, k) }, n = { 255, Mix(142, 246, k), Mix(56, 206, k) }, w = { Mix(255, 255, k), Mix(110, 226, k), Mix(60, 166, k) }; var c = new double[4]; for (int q = 0; q < 3; q++) c[q] = Mix(Mix(w[q], n[q], nah), i[q], scheibe); c[3] = Math.Max(scheibe, schein) + (((int)x * 73 ^ (int)y * 151) & 7) / 1800.0 * (schein > 0.004 ? 1 : 0); return c;
        });
    }
    // Sehr feine, unregelmaessige Lichtstrahlen, wie sie eine Kamera sieht
    static Bitmap Strahlen()
    {
        var z = new Random(5); var ls = new List<double[]>(); for (int i = 0; i < 46; i++) ls.Add(new[] { z.NextDouble() * Math.PI * 2, 0.008 + z.NextDouble() * 0.03, 0.25 + z.NextDouble() * 0.75, 45 + z.NextDouble() * 105 });
        return Punkte(560, delegate(double x, double y) { double r = Math.Sqrt(x * x + y * y), a = Math.Atan2(y, x), s = 0; foreach (var l in ls) { double d = Math.Abs(a - l[0]) % (2 * Math.PI); if (d > Math.PI) d = 2 * Math.PI - d; if (d < l[1] * 4) s += l[2] * Math.Exp(-d * d / (l[1] * l[1])) * Math.Exp(-Math.Max(0, r - 40) / l[3]); } return new[] { 255, 250, 226, Math.Min(0.34, s * 0.26) * Math.Max(0, Math.Min(1, (278 - r) / 90)) }; });
    }
    public static void Sonne(Graphics g, float x, float y, float r, double hoch, double t)
    {
        int s = (int)Math.Round(Math.Max(0, Math.Min(1, hoch)) * 10); Bitmap b; lock (sperre) { if (!hof.TryGetValue(s, out b)) hof[s] = b = Hof(s); if (strahl == null) strahl = Strahlen(); }
        float z = r / 50 * (1 + 0.012f * (float)Math.Sin(t * 0.7)); var st = g.Save(); g.TranslateTransform(x, y);
        lock (b) g.DrawImage(b, new RectangleF(-380 * z, -380 * z, 760 * z, 760 * z), new RectangleF(0, 0, 760, 760), GraphicsUnit.Pixel); if (s > 3) { g.RotateTransform((float)(t * 0.5 % 360)); lock (strahl) g.DrawImage(strahl, new RectangleF(-280 * z, -280 * z, 560 * z, 560 * z), new RectangleF(0, 0, 560, 560), GraphicsUnit.Pixel); } g.Restore(st);
    }
    // Weicher Lichtschein fuer Laternen, Lampen und den Mond
    public static void Schein(Graphics g, Color c, float x, float y, float r, int a) { if (r < 1) return; using (var p = new GraphicsPath()) { p.AddEllipse(x - r, y - r, 2 * r, 2 * r); using (var q = new PathGradientBrush(p)) { q.CenterPoint = new PointF(x, y); var bl = new ColorBlend(4); bl.Colors = new[] { Color.FromArgb(0, c), Color.FromArgb(a / 6, c), Color.FromArgb(a / 2, c), Color.FromArgb(a, c) }; bl.Positions = new[] { 0f, 0.4f, 0.75f, 1f }; q.InterpolationColors = bl; g.FillPath(q, p); } } }
    // Kleine Sonne fuer die Vorhersage: leuchtende Kugel statt Strichen
    public static void Klein(Graphics g, float x, float y, float r)
    {
        Schein(g, Color.FromArgb(255, 190, 70), x, y, r * 2.1f, 150); using (var p = new GraphicsPath()) { p.AddEllipse(x - r, y - r, 2 * r, 2 * r); using (var q = new PathGradientBrush(p)) { q.CenterPoint = new PointF(x - r * 0.25f, y - r * 0.3f); q.CenterColor = Color.FromArgb(255, 253, 232); q.SurroundColors = new[] { Color.FromArgb(255, 176, 44) }; var bl = new Blend(3); bl.Factors = new[] { 0f, 0.55f, 1f }; bl.Positions = new[] { 0f, 0.45f, 1f }; q.Blend = bl; g.FillPath(q, p); } }
    }
    // Wolke mit Licht von oben und Schatten unten, im Raster 100 x 100
    public static void Wolke(Graphics g, float o, bool dunkel)
    {
        Color hell = dunkel ? Color.FromArgb(188, 198, 216) : Color.FromArgb(250, 252, 255), tief = dunkel ? Color.FromArgb(104, 116, 142) : Color.FromArgb(158, 174, 204);
        using (var p = new GraphicsPath(FillMode.Winding)) { p.AddEllipse(6, 42 + o, 34, 34); p.AddEllipse(24, 22 + o, 46, 46); p.AddEllipse(52, 34 + o, 42, 42); p.AddEllipse(14, 50 + o, 40, 26); p.AddEllipse(32, 46 + o, 40, 30); p.AddEllipse(46, 50 + o, 40, 26); using (var q = new LinearGradientBrush(new RectangleF(0, 20 + o, 100, 58), hell, tief, 90f)) g.FillPath(q, p); var st = g.Save(); g.SetClip(p, CombineMode.Intersect); Schein(g, Color.White, 40, 32 + o, 26, dunkel ? 90 : 170); Schein(g, Color.White, 72, 42 + o, 20, dunkel ? 60 : 130); Schein(g, tief, 54, 74 + o, 26, 110); g.Restore(st); }
    }
}
