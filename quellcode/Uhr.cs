// Die grosse Uhr in vielen Gestalten, dazu die Wahl zwischen 24 Stunden und 12 Stunden mit AM/PM.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

static class Uhrzeit
{
    static int art = -1;
    // Ohne eigene Wahl gilt, was in Windows eingestellt ist
    public static bool H12 { get { if (art < 0) { string p = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern; art = Store.B("Uhr12", p.Contains("h") && !p.Contains("H")) ? 1 : 0; } return art == 1; } set { art = value ? 1 : 0; Store.SetB("Uhr12", value); } }
    public static string Uhr(this DateTime t) { return t.ToString(H12 ? "h:mm tt" : "HH:mm", CultureInfo.InvariantCulture); }
    // Fuer sehr grosse Ziffern: ohne AM/PM, das steht dort klein daneben
    public static string UhrG(this DateTime t) { return t.ToString(H12 ? "h:mm" : "HH:mm", CultureInfo.InvariantCulture); }
    public static string Halb(DateTime t) { return H12 ? t.Hour < 12 ? "AM" : "PM" : ""; }
    public static string Wort { get { return H12 ? "" : Sp.T(" Uhr", ""); } }
}

static partial class Look
{
    public static readonly string[] UhrNamen = { Sp.T("Digital", "Digital"), Sp.T("Bahnhofsuhr", "Station clock"), Sp.T("Edel in Gold", "Elegant gold"), Sp.T("Klassisch mit 24-Stunden-Ring", "Classic with 24-hour ring"), Sp.T("Radiowecker", "Clock radio"), Sp.T("Klappziffern", "Flip clock"), Sp.T("Haustier-Uhr", "Pet clock"), Sp.T("Uhr in Worten", "Clock in words"), Sp.T("Leuchtringe", "Glowing rings") };
    static int uhrArt = -1; public static int UhrArt { get { if (uhrArt < 0) uhrArt = Math.Max(0, Math.Min(UhrNamen.Length - 1, Store.I("UhrArt", 0))); return uhrArt; } set { uhrArt = value; Store.SetI("UhrArt", value); } }
    // Jede Uhr merkt sich ihre eigene Farbe. 0 ist das Original, die letzte ist frei waehlbar
    public static readonly string[] UhrFarben = { Sp.T("Originalfarbe", "Original colour"), Sp.T("Gold", "Gold"), Sp.T("Rot", "Red"), "Orange", Sp.T("Gr\u00fcn", "Green"), Sp.T("T\u00fcrkis", "Turquoise"), Sp.T("Blau", "Blue"), Sp.T("Lila", "Purple"), "Pink", Sp.T("Silber", "Silver"), Sp.T("Eigene Farbe \u2026", "Custom colour \u2026") };
    static readonly Color[] uhrTon = { Color.Empty, Color.FromArgb(240, 196, 92), Color.FromArgb(255, 70, 64), Color.FromArgb(255, 146, 48), Color.FromArgb(84, 214, 110), Color.FromArgb(60, 214, 206), Color.FromArgb(84, 160, 255), Color.FromArgb(176, 120, 255), Color.FromArgb(255, 110, 186), Color.FromArgb(214, 218, 228) };
    public static int UhrFarbe { get { return Math.Max(0, Math.Min(UhrFarben.Length - 1, Store.I("UhrFarbe" + UhrArt, 0))); } set { Store.SetI("UhrFarbe" + UhrArt, value); } }
    public static Color UhrEigen { get { return Color.FromArgb(255, Color.FromArgb(Store.I("UhrEigen" + UhrArt, uhrTon[6].ToArgb()))); } set { Store.SetI("UhrEigen" + UhrArt, value.ToArgb()); } }
    static bool gefaerbt; static Color uhrZiel;
    static void Farbtopf() { int f = UhrFarbe; gefaerbt = f > 0; if (gefaerbt) uhrZiel = f < uhrTon.Length ? uhrTon[f] : Lesbar(UhrEigen); }
    // Sehr dunkle Farben waeren auf dem schwarzen Grund nicht zu sehen
    public static Color Lesbar(Color c) { int m = Math.Max(c.R, Math.Max(c.G, c.B)); if (m >= 150) return c; double k = 150.0 / Math.Max(1, m); return m < 12 ? Color.FromArgb(150, 150, 150) : Color.FromArgb((int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }
    static Color AusHsl(int a, double h, double s, double l)
    {
        h = (h % 360 + 360) % 360; double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r0 = 0, g0 = 0, b0 = 0;
        if (h < 60) { r0 = c; g0 = x; } else if (h < 120) { r0 = x; g0 = c; } else if (h < 180) { g0 = c; b0 = x; } else if (h < 240) { g0 = x; b0 = c; } else if (h < 300) { r0 = x; b0 = c; } else { r0 = c; b0 = x; }
        return Color.FromArgb(a, (int)Math.Round((r0 + m) * 255), (int)Math.Round((g0 + m) * 255), (int)Math.Round((b0 + m) * 255));
    }
    // Faerbt eine Farbe der Uhr um: Helligkeit bleibt, Farbton und Kraft kommen von der Wahl. So bleiben Licht und Schatten erhalten
    static Color Ton(Color c) { return Ton(c, 0); }
    static Color Ton(Color c, double dreh) { return !gefaerbt ? c : AusHsl(c.A, uhrZiel.GetHue() + dreh, Math.Min(1, c.GetSaturation() * 1.15) * uhrZiel.GetSaturation(), c.GetBrightness()); }
    // Fuer helle Ziffern: direkt die gewaehlte Farbe
    public static Color Hell(Color c) { return gefaerbt ? Color.FromArgb(c.A, uhrZiel) : c; }
    // Diese Uhren bewegen sich fluessig und brauchen mehr als ein Bild pro Sekunde
    public static bool UhrLebt { get { int a = UhrArt; return a == 1 || a == 2 || a == 3 || a == 5 || a == 6 || a == 8; } }
    public static Bitmap Uhr(DateTime n)
    {
        int a = UhrArt; Farbtopf(); if (a == 0) return Painter.Clock(n); Graphics g; bool up = Lage.Hoch; var b = up ? Blank(out g) : New(out g);
        using (g)
        {
            if (a == 4) Wecker(g, n, up); else if (a == 5) Klapp(g, n, up); else if (a == 7) Worte(g, n, up);
            else
            {
                float r = up ? 206 : PrintInfo.On ? 186 : 212, cx = up ? 231 : 262, cy = up ? 250 : PrintInfo.On ? 200 : 231; if (a == 1) Bahnhof(g, n, cx, cy, r); else if (a == 2) Edel(g, n, cx, cy, r); else if (a == 3) Klassisch(g, n, cx, cy, r); else if (a == 6) TierUhr(g, n, cx, cy, r); else Ringe(g, n, cx, cy, r);
                var c = a == 2 ? Color.FromArgb(222, 184, 104) : a == 1 ? Color.FromArgb(92, 196, 156) : a == 8 ? Color.FromArgb(120, 220, 255) : Second; Daneben(g, n, up, Hell(c));
            }
            if (up) Under(g); else Foot(g);
        }
        return b;
    }
    // Zeit, Wochentag und Datum neben oder unter dem Zifferblatt
    static void Daneben(Graphics g, DateTime n, bool up, Color c)
    {
        string z = n.UhrG(), h = Uhrzeit.Halb(n), tag = n.ToString("dddd", De), dat = n.ToString(Sp.T("d. MMMM yyyy", "d MMMM yyyy"), De);
        if (up) { var f = Fit(g, z, 168, true, h == "" ? 430 : 340); float w = W(g, z, f) + (h == "" ? 0 : 14 + W(g, h, F(48, true))); T(g, z, f, White, 231 - w / 2, 540); if (h != "") T(g, h, F(48, true), c, 231 + w / 2 - W(g, h, F(48, true)), 580); C(g, tag, Fit(g, tag, 60, true, 430), c, 231, 780); C(g, dat, Fit(g, dat, 46, false, 430), Dim, 231, 866); }
        else { var f = F(212, true); T(g, z, f, White, 560, 72); if (h != "") T(g, h, F(64, true), c, 580 + W(g, z, f), 100); float x = 590 + W(g, z, f) + (h == "" ? 60 : 150), max = 1890 - x; T(g, tag, Fit(g, tag, 84, true, max), c, x, 122); T(g, dat, Fit(g, dat, 60, false, max), Dim, x, 232); }
    }

    // ---- Werkzeuge fuers Zifferblatt
    static PointF Auf(float cx, float cy, float r, double grad) { double a = (grad - 90) * Math.PI / 180; return new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r); }
    static void Strich(Graphics g, Color c, float w, float cx, float cy, float von, float bis, double grad, bool rund) { using (var p = new Pen(c, w)) { if (rund) p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, Auf(cx, cy, von, grad), Auf(cx, cy, bis, grad)); } }
    static void Kreis(Graphics g, Color c, float cx, float cy, float r) { using (var b = new SolidBrush(c)) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r); }
    static void Rand(Graphics g, Color c, float w, float cx, float cy, float r) { using (var p = new Pen(c, w)) g.DrawEllipse(p, cx - r, cy - r, 2 * r, 2 * r); }
    static double Std(DateTime n) { return (n.Hour % 12 + n.Minute / 60.0 + n.Second / 3600.0) * 30; } static double Min(DateTime n, bool fliessend) { return n.Minute * 6 + (fliessend ? n.Second * 0.1 : 0); } static double Sek(DateTime n) { return (n.Second + n.Millisecond / 1000.0) * 6; }
    static void Zahl(Graphics g, string s, Font f, Color c, float cx, float cy, float r, double grad) { var p = Auf(cx, cy, r, grad); T(g, s, f, c, p.X - W(g, s, f) / 2, p.Y - f.GetHeight(g) / 2); }
    // Sonne am Tag, Mond in der Nacht: so sieht man auf einen Blick, welche Haelfte des Tages gemeint ist
    static void TagNacht(Graphics g, DateTime n, float x, float y, float r, Color grund) { if (n.Hour >= 6 && n.Hour < 20) { for (int i = 0; i < 8; i++) Strich(g, Color.FromArgb(255, 190, 50), r * 0.2f, x, y, r * 0.85f, r * 1.15f, i * 45, true); Kreis(g, Color.FromArgb(255, 190, 50), x, y, r * 0.62f); } else { Kreis(g, Color.FromArgb(150, 170, 215), x, y, r * 0.9f); Kreis(g, grund, x + r * 0.42f, y - r * 0.2f, r * 0.78f); } }

    // Eigener Entwurf: dunkelgruenes Gehaeuse, Elfenbein, Ziffern und spitze Zeiger
    static void Bahnhof(Graphics g, DateTime n, float cx, float cy, float r)
    {
        Color w = Color.FromArgb(250, 243, 222), s = Color.FromArgb(34, 38, 36), gr = Ton(Color.FromArgb(24, 92, 72)), rot = Color.FromArgb(204, 62, 44); Kreis(g, gr, cx, cy, r); Kreis(g, Color.FromArgb(206, 168, 92), cx, cy, r - 13); Kreis(g, w, cx, cy, r - 18); float i = r - 25;
        for (int k = 0; k < 60; k++) if (k % 5 == 0) { var p = Auf(cx, cy, i - 5, k * 6); Kreis(g, gr, p.X, p.Y, 5.5f); } else { var p = Auf(cx, cy, i - 5, k * 6); Kreis(g, Color.FromArgb(150, s), p.X, p.Y, 2); }
        using (var f = new Font("Georgia", r * 0.21f, FontStyle.Bold, GraphicsUnit.Pixel)) for (int k = 1; k <= 12; k++) Zahl(g, k.ToString(), f, s, cx, cy, r * 0.69f, k * 30);
        TagNacht(g, n, cx, cy + r * 0.36f, r * 0.09f, w); if (Uhrzeit.H12) C(g, Uhrzeit.Halb(n), F((int)(r * 0.12f), true), gr, cx, cy - r * 0.42f);
        Zeiger(g, s, Color.FromArgb(78, 84, 80), cx, cy, r * 0.48f, r * 0.075f, Std(n)); Zeiger(g, s, Color.FromArgb(78, 84, 80), cx, cy, r * 0.8f, r * 0.055f, Min(n, true)); Strich(g, rot, 4, cx, cy, -r * 0.18f, r * 0.82f, Sek(n), true); Kreis(g, rot, cx, cy, r * 0.05f);
    }
    static void Edel(Graphics g, DateTime n, float cx, float cy, float r)
    {
        Color gold = Ton(Color.FromArgb(222, 184, 104)), hell = Ton(Color.FromArgb(255, 232, 176)), tief = Ton(Color.FromArgb(122, 92, 40)), schwarz = Color.FromArgb(14, 14, 18);
        using (var b = new LinearGradientBrush(new RectangleF(cx - r - 1, cy - r - 1, 2 * r + 2, 2 * r + 2), hell, tief, 55f)) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r); using (var b = new LinearGradientBrush(new RectangleF(cx - r, cy - r, 2 * r, 2 * r), tief, hell, 55f)) g.FillEllipse(b, cx - r + 8, cy - r + 8, 2 * r - 16, 2 * r - 16);
        using (var pf = new GraphicsPath()) { pf.AddEllipse(cx - r + 14, cy - r + 14, 2 * r - 28, 2 * r - 28); using (var b = new PathGradientBrush(pf)) { b.CenterColor = Color.FromArgb(44, 44, 56); b.SurroundColors = new[] { schwarz }; g.FillPath(b, pf); } } float i = r - 26;
        for (int k = 0; k < 60; k++) if (k % 5 != 0) Strich(g, tief, 2.5f, cx, cy, i - 7, i, k * 6, false); string[] rom = { "XII", "", "", "III", "", "", "VI", "", "", "IX", "", "" }; using (var f = new Font("Georgia", r * 0.17f, FontStyle.Bold, GraphicsUnit.Pixel)) for (int k = 0; k < 12; k++) if (rom[k] == "") Strich(g, gold, 6, cx, cy, i - r * 0.17f, i, k * 30, true); else Zahl(g, rom[k], f, gold, cx, cy, i - r * 0.12f, k * 30);
        string h = Uhrzeit.H12 ? Uhrzeit.Halb(n) : n.Hour.ToString("00") + ":" + n.Minute.ToString("00"); var hf = F((int)(r * 0.115f), true); C(g, h, hf, Color.FromArgb(200, gold), cx, cy + r * 0.3f); TagNacht(g, n, cx, cy - r * 0.38f, r * 0.08f, Color.FromArgb(34, 34, 43));
        Zeiger(g, gold, hell, cx, cy, r * 0.5f, r * 0.05f, Std(n)); Zeiger(g, gold, hell, cx, cy, r * 0.76f, r * 0.04f, Min(n, true)); Strich(g, hell, 2.5f, cx, cy, -r * 0.2f, r * 0.8f, Sek(n), true); Kreis(g, gold, cx, cy, r * 0.05f); Kreis(g, schwarz, cx, cy, r * 0.02f);
    }
    static void Zeiger(Graphics g, Color c, Color licht, float cx, float cy, float len, float w, double grad) { var s = g.Save(); g.TranslateTransform(cx, cy); g.RotateTransform((float)grad); using (var b = new SolidBrush(c)) g.FillPolygon(b, new[] { new PointF(0, -len), new PointF(w, -len * 0.62f), new PointF(w * 0.45f, len * 0.16f), new PointF(-w * 0.45f, len * 0.16f), new PointF(-w, -len * 0.62f) }); using (var b = new SolidBrush(licht)) g.FillPolygon(b, new[] { new PointF(0, -len), new PointF(0, len * 0.16f), new PointF(-w * 0.45f, len * 0.16f), new PointF(-w, -len * 0.62f) }); g.Restore(s); }
    static void Klassisch(Graphics g, DateTime n, float cx, float cy, float r)
    {
        var m = Hell(Main); var z = Hell(Second); var grund = Color.FromArgb(20, 22, 30); Kreis(g, Color.FromArgb(60, m), cx, cy, r); Kreis(g, grund, cx, cy, r - 6); Rand(g, m, 4, cx, cy, r - 4); float i = r - 14; for (int k = 0; k < 60; k++) Strich(g, k % 5 == 0 ? White : Dim, k % 5 == 0 ? 5 : 2, cx, cy, i - (k % 5 == 0 ? 12 : 7), i, k * 6, false);
        // Aussen 1 bis 12, innen 13 bis 24. Der Ring, der gerade gilt, leuchtet
        bool spaet = n.Hour >= 12; var fa = F((int)(r * 0.17f), true); var fi = F((int)(r * 0.105f), true); for (int k = 1; k <= 12; k++) { Zahl(g, k.ToString(), fa, spaet && !Uhrzeit.H12 ? Color.FromArgb(150, White) : White, cx, cy, r * 0.75f, k * 30); if (!Uhrzeit.H12) Zahl(g, (k + 12) % 24 == 0 ? "24" : (k + 12).ToString(), fi, spaet ? z : Color.FromArgb(120, Dim), cx, cy, r * 0.53f, k * 30); }
        if (Uhrzeit.H12) C(g, Uhrzeit.Halb(n), F((int)(r * 0.15f), true), z, cx, cy + r * 0.26f); TagNacht(g, n, cx, cy - r * 0.3f, r * 0.075f, grund); Strich(g, White, r * 0.058f, cx, cy, 0, r * 0.46f, Std(n), true); Strich(g, White, r * 0.038f, cx, cy, 0, r * 0.72f, Min(n, true), true); Strich(g, z, 3, cx, cy, -r * 0.16f, r * 0.82f, Sek(n), true); Kreis(g, z, cx, cy, r * 0.045f);
    }
    static void TierUhr(Graphics g, DateTime n, float cx, float cy, float r)
    {
        bool nacht = n.Hour >= 21 || n.Hour < 6; var grund = Ton(nacht ? Color.FromArgb(30, 36, 78) : Color.FromArgb(120, 190, 235)); Kreis(g, Color.White, cx, cy, r); Kreis(g, grund, cx, cy, r - 9); var f = F((int)(r * 0.15f), true); for (int k = 1; k <= 12; k++) Zahl(g, k.ToString(), f, Color.White, cx, cy, r * 0.84f, k * 30);
        // Die Arme liegen hinter dem Tier, sonst verdecken sie um zwoelf das Gesicht. Zur vollen Stunde freut es sich
        Tier.Pfote(g, cx, cy, r * 0.76f, Min(n, true), r * 0.1f); Tier.Pfote(g, cx, cy, r * 0.56f, Std(n), r * 0.15f);
        var clip = g.Save(); Tier.Draw(g, Tier.Kind, new Tier.Pose { M = n.Minute == 0 && n.Second < 12 ? Tier.Mood.Freut : Tier.Mood.Ruhig, T = n.TimeOfDay.TotalSeconds, Blink = n.TimeOfDay.TotalSeconds % 4.3 < 0.16, OhneArme = true }, cx, cy + r * 0.44f, r / 345f); g.Restore(clip);
        double q = Sek(n); var p = Auf(cx, cy, r - 5, q); Kreis(g, Color.FromArgb(255, 96, 120), p.X, p.Y, 9); if (Uhrzeit.H12) C(g, Uhrzeit.Halb(n), F((int)(r * 0.12f), true), Color.White, cx, cy + r * 0.5f);
    }
    static void Ringe(Graphics g, DateTime n, float cx, float cy, float r)
    {
        double s = n.Second + n.Millisecond / 1000.0, m = n.Minute + s / 60, h = Uhrzeit.H12 ? n.Hour % 12 + m / 60 : n.Hour + m / 60; double[] v = { h / (Uhrzeit.H12 ? 12 : 24), m / 60, s / 60 }; Color[] c = { Color.FromArgb(255, 80, 130), Color.FromArgb(255, 200, 60), Color.FromArgb(80, 210, 255) }; if (gefaerbt) { c[0] = Painter.Misch(uhrZiel, Color.Black, 0.25); c[1] = uhrZiel; c[2] = Painter.Misch(uhrZiel, Color.White, 0.45); }
        for (int i = 0; i < 3; i++) { float q = r - 18 - i * r * 0.21f, w = r * 0.14f; var box = new RectangleF(cx - q, cy - q, 2 * q, 2 * q); using (var p = new Pen(Color.FromArgb(38, c[i]), w)) g.DrawEllipse(p, box); float a = (float)Math.Max(0.5, v[i] * 360); using (var p = new Pen(Color.FromArgb(50, c[i]), w * 1.7f)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, box, -90, a); } using (var p = new Pen(c[i], w)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, box, -90, a); } var e = Auf(cx, cy, q, a); Kreis(g, Color.White, e.X, e.Y, w * 0.22f); }
        TagNacht(g, n, cx, cy, r * 0.17f, Color.Black);
    }

    // ---- Radiowecker: sieben Segmente je Ziffer, ausgeschaltete schimmern leicht durch
    static readonly int[] Seg = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
    static void Ziffer(Graphics g, int z, float x, float y, float w, float h, Color an, Color aus)
    {
        float d = w * 0.17f, m = h / 2; int s = z < 0 ? 0 : Seg[z]; Action<int, float, float, bool> teil = delegate(int k, float ax, float ay, bool quer) { float l = (quer ? w : m) - d * 1.25f; var p = quer ? new[] { new PointF(ax, ay), new PointF(ax + d / 2, ay - d / 2), new PointF(ax + l - d / 2, ay - d / 2), new PointF(ax + l, ay), new PointF(ax + l - d / 2, ay + d / 2), new PointF(ax + d / 2, ay + d / 2) } : new[] { new PointF(ax, ay), new PointF(ax + d / 2, ay + d / 2), new PointF(ax + d / 2, ay + l - d / 2), new PointF(ax, ay + l), new PointF(ax - d / 2, ay + l - d / 2), new PointF(ax - d / 2, ay + d / 2) }; if ((s >> k & 1) != 0) using (var q = new Pen(Color.FromArgb(60, an), d * 0.9f)) { q.LineJoin = LineJoin.Round; g.DrawPolygon(q, p); } using (var b = new SolidBrush((s >> k & 1) != 0 ? an : aus)) g.FillPolygon(b, p); };
        float o = d * 0.62f; for (int runde = 0; runde < 2; runde++) for (int k = 0; k < 7; k++) { bool hell = (s >> k & 1) != 0; if (hell != (runde == 1)) continue; if (k == 0) teil(0, x + o, y, true); else if (k == 1) teil(1, x + w, y + o, false); else if (k == 2) teil(2, x + w, y + m + o, false); else if (k == 3) teil(3, x + o, y + h, true); else if (k == 4) teil(4, x, y + m + o, false); else if (k == 5) teil(5, x, y + o, false); else teil(6, x + o, y + m, true); }
    }
    static void Wecker(Graphics g, DateTime n, bool up)
    {
        Color an = Hell(Color.FromArgb(255, 44, 36)), aus = gefaerbt ? Painter.Misch(Color.Black, uhrZiel, 0.11) : Color.FromArgb(30, 8, 8), an2 = gefaerbt ? Painter.Misch(uhrZiel, Color.Black, 0.12) : Color.FromArgb(230, 60, 50), an3 = gefaerbt ? Painter.Misch(uhrZiel, Color.Black, 0.35) : Color.FromArgb(170, 50, 44); int h = Uhrzeit.H12 ? (n.Hour + 11) % 12 + 1 : n.Hour; int[] z = { Uhrzeit.H12 && h < 10 ? -1 : h / 10, h % 10, n.Minute / 10, n.Minute % 10 }; string tag = n.ToString("dddd", De), dat = n.ToString(Sp.T("d. MMMM", "d MMMM"), De); bool punkt = n.Second % 2 == 0;
        if (up)
        {
            for (int i = 0; i < 4; i++) Ziffer(g, z[i], 60 + i % 2 * 196, 80 + i / 2 * 430, 146, 320, an, aus); foreach (float x in new[] { 171f, 291f }) { Kreis(g, punkt ? Color.FromArgb(60, an) : aus, x, 455, 20); Kreis(g, punkt ? an : aus, x, 455, 13); } if (Uhrzeit.H12) for (int i = 0; i < 2; i++) T(g, i == 0 ? "AM" : "PM", F(48, true), n.Hour < 12 == (i == 0) ? an : aus, 110 + i * 160, 880); C(g, tag, Fit(g, tag, 60, true, 430), an2, 231, 980); C(g, dat, Fit(g, dat, 50, false, 430), an3, 231, 1066); return;
        }
        float hh = PrintInfo.On ? 290 : 330, y0 = PrintInfo.On ? 56 : 66; for (int i = 0; i < 4; i++) Ziffer(g, z[i], 70 + i * 226 + (i > 1 ? 74 : 0), y0, 158, hh, an, aus); foreach (float q in new[] { 0.3f, 0.7f }) { Kreis(g, punkt ? Color.FromArgb(60, an) : aus, 522, y0 + hh * q, 25); Kreis(g, punkt ? an : aus, 522, y0 + hh * q, 16); }
        if (Uhrzeit.H12) for (int i = 0; i < 2; i++) T(g, i == 0 ? "AM" : "PM", F(64, true), n.Hour < 12 == (i == 0) ? an : aus, 1080, y0 + 20 + i * 190); float tx = Uhrzeit.H12 ? 1260 : 1140; T(g, tag, Fit(g, tag, 96, true, 1890 - tx), an2, tx, 112); T(g, dat, Fit(g, dat, 74, false, 1890 - tx), an3, tx, 232);
    }

    // ---- Klappziffern: Beim Wechsel der Minute klappt die obere Haelfte nach unten
    static void Karte(Graphics g, string s, RectangleF r, int px, bool oben, float stauch)
    {
        var f = Fit(g, "00", px, true, r.Width - 30); var st = g.Save(); float my = r.Y + r.Height / 2; g.TranslateTransform(0, my); g.ScaleTransform(1, stauch); g.TranslateTransform(0, -my); g.SetClip(new RectangleF(r.X, oben ? r.Y : my, r.Width, r.Height / 2), CombineMode.Intersect); using (var p = new GraphicsPath()) { float d = 44; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), oben ? Color.FromArgb(62, 64, 72) : Color.FromArgb(40, 42, 48), oben ? Color.FromArgb(44, 46, 52) : Color.FromArgb(28, 29, 34), 90f)) g.FillPath(b, p); }
        // Als Form gezeichnet, damit die Ziffern beim Umklappen genau an ihrem Platz bleiben
        using (var p = new GraphicsPath()) using (var q = new GraphicsPath()) using (var b = new SolidBrush(Hell(White))) { p.AddString(s, f.FontFamily, (int)f.Style, f.Size, new PointF(0, 0), StringFormat.GenericTypographic); q.AddString("0", f.FontFamily, (int)f.Style, f.Size, new PointF(0, 0), StringFormat.GenericTypographic); RectangleF bp = p.GetBounds(), bq = q.GetBounds(); g.TranslateTransform(r.X + r.Width / 2 - bp.X - bp.Width / 2, my - bq.Y - bq.Height / 2); g.FillPath(b, p); } g.Restore(st);
    }
    static void Tafel(Graphics g, string neu, string alt, double t, RectangleF r, int px)
    {
        bool klappt = neu != alt && t < 0.7; Karte(g, neu, r, px, true, 1); Karte(g, klappt ? alt : neu, r, px, false, 1); if (klappt) { double p = t / 0.7; if (p < 0.5) Karte(g, alt, r, px, true, (float)Math.Max(0.02, Math.Cos(p * Math.PI))); else Karte(g, neu, r, px, false, (float)Math.Max(0.02, Math.Sin((p - 0.5) * Math.PI))); }
        using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, r.X, r.Y + r.Height / 2 - 3, r.Width, 6);
    }
    static void Klapp(Graphics g, DateTime n, bool up)
    {
        var v = n.AddMinutes(-1); double t = n.Second + n.Millisecond / 1000.0; Func<DateTime, string> st = delegate(DateTime d) { return Uhrzeit.H12 ? ((d.Hour + 11) % 12 + 1).ToString() : d.Hour.ToString("00"); }; string tag = n.ToString("dddd", De), dat = n.ToString(Sp.T("d. MMMM", "d MMMM"), De), h = Uhrzeit.Halb(n); if (h != "") tag = h + "  " + tag;
        if (up) { Tafel(g, st(n), st(v), t, new RectangleF(36, 60, 390, 380), 330); Tafel(g, n.Minute.ToString("00"), v.Minute.ToString("00"), t, new RectangleF(36, 470, 390, 380), 330); C(g, tag, Fit(g, tag, 60, true, 430), Hell(Second), 231, 910); C(g, dat, Fit(g, dat, 50, false, 430), Dim, 231, 994); return; }
        float hh = PrintInfo.On ? 350 : 402; Tafel(g, st(n), st(v), t, new RectangleF(40, 30, 470, hh), 380); Tafel(g, n.Minute.ToString("00"), v.Minute.ToString("00"), t, new RectangleF(540, 30, 470, hh), 380); T(g, tag, Fit(g, tag, 100, true, 820), Hell(Second), 1070, 104); T(g, dat, Fit(g, dat, 78, false, 820), Dim, 1070, 232);
    }

    // ---- Uhr in Worten, auf fuenf Minuten genau. Kleine Punkte zeigen die Minuten dazwischen
    static readonly string[] ZahlDe = { "zw\u00f6lf", "eins", "zwei", "drei", "vier", "f\u00fcnf", "sechs", "sieben", "acht", "neun", "zehn", "elf" }, ZahlEn = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };
    public static string InWorten(DateTime n, bool englisch)
    {
        int k = n.Minute / 5, h = n.Hour % 12, w = (h + 1) % 12; var z = englisch ? ZahlEn : ZahlDe;
        if (englisch) { string[] e = { "", "five past", "ten past", "quarter past", "twenty past", "twenty-five past", "half past", "twenty-five to", "twenty to", "quarter to", "ten to", "five to" }; return k == 0 ? "It\u2019s " + z[h] + " o\u2019clock" : "It\u2019s " + e[k] + " " + z[k > 6 ? w : h]; }
        string[] d = { "", "f\u00fcnf nach", "zehn nach", "viertel nach", "zwanzig nach", "f\u00fcnf vor halb", "halb", "f\u00fcnf nach halb", "zwanzig vor", "viertel vor", "zehn vor", "f\u00fcnf vor" }; return k == 0 ? "Es ist " + (h == 1 ? "ein" : z[h]) + " Uhr" : "Es ist " + d[k] + " " + z[k >= 5 ? w : h];
    }
    static readonly string[] StdPl = { "dwunasta", "pierwsza", "druga", "trzecia", "czwarta", "pi\u0105ta", "sz\u00f3sta", "si\u00f3dma", "\u00f3sma", "dziewi\u0105ta", "dziesi\u0105ta", "jedenasta" };
    public static string AufPolnisch(DateTime n)
    {
        int k = n.Minute / 5, h = n.Hour % 12; string j = StdPl[h], w = StdPl[(h + 1) % 12]; Func<string, string> bei = delegate(string s) { return s == "druga" ? "drugiej" : s == "trzecia" ? "trzeciej" : s.Substring(0, s.Length - 1) + "ej"; };
        string[] m = { "", "pi\u0119\u0107", "dziesi\u0119\u0107", "kwadrans", "dwadzie\u015bcia", "dwadzie\u015bcia pi\u0119\u0107" }; return "Jest " + (k == 0 ? j : k < 6 ? m[k] + " po " + bei(j) : k == 6 ? "wp\u00f3\u0142 do " + bei(w) : "za " + m[12 - k] + " " + w);
    }
    static void Worte(Graphics g, DateTime n, bool up)
    {
        string s = Sp.Art == 2 ? AufPolnisch(n) : InWorten(n, Sp.En), tz = n.Hour < 5 ? Sp.T("in der Nacht", "at night") : n.Hour < 10 ? Sp.T("am Morgen", "in the morning") : n.Hour < 12 ? Sp.T("am Vormittag", "in the morning") : n.Hour < 14 ? Sp.T("am Mittag", "at midday") : n.Hour < 18 ? Sp.T("am Nachmittag", "in the afternoon") : n.Hour < 22 ? Sp.T("am Abend", "in the evening") : Sp.T("in der Nacht", "at night"), dat = n.Uhr() + Uhrzeit.Wort + "   " + n.ToString(Sp.T("dddd, d. MMMM", "dddd, d MMMM"), De); int rest = n.Minute % 5;
        if (up) { var z = Lines(g, s, F(92, true), 420, 6); float y = 150; foreach (string q in z) { T(g, q, Fit(g, q, 92, true, 420), Hell(White), 24, y); y += 112; } T(g, tz, Fit(g, tz, 58, true, 420), gefaerbt ? Painter.Misch(uhrZiel, Color.White, 0.5) : Second, 24, y + 24); for (int i = 0; i < 4; i++) Kreis(g, i < rest ? Hell(Second) : Color.FromArgb(50, Hell(Second)), 44 + i * 44, y + 150, 11); T(g, n.ToString("dddd", De), F(46, false), Dim, 24, y + 210); T(g, n.ToString(Sp.T("d. MMMM", "d MMMM"), De), F(46, false), Dim, 24, y + 270); return; }
        var f = Fit(g, s, 172, true, 1800); T(g, s, f, Hell(White), 50, 46 + (172 - f.Size) * 0.6f); T(g, tz, F(84, true), gefaerbt ? Painter.Misch(uhrZiel, Color.White, 0.5) : Second, 56, 240); float x = 56 + W(g, tz, F(84, true)) + 60; for (int i = 0; i < 4; i++) Kreis(g, i < rest ? Hell(Second) : Color.FromArgb(50, Hell(Second)), x + i * 46, 296, 12); if (!PrintInfo.On && !Marks.Any) T(g, dat, F(48, false), Dim, 58, 366);
    }
}

static partial class Program
{
    static void PageUhr(Ui u)
    {
        u.Title(Sp.T("Gro\u00dfe Uhr", "Big clock"), 92); ComboBox fa = null; bool still = false; Action neu = delegate { if (mode != 1 && !zOn) Choose(1); rev++; zRev++; };
        u.Cmb(0, 130, 256, Look.UhrNamen, Look.UhrArt, delegate(int v) { Look.UhrArt = v; still = true; fa.SelectedIndex = Look.UhrFarbe; still = false; neu(); }); u.Cmb(266, 130, 186, new[] { Sp.T("24 Stunden", "24 hours"), Sp.T("12 Stunden (AM/PM)", "12 hours (AM/PM)") }, Uhrzeit.H12 ? 1 : 0, delegate(int v) { Uhrzeit.H12 = v == 1; rev++; zRev++; });
        fa = u.Cmb(462, 130, 178, Look.UhrFarben, Look.UhrFarbe, delegate(int v) { if (still) return; if (v == Look.UhrFarben.Length - 1) using (var cd = new ColorDialog()) { cd.FullOpen = true; cd.Color = Look.UhrEigen; if (cd.ShowDialog(fa.FindForm()) != DialogResult.OK) { still = true; fa.SelectedIndex = Look.UhrFarbe; still = false; return; } Look.UhrEigen = cd.Color; } Look.UhrFarbe = v; neu(); });
    }
}
