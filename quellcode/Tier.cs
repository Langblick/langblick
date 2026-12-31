// Das Display-Haustier: fuenf selbst gezeichnete Tiere, die auf Uhrzeit, Musik, Wetter, Waerme und Knoepfe reagieren.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

static partial class Tier
{
    public static readonly string[] Kinds = { Sp.T("Katze", "Cat"), Sp.T("Hund", "Dog"), Sp.T("Hase", "Rabbit"), Sp.T("Pinguin", "Penguin"), Sp.T("Drache", "Dragon") }, Called = { Sp.T("Deine Katze", "Your cat"), Sp.T("Dein Hund", "Your dog"), Sp.T("Dein Hase", "Your rabbit"), Sp.T("Dein Pinguin", "Your penguin"), Sp.T("Dein Drache", "Your dragon") };
    static volatile int kind = -1; static volatile string name = "";
    public static int Kind { get { if (kind < 0) Load(); return kind; } set { kind = value; Store.SetI("Tier", value); } }
    public static string Name { get { if (kind < 0) Load(); return name; } set { name = value ?? ""; Store.SetS("TierName", name); } }
    static void Load() { name = Store.S("TierName", ""); kind = Math.Max(0, Math.Min(Kinds.Length - 1, Store.I("Tier", 0))); }

    public enum Mood { Ruhig, Laeuft, Schlaeft, Tanzt, Schwitzt, Freut, Gestreichelt, Frisst, Winkt, Dreht, Rueckwaerts, Salto, Jongliert }
    public class Pose { public Mood M; public double T, Phase; public float Dir = 1; public bool Blink, Umbrella, Scarf, Glasses, OhneArme; public int Hut; public bool Brief, Ruecken; public double U; }

    // ---- Zeichnen. Nullpunkt: Mitte zwischen den Fuessen, etwa 300 Punkte hoch
    static readonly Color[] Fur = { Color.FromArgb(244, 162, 89), Color.FromArgb(206, 158, 110), Color.FromArgb(214, 206, 222), Color.FromArgb(52, 68, 108), Color.FromArgb(88, 190, 142) };
    static readonly Color[] Belly = { Color.FromArgb(255, 235, 212), Color.FromArgb(250, 234, 212), Color.FromArgb(250, 247, 252), Color.FromArgb(246, 248, 252), Color.FromArgb(244, 230, 160) };
    static readonly Color[] Deep = { Color.FromArgb(214, 120, 50), Color.FromArgb(126, 82, 54), Color.FromArgb(182, 170, 196), Color.FromArgb(36, 48, 80), Color.FromArgb(52, 140, 104) };
    static readonly Color Ink = Color.FromArgb(38, 30, 44), Pink = Color.FromArgb(246, 152, 164), Beak = Color.FromArgb(255, 170, 50);
    static void E(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - w / 2, y - h / 2, w, h); }
    static void Et(Graphics g, Color c, float x, float y, float w, float h, float a) { var s = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(a); E(g, c, 0, 0, w, h); g.Restore(s); }
    static void P(Graphics g, Color c, params float[] v) { var p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]); using (var b = new SolidBrush(c)) using (var e = new Pen(c, 10)) { e.LineJoin = LineJoin.Round; g.FillPolygon(b, p); g.DrawPolygon(e, p); } }
    static void L(Graphics g, Color c, float w, params float[] v) { var p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]); using (var e = new Pen(c, w)) { e.StartCap = e.EndCap = LineCap.Round; e.LineJoin = LineJoin.Round; if (p.Length == 2) g.DrawLines(e, p); else g.DrawCurve(e, p, 0.5f); } }
    static float Sin(double t) { return (float)Math.Sin(t); }

    static void Tail(Graphics g, int k, double t, bool wild)
    {
        float s = Sin(t * (wild ? 11 : 2.2)) * (wild ? 16 : 9); Color f = Fur[k], d = Deep[k];
        if (k == 0) { L(g, f, 22, 44, -34, 92, -40, 112 + s, -90, 98 + s * 1.6f, -136); L(g, d, 22, 104 + s * 1.4f, -122, 98 + s * 1.6f, -137); }
        else if (k == 1) { L(g, f, 24, 48, -44, 84, -70, 96 + s * 1.5f, -112); E(g, Belly[1], 96 + s * 1.5f, -114, 24, 24); }
        else if (k == 2) E(g, Color.White, 66 + s * 0.3f, -40, 46, 46);
        else if (k == 3) P(g, d, 30, -26, 78, -8, 40, -4);
        else { L(g, f, 30, 40, -34, 90, -22, 128, -44 + s * 0.5f, 142 + s * 0.4f, -78 + s); P(g, d, 142 + s * 0.4f, -112 + s, 164 + s * 0.4f, -78 + s, 122 + s * 0.4f, -80 + s); }
    }
    static void Wings(Graphics g, double t, bool wild) { float a = Sin(t * (wild ? 12 : 1.8)) * (wild ? 16 : 5); foreach (int q in new[] { -1, 1 }) { var st = g.Save(); g.TranslateTransform(q * 48, -112); g.ScaleTransform(q, 1); g.RotateTransform(a); P(g, Deep[4], 0, 0, 58, -56, 84, -24, 64, -20, 66, 6, 44, 2, 34, 22); g.Restore(st); } }
    static void Ears(Graphics g, int k, double t, bool sleep)
    {
        float w = Sin(t * 1.3) > 0.96 ? 6 : 0;
        if (k == 0) foreach (int q in new[] { -1, 1 }) { P(g, Fur[0], q * 82, -30, q * (76 + w), -98, q * 26, -66); P(g, Pink, q * 70, -46, q * (69 + w), -78, q * 44, -62); }
        else if (k == 2) { float a = sleep ? 48 : 0; Et(g, Fur[2], -38 - a * 0.5f, -118 + a, 42, 124, -10 - a - w); Et(g, Pink, -38 - a * 0.5f, -114 + a, 20, 90, -10 - a - w); var s = g.Save(); g.TranslateTransform(36, -72); g.RotateTransform(12 + a + w); E(g, Fur[2], 0, -30, 42, 84); E(g, Pink, 0, -28, 20, 56); g.TranslateTransform(4, -62); g.RotateTransform(64); E(g, Fur[2], 0, -18, 38, 66); g.Restore(s); }
        else if (k == 4) { P(g, Color.FromArgb(252, 218, 130), -56, -62, -66, -104, -34, -74); P(g, Color.FromArgb(252, 218, 130), 56, -62, 66, -104, 34, -74); foreach (int q in new[] { -1, 1 }) P(g, Deep[4], q * 88, -18, q * 122, -34 - w, q * 92, 10); P(g, Deep[4], -12, -78, 0, -104, 12, -78); }
    }
    static void Head(Graphics g, int k, Pose p, float look)
    {
        bool sleep = p.M == Mood.Schlaeft, happy = p.M == Mood.Freut || p.M == Mood.Gestreichelt || p.M == Mood.Tanzt || p.M == Mood.Frisst || p.M >= Mood.Winkt; double t = p.T; Ears(g, k, t, sleep); Color f = Fur[k], d = Deep[k], b = Belly[k];
        E(g, f, 0, 0, 196, 164);
        if (k == 0) { foreach (int q in new[] { -1, 0, 1 }) L(g, d, 9, q * 24, -76, q * 20, -54); foreach (int q in new[] { -1, 1 }) { L(g, d, 8, q * 94, -2, q * 76, 0); L(g, d, 8, q * 90, 18, q * 74, 16); } E(g, b, look, 34, 88, 56); }
        else if (k == 1) { Et(g, d, 48 + look * 0.6f, -20, 66, 74, 14); E(g, b, look, 32, 104, 68); foreach (int q in new[] { -1, 1 }) Et(g, d, q * 92, -4 + (p.M == Mood.Tanzt ? Sin(t * 9) * 8 : 0), 50, 112, q * -14); }
        else if (k == 2) E(g, b, look, 34, 92, 56);
        else if (k == 3) { E(g, b, -34 + look, 8, 88, 112); E(g, b, 34 + look, 8, 88, 112); E(g, b, look, 34, 116, 76); }
        else { E(g, b, look, 38, 116, 62); E(g, d, -14 + look, 24, 8, 8); E(g, d, 14 + look, 24, 8, 8); }
        // Augen
        foreach (int q in new[] { -1, 1 })
        {
            float x = q * 42 + look, y = -8; Color eye = k == 1 && q == 1 ? Color.FromArgb(28, 18, 20) : Ink;
            if (p.Glasses && !sleep) continue;
            if (sleep || p.Blink) L(g, eye, 7, x - 15, y + 2, x, y + 10, x + 15, y + 2);
            else if (happy) L(g, eye, 8, x - 15, y + 6, x, y - 8, x + 15, y + 6);
            else { E(g, eye, x, y, 30, 36); E(g, Color.White, x + 5, y - 8, 12, 13); E(g, Color.White, x - 6, y + 8, 6, 6); if (p.M == Mood.Schwitzt) L(g, eye, 6, x - 16, y - 28 - q * 5, x + 16, y - 28 + q * 5); }
        }
        if (p.Glasses && !sleep) { foreach (int q in new[] { -1, 1 }) { E(g, Color.FromArgb(24, 24, 34), q * 42 + look, -6, 62, 50); L(g, Color.FromArgb(150, 170, 210), 5, q * 42 + look - 16, -8, q * 42 + look - 4, -20); } L(g, Color.FromArgb(24, 24, 34), 8, -14 + look, -10, 14 + look, -10); }
        if (happy || p.M == Mood.Schwitzt || sleep) foreach (int q in new[] { -1, 1 }) E(g, Color.FromArgb(120, Pink), q * 68 + look, 24, 32, 20);
        // Nase, Schnabel, Mund
        float m = look, o = p.M == Mood.Frisst ? 8 + 8 * Sin(t * 14) : p.M == Mood.Freut || p.M == Mood.Tanzt || p.M == Mood.Salto || p.M == Mood.Jongliert ? 14 : p.M == Mood.Schwitzt ? 15 : 0;
        if (k == 3) { P(g, Beak, m - 20, 24, m + 20, 24, m, 36 + o * 0.6f); if (o > 2) P(g, Color.FromArgb(196, 78, 62), m - 9, 28, m + 9, 28, m, 32 + o * 0.4f); }
        else
        {
            float ny = k == 1 ? 14 : k == 4 ? 30 : 20; if (k == 1) E(g, Ink, m, ny, 32, 23); else if (k != 4) E(g, k == 0 ? Color.FromArgb(226, 110, 118) : Pink, m, ny, 20, 14);
            float my = ny + 14; if (o > 2) { E(g, Color.FromArgb(120, 40, 52), m, my + 8, 26, 8 + o); E(g, Pink, m, my + 11 + o * 0.35f, 18, 4 + o * 0.4f); if (p.M == Mood.Schwitzt && k != 2) E(g, Pink, m + 4, my + 24, 18, 26); } else L(g, Ink, 5, m - 18, my, m - 9, my + 8, m, my, m + 9, my + 8, m + 18, my);
            if (k == 2) { using (var q = new SolidBrush(Color.White)) g.FillRectangle(q, m - 8, my + 6, 16, 13); L(g, Color.FromArgb(200, 196, 210), 2, m, my + 7, m, my + 18); }
            if (k == 0 || k == 2) foreach (int q in new[] { -1, 1 }) { L(g, Color.FromArgb(150, Ink), 3, m + q * 46, 28, m + q * 88, 20); L(g, Color.FromArgb(150, Ink), 3, m + q * 46, 38, m + q * 88, 42); }
            if (k == 4 && p.M == Mood.Freut && Sin(t * 5) > 0) { P(g, Color.FromArgb(255, 150, 40), m - 12, my + 34, m + 12, my + 34, m + Sin(t * 20) * 6, my + 74); P(g, Color.FromArgb(255, 226, 110), m - 4, my + 36, m + 4, my + 36, m, my + 54); }
        }
    }
    // Partyhut an Silvester und Geburtstagen, Weihnachtsmuetze an Nikolaus und Weihnachten
    static void Hut(Graphics g, int art)
    {
        if (art == 1) { P(g, Color.FromArgb(240, 80, 130), -34, -70, 36, -76, 10, -156); L(g, Color.FromArgb(255, 214, 80), 8, -20, -94, 30, -98); L(g, Color.FromArgb(90, 200, 255), 8, -8, -120, 22, -122); E(g, Color.FromArgb(255, 214, 80), 10, -162, 28, 28); }
        else if (art == 2) { P(g, Color.FromArgb(214, 44, 56), -56, -66, 54, -66, 30, -118, 92, -92); E(g, Color.White, 0, -64, 138, 32); E(g, Color.White, 98, -86, 32, 32); }
    }
    static void Umschlag(Graphics g, float x, float y) { P(g, Color.FromArgb(250, 246, 236), x - 44, y - 26, x + 44, y - 26, x + 44, y + 30, x - 44, y + 30); L(g, Color.FromArgb(150, 160, 185), 5, x - 44, y - 26, x, y + 8); L(g, Color.FromArgb(150, 160, 185), 5, x, y + 8, x + 44, y - 26); E(g, Color.FromArgb(222, 66, 74), x, y + 8, 20, 20); }
    static void Tonne(Graphics g, Color c, float x, float y, float z) { var s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(z, z); var d = Mix(c, Color.Black, 0.3); E(g, Color.FromArgb(60, 0, 0, 0), 0, 2, 150, 20); P(g, c, -48, -138, 48, -138, 40, -12, -40, -12); L(g, d, 6, -16, -112, -14, -34); L(g, d, 6, 16, -112, 14, -34); P(g, d, -56, -152, 56, -152, 56, -144, -56, -144); E(g, Ink, -30, -8, 26, 26); E(g, Ink, 30, -8, 26, 26); g.Restore(s); }
    // Uhrzeiger der Haustier-Uhr: ein langer Arm mit Pfote
    public static void Pfote(Graphics g, float cx, float cy, float len, double grad, float w) { double a = (grad - 90) * Math.PI / 180; float x = cx + (float)Math.Cos(a) * len, y = cy + (float)Math.Sin(a) * len; int k = Kind; L(g, Color.FromArgb(120, Ink), w + 6, cx, cy, x, y); L(g, k == 3 ? Deep[3] : Fur[k], w, cx, cy, x, y); E(g, Color.FromArgb(120, Ink), x, y, w * 1.75f + 6, w * 1.75f + 6); E(g, Belly[k], x, y, w * 1.75f, w * 1.75f); E(g, k == 3 ? Deep[3] : Fur[k], cx, cy, w * 1.3f, w * 1.3f); }
    static void Arm(Graphics g, int k, int q, float a) { var s = g.Save(); g.TranslateTransform(q * (a > 70 ? 62 : 54), -118); g.RotateTransform(-q * a); Et(g, k == 3 ? Deep[3] : Fur[k], q * 6, 30, k == 3 ? 28 : 34, 78, 0); if (k != 3) E(g, Belly[k], q * 6, 60, 24, 20); g.Restore(s); }

    public static void Draw(Graphics g, int k, Pose p, float x, float y, float z)
    {
        var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(z, z); double t = p.T; E(g, Color.FromArgb(60, 0, 0, 0), 0, 2, p.M == Mood.Schlaeft ? 300 : 190, 26);
        if (p.M == Mood.Schlaeft)
        {
            float br = Sin(t * 1.6) * 4; if (!Steht(0)) { E(g, Color.FromArgb(112, 76, 140), 0, -12, 320, 58); E(g, Color.FromArgb(150, 108, 182), 0, -24, 292, 46); }
            if (p.Ruecken)
            {
                // Auf dem Ruecken: Bauch nach oben, Pfoten in der Luft, der Kopf haengt gemuetlich zur Seite
                if (k == 4) { var w2 = g.Save(); g.TranslateTransform(40, 26); Wings(g, 0, false); g.Restore(w2); } if (k == 2) E(g, Color.White, 132, -44, 46, 46); else if (k != 3) L(g, k == 1 ? Fur[1] : Deep[k], 22, 118, -44, 156, -40, 172, -58 + br * 2);
                foreach (int q in new[] { 0, 1 }) { float zuck = Sin(t * 0.9 + q * 2) > 0.93 ? Sin(t * 22) * 5 : 0; Et(g, k == 3 ? Beak : Deep[k], 78 + q * 34, -128 - br + q * 8 + zuck, 34, 60, 8 + q * 10); Et(g, k == 3 ? Deep[3] : Fur[k], -6 + q * 30, -122 - br - zuck, 28, 54, -14 + q * 16); }
                E(g, Fur[k], 40, -70 - br / 2, 210, 104 + br); E(g, Belly[k], 42, -92 - br, 150, 56 + br); g.TranslateTransform(-76, -74 - br / 2); g.RotateTransform(-118); g.ScaleTransform(0.8f, 0.8f); Head(g, k, p, 0); g.Restore(st); return;
            } if (k == 4) { var w = g.Save(); g.TranslateTransform(36, 26); Wings(g, 0, false); g.Restore(w); }
            if (k == 2) E(g, Color.White, 122, -66, 46, 46); E(g, Fur[k], 26, -72 - br / 2, 216, 112 + br); if (k == 0) for (int i = 0; i < 3; i++) L(g, Deep[0], 10, 34 + i * 30, -124 - br + i * 5, 38 + i * 30, -100 - br + i * 5); if (k != 2 && k != 3) L(g, k == 1 ? Fur[1] : Deep[k], 24, 124, -52, 96, -26, 40, -24); E(g, Belly[k], 0, -34, 62, 26);
            g.TranslateTransform(-62, -82 - br); g.RotateTransform(-8); g.ScaleTransform(0.86f, 0.86f); Head(g, k, p, 0); Hut(g, p.Hut); g.Restore(st); return;
        }
        if (p.M == Mood.Dreht) { float q = (float)Math.Cos(p.U * 6.5); if (Math.Abs(q) < 0.12f) q = q < 0 ? -0.12f : 0.12f; g.ScaleTransform(q, 1); }
        if (p.M == Mood.Salto) { double u = Math.Min(1, p.U % 1.9 / 1.35); g.TranslateTransform(0, -110 - (float)(4 * 66 * u * (1 - u))); g.RotateTransform((float)(360 * u) * p.Dir); g.TranslateTransform(0, 110); }
        bool dance = p.M == Mood.Tanzt, joy = p.M == Mood.Freut, walk = p.M == Mood.Laeuft; double ph = p.Phase; float bob = dance ? Math.Abs(Sin(t * 7)) * 20 : joy ? Math.Abs(Sin(t * 8)) * 46 : walk ? Math.Abs(Sin(ph)) * 7 : Sin(t * 2) * 2.5f, tilt = dance ? Sin(t * 7) * 8 : walk ? Sin(ph) * (k == 3 ? 7 : 3) : p.M == Mood.Gestreichelt ? Sin(t * 5) * 4 : 0; float look = walk ? p.Dir * 16 : Sin(t * 0.7) > 0.6 ? 10 : Sin(t * 0.7) < -0.6 ? -10 : 0;
        float lift = joy ? bob : 0, sa = walk ? Sin(ph) * 14 : 0; g.TranslateTransform(0, -lift); foreach (int q in new[] { -1, 1 }) { float up = walk ? Math.Max(0, Sin(ph + (q > 0 ? 0 : Math.PI))) * 16 : dance ? Math.Max(0, q * Sin(t * 7)) * 18 : 0; E(g, k == 3 ? Beak : k == 2 ? Fur[k] : Deep[k], q * 36 + p.Dir * (walk ? q * sa * 0.6f : 0), -10 - up, k == 2 ? 70 : 60, 32); }
        if (!joy) g.TranslateTransform(0, -bob); g.RotateTransform(tilt); var tl = g.Save(); if (walk && p.Dir > 0) g.ScaleTransform(-1, 1); Tail(g, k, t, joy || dance || p.M == Mood.Gestreichelt || p.M == Mood.Frisst); g.Restore(tl); if (k == 4) Wings(g, t, joy || dance);
        E(g, Fur[k], 0, -82, 140, 152); E(g, Belly[k], look * 0.3f, -72, k == 3 ? 108 : 90, 118); if (k == 4) for (int i = 0; i < 3; i++) L(g, Color.FromArgb(214, 192, 110), 4, -30 + i * 2, -96 + i * 26, 0, -90 + i * 26, 30 - i * 2, -96 + i * 26); if (k == 0) foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 2; i++) L(g, Deep[0], 8, q * 66, -96 + i * 26, q * 50, -94 + i * 26);
        float a1 = p.M == Mood.Dreht ? 96 : p.M == Mood.Salto ? 60 : p.M == Mood.Jongliert ? 64 + Sin(p.U * 8.5) * 16 : joy ? 116 + Sin(t * 16) * 12 : dance ? 80 + Sin(t * 7) * 56 : p.Umbrella ? 12 : walk ? 16 + sa : p.M == Mood.Frisst ? -34 : 12, a2 = p.M == Mood.Winkt ? 116 + Sin(t * 13) * 22 : p.M == Mood.Jongliert ? 64 - Sin(p.U * 8.5) * 16 : p.M == Mood.Dreht || p.M == Mood.Salto || joy ? a1 : dance ? 80 - Sin(t * 7) * 56 : p.Umbrella ? 108 : walk ? 16 - sa : p.M == Mood.Frisst ? -34 : p.M == Mood.Schwitzt ? 112 + Sin(t * 14) * 10 : 12; if (!p.OhneArme) Arm(g, k, -1, a1);
        if (p.Umbrella) { L(g, Color.FromArgb(120, 84, 60), 8, 122, -112, 62, -352); }
        g.TranslateTransform(0, -190); if (p.M == Mood.Schwitzt) g.TranslateTransform(0, Math.Abs(Sin(t * 5)) * 4); Head(g, k, p, look); Hut(g, p.Hut); if (p.Brief) Umschlag(g, look, 72); g.TranslateTransform(0, 190); if (!p.OhneArme) Arm(g, k, 1, a2);
        if (p.Scarf) { E(g, Color.FromArgb(222, 66, 74), 0, -122, 136, 34); Et(g, Color.FromArgb(196, 48, 60), 44, -88, 30, 72, -10); for (int i = 0; i < 2; i++) L(g, Color.White, 6, 33 + i * 4, -96 + i * 22, 55 + i * 4, -99 + i * 22); }
        if (p.Umbrella) { var u = g.Save(); g.TranslateTransform(60, -350); g.RotateTransform(-8); using (var b = new SolidBrush(Color.FromArgb(230, 72, 82))) g.FillPie(b, -170, -86, 340, 190, 180, 180); using (var b = new SolidBrush(Color.FromArgb(255, 196, 84))) g.FillPie(b, -62, -86, 124, 190, 180, 180); L(g, Color.FromArgb(120, 84, 60), 8, 0, -88, 0, -100); g.Restore(u); }
        if (p.M == Mood.Jongliert) for (int i = 0; i < 3; i++) { double q = (p.U * 0.75 + i / 3.0) % 1, h = q * 2 % 1; float bx = q < 0.5 ? -92 + 184 * (float)h : 92 - 184 * (float)h; Color c = new[] { Color.FromArgb(255, 90, 96), Color.FromArgb(255, 206, 60), Color.FromArgb(90, 170, 255) }[i]; float by = -150 - (float)(4 * 178 * h * (1 - h)); E(g, c, bx, by, 40, 40); E(g, Color.FromArgb(150, 255, 255, 255), bx - 7, by - 8, 11, 11); }
        if (p.M == Mood.Schwitzt) for (int i = 0; i < 3; i++) { double q = (t * 0.9 + i / 3.0) % 1; Drop(g, Color.FromArgb((int)(230 * (1 - q)), 130, 205, 255), (i - 1) * 96 + (i == 1 ? 60 : 0), -260 + (float)q * 90, 1.3f); }
        if (p.M == Mood.Frisst) { float s = (float)Math.Max(0.25, 1 - (t % 4) / 4); Et(g, Color.FromArgb(214, 150, 84), 0, -130, 52 * s, 44 * s, 10); for (int i = 0; i < 4; i++) { double q = (t * 1.6 + i / 4.0) % 1; E(g, Color.FromArgb((int)(220 * (1 - q)), 214, 150, 84), (i - 1.5f) * 26, -120 + (float)q * 80, 8, 8); } }
        g.Restore(st);
    }
    static void Drop(Graphics g, Color c, float x, float y, float z) { using (var p = new GraphicsPath()) using (var b = new SolidBrush(c)) { p.AddBezier(x, y - 16 * z, x + 4 * z, y - 6 * z, x + 10 * z, y, x + 9 * z, y + 7 * z); p.AddArc(x - 9 * z, y - 2 * z, 18 * z, 18 * z, 0, 180); p.AddBezier(x - 9 * z, y + 7 * z, x - 10 * z, y, x - 4 * z, y - 6 * z, x, y - 16 * z); g.FillPath(b, p); } }
    static void Heart(Graphics g, Color c, float x, float y, float z) { using (var p = new GraphicsPath()) using (var b = new SolidBrush(c)) { p.AddBezier(x, y + 14 * z, x - 30 * z, y - 6 * z, x - 12 * z, y - 26 * z, x, y - 8 * z); p.AddBezier(x, y - 8 * z, x + 12 * z, y - 26 * z, x + 30 * z, y - 6 * z, x, y + 14 * z); g.FillPath(b, p); } }
    static void Note(Graphics g, Color c, float x, float y, float z) { Et(g, c, x, y, 22 * z, 16 * z, -20); L(g, c, 4 * z, x + 9 * z, y - 3 * z, x + 9 * z, y - 42 * z); L(g, c, 6 * z, x + 9 * z, y - 42 * z, x + 24 * z, y - 32 * z); }

    // Bild fuer Knoepfe und Einstellungen
    public static Bitmap Portrait(int k, int size) { var b = new Bitmap(size, size, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; Draw(g, k, new Pose { M = Mood.Ruhig, T = 0.2 }, size * 0.48f, size * 0.95f, size / (k == 2 ? 392f : 336f)); } return b; }

    // ---- Verhalten
    static readonly Random rnd = new Random(); static double at = -1, target = 0.5, wait, phase; static float dir = 1; static DateTime last = DateTime.MinValue, until = DateTime.MinValue, bubbleEnd = DateTime.MinValue, nextTalk = DateTime.MinValue; static Mood forced, before; static string bubble = "";
    static DateTime wachBis = DateTime.MinValue; // wer es nachts streichelt, hat noch kurz etwas davon
    public static void Pet() { Jahr.Plus("streicheln", 1); Herz(); wachBis = DateTime.Now.AddSeconds(50); forced = Mood.Gestreichelt; until = DateTime.Now.AddSeconds(5); Say(Pick(Sp.T("Das tut gut!", "That feels good!"), Sp.T("Mehr davon!", "More of that!"), Sp.T("Sch\u00f6n, dass du da bist.", "Nice to see you.")), 5); Freund(5); }
    public static void Feed() { Jahr.Plus("leckerli", 1); Herz(); wachBis = DateTime.Now.AddSeconds(50); forced = Mood.Frisst; until = DateTime.Now.AddSeconds(8); Say(Pick(Sp.T("Mjam!", "Yum!"), Sp.T("Lecker!", "Tasty!"), Sp.T("Danke!", "Thank you!")), 7); Freund(8); }
    // ---- Kunststuecke: Mit jedem Streicheln und Fuettern wird es zutraulicher und lernt dazu. Es verlernt nie etwas und ist nie traurig.
    static readonly Mood[] Kunst = { Mood.Winkt, Mood.Dreht, Mood.Rueckwaerts, Mood.Salto, Mood.Jongliert }; static readonly int[] Ab = { 1, 4, 9, 15, 22, 30 };
    public static readonly string[] KunstName = { Sp.T("Winken", "Waving"), Sp.T("Pirouette", "Pirouette"), Sp.T("Moonwalk", "Moonwalk"), Sp.T("Salto", "Somersault"), Sp.T("Jonglieren", "Juggling"), Sp.T("Auf dem R\u00fccken schlafen", "Sleeping on its back") };
    static int freund = -1, folgt = -1; static bool neu; static DateTime gezaehlt = DateTime.MinValue, folgtBis = DateTime.MinValue, kunstAb = DateTime.MinValue, naechste = DateTime.MinValue;
    public static int Punkte { get { if (freund < 0) freund = Math.Max(0, Store.I("TierFreund", 0)); return freund; } }
    public static int Gelernt { get { int n = 0; while (n < Ab.Length && Punkte >= Ab[n]) n++; return n; } }
    public static string Stand { get { int g = Gelernt; return g == 0 ? Sp.T("Streichle oder f\u00fcttere es, dann lernt es Kunstst\u00fccke.", "Stroke or feed it and it will learn tricks.") : Sp.T("Kann schon: ", "Already knows: ") + string.Join(", ", new List<string>(KunstName).GetRange(0, g).ToArray()) + (g < Ab.Length ? Sp.T(". Da kommt noch mehr!", ". More to come!") : Sp.T(". Alles gelernt!", ". Learned everything!")); } }
    static void Freund(int sek)
    {
        var n = DateTime.Now; int vor = Gelernt; if ((n - gezaehlt).TotalSeconds >= 12 && vor < Ab.Length)
        {
            // Hoechstens zwoelf Punkte am Tag, damit es ein paar Tage etwas zu entdecken gibt
            gezaehlt = n; int tag = Muell.Num(n), heute = Store.I("TierTag", 0) == tag ? Store.I("TierHeute", 0) : 0; if (heute < 12) { Store.SetI("TierTag", tag); Store.SetI("TierHeute", heute + 1); freund = Punkte + 1; Store.SetI("TierFreund", freund); }
        }
        int g = Gelernt; neu = g > vor; if (neu) folgt = g - 1; else if (g > 0 && rnd.Next(2) == 0) folgt = rnd.Next(Math.Min(g, Kunst.Length)); else return; folgtBis = n.AddSeconds(sek + 20);
    }
    public static void Zeig() { wachBis = DateTime.Now.AddSeconds(50); int g = Math.Min(Gelernt, Kunst.Length); until = DateTime.Now; if (g == 0) { Say(Sp.T("Streichel mich erst mal!", "Stroke me first!"), 5); return; } neu = false; folgt = reihe++ % g; folgtBis = DateTime.Now.AddSeconds(20); } static int reihe;
    static void Los(int i, DateTime n)
    {
        folgt = -1; if (neu) { neu = false; Say(Sp.T("Schau, was ich kann: ", "Look what I can do: ") + KunstName[i] + "!", 7); if (i >= Kunst.Length) return; } else if (rnd.Next(2) == 0) Say(Pick(Sp.T("Schau mal!", "Watch this!"), "Tadaa!", Sp.T("Kannst du das auch?", "Can you do that too?")), 5);
        forced = Kunst[i]; kunstAb = n; until = n.AddSeconds(i == 0 ? 4 : i == 1 ? 3.9 : i == 2 ? 6 : i == 3 ? 3.7 : 7); naechste = until.AddSeconds(70 + rnd.Next(110));
    }
    // ---- Das Haustier bringt Meldungen: 0 mit Brief, 1 mit Muelltonne, 2 nur ein Gruss
    static int bArt; static string bTitel = "", bText = ""; static Color bFarbe; static bool bNeu; static float bVon; static DateTime bStart = DateTime.MinValue, bEnde = DateTime.MinValue;
    public static bool Da { get { return DateTime.Now < bEnde; } }
    // Was bei Musik zu sehen ist: 0 wie gewaehlt, 1 Tier tanzt immer, 2 Tier schaut ab und zu vorbei, 3 nur die Musik. Gilt nur fuer die Haustier- und die Musik-Ansicht
    public static readonly string[] MusikWahl = { Sp.T("nichts umschalten", "don't switch"), Sp.T("Haustier tanzt die ganze Zeit", "pet dances all the time"), Sp.T("Musik, das Haustier schaut ab und zu vorbei", "music, the pet drops by now and then"), Sp.T("nur die Musik, ohne Haustier", "music only, no pet"), Sp.T("jedes Lied kurz zeigen, dann wieder deine Ansicht", "show each song briefly, then your view again") }; static DateTime lief = DateTime.MinValue;
    public static int BeiMusik(int v) { return BeiMusik(v, DateTime.Now); }
    // Zu Beginn jedes Liedes kurz Titel und Bild, danach die gewaehlte Ansicht. Wer die Musik selbst gewaehlt hat, sieht dazwischen das Haustier
    const int LiedSek = 15; static string lied = ""; static DateTime liedAb = DateTime.MinValue;
    static int Kurz(int v, DateTime n)
    {
        if (v == 7 || v == 17 || v >= 20 && v != 23 && v != 24 && v != 25 && v != 27 && v != 28 || Game.Running) return v; bool an = Music.Playing && Music.Title != "";
        if (an) { string s = Music.Title + "|" + Music.Artist; if (s != lied || (n - lief).TotalSeconds > 60) { lied = s; liedAb = n; } lief = n; } double seit = (n - liedAb).TotalSeconds; return an && seit >= 0 && seit < LiedSek ? 11 : v == 11 ? 23 : v;
    }
    public static int BeiMusik(int v, DateTime n)
    {
        int w = Store.I("TierMusik", 0); if (w == 4) return Kurz(v, n); if (v != 23 && v != 11) return v; if (w == 0) return v; if (Music.Playing && Music.Title != "") lief = n; double her = (n - lief).TotalSeconds; if (her < 0 || her > 8) return v; // kurze Pausen zwischen zwei Liedern zaehlen mit
        return w == 1 || n < until ? 23 : w == 3 ? 11 : n.TimeOfDay.TotalSeconds % 240 < 25 ? 23 : 11;
    }
    public static void Melden(int art, string titel, string text, Color c, int sek)
    {
        if (!Store.B("TierBote", true) || Look.Simple) { Alert.Show(titel, text, c, sek); return; } bool hier = Program.Showing(23); bNeu = !hier; bVon = at < 0 ? 0.45f : (float)at; bArt = art; bTitel = titel; bText = text; bFarbe = c; bStart = DateTime.Now; bEnde = bStart.AddSeconds(sek);
    }
    static int Kopfputz(DateTime n)
    {
        if (!Party.Enabled) return 0; if (n.Month == 12 && n.Day == 31 || n.Month == 1 && n.Day == 1) return 1; if (n.Month == 12 && (n.Day == 6 || n.Day >= 24 && n.Day <= 26)) return 2; var f = Party.Today(n); return f != null && f.Kind == Party.Kind.Balloon ? 1 : 0;
    }
    static string Pick(params string[] s) { return s[rnd.Next(s.Length)]; }
    static void Say(string s, int sec) { bubble = s; bubbleEnd = DateTime.Now.AddSeconds(sec); nextTalk = DateTime.Now.AddSeconds(sec + 60 + rnd.Next(120)); }
    static bool Bedtime(DateTime n) { if (n.Month == 12 && n.Day == 31 || n.Month == 1 && n.Day == 1 && n.Hour < 3) return false; /* an Silvester bleibt es wach */ return n.Hour >= 22 || n.Hour < 7; }
    public static bool Wet(int c) { return c >= 51 && c <= 67 || c >= 80 && c <= 82 || c >= 95; } public static bool Snow(int c) { return c >= 71 && c <= 77 || c == 85 || c == 86; }
    static Mood Feel(DateTime n)
    {
        if (n < until) return forced; double hot = Math.Max(Sensors.Cpu, Sensors.Gpu); if (Program.JustDone) return Mood.Freut; if (hot >= (before == Mood.Schwitzt ? 77 : 82)) return Mood.Schwitzt; if (Music.Playing && Music.Title != "") return Mood.Tanzt; if (Bedtime(n) && n > wachBis) return Mood.Schlaeft; return Mood.Ruhig;
    }
    static void Greet(Mood m, DateTime n)
    {
        if (m == Mood.Schwitzt) Say(Sp.T("Puh, ist der PC warm!", "Phew, the PC is warm!"), 7); else if (m == Mood.Tanzt) Say(Pick(Sp.T("Das Lied mag ich!", "I like this song!"), Sp.T("Tanz mit!", "Dance with me!")), 5); else if (m == Mood.Freut) Say(Sp.T("Der Druck ist fertig!", "The print is done!"), 9); else if (m == Mood.Schlaeft) Say(Sp.T("Gute Nacht!", "Good night!"), 4); else if (before == Mood.Schlaeft && m == Mood.Ruhig) Say(Sp.T("Guten Morgen!", "Good morning!"), 7);
    }
    static void Chat(DateTime n)
    {
        var w = Weather.Now; string mu = Muell.Due(n); if (nextTalk == DateTime.MinValue) { Say(Name == "" ? Sp.T("Hallo!", "Hello!") : Sp.T("Hallo, ich bin ", "Hello, I'm ") + Name + "!", 6); return; }
        if (mu != "" && rnd.Next(2) == 0) { Say(Sp.T("Denk an die Tonne!", "Don't forget the bin!"), 7); return; } if (w != null && Wet(w.Code) && rnd.Next(2) == 0) { Say(Sp.T("Es regnet drau\u00dfen.", "It's raining outside."), 6); return; } if (w != null && w.Temp < 0 && rnd.Next(2) == 0) { Say(Sp.T("Brr, ist das kalt.", "Brr, it's cold."), 6); return; }
        if (n.Month == 12 && n.Day == 31 && rnd.Next(2) == 0) { Say(n.Hour >= 18 ? Pick(Sp.T("Gleich knallt es!", "Fireworks soon!"), Sp.T("Guten Rutsch!", "Happy New Year's Eve!")) : Sp.T("Heute ist Silvester!", "It's New Year's Eve!"), 6); return; } if (n.Month == 1 && n.Day == 1 && rnd.Next(2) == 0) { Say(Sp.T("Frohes neues Jahr!", "Happy New Year!"), 6); return; }
        Say(n.Hour == 12 ? Sp.T("Mittagspause?", "Lunch break?") : n.Hour >= 20 ? Pick(Sp.T("Bald ist Schlafenszeit.", "Almost bedtime."), Sp.T("Sch\u00f6ner Abend.", "Lovely evening.")) : Pick(Sp.T("Trinkst du auch genug?", "Are you drinking enough?"), Sp.T("Mal kurz strecken?", "Time for a stretch?"), Sp.T("Was machen wir heute?", "What are we doing today?"), Sp.T("Ich pass hier auf.", "I'm keeping watch."), Sp.T("Sch\u00f6nen ", "Have a nice ") + (n.DayOfWeek == DayOfWeek.Friday ? Sp.T("Freitag!", "Friday!") : Sp.T("Tag noch!", "day!"))), 6);
    }

    static Color Mix(Color a, Color b, double k) { k = Math.Max(0, Math.Min(1, k)); return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }
    static readonly CultureInfo De = Sp.Kultur;
    static Bitmap ground; static string groundKey = "";
    // Zwischenspeicher fuer das zweite Display, wenn es anders herum steht
    static Bitmap ground2; static string groundKey2 = ""; public static void Tausch() { { var t = ground; ground = ground2; ground2 = t; } { var t = groundKey; groundKey = groundKey2; groundKey2 = t; } }
    static void Ground(int W, int H, float gy, DateTime n, bool gray, bool snow)
    {
        double h = n.Hour + n.Minute / 60.0, day = h < 6 || h > 21 ? 0 : h < 8 ? (h - 6) / 2 : h > 18.5 ? (21 - h) / 2.5 : 1, red = Math.Max(0, 1 - Math.Abs(h - 7) / 1.2) + Math.Max(0, 1 - Math.Abs(h - 19.4) / 1.6); string key = W + "/" + n.Hour + ":" + n.Minute / 5 + gray + snow; if (ground != null && key == groundKey) return; if (ground != null) ground.Dispose(); groundKey = key;
        Color top = Mix(Color.FromArgb(12, 16, 44), gray ? Color.FromArgb(108, 126, 150) : Color.FromArgb(66, 144, 220), day), bot = Mix(Mix(Color.FromArgb(38, 42, 92), gray ? Color.FromArgb(168, 182, 198) : Color.FromArgb(172, 220, 246), day), Color.FromArgb(255, 156, 112), gray ? 0 : red * 0.8);
        ground = new Bitmap(W, H, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(ground))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; using (var b = new LinearGradientBrush(new RectangleF(0, -1, W, gy + 2), top, bot, 90f)) g.FillRectangle(b, 0, 0, W, gy + 1); var r = new Random(7);
            if (day < 0.4 && !gray) for (int i = 0; i < 70; i++) E(g, Color.FromArgb((int)((60 + r.Next(170)) * (1 - day * 2.5)), 255, 255, 255), (float)r.NextDouble() * W, (float)r.NextDouble() * gy * 0.8f, 2 + r.Next(4), 2 + r.Next(4));
            Color g1 = snow ? Color.FromArgb(150, 176, 210) : Color.FromArgb(104, 178, 96), g2 = snow ? Color.FromArgb(172, 195, 224) : Color.FromArgb(78, 152, 78); double dark = 0.35 + 0.65 * day; g1 = Mix(Color.FromArgb(14, 20, 44), g1, dark); g2 = Mix(Color.FromArgb(10, 16, 36), g2, dark);
            for (int i = 0; i < W / 300 + 2; i++) E(g, g1, i * 320 + (i % 2) * 60, gy + 46, 560, 190 + (i * 53) % 70); using (var b = new SolidBrush(g2)) g.FillRectangle(b, 0, gy, W, H - gy); for (int i = 0; i < W / 14; i++) { float x = (float)r.NextDouble() * W, y = gy + 8 + (float)r.NextDouble() * Math.Max(10, H - gy - 14); L(g, Mix(g2, snow ? Color.White : Color.FromArgb(140, 206, 112), 0.5 * dark), 3, x, y, x + r.Next(-4, 5), y - 9); }
        }
    }
    public static Bitmap Frame(DateTime n)
    {
        int W = Lage.W, H = Lage.H; bool up = Lage.Hoch; bool fort = Fort; double dt = Math.Max(0, Math.Min(0.3, (n - last).TotalSeconds)); if (!fort) last = n; if (kind < 0) Load(); int k = kind; var w = Weather.Now; int code = w == null ? 0 : w.Code; bool wet = Wet(code), snow = Snow(code);
        if (fort) return Leer(n, w, up, wet, snow, code); // gerade zu Besuch auf dem anderen Display
        bool da = n < bEnde; var m = Feel(n); if (da) m = bArt == 2 ? Mood.Freut : Mood.Ruhig; else if (m != before) { Greet(m, n); before = m; } else if (m == Mood.Ruhig && n > nextTalk) Chat(n);
        // Kunststuecke: gleich nach dem Streicheln oder ab und zu von selbst
        if (!da && n >= until && folgt >= 0) { if (n > folgtBis) { folgt = -1; neu = false; } else if (m == Mood.Ruhig || m == Mood.Schlaeft) { Los(folgt, n); m = before = Feel(n); } }
        else if (m == Mood.Ruhig && !da && Gelernt > 0) { if (naechste == DateTime.MinValue) naechste = n.AddSeconds(50); else if (n > naechste) { Los(rnd.Next(Math.Min(Gelernt, Kunst.Length)), n); m = before = Feel(n); } }
        bool mond = m == Mood.Rueckwaerts; if (mond) { double ab = at < 0 ? 0.45 : at; if (dir > 0 && ab < 0.08 || dir < 0 && ab > 0.92) dir = -dir; at = Math.Max(0.03, Math.Min(0.97, ab - dir * dt * (up ? 0.16 : 0.065))); target = at; phase += dt * 8; m = Mood.Laeuft; }
        // Umherlaufen, dazwischen stehen bleiben
        if (at < 0) at = 0.45; if (m == Mood.Ruhig && !da && gang == 0) { if (Math.Abs(target - at) < 0.01) { wait -= dt; if (wait <= 0) { target = 0.05 + rnd.NextDouble() * 0.9; wait = 4 + rnd.NextDouble() * 10; } } else { dir = target > at ? 1 : -1; at += dir * dt * (up ? 0.22 : 0.075) * (k == 3 ? 0.7 : 1); phase += dt * 9; if (dir > 0 && at > target || dir < 0 && at < target) at = target; m = Mood.Laeuft; } }
        float gy = up ? 1500 : 404, z = up ? 1.12f : 1.0f, x = up ? 170 + (float)at * 122 : 190 + (float)at * 1000; bool brolly = !da && wet && (m == Mood.Ruhig || m == Mood.Laeuft); if (brolly) { if (up) { z = 0.95f; x -= 40; } else z = 0.86f; } if (up && Lage.Ende < 1920) gy -= 30;
        if (da)
        {
            // Hereinlaufen, stehen bleiben, am Ende wieder hinaus. War es schon im Bild, bleibt es danach einfach da.
            double u = (n - bStart).TotalSeconds, rest = (bEnde - n).TotalSeconds; float ziel = up ? (bArt == 1 ? 170 : 231) : 330, weg = up ? -190 : -240, von = bNeu ? weg : up ? 170 + bVon * 122 : 190 + bVon * 1000;
            if (u < 1.8) { x = von + (ziel - von) * (float)(u / 1.8); dir = ziel >= von ? 1 : -1; m = Mood.Laeuft; phase += dt * 11; } else if (rest < 1.5 && bNeu) { x = ziel + (weg - ziel) * (float)(1 - rest / 1.5); dir = -1; m = Mood.Laeuft; phase += dt * 11; } else { x = ziel; dir = 1; if (!bNeu) at = target = up ? 0.5 : 0.14; }
        }
        if (!da && Schritt(dt, up, ref x, n)) m = Mood.Laeuft;
        else if (!da && m == Mood.Schlaeft && Steht(0))
        {
            // Zum Schlafen geht es in sein Koerbchen
            double kb = KorbAt(up); if (Math.Abs(at - kb) > 0.012) { dir = kb > at ? 1 : -1; at += dir * dt * (up ? 0.22 : 0.075); phase += dt * 9; if (dir > 0 && at > kb || dir < 0 && at < kb) at = kb; m = Mood.Laeuft; } target = at; x = up ? 170 + (float)at * 122 : 190 + (float)at * 1000; if (up && m == Mood.Schlaeft) x = 172;
        }
        if (neuDa >= 0 && !da) { neuDa = -1; forced = Mood.Freut; until = n.AddSeconds(5); Say(Pick(Sp.T("F\u00fcr mich? Danke!", "For me? Thank you!"), Sp.T("Oh, wie sch\u00f6n!", "Oh, how lovely!")), 6); }
        double t = n.TimeOfDay.TotalSeconds; var pose = new Pose { U = (n - kunstAb).TotalSeconds, Ruecken = m == Mood.Schlaeft && Gelernt >= Ab.Length && n.Minute / 10 % 2 == 0, Hut = Kopfputz(n), Brief = da && bArt == 0, M = m, T = t, Phase = phase, Dir = dir, Blink = t % 4.3 < 0.16, Umbrella = brolly, Scarf = m != Mood.Schlaeft && w != null && w.Temp < 5, Glasses = m != Mood.Schlaeft && m != Mood.Schwitzt && w != null && w.Temp >= 22 && code <= 1 && n.Hour > 8 && n.Hour < 19 };
        Ground(W, H, gy - 14, n, wet || snow || code == 3 || code == 45 || code == 48, snow); var b = new Bitmap(W, H, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b))
        {
            g.DrawImage(ground, new Rectangle(0, 0, W, H)); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; if (!da && !wet && !snow && code <= 2) { bool nacht = n.Hour >= 20 || n.Hour < 6 || n.Hour < 7 && (n.Month < 4 || n.Month > 9); float sx = up ? 356 : 1240, sy = up ? 560 : 86; if (nacht) { Gestirn.Schein(g, Color.FromArgb(210, 220, 255), sx, sy, 130, 110); E(g, Color.FromArgb(238, 238, 214), sx, sy, 92, 92); E(g, Color.FromArgb(214, 214, 190), sx - 16, sy - 12, 20, 18); E(g, Color.FromArgb(214, 214, 190), sx + 18, sy + 14, 14, 13); } else { Gestirn.Sonne(g, sx, sy, 44, n.Hour < 8 || n.Hour >= 18 ? 0.35 : 0.8, n.TimeOfDay.TotalSeconds); } }
            if (wet) for (int i = 0; i < 46; i++) { double q = (t * 1.5 + i * 0.137) % 1; float rx = (i * 211 % (W + 80)) - (float)q * 40; L(g, Color.FromArgb(150, 190, 220, 255), 3, rx, (float)q * gy, rx - 6, (float)q * gy + 22); } else if (snow) for (int i = 0; i < 60; i++) { double q = (t * 0.16 + i * 0.137) % 1; E(g, Color.FromArgb(230, 255, 255, 255), (i * 173 % W) + Sin(t + i) * 12, (float)q * gy, 6 + i % 6, 6 + i % 6); }
            DekoHinten(g, n, up, gy); string mu = da ? "" : Muell.Due(n); if (mu != "") Tonne(g, Muell.Tint(mu), up ? 398 : 1262, gy, up ? 0.8f : 0.95f);
            Draw(g, k, pose, x, gy, z); DekoVorn(g, n, up, gy, x, m == Mood.Laeuft, dt, false); if (da && bArt == 1) Tonne(g, bFarbe, x + (up ? 150 : 172), gy, up ? 0.95f : 1.1f);
            // Kleine Zeichen ueber dem Kopf
            float hx = x + 120 * z, hy = gy - 270 * z; if (m == Mood.Schlaeft) for (int i = 0; i < 3; i++) { double q = (t * 0.3 + i / 3.0) % 1; using (var zf = new Font("Segoe UI", 28 + (float)q * 34, FontStyle.Bold, GraphicsUnit.Pixel)) using (var zb = new SolidBrush(Color.FromArgb((int)(240 * Math.Sin(q * Math.PI)), 255, 255, 255))) g.DrawString("Z", zf, zb, x - 40 + (float)q * 120, gy - 190 * z - (float)q * 130); }
            if (m == Mood.Tanzt) for (int i = 0; i < 3; i++) { double q = (t * 0.45 + i / 3.0) % 1; Note(g, Color.FromArgb((int)(235 * Math.Sin(q * Math.PI)), Tech.Accent(i == 1)), x + (i - 1) * 150 + (i == 1 ? 60 : 0) + Sin(t * 3 + i) * 12, hy + 60 - (float)q * 130, 1.4f); }
            if (m == Mood.Gestreichelt) for (int i = 0; i < 4; i++) { double q = (t * 0.6 + i / 4.0) % 1; Heart(g, Color.FromArgb((int)(240 * Math.Sin(q * Math.PI)), 255, 96, 120), x + (i - 1.5f) * 70, hy + 40 - (float)q * 110, 1.3f); }
            if (da) { Botschaft(g, n, up); return b; } if (n < bubbleEnd && bubble != "") Bubble(g, bubble, x, gy - (brolly ? 440 : 300) * z, up); Info(g, n, w, up);
        }
        return b;
    }
    static Bitmap Leer(DateTime n, Weather.Data w, bool up, bool wet, bool snow, int code)
    {
        int W = Lage.W, H = Lage.H; float gy = up ? 1500 - (Lage.Ende < 1920 ? 30 : 0) : 404; Ground(W, H, gy - 14, n, wet || snow || code == 3 || code == 45 || code == 48, snow); var b = new Bitmap(W, H, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) { g.DrawImage(ground, new Rectangle(0, 0, W, H)); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; DekoHinten(g, n, up, gy); Zettel(g, up, gy); DekoVorn(g, n, up, gy, -999, false, 0, true); Info(g, n, w, up); } return b;
    }
    static void Botschaft(Graphics g, DateTime n, bool up)
    {
        float breit = up ? 430 : 1230; Func<Font, Func<string, float>> mass = delegate(Font f) { return delegate(string q) { return g.MeasureString(q, f, 9999, StringFormat.GenericTypographic).Width; }; };
        using (var a = new Font("Segoe UI", up ? 62 : 92, FontStyle.Bold, GraphicsUnit.Pixel)) using (var c = new Font("Segoe UI", up ? 44 : 54, FontStyle.Bold, GraphicsUnit.Pixel)) using (var s = new SolidBrush(Color.FromArgb(170, 10, 16, 40))) using (var w = new SolidBrush(Color.White)) using (var h = new SolidBrush(bArt == 0 ? Color.FromArgb(255, 224, 110) : Mix(Muell.Hell(bFarbe), Color.White, 0.25)))
        {
            var kopf = Lage.Wrap(mass(a), bTitel, breit, up ? 3 : 1); var text = bText == "" ? new List<string>() : Lage.Wrap(mass(c), bText, breit, up ? 9 : 3); float la = a.Size * 1.22f, lc = c.Size * 1.24f, y = up ? 130 : Math.Max(24, (462 - kopf.Count * la - text.Count * lc) / 2 - 16);
            Action<string, Font, Brush> zeile = delegate(string q, Font f, Brush b) { float x = up ? 231 - mass(f)(q) / 2 : 660; g.DrawString(q, f, s, x + 3, y + 4, StringFormat.GenericTypographic); g.DrawString(q, f, b, x, y, StringFormat.GenericTypographic); };
            foreach (string q in kopf) { zeile(q, a, h); y += la; } y += up ? 24 : 6; foreach (string q in text) { zeile(q, c, w); y += lc; }
        }
    }
    static void Bubble(Graphics g, string s, float x, float top, bool up)
    {
        using (var f = new Font("Segoe UI", up ? 38 : 40, FontStyle.Bold, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(Ink))
        {
            Func<string, float> wd = delegate(string q) { return g.MeasureString(q, f, 9999, StringFormat.GenericTypographic).Width; }; var l = Lage.Wrap(wd, s, up ? 370 : 330, 3); float w = 0; foreach (string q in l) w = Math.Max(w, wd(q)); float bw = w + 52, bh = l.Count * 48 + 30, bx, by;
            if (up) { bx = Math.Max(14, Math.Min(448 - bw, x - bw / 2)); by = top - bh - 34; P(g, Color.White, x - 16, by + bh - 6, x + 16, by + bh - 6, x + 6, by + bh + 22); } else { bool left = x > 800; bx = left ? x - 150 - bw : x + 150; by = 46; if (left) P(g, Color.White, bx + bw - 6, by + bh / 2 - 12, bx + bw - 6, by + bh / 2 + 14, bx + bw + 24, by + bh / 2 + 22); else P(g, Color.White, bx + 6, by + bh / 2 - 12, bx + 6, by + bh / 2 + 14, bx - 24, by + bh / 2 + 22); }
            Painter.Round(g, Color.White, new RectangleF(bx, by, bw, bh), 40); for (int i = 0; i < l.Count; i++) g.DrawString(l[i], f, ink, bx + (bw - wd(l[i])) / 2, by + 12 + i * 48, StringFormat.GenericTypographic);
        }
    }
    static void Info(Graphics g, DateTime n, Weather.Data w, bool up)
    {
        string z = n.Uhr(), d = n.ToString(up ? Sp.T("ddd, d. MMMM", "ddd, d MMMM") : Sp.T("dddd, d. MMMM", "dddd, d MMMM"), De), t = w == null ? Name : Math.Round(Mass.Aussen(w.Temp)).ToString("0").Replace("-0", "0") + "\u00b0  " + Weather.Word(w.Code); float cx = up ? 231 : 1620;
        using (var a = new Font("Segoe UI", up ? 156 : 176, FontStyle.Bold, GraphicsUnit.Pixel)) using (var c = new Font("Segoe UI", up ? 44 : 46, FontStyle.Bold, GraphicsUnit.Pixel)) { if (up) { Mid(g, z, a, cx, 40, 430); Mid(g, d, c, cx, 240, 420); Mid(g, t, c, cx, 302, 420); if (Name != "" && w != null) Mid(g, Name, c, cx, 1560, 420); Look.Under(g); } else { Mid(g, z, a, cx, 40, 540); Mid(g, d, c, cx, 252, 540); Mid(g, t, c, cx, 316, 540); if (PrintInfo.On) PrintInfo.Line(g, 1390, 404, 34, 480); else if (Name != "" && w != null) Mid(g, Name, c, cx, 392, 540); } }
    }
    static void Mid(Graphics g, string s, Font f, float cx, float y, float max)
    {
        if (s == "") return; float w = g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width, q = Math.Min(1, max / Math.Max(1, w)); var st = g.Save(); g.TranslateTransform(cx, y + f.Size * (1 - q) * 0.6f); g.ScaleTransform(q, q); using (var k = new SolidBrush(Color.FromArgb(150, 10, 16, 40))) using (var b = new SolidBrush(Color.White)) { g.DrawString(s, f, k, -w / 2 + 3, 4, StringFormat.GenericTypographic); g.DrawString(s, f, b, -w / 2, 0, StringFormat.GenericTypographic); } g.Restore(st);
    }
}
