// Das Zuhause vom Haustier: Fuers Streicheln und Fuettern gibt es Herzen, damit richtet man ihm etwas ein. Es geht nie etwas verloren.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

static partial class Tier
{
    public static readonly string[] Dinge = { Sp.T("K\u00f6rbchen", "Basket"), Sp.T("Blumenbeet", "Flower bed"), "Ball", Sp.T("Laterne", "Lantern"), Sp.T("Lichterkette", "Fairy lights"), Sp.T("Teich", "Pond"), Sp.T("Apfelbaum", "Apple tree"), Sp.T("H\u00e4uschen", "Little house") }; public static readonly int[] Preis = { 5, 10, 15, 20, 30, 40, 55, 75 };
    public const int AmTag = 20; static DateTime herzAm = DateTime.MinValue; static int herzen = -1; static string wo; static volatile int neuDa = -1;
    // Wer schon Kunststuecke gesammelt hat, faengt mit diesen Punkten an, dazu ein kleines Startgeschenk
    public static int Herzen { get { if (herzen < 0) herzen = Math.Max(0, Store.I("TierHerzen", Punkte + 10)); return herzen; } private set { herzen = value; Store.SetI("TierHerzen", value); } }
    public static int Heute { get { return Store.I("HerzTag", 0) == Muell.Num(DateTime.Today) ? Store.I("HerzHeute", 0) : 0; } }
    static void Herz() { var n = DateTime.Now; if ((n - herzAm).TotalSeconds < 6) return; int h = Heute; if (h >= AmTag) return; herzAm = n; Store.SetI("HerzTag", Muell.Num(n)); Store.SetI("HerzHeute", h + 1); Herzen = Herzen + 1; }
    public static void Geschenk(int n) { Herzen = Herzen + n; }
    // Je Ding eine Ziffer: - nicht da, 0 weggeraeumt, 1 Display 1, 2 Display 2, 3 beide
    static string Wo { get { if (wo == null) { string s = Store.S("TierDinge", ""); wo = s.Length == Dinge.Length ? s : (s + new string('-', Dinge.Length)).Substring(0, Dinge.Length); } return wo; } }
    public static bool Hat(int i) { return Wo[i] != '-'; } public static int Platz(int i) { return Hat(i) ? Wo[i] - '0' : 0; } public static void Stell(int i, int p) { var c = Wo.ToCharArray(); c[i] = (char)('0' + p); wo = new string(c); Store.SetS("TierDinge", wo); Marks.Kick = true; }
    public static bool Holen(int i) { if (Hat(i) || Herzen < Preis[i]) return false; Herzen = Herzen - Preis[i]; Stell(i, 3); neuDa = i; return true; }
    static bool Steht(int i) { int p = Platz(i); return p != 0 && (!Program.Getrennt || (p & (Program.ZDraw ? 2 : 1)) != 0); }

    // ---- Zeichnen. x ist die Mitte, y der Boden
    static void Rund(Graphics g, Color c, float x, float y, float w, float h, float r) { Painter.Round(g, c, new RectangleF(x, y, w, h), r); }
    static void Korb(Graphics g, float x, float y, float z, bool vorn) { Color a = Color.FromArgb(176, 122, 72), b = Color.FromArgb(140, 92, 50); if (!vorn) { E(g, b, x, y - 34 * z, 236 * z, 74 * z); E(g, Color.FromArgb(232, 120, 120), x, y - 30 * z, 204 * z, 54 * z); return; } using (var p = new GraphicsPath()) { p.AddBezier(x - 122 * z, y - 38 * z, x - 112 * z, y + 26 * z, x + 112 * z, y + 26 * z, x + 122 * z, y - 38 * z); p.AddBezier(x + 122 * z, y - 38 * z, x + 70 * z, y - 2 * z, x - 70 * z, y - 2 * z, x - 122 * z, y - 38 * z); using (var s = new SolidBrush(a)) g.FillPath(s, p); var st = g.Save(); g.SetClip(p, CombineMode.Intersect); for (int i = -5; i <= 5; i++) L(g, b, 4 * z, x + i * 24 * z, y - 40 * z, x + (i * 24 + 10) * z, y + 20 * z); g.Restore(st); } }
    static void Beet(Graphics g, float x, float y, float z, DateTime n)
    {
        E(g, Color.FromArgb(110, 76, 50), x, y, 200 * z, 26 * z); Color[] f = { Color.FromArgb(255, 110, 130), Color.FromArgb(255, 206, 70), Color.FromArgb(190, 130, 250), Color.FromArgb(255, 150, 90), Color.FromArgb(120, 180, 255) }; bool winter = n.Month == 12 || n.Month <= 2; double t = n.TimeOfDay.TotalSeconds;
        for (int i = 0; i < 5; i++) { float bx = x + (i - 2) * 38 * z, h = (52 + i * 37 % 22) * z, sx = Sin(t * 1.3 + i) * 5 * z; L(g, Color.FromArgb(66, 140, 74), 5 * z, bx, y - 4 * z, bx + sx, y - h); if (winter) { E(g, Color.FromArgb(240, 246, 255), bx + sx, y - h, 20 * z, 24 * z); continue; } for (int k = 0; k < 5; k++) { double a = k * Math.PI * 0.4 + i; E(g, f[i], bx + sx + (float)Math.Cos(a) * 11 * z, y - h + (float)Math.Sin(a) * 11 * z, 16 * z, 16 * z); } E(g, Color.FromArgb(255, 240, 170), bx + sx, y - h, 12 * z, 12 * z); }
    }
    static double ballX = double.NaN, ballV, ballDreh; static int ballOrt = -1;
    static void Ball(Graphics g, float x, float y, float z, double dreh) { float r = 30 * z; E(g, Color.FromArgb(60, 0, 0, 0), x, y + 2, 2 * r, 10 * z); var st = g.Save(); g.TranslateTransform(x, y - r); g.RotateTransform((float)dreh); E(g, Color.FromArgb(240, 70, 80), 0, 0, 2 * r, 2 * r); using (var s = new SolidBrush(Color.White)) { g.FillPie(s, -r, -r, 2 * r, 2 * r, 20, 55); g.FillPie(s, -r, -r, 2 * r, 2 * r, 200, 55); } using (var s = new SolidBrush(Color.FromArgb(70, 140, 240))) { g.FillPie(s, -r, -r, 2 * r, 2 * r, 110, 55); g.FillPie(s, -r, -r, 2 * r, 2 * r, 290, 55); } E(g, Color.White, 0, 0, r * 0.5f, r * 0.5f); g.Restore(st); E(g, Color.FromArgb(90, 255, 255, 255), x - r * 0.35f, y - r * 1.4f, r * 0.5f, r * 0.34f); }
    static bool Dunkel(DateTime n) { return n.Hour >= 18 || n.Hour < 7; }
    static void Licht0(Graphics g, Color c, float x, float y, float r) { Gestirn.Schein(g, c, x, y, r, 150); }
    static void Laterne(Graphics g, float x, float y, float z, bool an) { Color m = Color.FromArgb(52, 56, 72), l = Color.FromArgb(255, 220, 120); L(g, m, 9 * z, x, y, x, y - 180 * z); Rund(g, m, x - 24 * z, y - 10 * z, 48 * z, 14 * z, 8 * z); if (an) Licht0(g, l, x, y - 212 * z, 170 * z); P(g, an ? l : Color.FromArgb(200, 210, 224), x - 24 * z, y - 236 * z, x + 24 * z, y - 236 * z, x + 17 * z, y - 182 * z, x - 17 * z, y - 182 * z); P(g, m, x - 34 * z, y - 234 * z, x + 34 * z, y - 234 * z, x, y - 264 * z); L(g, m, 7 * z, x - 20 * z, y - 181 * z, x + 20 * z, y - 181 * z); }
    static void Kette(Graphics g, float x0, float x1, float y, float tief, int bogen, DateTime n, float z)
    {
        Color[] f = { Color.FromArgb(255, 90, 90), Color.FromArgb(255, 210, 80), Color.FromArgb(90, 210, 120), Color.FromArgb(90, 160, 255), Color.FromArgb(240, 120, 230) }; double t = n.TimeOfDay.TotalSeconds; bool an = Dunkel(n); int je = 6; PointF v = new PointF(x0, y); var l = new List<PointF>(); for (int i = 1; i <= bogen * je; i++) { double u = i % je / (double)je; float x = x0 + (x1 - x0) * i / (bogen * je), yy = y + tief * (float)(4 * u * (1 - u)); var p = new PointF(x, yy); L(g, Color.FromArgb(44, 60, 50), 4 * z, v.X, v.Y, p.X, p.Y); v = p; l.Add(p); }
        for (int i = 0; i < l.Count; i++) { double k = 0.65 + 0.35 * Math.Sin(t * 2 + i * 1.7); var c = f[i % 5]; if (an) Licht0(g, c, l[i].X, l[i].Y + 13 * z, (float)(34 * k) * z); E(g, Mix(Color.FromArgb(70, 70, 80), c, an ? k : 0.85), l[i].X, l[i].Y + 13 * z, 16 * z, 22 * z); }
    }
    static void Teich(Graphics g, float x, float y, float z, DateTime n)
    {
        double t = n.TimeOfDay.TotalSeconds, u = t % 17; bool eis = Weather.Now != null && Weather.Now.Temp < -2; E(g, Color.FromArgb(150, 150, 156), x, y, 276 * z, 62 * z); E(g, eis ? Color.FromArgb(206, 230, 246) : Color.FromArgb(70, 150, 214), x, y, 256 * z, 50 * z); if (eis) { L(g, Color.White, 3 * z, x - 70 * z, y - 4 * z, x - 10 * z, y + 8 * z); L(g, Color.White, 3 * z, x + 20 * z, y - 10 * z, x + 70 * z, y); return; }
        for (int i = 0; i < 2; i++) { double q = (t * 0.25 + i * 0.5) % 1; using (var p = new Pen(Color.FromArgb((int)(130 * (1 - q)), 220, 240, 255), 2.5f * z)) g.DrawEllipse(p, x + (i * 90 - 60) * z - (float)q * 34 * z, y - (float)q * 9 * z, (float)q * 68 * z, (float)q * 18 * z); } E(g, Color.FromArgb(80, 170, 90), x + 78 * z, y + 6 * z, 44 * z, 14 * z); E(g, Color.FromArgb(255, 170, 200), x + 82 * z, y - 1 * z, 16 * z, 12 * z);
        if (u < 1.1) { double q = u / 1.1; float fx = x + (-60 + (float)q * 90) * z, fy = y - (float)Math.Sin(q * Math.PI) * 74 * z; var st = g.Save(); g.TranslateTransform(fx, fy); g.RotateTransform((float)(-60 + q * 120)); E(g, Color.FromArgb(255, 150, 60), 0, 0, 38 * z, 19 * z); P(g, Color.FromArgb(255, 130, 40), -16 * z, 0, -32 * z, -11 * z, -32 * z, 11 * z); E(g, Color.Black, 11 * z, -2 * z, 4 * z, 4 * z); g.Restore(st); }
    }
    static readonly int[] apfel = { -84, 172, -52, 214, -14, 264, 34, 246, 80, 196, 46, 160, -8, 190, -42, 146, 12, 142 };
    static void Baum(Graphics g, float x, float y, float z, DateTime n)
    {
        int m = n.Month; bool winter = m == 12 || m <= 2, blueht = m == 4 || m == 5, reif = m >= 8 && m <= 10; P(g, Color.FromArgb(120, 82, 52), x - 20 * z, y, x + 20 * z, y, x + 12 * z, y - 130 * z, x - 12 * z, y - 130 * z); if (winter) { foreach (var q in new[] { new[] { -70, -215 }, new[] { 66, -225 }, new[] { -30, -262 }, new[] { 30, -272 }, new[] { -92, -160 }, new[] { 90, -168 } }) { L(g, Color.FromArgb(120, 82, 52), 9 * z, x, y - 118 * z, x + q[0] * z, y + q[1] * z); E(g, Color.White, x + q[0] * z, y + (q[1] - 3) * z, 34 * z, 16 * z); } return; }
        Color k = m >= 10 ? Color.FromArgb(214, 140, 56) : Color.FromArgb(70, 150, 78), h = Mix(k, Color.White, 0.14); foreach (var q in new[] { new[] { -56, -176, 120 }, new[] { 56, -176, 120 }, new[] { 0, -224, 146 }, new[] { -30, -150, 110 }, new[] { 34, -148, 110 } }) E(g, k, x + q[0] * z, y + q[1] * z, q[2] * z, q[2] * z); E(g, h, x - 22 * z, y - 242 * z, 74 * z, 60 * z); E(g, h, x + 54 * z, y - 194 * z, 54 * z, 44 * z); for (int i = 0; i < 9; i++) { float ax = x + apfel[2 * i] * z, ay = y - apfel[2 * i + 1] * z; if (blueht) E(g, Color.FromArgb(255, 200, 220), ax, ay, 16 * z, 16 * z); else if (reif) { E(g, Color.FromArgb(226, 50, 50), ax, ay, 19 * z, 19 * z); E(g, Color.FromArgb(255, 160, 150), ax - 4 * z, ay - 4 * z, 6 * z, 6 * z); } }
    }
    static void Haus(Graphics g, float x, float y, float z, DateTime n)
    {
        bool an = Dunkel(n), winter = n.Month == 12 || n.Month <= 2; Color w = Color.FromArgb(244, 222, 184), d = Color.FromArgb(196, 78, 70); double t = n.TimeOfDay.TotalSeconds; if (winter || an) for (int i = 0; i < 3; i++) { double q = (t * 0.22 + i / 3.0) % 1; E(g, Color.FromArgb((int)(120 * (1 - q)), 235, 238, 246), x + (62 + (float)q * 26) * z, y - (262 + (float)q * 90) * z, (22 + (float)q * 34) * z, (20 + (float)q * 28) * z); }
        Rund(g, Color.FromArgb(150, 80, 70), x + 48 * z, y - 252 * z, 30 * z, 70 * z, 6 * z); Rund(g, w, x - 100 * z, y - 150 * z, 200 * z, 150 * z, 14 * z); P(g, d, x - 128 * z, y - 140 * z, x + 128 * z, y - 140 * z, x, y - 254 * z); if (winter) { using (var p = new Pen(Color.White, 15 * z)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new[] { new PointF(x - 122 * z, y - 146 * z), new PointF(x, y - 252 * z), new PointF(x + 122 * z, y - 146 * z) }); } } using (var p = new GraphicsPath()) { p.AddArc(x - 42 * z, y - 108 * z, 84 * z, 84 * z, 180, 180); p.AddLine(x + 42 * z, y - 66 * z, x + 42 * z, y); p.AddLine(x + 42 * z, y, x - 42 * z, y); p.CloseFigure(); using (var s = new SolidBrush(an ? Color.FromArgb(255, 206, 110) : Color.FromArgb(86, 58, 46))) g.FillPath(s, p); } if (an) Licht0(g, Color.FromArgb(255, 214, 130), x, y - 54 * z, 130 * z);
        Heart(g, Color.FromArgb(230, 70, 90), x, y - 176 * z, 1.1f * z);
    }
    // Was hinter dem Tier steht
    static void DekoHinten(Graphics g, DateTime n, bool up, float gy)
    {
        Raketen(g, n, up ? 104 : 1200, up ? 1694 : gy - 6, up ? 0.95f : 1); if (up) { if (Steht(4)) Kette(g, -10, 472, 400, 60, 2, n, 0.95f); if (Steht(6)) Baum(g, 88, gy - 6, 1.15f, n); if (Steht(7)) Haus(g, 356, gy - 8, 0.8f, n); if (Steht(3)) Laterne(g, 430, gy + 8, 0.95f, Dunkel(n)); if (Steht(0)) Korb(g, 172, gy + 8, 1.12f, false); }
        else { if (Steht(4)) Kette(g, -10, 1930, 10, 36, 6, n, 1); if (Steht(6)) Baum(g, 108, gy - 8, 1.18f, n); if (Steht(7)) Haus(g, 1010, gy - 12, 0.98f, n); if (Steht(3)) Laterne(g, 838, gy - 2, 0.95f, Dunkel(n)); if (Steht(1)) Beet(g, 560, gy - 8, 0.9f, n); if (Steht(0)) Korb(g, 318, gy + 6, 1.18f, false); }
    }
    // Was davor liegt. Der Ball rollt weiter, wenn das Tier dagegen laeuft
    static void DekoVorn(Graphics g, DateTime n, bool up, float gy, float x, bool laeuft, double dt, bool fort)
    {
        if (up) { float u = Math.Min(Lage.Ende, Lage.Boden) - 60; if (Steht(5)) Teich(g, 250, Math.Min(1760, u), 1.2f, n); if (Steht(1)) Beet(g, 330, 1668, 0.95f, n); if (Steht(0)) Korb(g, 172, gy + 8, 1.12f, true); } else { if (Steht(5)) Teich(g, 700, 436, 0.92f, n); if (Steht(0)) Korb(g, 318, gy + 6, 1.18f, true); }
        if (!Steht(2)) return; int o = Program.ZDraw ? 1 : 0; float lo = up ? 40 : 60, hi = up ? 420 : 1230; if (double.IsNaN(ballX) || ballOrt != o && !fort) { ballX = up ? 330 : 930; ballV = 0; ballOrt = o; } double bx = ballOrt == o ? ballX : up ? 330 : 930;
        if (!fort && ballOrt == o) { if (laeuft && Math.Abs(x + dir * 40 - ballX) < 60 && Math.Abs(ballV) < 60) ballV = dir * (up ? 170 : 420); ballX += ballV * dt; ballDreh += ballV * dt * 1.9; ballV *= Math.Pow(0.32, dt); if (Math.Abs(ballV) < 6) ballV = 0; if (!up && Steht(5) && ballX > 565 && ballX < 835 && Math.Abs(ballV) < 60) ballV = ballX < 700 ? -60 : 60; if (ballX < lo) { ballX = lo; ballV = -ballV * 0.6; } if (ballX > hi) { ballX = hi; ballV = -ballV * 0.6; } bx = ballX; } Ball(g, (float)bx, up ? gy + 36 : gy + 22, up ? 0.95f : 1, ballDreh);
    }
    // An Silvester und Neujahr stehen Raketen im Garten. Um Mitternacht sind sie weg, dafuer steht das neue Jahr da
    static void Raketen(Graphics g, DateTime n, float x, float y, float z)
    {
        bool alt = n.Month == 12 && n.Day == 31, neu = n.Month == 1 && n.Day == 1; if (!alt && !neu || !Party.Enabled) return; Color[] f = { Color.FromArgb(240, 80, 90), Color.FromArgb(255, 200, 70), Color.FromArgb(90, 170, 255) };
        for (int i = 0; i < 3; i++)
        {
            float bx = x + (i - 1) * 46 * z; if (alt) { var st = g.Save(); g.TranslateTransform(bx, y - 40 * z); g.RotateTransform((i - 1) * 7); L(g, Color.FromArgb(190, 150, 100), 5 * z, 0, 10 * z, 0, -60 * z); Rund(g, f[i], -10 * z, -106 * z, 20 * z, 50 * z, 5 * z); Rund(g, Color.White, -10 * z, -88 * z, 20 * z, 8 * z, 2 * z); P(g, Mix(f[i], Color.Black, 0.2), -11 * z, -106 * z, 11 * z, -106 * z, 0, -126 * z); g.Restore(st); }
            Rund(g, Color.FromArgb(56, 120, 76), bx - 11 * z, y - 44 * z, 22 * z, 46 * z, 7 * z); Rund(g, Color.FromArgb(56, 120, 76), bx - 5 * z, y - 62 * z, 10 * z, 24 * z, 3 * z); Rund(g, Color.FromArgb(236, 230, 206), bx - 11 * z, y - 30 * z, 22 * z, 16 * z, 1 * z);
        }
        if (neu) using (var s = new Font("Segoe UI", 50 * z, FontStyle.Bold, GraphicsUnit.Pixel)) using (var q = new StringFormat()) { q.Alignment = StringAlignment.Center; string t = n.Year.ToString(); using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.DrawString(t, s, b, x + 3, y - 137 * z, q); using (var b = new SolidBrush(Color.FromArgb(255, 210, 90))) g.DrawString(t, s, b, x, y - 140 * z, q); }
    }
    static double KorbAt(bool up) { return up ? 0.02 : (318 - 190) / 1000.0; }
    // Kleines Bild fuer das Fenster zum Einrichten
    public static Bitmap Ding(int i, int w, int h)
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppRgb); var n = i == 3 || i == 4 ? DateTime.Today.AddHours(20) : DateTime.Today.AddHours(12); using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; bool d = Dunkel(n); using (var v = new LinearGradientBrush(new Rectangle(0, 0, w, h), d ? Color.FromArgb(22, 28, 66) : Color.FromArgb(110, 180, 236), d ? Color.FromArgb(56, 58, 110) : Color.FromArgb(196, 230, 248), 90f)) g.FillRectangle(v, 0, 0, w, h); Color gr = d ? Color.FromArgb(38, 74, 52) : Color.FromArgb(96, 172, 92); using (var s = new SolidBrush(gr)) g.FillRectangle(s, 0, h - 26, w, 26); float x = w / 2f, y = h - 16, z = h / 330f;
            if (i == 0) { Korb(g, x, y, z * 1.9f, false); Korb(g, x, y, z * 1.9f, true); } else if (i == 1) Beet(g, x, y, z * 2f, n); else if (i == 2) Ball(g, x, y, z * 2.8f, 12); else if (i == 3) Laterne(g, x, y, z * 1.05f, true); else if (i == 4) Kette(g, -6, w + 6, 22, 34, 2, n, z * 2.4f); else if (i == 5) Teich(g, x, y - 6, z * 1.8f, n.AddSeconds(0.5 - n.TimeOfDay.TotalSeconds % 17)); else if (i == 6) Baum(g, x, y, z * 0.98f, n); else Haus(g, x, y, z * 1.02f, n); } return b;
    }
}

static partial class Program
{
    public static bool Getrennt { get { return zOn && Akp.Both; } }
    static Form BuildZuhause()
    {
        var f = Dark(Sp.T("Zuhause einrichten", "Furnish the home"), 800, 604); Lab(f, Sp.T("Ein Zuhause f\u00fcr ", "A home for ") + (Tier.Name == "" ? Sp.T("dein Tier", "your pet") : Tier.Name), 24, 16, 520, 36, 24, true, CWhite); var stand = Lab(f, "", 560, 18, 216, 32, 22, true, CGold); stand.TextAlign = ContentAlignment.MiddleRight; var info = Lab(f, "", 24, 54, 752, 24, 15, false, CDim); var auf = new List<Action>(); bool busy = false; string[] wahl = { Sp.T("wegger\u00e4umt", "put away"), "Display 1", "Display 2", Sp.T("beide Displays", "both displays") };
        Action alles = delegate { stand.Text = Tier.Herzen + " \u2665"; int rest = Tier.AmTag - Tier.Heute; info.Text = rest > 0 ? Sp.T("Jedes Streicheln und jedes Leckerli bringt ein Herz, heute noch ", "Every stroke and every treat earns a heart, ") + rest + Sp.T(" m\u00f6glich. Fertige Drucke bringen 3.", " more today. Finished prints earn 3.") : Sp.T("F\u00fcr heute hast du alle Herzen gesammelt. Morgen geht es weiter!", "You have collected all hearts for today. More tomorrow!"); foreach (var q in auf) q(); };
        for (int i = 0; i < Tier.Dinge.Length; i++)
        {
            int k = i; var c = new Panel(); c.SetBounds(24 + i % 4 * 190, 90 + i / 4 * 226, 182, 216); c.BackColor = Stil.Karte; using (var rp = Stil.Rund(new RectangleF(0, 0, 182, 216), 22)) c.Region = new Region(rp); f.Controls.Add(c); var b = new PictureBox(); b.SetBounds(0, 0, 182, 122); var bi = Tier.Ding(i, 182, 122); b.Image = bi; f.Disposed += delegate { bi.Dispose(); }; c.Controls.Add(b); Lab(c, Tier.Dinge[i], 12, 130, 160, 24, 16, true, CWhite);
            var h = new Knopf(); h.SetBounds(12, 168, 158, 34); h.Click += delegate { if (Tier.Holen(k)) { if (mode != 23) Choose(23); alles(); } }; c.Controls.Add(h); var w = new Liste(); w.DropDownStyle = ComboBoxStyle.DropDownList; foreach (string s in wahl) w.Items.Add(s); w.SetBounds(12, 170, 158, 30); w.SelectedIndexChanged += delegate { if (!busy) Tier.Stell(k, w.SelectedIndex); }; c.Controls.Add(w);
            auf.Add(delegate { bool hat = Tier.Hat(k); h.Visible = !hat; w.Visible = hat; int fehlt = Tier.Preis[k] - Tier.Herzen; h.Enabled = fehlt <= 0; h.Text = (fehlt <= 0 ? Sp.T("Holen: ", "Get it: ") : "") + Tier.Preis[k] + " \u2665"; h.BackColor = fehlt <= 0 ? CAcc : CCard; busy = true; if (hat) w.SelectedIndex = Tier.Platz(k); busy = false; });
        }
        Big(f, Sp.T("Streicheln", "Stroke"), 24, 552, 150, 40, 16, delegate { if (mode != 23) Choose(23); Tier.Pet(); alles(); }); Big(f, Sp.T("Leckerli geben", "Give a treat"), 184, 552, 170, 40, 16, delegate { if (mode != 23) Choose(23); Tier.Feed(); alles(); }); Big(f, Sp.T("Fertig", "Done"), 636, 552, 140, 40, 16, delegate { f.Close(); }).BackColor = CAcc; var tm = new System.Windows.Forms.Timer(); tm.Interval = 1500; tm.Tick += delegate { alles(); }; tm.Start(); f.Disposed += delegate { tm.Dispose(); }; alles(); return f;
    }
    public static void Zuhause() { using (var f = BuildZuhause()) f.ShowDialog(); }
}
