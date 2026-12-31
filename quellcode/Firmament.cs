// Der Himmel ueber dem eigenen Ort: Sonne, Mond und Sternschnuppen. Alles wird hier ausgerechnet, ohne Internet.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;

static class Sternzeit
{
    const double G = Math.PI / 180; static double Jd(DateTime utc) { return (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays; } static double M360(double a) { a %= 360; return a < 0 ? a + 360 : a; }
    static double SonneLaenge(double d) { double g = M360(357.529 + 0.98560028 * d) * G; return M360(280.459 + 0.98564736 * d + 1.915 * Math.Sin(g) + 0.020 * Math.Sin(2 * g)); }
    // Winkel zwischen Mond und Sonne: 0 Neumond, 180 Vollmond
    public static double Winkel(DateTime utc)
    {
        double d = Jd(utc) + 70 / 86400.0, L = 218.3164 + 13.17639648 * d, D = (297.8502 + 12.19074912 * d) * G, M = (357.5291 + 0.98560028 * d) * G, N = (134.9634 + 13.06499295 * d) * G, F = (93.2721 + 13.22935024 * d) * G;
        double l = L + 6.2888 * Math.Sin(N) + 1.2740 * Math.Sin(2 * D - N) + 0.6583 * Math.Sin(2 * D) + 0.2136 * Math.Sin(2 * N) - 0.1851 * Math.Sin(M) - 0.1143 * Math.Sin(2 * F) + 0.0588 * Math.Sin(2 * D - 2 * N) + 0.0572 * Math.Sin(2 * D - M - N) + 0.0533 * Math.Sin(2 * D + N) + 0.0458 * Math.Sin(2 * D - M) - 0.0409 * Math.Sin(M - N) - 0.0347 * Math.Sin(D) - 0.0304 * Math.Sin(M + N) + 0.0153 * Math.Sin(2 * D - 2 * F);
        return M360(l - SonneLaenge(d));
    }
    public static double Hell(double winkel) { return (1 - Math.Cos(winkel * G)) / 2; }
    public static DateTime Naechster(DateTime utc, double ziel)
    {
        Func<DateTime, double> f = delegate(DateTime t) { double x = M360(Winkel(t) - ziel); return x > 180 ? x - 360 : x; }; var a = utc; double fa = f(a); for (int i = 0; i < 160; i++) { var b = a.AddHours(6); double fb = f(b); if (fa < 0 && fb >= 0 && fb - fa < 90) { for (int k = 0; k < 24; k++) { var m = a.AddTicks((b - a).Ticks / 2); if (f(m) < 0) a = m; else b = m; } return b; } a = b; fa = fb; } return utc;
    }
    public static string Name(double w) { return w < 7 || w > 353 ? Sp.T("Neumond", "New moon") : w < 83 ? Sp.T("Zunehmende Sichel", "Waxing crescent") : w < 97 ? Sp.T("Zunehmender Halbmond", "First quarter") : w < 173 ? Sp.T("Zunehmender Mond", "Waxing moon") : w <= 187 ? Sp.T("Vollmond", "Full moon") : w < 263 ? Sp.T("Abnehmender Mond", "Waning moon") : w < 277 ? Sp.T("Abnehmender Halbmond", "Last quarter") : Sp.T("Abnehmende Sichel", "Waning crescent"); }
    // Auf- und Untergang der Sonne in Ortszeit. Liefert -1 bei Polarnacht, 1 bei Polartag, sonst 0
    public static int Sonne(DateTime tag, double breite, double laenge, out DateTime auf, out DateTime unter)
    {
        auf = unter = tag.Date; int r = 0; for (int i = 0; i < 2; i++)
        {
            double t = 0.5 - laenge / 360 + (i == 0 ? -0.25 : 0.25); for (int k = 0; k < 5; k++)
            {
                double d = Jd(new DateTime(tag.Year, tag.Month, tag.Day, 0, 0, 0, DateTimeKind.Utc)) + t, l = SonneLaenge(d) * G, e = 23.439 * G, dek = Math.Asin(Math.Sin(e) * Math.Sin(l)), ra = M360(Math.Atan2(Math.Cos(e) * Math.Sin(l), Math.Cos(l)) / G), q = M360(280.459 + 0.98564736 * d), gl = q - ra; if (gl > 180) gl -= 360; if (gl < -180) gl += 360;
                double h = (Math.Sin(-0.833 * G) - Math.Sin(breite * G) * Math.Sin(dek)) / (Math.Cos(breite * G) * Math.Cos(dek)); if (h > 1) { r = -1; h = 1; } else if (h < -1) { r = 1; h = -1; } double w = Math.Acos(h) / G; t = 0.5 - laenge / 360 - gl / 360 + (i == 0 ? -w : w) / 360;
            }
            var z = TimeZoneInfo.ConvertTimeFromUtc(new DateTime(tag.Year, tag.Month, tag.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(t), TimeZoneInfo.Local); if (i == 0) auf = z; else unter = z;
        }
        return r;
    }
    // Grosse Sternschnuppen-Stroeme mit der ueblichen Nacht des Hoehepunkts
    static readonly object[][] Stroeme = { new object[] { 1, 3, Sp.T("Quadrantiden", "Quadrantids"), 80 }, new object[] { 4, 22, Sp.T("Lyriden", "Lyrids"), 18 }, new object[] { 5, 5, Sp.T("Eta-Aquariiden", "Eta Aquariids"), 40 }, new object[] { 8, 12, Sp.T("Perseiden", "Perseids"), 100 }, new object[] { 10, 21, Sp.T("Orioniden", "Orionids"), 20 }, new object[] { 11, 17, Sp.T("Leoniden", "Leonids"), 15 }, new object[] { 12, 13, Sp.T("Geminiden", "Geminids"), 120 }, new object[] { 12, 22, Sp.T("Ursiden", "Ursids"), 10 } };
    public static int Strom(DateTime n, out string name, out DateTime nacht)
    {
        var abend = n.Hour < 8 ? n.Date.AddDays(-1) : n.Date; name = ""; nacht = abend; int best = 9999; for (int j = 0; j < 2; j++) foreach (var s in Stroeme) { var d = new DateTime(abend.Year + j, (int)s[0], (int)s[1]); int t = (d - abend).Days; if (t >= 0 && t < best) { best = t; name = (string)s[2]; nacht = d; } } return best;
    }
}

static partial class Look
{
    static readonly Dictionary<bool, Bitmap> himmelBild = new Dictionary<bool, Bitmap>();
    static Bitmap Sternhimmel(bool up)
    {
        Bitmap b; if (himmelBild.TryGetValue(up, out b)) return b; int w = up ? 462 : 1920, h = up ? 1920 : 462; b = new Bitmap(w, h, PixelFormat.Format32bppRgb); var r = new Random(11); using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; using (var v = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(6, 9, 28), Color.FromArgb(28, 32, 78), up ? 90f : 60f)) g.FillRectangle(v, 0, 0, w, h); for (int i = 0; i < 230; i++) { float x = r.Next(w), y = r.Next(h), z = 1 + (float)r.NextDouble() * 2.4f; using (var s = new SolidBrush(Color.FromArgb(50 + r.Next(170), 205, 218, 255))) g.FillEllipse(s, x, y, z, z); }
        }
        return himmelBild[up] = b;
    }
    // Der Mond, wie er gerade aussieht. links: beleuchtete Seite links
    public static void Mond(Graphics g, float cx, float cy, float r, double winkel, bool sued)
    {
        using (var s = new SolidBrush(Color.FromArgb(26, 238, 236, 214))) { g.FillEllipse(s, cx - r * 1.16f, cy - r * 1.16f, r * 2.32f, r * 2.32f); } using (var s = new SolidBrush(Color.FromArgb(44, 48, 72))) g.FillEllipse(s, cx - r, cy - r, 2 * r, 2 * r);
        bool zu = winkel < 180; double k = Math.Cos(winkel * Math.PI / 180); int seite = zu != sued ? 1 : -1; using (var p = new GraphicsPath()) { var l = new List<PointF>(); for (int i = 0; i <= 60; i++) { double a = -Math.PI / 2 + Math.PI * i / 60; l.Add(new PointF(cx + seite * r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a))); } for (int i = 60; i >= 0; i--) { double a = -Math.PI / 2 + Math.PI * i / 60; l.Add(new PointF(cx + seite * r * (float)(k * Math.Cos(a)), cy + r * (float)Math.Sin(a))); } p.AddPolygon(l.ToArray());
            using (var s = new SolidBrush(Color.FromArgb(240, 237, 216))) g.FillPath(s, p); var st = g.Save(); g.SetClip(p, CombineMode.Intersect); foreach (var q in new[] { new[] { -0.34f, -0.36f, 0.30f }, new[] { 0.22f, -0.42f, 0.22f }, new[] { 0.40f, -0.06f, 0.18f }, new[] { -0.46f, 0.12f, 0.24f }, new[] { 0.06f, 0.08f, 0.13f }, new[] { -0.08f, 0.56f, 0.15f }, new[] { 0.40f, 0.46f, 0.12f } }) using (var s = new SolidBrush(Color.FromArgb(70, 150, 146, 128))) g.FillEllipse(s, cx + (q[0] - q[2]) * r, cy + (q[1] - q[2]) * r, 2 * q[2] * r, 2 * q[2] * r); g.Restore(st); }
    }
    static void Schnuppe(Graphics g, DateTime n, int w, int h, bool viele)
    {
        double takt = viele ? 5 : 23, t = n.TimeOfDay.TotalSeconds, u = t % takt; if (u > 0.9) return; var r = new Random((int)(t / takt)); float x = w * (0.25f + (float)r.NextDouble() * 0.7f), y = h * (float)r.NextDouble() * 0.35f, l = 420; double q = u / 0.9; float dx = -(float)q * l, dy = (float)q * l * 0.42f; int a = (int)(230 * Math.Sin(q * Math.PI));
        using (var p = new Pen(Color.White, 3)) for (int i = 0; i < 12; i++) { p.Color = Color.FromArgb(a * (12 - i) / 12, 230, 238, 255); p.Width = 4 - i * 0.28f; g.DrawLine(p, x + dx + i * 9, y + dy - i * 3.8f, x + dx + (i + 1) * 9, y + dy - (i + 1) * 3.8f); }
    }
    static string InTagen(DateTime d, DateTime n) { int t = (d.Date - n.Date).Days; return t <= 0 ? Sp.T("heute", "today") : t == 1 ? Sp.T("morgen", "tomorrow") : d.ToString(Sp.T("d. MMMM", "d MMMM"), De); }
    public static Bitmap Firmament(DateTime n)
    {
        bool up = Lage.Hoch; Graphics g; var b = up ? Blank(out g) : New(out g); double br = 0, la = 0; bool ort = double.TryParse(Weather.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out br) && double.TryParse(Weather.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out la); using (g)
        {
            g.DrawImage(Sternhimmel(up), 0, 0, b.Width, b.Height); var utc = n.ToUniversalTime(); double w = Sternzeit.Winkel(utc); var voll = Sternzeit.Naechster(utc, 180).ToLocalTime(); var neu = Sternzeit.Naechster(utc, 0).ToLocalTime(); string strom; DateTime nacht; int tage = Sternzeit.Strom(n, out strom, out nacht); bool heute = tage <= 1; Schnuppe(g, n, b.Width, up ? 1300 : 462, heute);
            Color gold = Color.FromArgb(255, 208, 96), hell = Color.FromArgb(244, 246, 255), leise = Color.FromArgb(168, 178, 214); string wo = Weather.City == "" ? Sp.T("Der Himmel", "The sky") : Sp.T("Himmel \u00fcber ", "Sky above ") + Weather.City, mond = Sternzeit.Name(w), pz = Math.Round(Sternzeit.Hell(w) * 100) + Sp.T(" % beleuchtet", " % lit"), vm = voll < neu ? Sp.T("Vollmond: ", "Full moon: ") + InTagen(voll, n) : Sp.T("Neumond: ", "New moon: ") + InTagen(neu, n);
            DateTime auf = n, unter = n; int pol = ort ? Sternzeit.Sonne(n, br, la, out auf, out unter) : 0; string lang = ""; if (ort && pol == 0) { DateTime a2, u2; Sternzeit.Sonne(n.AddDays(-1), br, la, out a2, out u2); double m = (unter - auf).TotalMinutes, dm = (m - (u2 - a2).TotalMinutes) * 60; lang = Sp.T("Tag: ", "Day: ") + (int)(m / 60) + Sp.T(" Std ", " h ") + (int)(m % 60) + Sp.T(" Min", " min") + (Math.Abs(dm) >= 1 ? "  (" + (dm > 0 ? "+" : "\u2212") + (Math.Abs(dm) >= 60 ? (int)(Math.Abs(dm) / 60) + ":" + ((int)Math.Abs(dm) % 60).ToString("00") + Sp.T(" Min", " min") : (int)Math.Abs(dm) + Sp.T(" Sek", " s")) + ")" : ""); }
            string s1 = tage == 0 ? Sp.T("Heute Nacht Sternschnuppen!", "Shooting stars tonight!") : tage == 1 ? Sp.T("Morgen Nacht Sternschnuppen!", "Shooting stars tomorrow night!") : Sp.T("N\u00e4chste Sternschnuppen", "Next shooting stars"), s2 = tage <= 1 ? strom : strom + ", " + nacht.ToString(Sp.T("d. MMMM", "d MMMM"), De);
            if (up)
            {
                C(g, n.Uhr(), Fit(g, n.Uhr(), 96, true, 400), hell, 231, 36); C(g, wo, Fit(g, wo, 40, false, 420), leise, 231, 156); Mond(g, 231, 420, 160, w, br < 0); C(g, mond, Fit(g, mond, 52, true, 430), gold, 231, 616); C(g, pz, F(38, false), hell, 231, 686); C(g, vm, Fit(g, vm, 38, false, 430), leise, 231, 738);
                if (ort) Bogen(g, n, auf, unter, pol, 231, 1100, 180, gold, leise); if (ort && pol == 0) { C(g, auf.Uhr(), F(44, true), hell, 104, 1122); C(g, unter.Uhr(), F(44, true), hell, 358, 1122); C(g, lang, Fit(g, lang, 36, false, 430), leise, 231, 1192); } else if (!ort) { float yy = 960; foreach (string q in Lines(g, Sp.T("Stell unter \u201eWetter und M\u00fcll\u201c deinen Ort ein, dann siehst du hier die Sonne.", "Set your location under \u201cWeather and bins\u201d to see the sun here."), F(36, false), 420, 6)) { C(g, q, F(36, false), leise, 231, yy); yy += 46; } }
                float y = 1330; foreach (string q in Lines(g, s1, F(46, true), 420, 3)) { C(g, q, F(46, true), heute ? gold : hell, 231, y); y += 58; } foreach (string q in Lines(g, s2, F(38, false), 420, 2)) { C(g, q, F(38, false), leise, 231, y + 6); y += 48; } Under(g);
            }
            else
            {
                float h = H, cy = PrintInfo.On ? 200 : 231; Mond(g, 214, cy, PrintInfo.On ? 140 : 164, w, br < 0); T(g, wo, Fit(g, wo, 40, false, 560), leise, 430, 40); T(g, mond, Fit(g, mond, 74, true, 560), gold, 428, 100); T(g, pz, F(44, false), hell, 430, 208); T(g, vm, Fit(g, vm, 44, false, 560), leise, 430, 270);
                if (ort) { Bogen(g, n, auf, unter, pol, 1210, 268, 170, gold, leise); if (pol == 0) { C(g, auf.Uhr(), F(44, true), hell, 1062, 284); C(g, unter.Uhr(), F(44, true), hell, 1358, 284); C(g, lang, Fit(g, lang, 34, false, 440), leise, 1210, 346); } } else { float yy = 120; foreach (string q in Lines(g, Sp.T("Stell unter \u201eWetter und M\u00fcll\u201c deinen Ort ein, dann siehst du hier die Sonne.", "Set your location under \u201cWeather and bins\u201d to see the sun here."), F(36, false), 400, 5)) { C(g, q, F(36, false), leise, 1210, yy); yy += 46; } }
                T(g, n.Uhr(), F(96, true), hell, 1896 - W(g, n.Uhr(), F(96, true)), 24); float y = 190; foreach (string q in Lines(g, s1, F(48, true), 430, 2)) { T(g, q, F(48, true), heute ? gold : hell, 1470, y); y += 60; } T(g, s2, Fit(g, s2, 38, false, 430), leise, 1470, y + 6); Foot(g);
            }
        }
        return b;
    }
    // Weg der Sonne vom Aufgang bis zum Untergang, mit ihrem Platz von jetzt
    static void Bogen(Graphics g, DateTime n, DateTime auf, DateTime unter, int pol, float cx, float cy, float r, Color gold, Color leise)
    {
        if (pol != 0) { string s = pol > 0 ? Sp.T("Die Sonne geht heute nicht unter", "The sun does not set today") : Sp.T("Die Sonne geht heute nicht auf", "The sun does not rise today"); float y = cy - 110; foreach (string q in Lines(g, s, F(40, true), 400, 3)) { C(g, q, F(40, true), gold, cx, y); y += 50; } return; }
        double p = (n - auf).TotalSeconds / Math.Max(1, (unter - auf).TotalSeconds); using (var q = new Pen(Color.FromArgb(90, leise), 5)) { q.DashStyle = DashStyle.Dot; g.DrawArc(q, cx - r, cy - r, 2 * r, 2 * r, 180, 180); } using (var q = new Pen(Color.FromArgb(120, leise), 3)) g.DrawLine(q, cx - r - 26, cy, cx + r + 26, cy);
        if (p > 0 && p < 1) { using (var q = new Pen(gold, 6)) { q.StartCap = q.EndCap = LineCap.Round; if (p > 0.01) g.DrawArc(q, cx - r, cy - r, 2 * r, 2 * r, 180, (float)(180 * p)); } double a = Math.PI * (1 + p); float x = cx + r * (float)Math.Cos(a), y = cy + r * (float)Math.Sin(a); using (var s = new SolidBrush(Color.FromArgb(70, gold))) g.FillEllipse(s, x - 34, y - 34, 68, 68); using (var s = new SolidBrush(gold)) g.FillEllipse(s, x - 21, y - 21, 42, 42); }
        var ziel = p < 0 ? auf : p < 1 ? unter : auf.AddDays(1); var t = ziel - n; string z = (int)t.TotalHours > 0 ? (int)t.TotalHours + Sp.T(" Std ", " h ") + t.Minutes + Sp.T(" Min", " min") : Math.Max(0, t.Minutes) + Sp.T(" Min", " min"); C(g, p > 0 && p < 1 ? Sp.T("Sonne noch", "Sun for") : Sp.T("Sonne in", "Sun in"), F(30, false), leise, cx, cy - 96); C(g, z, Fit(g, z, 40, true, 2 * r - 60), Color.White, cx, cy - 60);
    }
}
