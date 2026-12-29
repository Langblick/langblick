// Lebendes Wetter: der Himmel hinter der Wetteransicht. Sonnenstand und Mondphase werden aus Ort und Uhrzeit berechnet.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

static class Himmel
{
    static int W { get { return Lage.W; } } static int H { get { return Lage.H; } } static readonly Random rnd = new Random(); static DateTime last; static double clock;
    public static bool On { get { return Store.B("WetterLebt", true); } }
    public static readonly string[] Names = { Sp.T("Sonne", "Sun"), Sp.T("Leicht bew\u00f6lkt", "Partly cloudy"), Sp.T("Bedeckt", "Overcast"), Sp.T("Regen", "Rain"), Sp.T("Gewitter", "Thunderstorm"), Sp.T("Schnee", "Snow"), Sp.T("Nebel", "Fog"), Sp.T("Sonnenuntergang", "Sunset"), Sp.T("Sternenhimmel", "Starry sky") }; static readonly int[] tryCode = { 0, 2, 3, 63, 95, 75, 45, 1, 0 }; static readonly double[] tryHigh = { 35, 30, 25, 20, 15, 12, 10, 1.2, -30 };
    static volatile int trial = -1; static long trialEnd; public static void Try(int i) { trial = i; trialEnd = DateTime.Now.AddSeconds(20).Ticks; last = DateTime.MinValue; } public static bool Trying { get { return trial >= 0 && DateTime.Now.Ticks < trialEnd; } }

    // Hoehe der Sonne in Grad und Tageslauf (0 = Aufgang, 1 = Untergang), auf etwa ein Grad genau
    public static double Sun(DateTime utc, double lat, double lon, out double path)
    {
        double d = (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays, r = Math.PI / 180, g = (357.529 + 0.98560028 * d) * r, q = 280.459 + 0.98564736 * d, l = (q + 1.915 * Math.Sin(g) + 0.02 * Math.Sin(2 * g)) * r, e = 23.439 * r;
        double dec = Math.Asin(Math.Sin(e) * Math.Sin(l)), ra = Math.Atan2(Math.Cos(e) * Math.Sin(l), Math.Cos(l)) / r, ha = ((280.46061837 + 360.98564736629 * d + lon - ra) % 360 + 540) % 360 - 180; double c = -Math.Tan(lat * r) * Math.Tan(dec), half = c <= -1 ? 180 : c >= 1 ? 1 : Math.Acos(c) / r; path = 0.5 + ha / (2 * half);
        return Math.Asin(Math.Sin(lat * r) * Math.Sin(dec) + Math.Cos(lat * r) * Math.Cos(dec) * Math.Cos(ha * r)) / r;
    }
    // 0 = Neumond, 0.5 = Vollmond
    public static double Moon(DateTime utc) { double p = (utc - new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc)).TotalDays / 29.530588853; return p - Math.Floor(p); }
    static double Num(string s, double d) { double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : d; }
    static Color Mix(Color a, Color b, double t) { t = Math.Max(0, Math.Min(1, t)); return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    static readonly double[] at = { -18, -9, -2, 3, 10, 30 }; static readonly Color[] top = { C(3, 6, 18), C(10, 16, 48), C(36, 40, 96), C(48, 80, 150), C(34, 98, 176), C(24, 96, 190) }, low = { C(12, 20, 44), C(44, 40, 88), C(196, 92, 72), C(236, 150, 84), C(140, 184, 214), C(112, 178, 226) };
    static void Sky(double h, double gray, out Color a, out Color b)
    {
        int i = 0; while (i < at.Length - 2 && h > at[i + 1]) i++; double t = (h - at[i]) / (at[i + 1] - at[i]); a = Mix(top[i], top[i + 1], t); b = Mix(low[i], low[i + 1], t); double day = Math.Max(0, Math.Min(1, (h + 8) / 20)); a = Mix(a, Mix(C(14, 17, 26), C(70, 82, 98), day), gray); b = Mix(b, Mix(C(24, 28, 38), C(128, 140, 154), day), gray);
    }

    // Zwischenspeicher fuer das zweite Display, wenn es anders herum steht
    static Bitmap back2; static string backKey2 = ""; public static void Tausch() { { var t = back; back = back2; back2 = t; } { var t = backKey; backKey = backKey2; backKey2 = t; } }
    static Bitmap[] clouds; static int tint = -1; static float[][] cl, rain, snow, star; static Bitmap back; static string backKey = ""; static double flash, nextFlash; static PointF[] bolt;
    static void Clouds(double h, double gray)
    {
        int k = (int)(Math.Max(0, Math.Min(1, (h + 6) / 16)) * 12) * 100 + (int)(gray * 10); if (k == tint && clouds != null) return; tint = k; if (clouds != null) foreach (var x in clouds) x.Dispose(); clouds = new Bitmap[3]; double day = k / 100 / 12.0; var col = Mix(Mix(C(48, 56, 78), C(246, 249, 255), day), Mix(C(34, 38, 50), C(150, 160, 174), day), gray); var r = new Random(7);
        for (int i = 0; i < 3; i++) { var b = new Bitmap(620, 230, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) for (int n = 0; n < 16; n++) { float w = 130 + r.Next(150), z = w * 0.62f, x = 30 + (float)r.NextDouble() * (560 - w), y = 110 - z / 2 + (float)(r.NextDouble() - 0.5) * 60 + (n < 6 ? 20 : -8); using (var p = new GraphicsPath()) { p.AddEllipse(x, y, w, z); using (var q = new PathGradientBrush(p)) { q.CenterColor = Color.FromArgb(120, col); q.SurroundColors = new[] { Color.FromArgb(0, col) }; q.FocusScales = new PointF(0.25f, 0.25f); g.FillPath(q, p); } } } clouds[i] = b; }
    }
    static float[][] Many(int n, int k) { var a = new float[n][]; for (int i = 0; i < n; i++) { a[i] = new float[k]; for (int j = 0; j < k; j++) a[i][j] = (float)rnd.NextDouble(); } return a; }
    static void Glow(Graphics g, float x, float y, float r, Color c, int a) { using (var p = new GraphicsPath()) { p.AddEllipse(x - r, y - r, 2 * r, 2 * r); using (var q = new PathGradientBrush(p)) { q.CenterColor = Color.FromArgb(a, c); q.SurroundColors = new[] { Color.FromArgb(0, c) }; g.FillPath(q, p); } } }

    public static Bitmap Draw(Weather.Data w, DateTime now)
    {
        if (star == null) { star = Many(170, 3); cl = Many(16, 4); rain = Many(420, 3); snow = Many(260, 4); nextFlash = 2; }
        double dt = Math.Max(0, Math.Min(0.25, (now - last).TotalSeconds)); last = now; clock += dt; int code = w.Code; double path, h = Sun(now.ToUniversalTime(), Num(Weather.Lat, 51.3), Num(Weather.Lon, 9.5), out path), wind = Math.Max(4, Math.Min(70, w.Wind)); if (Trying) { code = tryCode[trial]; h = tryHigh[trial]; path = trial == 7 ? 0.93 : 0.3; wind = trial == 4 ? 45 : 14; }
        bool fog = code == 45 || code == 48, sn = code >= 71 && code <= 77 || code == 85 || code == 86, storm = code >= 95, wet = code > 48 && !sn; double gray = code <= 1 ? 0 : code == 2 ? 0.15 : code == 3 ? 0.65 : fog ? 0.75 : storm ? 0.95 : sn ? 0.7 : 0.8; int heavy = storm || code == 65 || code == 82 ? 420 : code == 63 || code == 81 ? 300 : code <= 55 || code == 56 || code == 57 ? 110 : 190;
        Color a, b; Sky(h, gray, out a, out b); string key = a.ToArgb() + "/" + b.ToArgb() + W; if (key != backKey) { if (back != null && back.Width != W) { back.Dispose(); back = null; } if (back == null) back = new Bitmap(W, H, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(back)) using (var q = new LinearGradientBrush(new Rectangle(0, -1, W, H + 2), a, b, 90f)) g.FillRectangle(q, 0, 0, W, H); backKey = key; }
        var o = new Bitmap(W, H, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(o))
        {
            g.DrawImage(back, new Rectangle(0, 0, W, H)); g.SmoothingMode = SmoothingMode.AntiAlias; double dark = Math.Max(0, Math.Min(1, (-h - 3) / 9)) * (1 - gray);
            if (dark > 0.05) foreach (var s in star) { double t = 0.55 + 0.45 * Math.Sin(clock * (0.8 + s[2] * 2.5) + s[0] * 60); int al = (int)(230 * dark * t); float z = 1.6f + s[2] * 3; using (var q = new SolidBrush(Color.FromArgb(al, 235, 240, 255))) g.FillEllipse(q, s[0] * W, s[1] * H * 0.95f, z, z); }
            if (gray < 0.6)
            {
                if (h > -3) { float x = 500 + (float)Math.Max(0, Math.Min(1, path)) * 190, y = 420 - (float)Math.Sqrt(Math.Max(0, Math.Min(1, (h + 1) / 40))) * 270 + (h < -1 ? 30 : 0); if (Lage.Hoch) { x = 100 + (float)Math.Max(0, Math.Min(1, path)) * 262; y += 390; } var c = Mix(C(255, 130, 60), C(255, 236, 170), h / 14); Glow(g, x, y, 340, c, 120); Glow(g, x, y, 150, c, 190); for (int i = 0; i < 12; i++) { double an = clock * 0.06 + i * Math.PI / 6; float l = 170 + 26 * (float)Math.Sin(clock * 0.9 + i * 2); using (var p = new Pen(Color.FromArgb(70, c), 16)) { p.EndCap = LineCap.Triangle; g.DrawLine(p, x + (float)Math.Cos(an) * 84, y + (float)Math.Sin(an) * 84, x + (float)Math.Cos(an) * l, y + (float)Math.Sin(an) * l); } } using (var q = new SolidBrush(Mix(c, Color.White, 0.35))) g.FillEllipse(q, x - 54, y - 54, 108, 108); }
                else { double ph = Moon(now.ToUniversalTime()); float x = Lage.Hoch ? 231 : 610, y = Lage.Hoch ? 660 : 170, r = 58; Glow(g, x, y, 170, C(200, 215, 255), (int)(90 * dark)); using (var m = new GraphicsPath()) { bool wax = ph < 0.5; float k = (float)Math.Cos(ph * 2 * Math.PI) * r; m.AddArc(x - r, y - r, 2 * r, 2 * r, wax ? -90 : 90, 180); float e = Math.Max(0.5f, Math.Abs(k)); m.AddArc(x - e, y - r, 2 * e, 2 * r, wax ? 90 : -90, k > 0 ? -180 : 180); using (var q = new SolidBrush(Color.FromArgb(38, 210, 220, 250))) g.FillEllipse(q, x - r, y - r, 2 * r, 2 * r); using (var q = new SolidBrush(C(238, 241, 252))) g.FillPath(q, m); } }
            }
            Clouds(h, gray); int nc = code == 0 ? 0 : code == 1 ? 2 : code == 2 ? 5 : fog ? 7 : 13; for (int i = 0; i < nc; i++) { var s = cl[i]; float z = 0.75f + s[2] * 0.75f; s[0] += (float)(dt * wind * (0.6 + s[2]) * 0.55 / W); if (s[0] > 1.35f) s[0] -= 1.7f; float x = s[0] * W - 360, y = (nc > 8 ? -90 : -40) + s[1] * (nc > 8 ? 190 : 250); if (Lage.Hoch) { x = s[0] * 800 - 620; y = nc > 8 ? -60 + (y + 90) * 3.2f : 430 + (y + 40) * 1.3f; } g.DrawImage(clouds[i % 3], new RectangleF(x, y, 620 * z, 230 * z), new RectangleF(0, 0, 620, 230), GraphicsUnit.Pixel); }
            if (fog) { using (var q = new SolidBrush(Color.FromArgb(70, 214, 220, 230))) g.FillRectangle(q, 0, 0, W, H); for (int i = 0; i < 4; i++) { float y = (20 + i * 105) * H / 462 + (float)Math.Sin(clock * 0.25 + i * 1.9) * 34, z = 150; for (int c = 0; c < 6; c++) { float x = (float)(((c * 420 + i * 170 + clock * (14 + i * 8)) % 2520 + 2520) % 2520) - 520; using (var p = new GraphicsPath()) { p.AddEllipse(x, y, 640, z); using (var q = new PathGradientBrush(p)) { q.CenterColor = Color.FromArgb(150, 226, 231, 240); q.SurroundColors = new[] { Color.FromArgb(0, 226, 231, 240) }; g.FillPath(q, p); } } } } }
        }
        fWet = wet; fSnow = sn; fStorm = storm; fHeavy = heavy; fCode = code; fWind = wind; fDt = dt; return o;
    }
    static bool fWet, fSnow, fStorm; static int fHeavy, fCode; static double fWind, fDt;
    // Was vor den Kaesten faellt: Regen, Schnee und Blitze
    public static void Front(Graphics g)
    {
        bool wet = fWet, sn = fSnow, storm = fStorm; int heavy = fHeavy, code = fCode; double wind = fWind, dt = fDt; g.SmoothingMode = SmoothingMode.AntiAlias;
        if (wet) { float lean = (float)(wind * 0.007); using (var p = new Pen(Color.FromArgb(165, 200, 224, 255), 2.6f)) using (var q = new Pen(Color.FromArgb(100, 200, 224, 255), 1.6f)) for (int i = 0; i < heavy; i++) { var s = rain[i]; float v = (1.5f + s[2] * 1.3f) * (Lage.Hoch ? 0.45f : 1); s[1] += (float)dt * v; s[0] += (float)dt * v * lean * H / W; if (s[1] > 1.05f) { s[1] = -0.12f; s[0] = (float)rnd.NextDouble() * 1.2f - 0.2f; } float l = 22 + s[2] * 26, x = s[0] * W, y = s[1] * H; g.DrawLine(s[2] > 0.5f ? p : q, x, y, x + l * lean, y + l); if (s[2] > 0.72f && s[1] > 0.955f) g.DrawArc(q, x - 9, H - 9, 18, 8, 180, 180); } }
            if (sn) for (int i = 0; i < (code == 71 || code == 77 ? 120 : 260); i++) { var s = snow[i]; float v = (0.10f + s[2] * 0.16f) * (Lage.Hoch ? 0.4f : 1); s[1] += (float)dt * v; s[0] += (float)(dt * wind * 0.0011 * (0.5 + s[2])); if (s[1] > 1.04f) { s[1] = -0.04f; s[0] = (float)rnd.NextDouble(); } if (s[0] > 1.03f) s[0] -= 1.06f; float z = 3 + s[2] * 9; using (var q = new SolidBrush(Color.FromArgb(120 + (int)(s[2] * 130), 255, 255, 255))) g.FillEllipse(q, s[0] * W + (float)Math.Sin(clock * 1.1 + s[3] * 9) * 14, s[1] * H, z, z); }
            if (storm)
            {
                if (clock > nextFlash) { flash = 1; nextFlash = clock + 2.5 + rnd.NextDouble() * 6; float x = W * (0.05f + 0.9f * (float)rnd.NextDouble()), y = 0; bolt = new PointF[11]; for (int i = 0; i < 11; i++) { bolt[i] = new PointF(x, y); x += (float)(rnd.NextDouble() - 0.5) * 90; y += (34 + rnd.Next(18)) * H / 462; } }
                if (flash > 0.03) { using (var q = new SolidBrush(Color.FromArgb((int)(130 * flash), 220, 228, 255))) g.FillRectangle(q, 0, 0, W, H); if (bolt != null && flash > 0.25) { using (var p = new Pen(Color.FromArgb((int)(110 * flash), 170, 190, 255), 18)) { p.LineJoin = LineJoin.Round; g.DrawLines(p, bolt); } using (var p = new Pen(Color.FromArgb((int)(255 * flash), 255, 255, 255), 5)) { p.LineJoin = LineJoin.Round; g.DrawLines(p, bolt); } } flash *= Math.Pow(0.02, dt); }
            }
    }
}
