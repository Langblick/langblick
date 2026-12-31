// Feiertage: kleine Teilchen ueber jeder Ansicht, ein Gruss am Morgen und an Silvester Countdown mit Feuerwerk.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Party
{
    static int W { get { return Lage.W; } } static int H { get { return Lage.H; } } public enum Kind { None, Snow, Heart, Confetti, Egg, Bat, Star, Flag, Balloon } public class Fest { public string Name, Greet; public Kind Kind; public Color Col; public DateTime Day; }
    static Fest F(DateTime d, string n, string g, Kind k, int r, int gr, int b) { return new Fest { Day = d, Name = n, Greet = g, Kind = k, Col = Color.FromArgb(r, gr, b) }; }
    public static DateTime Easter(int y) { int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451, n = h + l - 7 * m + 114; return new DateTime(y, n / 31, n % 31 + 1); }
    public static readonly string[] Tests = { Sp.T("Silvester mit Feuerwerk", "New Year's Eve with fireworks"), Sp.T("Advent (Schnee)", "Advent (snow)"), Sp.T("Weihnachten", "Christmas"), Sp.T("Valentinstag", "Valentine's Day"), Sp.T("Fasching", "Carnival"), Sp.T("Ostern", "Easter"), "Halloween", Sp.T("Tag der Einheit", "German Unity Day"), Sp.T("Geburtstag", "Birthday") };
    // Eigene Tage, je Zeile "TT.MM. Name"
    static IEnumerable<Fest> Own(int y) { foreach (string z in Store.S("Geburtstage", "").Split('\n')) { var m = Regex.Match(z.Trim(), "^(\\d{1,2})\\.(\\d{1,2})\\.?\\s*(.+)$"); if (!m.Success) continue; DateTime d; int mo = int.Parse(m.Groups[2].Value), t = int.Parse(m.Groups[1].Value); try { d = new DateTime(y, mo, Math.Min(t, DateTime.DaysInMonth(y, mo))); } catch (ArgumentException) { continue; } string n = m.Groups[3].Value.Trim(); yield return F(d, Sp.T("Geburtstag ", "Birthday ") + n, Sp.T("Alles Gute, ", "Happy birthday, ") + n + "!", Kind.Balloon, 255, 120, 180); } }
    public static List<Fest> Year(int y)
    {
        var l = Own(y).ToList(); var e = Easter(y); l.Add(F(new DateTime(y, 1, 1), Sp.T("Neujahr", "New Year"), Sp.T("Frohes neues Jahr!", "Happy New Year!"), Kind.Star, 255, 200, 60)); l.Add(F(new DateTime(y, 2, 14), Sp.T("Valentinstag", "Valentine's Day"), Sp.T("Alles Liebe zum Valentinstag!", "Happy Valentine's Day!"), Kind.Heart, 255, 80, 120)); for (int i = -52; i <= -47; i++) l.Add(F(e.AddDays(i), Sp.T("Fasching", "Carnival"), Sp.T("Helau und Alaaf!", "Happy carnival!"), Kind.Confetti, 255, 176, 0)); for (int i = -2; i <= 1; i++) l.Add(F(e.AddDays(i), Sp.T("Ostern", "Easter"), Sp.T("Frohe Ostern!", "Happy Easter!"), Kind.Egg, 150, 220, 110));
        l.Add(F(new DateTime(y, 10, 3), Sp.T("Tag der Einheit", "German Unity Day"), Sp.T("Sch\u00f6nen Feiertag!", "Enjoy the holiday!"), Kind.Flag, 255, 204, 0)); l.Add(F(new DateTime(y, 10, 31), "Halloween", Sp.T("S\u00fc\u00dfes oder Saures!", "Trick or treat!"), Kind.Bat, 255, 130, 20)); l.Add(F(new DateTime(y, 12, 6), Sp.T("Nikolaus", "St Nicholas Day"), Sp.T("Sch\u00f6nen Nikolaustag!", "Happy St Nicholas Day!"), Kind.Snow, 220, 60, 60)); var ad = new DateTime(y, 12, 24); ad = ad.AddDays(-(int)ad.DayOfWeek - 21); for (var d = ad; d < new DateTime(y, 12, 24); d = d.AddDays(1)) l.Add(F(d, "Advent", "", Kind.Snow, 220, 230, 255)); for (int i = 24; i <= 26; i++) l.Add(F(new DateTime(y, 12, i), Sp.T("Weihnachten", "Christmas"), Sp.T("Frohe Weihnachten!", "Merry Christmas!"), Kind.Star, 255, 200, 60)); l.Add(F(new DateTime(y, 12, 31), Sp.T("Silvester", "New Year's Eve"), Sp.T("Guten Rutsch!", "Have a great New Year's Eve!"), Kind.Star, 255, 200, 60)); return l;
    }
    static Fest today; static DateTime known; static string source = null; public static bool Enabled { get { return Store.B("Feste", true); } }
    public static Fest Today(DateTime now) { string q = Store.S("Geburtstage", ""); if (known != now.Date || source != q) { source = q; known = now.Date; today = Year(now.Year).FirstOrDefault(delegate(Fest f) { return f.Day == now.Date; }); } return today; }
    public static Fest Next(DateTime now) { return Year(now.Year).Concat(Year(now.Year + 1)).Where(delegate(Fest f) { return f.Day >= now.Date && (f.Name != "Advent" || f.Day.DayOfWeek == DayOfWeek.Sunday); }).OrderBy(delegate(Fest f) { return f.Day; }).FirstOrDefault(); }

    // ---- Ausprobieren
    static volatile int trial = -1; static DateTime trialAt; public static void Try(int i) { trialAt = DateTime.Now; trial = i; } static bool Trying { get { return trial >= 0 && (DateTime.Now - trialAt).TotalSeconds < (trial == 0 ? 40 : 20); } }
    static Kind Active(DateTime now) { if (Trying) return new[] { Kind.Star, Kind.Snow, Kind.Star, Kind.Heart, Kind.Confetti, Kind.Egg, Kind.Bat, Kind.Flag, Kind.Balloon }[trial]; if (!Enabled) return Kind.None; var f = Today(now); return f == null ? Kind.None : f.Kind; }
    public static bool Deco(int m) { return m != 2 && m != 7 && m != 8 && m != 20 && m != 21 && Active(DateTime.Now) != Kind.None && (Trying || !Game.Running); }
    // Sekunden bis Mitternacht an Silvester (negativ = neues Jahr laeuft), sonst NaN
    public static double Left(DateTime now) { if (trial == 0 && Trying) return 12 - (now - trialAt).TotalSeconds; if (!Enabled) return double.NaN; var y = now.Month == 12 ? new DateTime(now.Year + 1, 1, 1) : new DateTime(now.Year, 1, 1); return (y - now).TotalSeconds; }
    public static bool Full { get { double s = Left(DateTime.Now); return s <= (Game.Running ? 60 : 600) && s > -600; } }
    public static string Pill(DateTime now) { if (!Enabled || Full || now.Month != 12 || now.Day != 31 || now.Hour < 18) return ""; double s = Left(now); if (!(s > 60) || s > 21600) return ""; var t = TimeSpan.FromSeconds(s); return (now.Year + 1) + " IN " + (int)t.TotalHours + ":" + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00"); }
    public static void Loop() { Thread.Sleep(25000); while (true) { var n = DateTime.Now; var f = Today(n); int d = Muell.Num(n); if (Enabled && f != null && f.Greet != "" && n.Hour >= 6 && !Alert.On && !Full && Store.I("FestGruss", 0) != d) { Store.SetI("FestGruss", d); Alert.Show(f.Greet, "", f.Col, 10); } Thread.Sleep(20000); } }

    // ---- Teilchen
    static readonly Random rnd = new Random(); static float[][] p; static Kind shape; static DateTime last; static double clock; static readonly Color[] party = { Color.FromArgb(255, 80, 90), Color.FromArgb(255, 200, 40), Color.FromArgb(70, 200, 120), Color.FromArgb(70, 160, 255), Color.FromArgb(200, 110, 255), Color.FromArgb(255, 140, 50) };
    static float R() { return (float)rnd.NextDouble(); }
    static void Heart(Graphics g, Brush b, float z) { using (var q = new GraphicsPath()) { q.AddBezier(0, z * 0.45f, -z * 0.75f, -z * 0.05f, -z * 0.42f, -z * 0.6f, 0, -z * 0.22f); q.AddBezier(0, -z * 0.22f, z * 0.42f, -z * 0.6f, z * 0.75f, -z * 0.05f, 0, z * 0.45f); g.FillPath(b, q); } }
    static void Star(Graphics g, Brush b, float z) { var q = new PointF[10]; for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5 - Math.PI / 2; float r = i % 2 == 0 ? z / 2 : z / 5; q[i] = new PointF((float)Math.Cos(a) * r, (float)Math.Sin(a) * r); } g.FillPolygon(b, q); }
    static void Bat(Graphics g, Brush b, float z, float flap) { float w = z * (0.55f + 0.18f * flap), u = -z * 0.28f * flap; g.FillPolygon(b, new[] { new PointF(0, -z * 0.1f), new PointF(-w * 0.45f, u - z * 0.12f), new PointF(-w, u), new PointF(-w * 0.72f, u + z * 0.2f), new PointF(-w * 0.42f, u * 0.4f + z * 0.12f), new PointF(-z * 0.1f, z * 0.2f), new PointF(0, z * 0.12f), new PointF(z * 0.1f, z * 0.2f), new PointF(w * 0.42f, u * 0.4f + z * 0.12f), new PointF(w * 0.72f, u + z * 0.2f), new PointF(w, u), new PointF(w * 0.45f, u - z * 0.12f) }); g.FillEllipse(b, -z * 0.12f, -z * 0.24f, z * 0.24f, z * 0.4f); g.FillPolygon(b, new[] { new PointF(-z * 0.11f, -z * 0.12f), new PointF(-z * 0.09f, -z * 0.34f), new PointF(-z * 0.01f, -z * 0.2f) }); g.FillPolygon(b, new[] { new PointF(z * 0.11f, -z * 0.12f), new PointF(z * 0.09f, -z * 0.34f), new PointF(z * 0.01f, -z * 0.2f) }); }
    // Zeichnet die Teilchen auf eine Kopie des Grundbilds
    public static Bitmap Over(Bitmap baseBmp)
    {
        var o = new Bitmap(W, H, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(o)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(baseBmp, new Rectangle(0, 0, W, H)); g.CompositingMode = CompositingMode.SourceOver; Paint(g, DateTime.Now); } return o;
    }
    public static void Paint(Graphics g, DateTime now)
    {
        var k = Active(now); if (k == Kind.None) return; int n = k == Kind.Snow ? 90 : k == Kind.Star ? 34 : k == Kind.Bat ? 9 : k == Kind.Egg ? 14 : k == Kind.Balloon ? 12 : k == Kind.Heart ? 26 : 60; if (p == null || shape != k) { shape = k; p = new float[n][]; for (int i = 0; i < n; i++) p[i] = new[] { R(), R(), R(), R(), R() }; }
        float dt = (float)Math.Max(0, Math.Min(0.25, (now - last).TotalSeconds)); last = now; clock += dt; g.SmoothingMode = SmoothingMode.AntiAlias; bool xmas = k == Kind.Star;
        foreach (var s in p)
        {
            bool up = k == Kind.Heart || k == Kind.Balloon; float v = k == Kind.Bat ? 0.05f + s[2] * 0.09f : k == Kind.Snow || xmas ? 0.05f + s[2] * 0.09f : k == Kind.Heart ? 0.07f + s[2] * 0.09f : 0.08f + s[2] * 0.12f; if (Lage.Hoch) v *= k == Kind.Bat ? 3 : 0.5f; if (k == Kind.Bat) { s[0] += v * dt; if (s[0] > 1.06f) { s[0] = -0.06f; s[1] = R() * 0.7f; } } else { s[1] += (up ? -v : v) * dt; if (s[1] > 1.12f) { s[1] = -0.1f; s[0] = R(); } if (s[1] < -0.2f) { s[1] = 1.15f; s[0] = R(); } }
            float x = s[0] * W + (float)Math.Sin(clock * (0.6 + s[3]) + s[4] * 9) * 20, y = s[1] * H + (k == Kind.Bat ? 40 + (float)Math.Sin(clock * 1.7 + s[4] * 9) * 34 : 0); var st = g.Save(); g.TranslateTransform(x, y);
            if (k == Kind.Snow) { float z = 4 + s[2] * 9; using (var b = new SolidBrush(Color.FromArgb(110 + (int)(s[2] * 130), 255, 255, 255))) g.FillEllipse(b, -z / 2, -z / 2, z, z); }
            else if (k == Kind.Star) { float z = 12 + s[2] * 24; int a = (int)(110 + 120 * Math.Abs(Math.Sin(clock * (0.7 + s[3]) + s[4] * 7))); g.RotateTransform((float)(clock * 25 * (s[3] - 0.5) + s[4] * 70)); using (var b = new SolidBrush(Color.FromArgb(a, 255, 205 + (int)(s[3] * 40), 90 + (int)(s[4] * 110)))) Star(g, b, z); }
            else if (k == Kind.Heart) { float z = 18 + s[2] * 34; g.RotateTransform((float)Math.Sin(clock + s[4] * 9) * 12); using (var b = new SolidBrush(Color.FromArgb(190, 255, 60 + (int)(s[3] * 90), 100 + (int)(s[4] * 80)))) Heart(g, b, z); }
            else if (k == Kind.Confetti || k == Kind.Flag) { var c = k == Kind.Flag ? new[] { Color.FromArgb(70, 70, 74), Color.FromArgb(221, 20, 30), Color.FromArgb(255, 206, 0) }[(int)(s[4] * 2.99f)] : party[(int)(s[4] * 5.99f)]; g.RotateTransform((float)(clock * 120 * (s[3] - 0.4) + s[4] * 360)); float w = 8 + s[2] * 8, q = (float)Math.Abs(Math.Cos(clock * (2 + s[3] * 3) + s[4] * 9)); using (var b = new SolidBrush(Color.FromArgb(215, c))) g.FillRectangle(b, -w / 2, -w * q, w, w * 2 * q + 1); }
            else if (k == Kind.Egg) { float z = 26 + s[2] * 22; var c = party[(int)(s[4] * 5.99f)]; g.RotateTransform((float)Math.Sin(clock * (0.8 + s[3]) + s[4] * 9) * 24); using (var e = new GraphicsPath()) { e.AddArc(-z * 0.4f, -z * 0.62f, z * 0.8f, z * 1.24f, 180, 180); e.AddArc(-z * 0.4f, -z * 0.4f, z * 0.8f, z * 0.8f, 0, 180); e.CloseFigure(); using (var b = new SolidBrush(c)) g.FillPath(b, e); g.SetClip(e, CombineMode.Intersect); using (var q = new Pen(Color.FromArgb(230, 255, 255, 255), z * 0.09f)) { var zz = new PointF[7]; for (int i = 0; i < 7; i++) zz[i] = new PointF(-z * 0.45f + i * z * 0.15f, (i % 2 == 0 ? -0.06f : 0.07f) * z); g.DrawLines(q, zz); g.DrawLine(q, -z / 2, -z * 0.24f, z / 2, -z * 0.24f); g.DrawLine(q, -z / 2, z * 0.22f, z / 2, z * 0.22f); } } }
            else if (k == Kind.Bat) { float z = 60 + s[2] * 60; using (var b = new SolidBrush(Color.FromArgb(235, 120, 60, 170))) Bat(g, b, z, (float)Math.Sin(clock * (9 + s[3] * 5) + s[4] * 9)); using (var b = new SolidBrush(Color.FromArgb(255, 170, 30))) { g.FillEllipse(b, -z * 0.07f, -z * 0.15f, z * 0.05f, z * 0.05f); g.FillEllipse(b, z * 0.02f, -z * 0.15f, z * 0.05f, z * 0.05f); } }
            else if (k == Kind.Balloon) { float z = 44 + s[2] * 34; var c = party[(int)(s[4] * 5.99f)]; using (var q = new Pen(Color.FromArgb(130, 255, 255, 255), 2)) g.DrawBezier(q, 0, z * 0.62f, 8, z * 0.9f, -8, z * 1.1f, 2, z * 1.4f); using (var b = new SolidBrush(Color.FromArgb(215, c))) { g.FillEllipse(b, -z / 2, -z * 0.6f, z, z * 1.2f); g.FillPolygon(b, new[] { new PointF(-6, z * 0.68f), new PointF(6, z * 0.68f), new PointF(0, z * 0.56f) }); } using (var b = new SolidBrush(Color.FromArgb(110, 255, 255, 255))) g.FillEllipse(b, -z * 0.27f, -z * 0.42f, z * 0.2f, z * 0.32f); }
            g.Restore(st);
        }
    }

    // ---- Countdown und Feuerwerk
    class Spark { public float X, Y, Vx, Vy, Life, Max; public int R, G, B; public bool Rocket; } 
    // Quer und hochkant haben je ein eigenes Feuerwerk, damit zwei verschieden haengende Displays gleichzeitig laufen
    class Buehne { public readonly List<Spark> Sparks = new List<Spark>(); public int[] Glow = new int[462 * 1920]; public double Next; public DateTime Last; public Bitmap Words; public string Key = ""; public readonly Dictionary<string, Bitmap> Ready = new Dictionary<string, Bitmap>(); }
    static readonly Buehne[] buehnen = { new Buehne(), new Buehne() }; static Buehne B { get { return buehnen[Lage.Hoch ? 1 : 0]; } } static List<Spark> sparks { get { return B.Sparks; } }
    static void Burst(float x, float y)
    {
        var c = party[rnd.Next(party.Length)]; var c2 = party[rnd.Next(party.Length)]; int kind = rnd.Next(4), n = kind == 1 ? 60 : 110; float pw = 190 + R() * 170; for (int i = 0; i < n; i++) { double a = kind == 1 ? i * 2 * Math.PI / n : R() * 2 * Math.PI; float v = pw * (kind == 1 ? 1 : (float)Math.Sqrt(R())); var q = kind == 2 && i % 2 == 0 ? c2 : kind == 3 ? Color.FromArgb(255, 200, 90) : c; sparks.Add(new Spark { X = x, Y = y, Vx = (float)Math.Cos(a) * v, Vy = (float)Math.Sin(a) * v, Life = 0, Max = (kind == 3 ? 2.1f : 1.3f) * (0.7f + R() * 0.5f), R = q.R, G = q.G, B = q.B }); }
    }
    static void Dot(int[] glow, float x, float y, int r, int g, int b, float k, int size) { int cx = (int)x, cy = (int)y; for (int j = -size; j <= size; j++) for (int i = -size; i <= size; i++) { int px = cx + i, py = cy + j; if (px < 0 || py < 0 || px >= W || py >= H) continue; float f = k * (1 - (i * i + j * j) / (float)((size + 1) * (size + 1))); if (f <= 0) continue; int o = glow[py * W + px], rr = Math.Min(255, (o >> 16 & 255) + (int)(r * f)), gg = Math.Min(255, (o >> 8 & 255) + (int)(g * f)), bb = Math.Min(255, (o & 255) + (int)(b * f)); glow[py * W + px] = rr << 16 | gg << 8 | bb; } }
    static Font big, mid, uhr;
    static void Text(Graphics g, string s, Font f, Color c, float y) { using (var m = new StringFormat(StringFormat.GenericTypographic)) { m.Alignment = StringAlignment.Center; for (int i = 4; i >= 1; i--) using (var b = new SolidBrush(Color.FromArgb(26, c))) for (int d = 0; d < 8; d++) g.DrawString(s, f, b, W / 2f + (float)Math.Cos(d * Math.PI / 4) * i * 4, y + (float)Math.Sin(d * Math.PI / 4) * i * 4, m); using (var b = new SolidBrush(Color.White)) g.DrawString(s, f, b, W / 2f, y, m); } }
    // Fertige Schriftbilder, jedes wird nur einmal gemalt
    static Bitmap Word(string key, string text, Font f, Color c, float y) { var ready = B.Ready; Bitmap b; if (ready.TryGetValue(key, out b)) return b; if (ready.Count > 3) { foreach (var q in ready.Values) q.Dispose(); ready.Clear(); } b = new Bitmap(W, H, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) { g.TextRenderingHint = TextRenderingHint.AntiAlias; Text(g, text, f, c, y); } ready[key] = b; return b; }
    public static Bitmap Fire(DateTime now)
    {
        var bu = B; var glow = bu.Glow; if (big == null) { uhr = new Font("Segoe UI", 150, FontStyle.Bold, GraphicsUnit.Pixel); big = new Font("Segoe UI", 270, FontStyle.Bold, GraphicsUnit.Pixel); mid = new Font("Segoe UI", 74, FontStyle.Bold, GraphicsUnit.Pixel); } double left = Left(now); float dt = (float)Math.Max(0.01, Math.Min(0.15, (now - bu.Last).TotalSeconds)); if ((now - bu.Last).TotalSeconds > 5) { sparks.Clear(); Array.Clear(glow, 0, glow.Length); bu.Next = 0; } bu.Last = now; int year = trial == 0 && Trying ? now.AddMonths(2).Year : now.Month == 12 ? now.Year + 1 : now.Year;
        // In den letzten zehn Minuten steigen schon einzelne Raketen, in der letzten Minute ist Ruhe vor dem grossen Knall
        if (!(left > 0) || left > 60 || sparks.Count > 0 || left > 50)
        {
            int k = (int)(256 * Math.Pow(0.02, dt)); for (int i = 0; i < glow.Length; i++) { int c = glow[i]; if (c != 0) glow[i] = (c >> 16 & 255) * k >> 8 << 16 | (c >> 8 & 255) * k >> 8 << 8 | (c & 255) * k >> 8; }
            bu.Next -= dt; if (left > 0 && left <= 60) bu.Next = 0; else if (bu.Next <= 0 && sparks.Count < 1400) { bu.Next = left > 60 ? 1.5 + R() * 2.5 : left > -20 ? 0.14 + R() * 0.2 : 0.22 + R() * 0.55; sparks.Add(new Spark { X = W * (0.06f + 0.88f * R()), Y = H, Vx = (R() - 0.5f) * 60, Vy = -(330 + R() * 210) * (Lage.Hoch ? 2.6f : 1), Max = (0.75f + R() * 0.35f) * (Lage.Hoch ? 1.5f : 1), R = 255, G = 220, B = 160, Rocket = true }); }
            var more = new List<Spark>(); for (int i = sparks.Count - 1; i >= 0; i--) { var s = sparks[i]; int steps = 3; for (int q = 0; q < steps; q++) { float d = dt / steps; s.X += s.Vx * d; s.Y += s.Vy * d; if (!s.Rocket) { s.Vx *= 1 - 1.1f * d; s.Vy = s.Vy * (1 - 1.1f * d) + 95 * d; } else s.Vy += 150 * d; Dot(glow, s.X, s.Y, s.R, s.G, s.B, (s.Rocket ? 0.5f : 0.85f * (1 - s.Life / s.Max)), s.Rocket ? 1 : 2); } s.Life += dt; if (s.Life >= s.Max) { sparks.RemoveAt(i); if (s.Rocket) more.Add(s); } } foreach (var s in more) Burst(s.X, s.Y);
        }
        var o = new Bitmap(W, H, PixelFormat.Format32bppRgb); var ld = o.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb); try { for (int y = 0; y < H; y++) Marshal.Copy(glow, y * W, new IntPtr(ld.Scan0.ToInt64() + (long)y * ld.Stride), W); } finally { o.UnlockBits(ld); }
        using (var g = Graphics.FromImage(o))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            if (left > 0) { int s = (int)Math.Ceiling(left); double f = s - left; var c = s <= 10 ? party[s % party.Length] : Color.FromArgb(255, 190, 60); using (var pen = new Pen(Color.FromArgb(s <= 10 ? 230 : 150, c), 14)) { pen.StartCap = pen.EndCap = LineCap.Round; if (Lage.Hoch) g.DrawLine(pen, 30, 1880, 30 + 402 * (float)Math.Min(1, left / (s > 60 ? 600 : 60)), 1880); else g.DrawLine(pen, 40, 440, 40 + 1840 * (float)Math.Min(1, left / (s > 60 ? 600 : 60)), 440); } float z = s <= 10 ? 1 + 0.25f * (float)Math.Pow(1 - f, 6) : 1; var st = g.Save(); float mx = W / 2f, my = Lage.Hoch ? 860 : 200; g.TranslateTransform(mx, my); g.ScaleTransform(z, z); g.TranslateTransform(-mx, -my); g.DrawImage(Word("z" + s, s > 60 ? s / 60 + ":" + (s % 60).ToString("00") : s.ToString(), s > 60 && Lage.Hoch ? uhr : big, c, Lage.Hoch ? s > 60 ? 780 : 680 : 20), new Rectangle(0, 0, W, H)); g.Restore(st); if (s > 10) g.DrawImage(Word("t" + year, Sp.T("Gleich ist ", "Almost ") + (Lage.Hoch ? "\n" : "") + year + "!", mid, c, Lage.Hoch ? 1080 : 330), new Rectangle(0, 0, W, H)); }
            else { string t = year.ToString(); if (bu.Key != t) { if (bu.Words != null) bu.Words.Dispose(); bu.Words = new Bitmap(W, H, PixelFormat.Format32bppPArgb); using (var q = Graphics.FromImage(bu.Words)) { q.TextRenderingHint = TextRenderingHint.AntiAlias; if (Lage.Hoch) { using (var y4 = new Font("Segoe UI", 180, FontStyle.Bold, GraphicsUnit.Pixel)) Text(q, t, y4, Color.FromArgb(255, 190, 60), 760); Text(q, Sp.T("Frohes\nneues Jahr!", "Happy\nNew Year!"), mid, Color.FromArgb(255, 190, 60), 1010); } else { Text(q, t, big, Color.FromArgb(255, 190, 60), 6); Text(q, Sp.T("Frohes neues Jahr!", "Happy New Year!"), mid, Color.FromArgb(255, 190, 60), 318); } } bu.Key = t; } g.DrawImage(bu.Words, new Rectangle(0, 0, W, H)); }
        }
        return o;
    }
}

static partial class Program
{
    static void PageFeste(Ui u)
    {
        u.Title(Sp.T("Feiertage", "Holidays"), 0); u.Chk(Sp.T("Feiertags-Looks und Silvester-Feuerwerk zeigen", "Show holiday looks and New Year's fireworks"), 0, 36, 460, "Feste", true, null); u.Live(delegate { var f = Party.Next(DateTime.Now); return f == null ? "" : Sp.T("Als N\u00e4chstes: ", "Next up: ") + f.Name + ", " + (f.Day == DateTime.Today ? Sp.T("heute", "today") : f.Day.ToString(Sp.T("dddd, d. MMMM", "dddd, d MMMM"), Social.De)); }, 0, 70, 620, 24);
        int a = 0; u.Cmb(0, 104, 250, Party.Tests, 0, delegate(int v) { a = v; }); u.Btn(Sp.T("Ausprobieren", "Try it out"), 264, 100, 150, delegate { Party.Try(a); Marks.Kick = true; }); u.Text(Sp.T("Beim Zocken macht der Look Pause.", "The look pauses while you are gaming."), 430, 108, 200, 40, true);
        u.Text(Sp.T("Geburtstage und eigene Tage, einer pro Zeile. Zum Beispiel: 24.05. Mama", "Birthdays and your own days, one per line, day.month. For example: 24.05. Mum"), 0, 152, 630, 24, false); var t = u.Area(0, 180, 414, 84, Store.S("Geburtstage", "").Replace("\n", "\r\n")); t.TextChanged += delegate { Store.SetS("Geburtstage", t.Text.Replace("\r", "")); };
        u.Title(Sp.T("Lebendes Wetter", "Living weather"), 282); u.Chk(Sp.T("Der Himmel bewegt sich passend zum echten Wetter", "The sky moves to match the real weather"), 0, 318, 500, "WetterLebt", true, null); int b = 0; u.Cmb(0, 358, 250, Himmel.Names, 0, delegate(int v) { b = v; }); u.Btn(Sp.T("Ausprobieren", "Try it out"), 264, 354, 150, delegate { if (Weather.Now == null) { MessageBox.Show(Sp.T("Stell zuerst unter \u201eWetter und M\u00fcll\u201c deinen Ort ein.", "First set your location under \u201cWeather, bins\u201d."), "Langblick"); return; } Himmel.Try(b); Choose(4); });
    }
}
