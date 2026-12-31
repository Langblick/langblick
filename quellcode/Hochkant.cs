// Ausrichtung des Displays und die Hochkant-Fassungen aller Ansichten (462 breit, 1920 hoch).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;

static class Lage
{
    // Der Zeichen-Thread uebernimmt eine neue Lage nur zwischen zwei Bildern
    public static volatile bool Wunsch; static volatile bool hoch; [ThreadStatic] static int eigen; // 1 quer, 2 hochkant, nur fuer den laufenden Thread
    public static bool Hoch { get { return eigen == 0 ? hoch : eigen == 2; } set { hoch = value; } } public static void Override(bool? h) { eigen = h == null ? 0 : h.Value ? 2 : 1; }
    public static int W { get { return Hoch ? 462 : 1920; } } public static int H { get { return Hoch ? 1920 : 462; } }
    // Unterkante fuer Inhalte: ueber den Schildern (Ende) und ueber der Druckzeile (Boden)
    public static int Ende { get { int n = Marks.Rows; return 1920 - (n > 0 ? n * 60 + 6 : 0); } } public static int Boden { get { return Ende - (PrintInfo.On ? 104 : 0); } }
    // Jeder Klick dreht um 90 Grad weiter: quer, hochkant, quer auf dem Kopf, hochkant auf dem Kopf
    public static void Next(bool hoch, bool kopf, out bool h2, out bool k2) { h2 = !hoch; k2 = hoch ? !kopf ^ true : !kopf; }
    public static string Name(bool hoch, bool kopf) { return (hoch ? Sp.T("hochkant", "upright") : Sp.T("quer", "landscape")) + (kopf ? Sp.T(", gedreht", ", turned over") : ""); }
    // Bei Dateinamen nach _ - . trennen, sonst vor Mitlaut plus Selbstlaut, wie man es im Deutschen meistens macht
    static int Cut(string s, int n)
    {
        for (int i = n; i > n / 2; i--) if ("_-./".IndexOf(s[i - 1]) >= 0) return i;
        const string v = "aeiouy\u00e4\u00f6\u00fc"; for (int i = n; i > n - 5 && i > 3; i--) { char a = char.ToLower(s[i]), b = i + 1 < s.Length ? char.ToLower(s[i + 1]) : ' ', c = char.ToLower(s[i - 1]); if (s.Length - i >= 3 && char.IsLetter(a) && v.IndexOf(a) < 0 && v.IndexOf(b) >= 0 && !(a == 'h' && "cpts".IndexOf(c) >= 0) && !(a == 'k' && c == 'c')) return i; }
        return char.IsHighSurrogate(s[n - 1]) ? n - 1 : n;
    }
    // Bricht um und trennt Woerter, die allein schon zu lang sind
    public static List<string> Wrap(Func<string, float> width, string s, float w, int max)
    {
        var l = new List<string>(); string cur = ""; foreach (string x in s.Split(' ')) { string word = x, t = cur == "" ? word : cur + " " + word; if (width(t) <= w) { cur = t; continue; } if (cur != "") { l.Add(cur); cur = ""; } while (width(word) > w && word.Length > 2) { int n = word.Length - 1; while (n > 1 && width(word.Substring(0, n) + "-") > w) n--; n = Cut(word, n); if (n < 1) break; l.Add(word.Substring(0, n) + (char.IsLetter(word[n - 1]) && char.IsLetter(word[n]) ? "-" : "")); word = word.Substring(n); } cur = word; }
        if (cur != "" || l.Count == 0) l.Add(cur); if (l.Count > max) { l = l.Take(max).ToList(); l[max - 1] = l[max - 1].TrimEnd('-') + "\u2026"; } return l;
    }
}

static partial class Look
{
    static int HH { get { return Lage.Boden; } }
    static Bitmap Blank(out Graphics g) { var b = new Bitmap(462, 1920, PixelFormat.Format32bppRgb); g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Color.Black); return b; }
    static List<string> Lines(Graphics g, string s, Font f, float w, int max) { return Lage.Wrap(delegate(string t) { return W(g, t, f); }, s, w, max); }
    // Groesste Schrift, bei der kein einzelnes Wort getrennt werden muss
    static Font Whole(Graphics g, string s, int px, int min, float w) { while (px > min && s.Split(' ').Any(delegate(string x) { return W(g, x, F(px, true)) > w; })) px -= 4; return F(px, true); }
    public static void Under(Graphics g)
    {
        if (!PrintInfo.On) return; var gr = Color.FromArgb(129, 220, 132); string t = PrintInfo.Text; C(g, t, Fit(g, t, 34, true, 420), gr, 231, HH + 12); using (var b = new SolidBrush(Color.FromArgb(45, gr))) g.FillRectangle(b, 24, HH + 68, 414, 14); using (var b = new SolidBrush(gr)) g.FillRectangle(b, 24, HH + 68, (float)(414 * Printer.Progress / 100), 14);
    }
    static Bitmap Stack(IList<Tile> l) { Graphics g; var b = Blank(out g); using (g) { int n = Math.Max(1, l.Count); float h = (HH - 40 - (n - 1) * 18) / (float)n; for (int i = 0; i < l.Count; i++) if (l[i] != null) Box(g, l[i], 20, 20 + i * (h + 18), 422, h); Under(g); } return b; }
    static void Center(Graphics g, IList<string> l, Font f, Color c, float y, float step) { for (int i = 0; i < l.Count; i++) C(g, l[i], f, c, 231, y + i * step); }

    static Bitmap MusikHoch(DateTime now)
    {
        Graphics g; var b = Blank(out g); var cv = Music.Cover; using (var film = Film.Copy()) using (g)
        {
            float low = 500; Image pic = film; if (cv != null) lock (cv)
            {
                if (cv != backOf || back == null || back.Width != 462) { if (back != null) back.Dispose(); back = new Bitmap(462, 1920, PixelFormat.Format32bppRgb); backOf = cv; using (var gb = Graphics.FromImage(back)) { using (var sm = new Bitmap(4, 12, PixelFormat.Format32bppRgb)) { using (var q = Graphics.FromImage(sm)) { q.InterpolationMode = InterpolationMode.HighQualityBilinear; q.DrawImage(cv, new Rectangle(0, 0, 4, 12)); } gb.InterpolationMode = InterpolationMode.HighQualityBicubic; gb.DrawImage(sm, new Rectangle(-120, -120, 700, 2160)); } using (var d = new SolidBrush(Color.FromArgb(165, 0, 0, 0))) gb.FillRectangle(d, 0, 0, 462, 1920); } }
                g.DrawImage(back, new Rectangle(0, 0, 462, 1920)); if (pic == null) low = Pic(g, cv, 130);
            }
            if (film != null) low = Pic(g, film, 130); string clock = now.Uhr(); C(g, clock, F(56, true), White, 231, 34); var f = Whole(g, Music.Title, 76, 40, 414); var l = Lines(g, Music.Title, f, 414, 5); float y = low + 60; foreach (string z in l) { T(g, z, f, White, 24, y); y += f.Size * 1.16f; } y += 22; foreach (string z in Lines(g, Music.Artist, F(46, false), 414, 3)) { T(g, z, F(46, false), Color.FromArgb(215, 218, 228), 24, y); y += 56; } if (!Music.Playing) T(g, Sp.T("Pause", "Paused"), F(44, true), Main, 24, y + 24);
            if (Music.Length > TimeSpan.Zero) { var p = Music.Pos; float yy = HH - 130; using (var a = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(a, 24, yy, 414, 14); float pw = (float)(414 * p.TotalSeconds / Music.Length.TotalSeconds); using (var a = new SolidBrush(Main)) { g.FillRectangle(a, 24, yy, pw, 14); g.FillEllipse(a, 10 + pw, yy - 7, 28, 28); } T(g, Min(p), F(36, false), White, 24, yy + 34); string e = Min(Music.Length); T(g, e, F(36, false), White, 438 - W(g, e, F(36, false)), yy + 34); } Under(g);
        }
        return b;
    }
    // Bild in voller Breite, sehr hohe Bilder werden begrenzt
    static float Pic(Graphics g, Image im, float top) { float w = 438, h = w * im.Height / im.Width; if (h > 850) { w *= 850 / h; h = 850; } float y = top + (h < 420 ? 110 : 0); g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(im, 231 - w / 2, y, w, h); using (var q = new Pen(Color.FromArgb(120, 255, 255, 255), 2)) g.DrawRectangle(q, 231 - w / 2, y, w, h); return y + h; }

    static Bitmap KalenderHoch(DateTime now)
    {
        var l = Calendar2.Upcoming(6); Graphics g; var b = Blank(out g); using (g)
        {
            Tech.Frame(g, 20, 20, 422, 400, 28, Main, true); C(g, now.ToString("dddd", De), F(46, true), Second, 231, 44); C(g, now.Day.ToString(), F(190, true), White, 231, 96); C(g, now.ToString("MMMM", De), F(44, false), Dim, 231, 304); C(g, now.Uhr(), F(44, true), White, 231, 354);
            if (l.Count == 0) Center(g, Lines(g, Calendar2.Error != "" ? Sp.T("Kalender ", "Calendar ") + Calendar2.Error : Sp.T("Keine Termine in den n\u00e4chsten 60 Tagen", "No events in the next 60 days"), F(48, true), 400, 6), F(48, true), White, 620, 60);
            float h = (HH - 440 - 20 - 5 * 14) / 6f; for (int i = 0; i < l.Count; i++) { float y = 440 + i * (h + 14); bool today = l[i].Start.Date <= now.Date; Tech.Frame(g, 20, y, 422, h, 18, today ? Main : Color.FromArgb(120, 128, 150), true); T(g, Cut(g, When(l[i], now), F(32, true), 370), F(32, true), today ? Second : Dim, 44, y + 18); var z = Lines(g, l[i].Title, F(42, true), 376, 3); for (int k = 0; k < z.Count; k++) T(g, z[k], F(42, true), White, 44, y + 64 + k * 48); } Under(g);
        }
        return b;
    }
    static Bitmap NachrichtenHoch(DateTime now)
    {
        var l = News.Items; int i = (int)(now.Ticks / 10000000 / 12 % Math.Min(10, l.Count)); Graphics g; var b = Blank(out g); using (g)
        {
            Tech.Frame(g, 20, 20, 422, HH - 40, 34, Main, true); C(g, now.Uhr(), Fit(g, now.Uhr(), 96, true, 380), White, 231, 60); { string dt = now.ToString(Sp.T("dddd, d. MMMM", "dddd, d MMMM"), De); C(g, dt, Fit(g, dt, 36, false, 372), Dim, 231, 176); } C(g, Cut(g, News.Source, F(40, true), 370), F(40, true), Second, 231, 300);
            int px = 62; List<string> z; while (true) { z = Lines(g, l[i][0], F(px, true), 372, 99); if (z.Count * px * 1.18f < HH - 640 && !(px > 46 && l[i][0].Split(' ').Any(delegate(string x) { return W(g, x, F(px, true)) > 372; })) || px <= 38) break; px -= 4; } var f = F(px, true); z = Lines(g, l[i][0], f, 372, 24); float lh = px * 1.18f, y = 400 + (HH - 640 - z.Count * lh) / 2; foreach (string t in z) { T(g, t, f, White, 46, y); y += lh; }
            if (l[i][1] != "") C(g, l[i][1], F(36, false), Dim, 231, HH - 160); int n = Math.Min(10, l.Count); float s = 372f / n; for (int k = 0; k < n; k++) using (var a = new SolidBrush(k == i ? Main : Color.FromArgb(60, Main))) g.FillRectangle(a, 46 + k * s, HH - 84, s - 8, 8); Under(g);
        }
        return b;
    }
    static Bitmap SonneHoch(DateTime now)
    {
        Graphics g; var b = Blank(out g); Color y = Color.FromArgb(255, 210, 60); using (g)
        {
            Tech.Frame(g, 20, 20, 422, 760, 34, y, true); C(g, Sp.T("Solaranlage", "Solar power"), F(46, true), y, 231, 60); using (var q = new SolidBrush(Color.FromArgb(Solar.Power > 5 ? 255 : 70, y))) g.FillEllipse(q, 161, 176, 140, 140); using (var p = new Pen(Color.FromArgb(Solar.Power > 5 ? 255 : 70, y), 12)) for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 231 + (float)Math.Cos(a) * 90, 246 + (float)Math.Sin(a) * 90, 231 + (float)Math.Cos(a) * 116, 246 + (float)Math.Sin(a) * 116); }
            string u, t = Watt(Solar.Power, out u); var f = Fit(g, t, 170, true, 380); C(g, t, f, White, 231, 390); C(g, u, F(60, true), Dim, 231, 584); C(g, Solar.Power > 5 ? Sp.T("wird gerade erzeugt", "being produced now") : Sp.T("gerade keine Sonne", "no sun right now"), F(36, false), Dim, 231, 690);
            Tech.Frame(g, 20, 800, 422, 700, 34, y, true); C(g, Solar.Day >= 0 ? Sp.T("Heute ", "Today ") + (Solar.Day / 1000).ToString("0.0", De) + " kWh" : Sp.T("Letzte 10 Minuten", "Last 10 minutes"), F(42, true), White, 231, 836); Graph(g, Arr(Solar.Hist), Solar.Peak, y, new RectangleF(48, 930, 366, 520));
            Tech.Frame(g, 20, 1520, 422, HH - 1540, 34, y, true); if (!double.IsNaN(Solar.Grid)) { string q = Watt(Math.Abs(Solar.Grid), out u); var c = Solar.Grid < 0 ? Color.FromArgb(129, 220, 132) : White; C(g, Solar.Grid < 0 ? Sp.T("Einspeisung", "Feeding in") : Sp.T("Aus dem Netz", "From the grid"), F(40, true), Dim, 231, 1552); C(g, q + " " + u, F(80, true), c, 231, 1612); } C(g, now.Uhr(), F(56, true), White, 231, HH - 110); Under(g);
        }
        return b;
    }
    static Bitmap HinweisHoch()
    {
        Graphics g; var b = Blank(out g); using (g)
        {
            var c = Alert.Col; using (var q = new LinearGradientBrush(new Rectangle(0, 0, 462, 1920), Color.FromArgb(c.R / 3, c.G / 3, c.B / 3), Color.FromArgb(c.R / 9, c.G / 9, c.B / 9), 90f)) g.FillRectangle(q, 0, 0, 462, 1920); Tech.Frame(g, 20, 20, 422, 1880, 44, c, false);
            var f = Whole(g, Alert.Title, 104, 48, 380); var a = Lines(g, Alert.Title, f, 380, 8); int px = Alert.Text.Length > 90 ? 46 : 54; var z = Alert.Text == "" ? new List<string>() : Lines(g, Alert.Text, F(px, false), 376, 16); float lh = f.Size * 1.14f, h = a.Count * lh + (z.Count > 0 ? 60 + z.Count * px * 1.24f : 0), y = (1920 - h) / 2; Center(g, a, f, White, y, lh); Center(g, z, F(px, false), Color.FromArgb(225, 228, 236), y + a.Count * lh + 60, px * 1.24f);
        }
        return b;
    }
    static Bitmap BremstHoch(Stats s)
    {
        var l = Bremse.Top; Graphics g; var b = Blank(out g); using (g)
        {
            Tech.Frame(g, 20, 20, 422, 400, 24, Main, true); double c = Bremse.Total; bool hard = c >= 88, mid = c >= 50; var col = hard ? Color.FromArgb(255, 80, 70) : mid ? Color.FromArgb(255, 180, 50) : Color.FromArgb(90, 220, 120); string w = s.Ram >= 93 ? Sp.T("Speicher voll", "Memory full") : hard ? Sp.T("Am Limit", "At the limit") : mid ? Sp.T("Gut besch\u00e4ftigt", "Quite busy") : Sp.T("Alles ruhig", "All quiet"); T(g, Sp.T("WAS BREMST?", "WHAT'S SLOW?"), F(32, true), Second, 48, 42); T(g, w, Fit(g, w, 58, true, 366), col, 48, 94);
            string q = c.ToString("0"); T(g, q, F(140, true), White, 44, 170); T(g, "% CPU", F(42, false), Dim, 60 + W(g, q, F(140, true)), 264); T(g, Sp.T("Speicher ", "Memory ") + s.RamUsed.ToString("0.0", De) + Sp.T(" von ", " of ") + s.RamTotal.ToString("0") + " GB", F(30, false), s.Ram >= 93 ? col : Dim, 48, 356);
            float h = (HH - 440 - 20 - 18) / 2f; ListHoch(g, Sp.T("RECHENLEISTUNG", "CPU POWER"), l.Take(6).ToList(), 440, h, delegate(Bremse.App a) { return a.Cpu.ToString(a.Cpu < 9.95 ? "0.0" : "0", De) + " %"; }, delegate(Bremse.App a) { return a.Cpu / 100; }); double mt = Math.Max(1, s.RamTotal); ListHoch(g, Sp.T("SPEICHER", "MEMORY"), l.OrderByDescending(delegate(Bremse.App a) { return a.Mem; }).Take(6).ToList(), 440 + h + 18, h, delegate(Bremse.App a) { return a.Mem.ToString("0.0", De) + " GB"; }, delegate(Bremse.App a) { return a.Mem / mt; }); Under(g);
        }
        return b;
    }
    static void ListHoch(Graphics g, string title, List<Bremse.App> l, float top, float h, Func<Bremse.App, string> val, Func<Bremse.App, double> part)
    {
        Tech.Frame(g, 20, top, 422, h, 24, Main, true); T(g, title, F(32, true), Second, 48, top + 22); float step = (h - 90) / 6; for (int i = 0; i < l.Count; i++) { float y = top + 80 + i * step; string v = val(l[i]); double k = Math.Max(0, Math.Min(1, part(l[i]))); var f = F(34, i == 0); float vw = W(g, v, f); T(g, Cut(g, l[i].Name, f, 350 - vw), f, i == 0 ? White : Color.FromArgb(215, 220, 232), 48, y); T(g, v, f, i == 0 ? White : Dim, 414 - vw, y); using (var a = new SolidBrush(Color.FromArgb(40, Main))) g.FillRectangle(a, 48, y + 48, 366, 10); using (var a = new SolidBrush(k > 0.5 ? Color.FromArgb(255, 80, 70) : Main)) g.FillRectangle(a, 48, y + 48, (float)Math.Max(3, 366 * k), 10); }
    }
    static Bitmap SterneHoch()
    {
        Graphics g; var b = Blank(out g); using (g) { float dz = Flug(); foreach (var s in star) { float z0 = s[2]; s[2] -= dz; if (s[2] < 0.03f) { s[0] = (float)rnd.NextDouble() * 2 - 1; s[1] = (float)rnd.NextDouble() * 2 - 1; s[2] = 1; continue; } float x = 231 + s[0] * 260 / s[2], y = 960 + s[1] * 500 / s[2]; if (x < -50 || x > 512 || y < -50 || y > 1970) { s[2] = 0; continue; } int a = (int)(255 * Math.Min(1, 1.15 - s[2])); using (var p = new Pen(Color.FromArgb(Math.Max(20, a), s[0] > 0.6 ? Second : White), Math.Max(1.5f, 5 * (1 - s[2])))) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 231 + s[0] * 260 / z0, 960 + s[1] * 500 / z0, x, y); } } UnderDark(g); } return b;
    }
    public static void UnderDark(Graphics g) { if (!PrintInfo.On) return; using (var k = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(k, 0, HH, 462, 104); Under(g); }
}

static partial class Painter
{
    static Bitmap Tall(out Graphics g) { var b = new Bitmap(462, 1920, PixelFormat.Format32bppRgb); g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Bg); return b; }
    static void Mid(Graphics g, string s, float px, bool bold, Color c, float y, float max) { Font f = F(px, bold); try { while (px > 18 && W(g, s, f) > max) { f.Dispose(); px *= 0.94f; f = F(px, bold); } T(g, s, f, c, 231 - W(g, s, f) / 2, y); } finally { f.Dispose(); } }
    static Bitmap ClockHoch(DateTime now)
    {
        Graphics g; var b = Tall(out g); using (g) { Mid(g, Uhrzeit.H12 ? ((now.Hour + 11) % 12 + 1).ToString() : now.ToString("HH"), 350, true, Look.Hell(Text), 250, 440); if (Uhrzeit.H12) Mid(g, Uhrzeit.Halb(now), 76, true, Dim, 1020, 420); Mid(g, now.ToString("mm"), 350, true, Look.Hell(Text), 620, 440); Mid(g, now.ToString("dddd", De), 76, false, Look.Hell(Color.FromArgb(96, 180, 255)), 1110, 420); Mid(g, now.ToString(Sp.T("d. MMMM", "d MMMM"), De), 60, false, Dim, 1210, 420); Weather0(g, 1400); Look.Under(g); } return b;
    }
    static void Weather0(Graphics g, float y) { var w = Weather.Now; if (w == null) return; Pages.Sign(g, w.Code, 151, y, 160); string t = Math.Round(Mass.Aussen(w.Temp)).ToString("0").Replace("-0", "0") + "\u00b0"; Mid(g, t, 90, true, Text, y + 170, 420); Mid(g, Weather.Word(w.Code), 40, false, Dim, y + 290, 420); }
    static Bitmap NoteHoch(string a, string b0)
    {
        Graphics g; var b = Tall(out g); using (g) using (var f = F(58, true)) using (var q = F(38, false)) { var l = Lage.Wrap(delegate(string t) { return W(g, t, f); }, a, 410, 8); var z = Lage.Wrap(delegate(string t) { return W(g, t, q); }, b0, 410, 16); float y = 960 - (l.Count * 68 + 40 + z.Count * 50) / 2f; foreach (string t in l) { T(g, t, f, Text, 26, y); y += 68; } y += 40; foreach (string t in z) { T(g, t, q, Dim, 26, y); y += 50; } } return b;
    }
    static void Value(Graphics g, float y, float h, string label, string val, string unit, string info, Color c, Queue<double> q, double max, double temp)
    {
        Round(g, Card, new RectangleF(16, y, 430, h), 36); T(g, label, FLabel, c, 44, y + 18); T(g, val, FVal, Text, 42, y + 54); T(g, unit, FDate, Dim, 52 + W(g, val, FVal), y + 116);
        if (temp > 0) { string d = Mass.Pc(temp); T(g, d, FTemp, temp >= 85 ? Color.FromArgb(255, 95, 86) : temp >= 75 ? Color.FromArgb(255, 183, 77) : Text, 418 - W(g, d, FTemp), y + 24); } if (info != "") T(g, info, FInfo, Dim, 418 - W(g, info, FInfo), y + (temp > 0 ? 84 : 24)); Graph(g, q, max, c, new RectangleF(44, y + 188, 374, h - 212));
    }
    static Bitmap DrawHoch(Stats s, DateTime now, Bitmap back)
    {
        Graphics g; var b = Tall(out g); int HH = Lage.Boden; using (g)
        {
            if (back != null) g.DrawImage(back, new Rectangle(0, 0, 462, 1920)); Round(g, Card, new RectangleF(16, 16, 430, 330), 36); Mid(g, now.Uhr(), 150, true, Text, 24, 400); Mid(g, now.ToString("dddd", De), 42, false, Color.FromArgb(96, 180, 255), 200, 400); Mid(g, now.ToString(Sp.T("d. MMMM yyyy", "d MMMM yyyy"), De), 36, false, Dim, 250, 400);
            float h = (HH - 362 - 16 - 3 * 14) / 4f, y = 360; double gt = s.GpuTemp > 0 ? s.GpuTemp : Sensors.Gpu; Value(g, y, h, "CPU", s.Cpu.ToString("0"), "%", "", Color.FromArgb(77, 208, 225), s.HCpu, 100, Sensors.Cpu); y += h + 14; Value(g, y, h, Sp.T("GRAFIK", "GRAPHICS"), s.HasGpu ? s.Gpu.ToString("0") : "--", s.HasGpu ? "%" : "", s.VTotal > 0 ? s.VUsed.ToString("0.0", De) + " GB" : "", Color.FromArgb(129, 220, 132), s.HGpu, 100, gt); y += h + 14;
            Value(g, y, h, "RAM", s.Ram.ToString("0"), "%", s.RamUsed.ToString("0.0", De) + " / " + s.RamTotal.ToString("0", De) + " GB", Color.FromArgb(186, 147, 255), s.HRam, 100, -1); y += h + 14; double max = 100000; foreach (double v in s.HNet.ToArray()) max = Math.Max(max, v); bool mb = s.Rx >= 1e6; Value(g, y, h, "INTERNET", mb ? (s.Rx / 1e6).ToString(s.Rx >= 1e8 ? "0" : "0.0", De) : (s.Rx / 1e3).ToString("0"), mb ? "MB/s" : "KB/s", "\u2191 " + Rate(s.Tx), Color.FromArgb(255, 183, 77), s.HNet, max, -1);
            if (back != null && PrintInfo.On) Look.UnderDark(g); else Look.Under(g);
        }
        return b;
    }
}

static partial class Pages
{
    public static void Sign(Graphics g, int code, float x, float y, float z) { Icon(g, code, x, y, z); }
    static Bitmap TallPage(out Graphics g) { var b = new Bitmap(462, 1920, PixelFormat.Format32bppRgb); g = Start(b); return b; }
    static void WetterHoch(Graphics g, Weather.Data w, DateTime now, Color card)
    {
        bool live = card.A == 0; Color dim = live ? Color.FromArgb(205, 214, 232) : Dim, blue = live ? Color.FromArgb(150, 208, 255) : Blue; string t, fl, hi, lo; Deg(g, w.Temp, out t); T(g, Cut(g, Weather.City, Norm, 290), Norm, blue, 28, 28); string z = now.Uhr(); T(g, z, Norm, dim, 434 - W(g, z, Norm), 28);
        T(g, t, Huge, Text, 24, 76); T(g, Cut(g, Weather.Word(w.Code), Mid, 410), Mid, Text, 28, 316); Deg(g, w.Feels, out fl); T(g, Sp.T("gef\u00fchlt ", "feels like ") + fl, Small, dim, 28, 384); T(g, Sp.T("Wind ", "Wind ") + Mass.Wind(w.Wind), Small, dim, 28, 426); if (!live) Icon(g, w.Code, 111, 540, 240);
        float top = 860, h = (Lage.Boden - top - 16) / 5f; for (int i = 0; i < 5 && i < w.Days.Count; i++)
        {
            var d = w.Days[i]; float y = top + i * h; if (!live) Painter.Round(g, card, new RectangleF(16, y, 430, h - 12), 36); bool td = d.Date.Date == now.Date; T(g, td ? Sp.T("Heute", "Today") : d.Date.ToString("dddd", De), Small, td ? blue : Text, 38, y + 18); Icon(g, d.Code, 38, y + 62, 110); Deg(g, d.Max, out hi); Deg(g, d.Min, out lo); T(g, hi, Big, Text, 300 - W(g, hi, Big), y + 66); T(g, lo, Norm, dim, 318, y + 96); string r = d.Rain.ToString("0", De) + (d.Code >= 71 && d.Code <= 77 || d.Code == 85 || d.Code == 86 ? Sp.T(" % Schnee", " % snow") : Sp.T(" % Regen", " % rain")); T(g, r, Tiny, blue, 424 - W(g, r, Tiny), y + 22);
        }
        Look.Under(g);
    }
    static Bitmap DruckerHoch(DateTime now)
    {
        Graphics g; var b = TallPage(out g); Color green = Color.FromArgb(129, 220, 132), orange = Color.FromArgb(255, 183, 77); using (g)
        {
            string st = Printer.State; Color c = st == "paused" ? orange : green; T(g, Cut(g, Printer.Title, Mid, 270), Mid, Blue, 28, 34); string z = now.Uhr(); T(g, z, Mid, Dim, 434 - W(g, z, Mid), 34); T(g, StateWord(st), Big, c, 26, 104);
            if (Printer.Printing)
            {
                float y = 214; foreach (string s in Lage.Wrap(delegate(string q) { return W(g, q, Norm); }, Printer.Job, 406, 3)) { T(g, s, Norm, Text, 28, y); y += 48; } string p = Printer.Progress.ToString("0", De); float cx = 231, cy = 620; if (Druckbild.An) { Painter.Round(g, Card, new RectangleF(16, 400, 430, 380), 40); Druckbild.Zeichne(g, new RectangleF(40, 420, 382, 340), Druckbild.Stand, c); using (var f = F(72, true)) C(g, p + " %", f, Text, cx, 784); } else { using (var a = new Pen(Color.FromArgb(45, c), 34)) g.DrawArc(a, cx - 180, cy - 180, 360, 360, 0, 360); using (var a = new Pen(c, 34)) { a.StartCap = a.EndCap = LineCap.Round; if (Printer.Progress >= 1) g.DrawArc(a, cx - 180, cy - 180, 360, 360, -90, (float)(3.6 * Printer.Progress)); } using (var f = F(130, true)) C(g, p, f, Text, cx, cy - 96); C(g, "%", Mid, Dim, cx, cy + 58); }
                string r = "", e = ""; if (Printer.Secs > 0) { var rem = TimeSpan.FromSeconds(Printer.Secs); r = (rem.TotalHours >= 1 ? (int)rem.TotalHours + Sp.T(" Std ", " h ") : "") + rem.Minutes + Sp.T(" Min", " min"); var end = now + rem; e = Sp.T("fertig um ", "done at ") + end.Uhr() + (end.Date > now.Date.AddDays(1) ? end.ToString(Sp.T(" (d.M.)", " (d MMM)"), De) : end.Date > now.Date ? Sp.T(" (morgen)", " (tomorrow)") : ""); } else if (Printer.Remain > 0) e = Sp.T("Restzeit wird gemessen \u2026", "Measuring time left \u2026"); if (r != "") { C(g, Sp.T("noch", "left"), Norm, Dim, 231, 880); using (var f = F(r.Length > 11 ? 58 : 68, true)) C(g, r, f, Text, 231, 926); } C(g, e, Norm, Dim, 231, 1020); if (Printer.Layers > 0) C(g, Sp.T("Schicht ", "Layer ") + Printer.Layer.ToString("0", De) + Sp.T(" von ", " of ") + Printer.Layers.ToString("0", De), Small, Dim, 231, 1076);
            }
            else { float y = 500; foreach (string s in Lage.Wrap(delegate(string q) { return W(g, q, Big); }, st == "offline" ? Sp.T("Drucker ist aus", "Printer is off") : st == "finished" ? Printer.Job : Sp.T("Kein Druck l\u00e4uft", "Nothing is printing"), 406, 5)) { T(g, s, Big, Text, 28, y); y += 90; } T(g, now.ToString(Sp.T("dddd, d. MMMM", "dddd, d MMMM"), De), Small, Dim, 30, y + 20); }
            float h = (Lage.Ende - 1180 - 36) / 2f; TempHoch(g, 1180, h, Sp.T("D\u00dcSE", "NOZZLE"), Printer.Nozzle, Printer.NozzleT, orange); TempHoch(g, 1196 + h, h, Sp.T("BETT", "BED"), Printer.Bed, Printer.BedT, Color.FromArgb(77, 208, 225));
        }
        return b;
    }
    static void TempHoch(Graphics g, float y, float h, string n, double v, double z, Color c)
    {
        Painter.Round(g, Card, new RectangleF(16, y, 430, h), 36); T(g, n, Mid, c, 44, y + 28); string s; Deg0(g, Mass.Duese(v), out s); if (v < 0) s = "--"; using (var f = F(110, true)) T(g, s, f, Text, 40, y + 80); string t; Deg0(g, Mass.Duese(z), out t); T(g, z > 0 ? Sp.T("Ziel ", "Target ") + t : Printer.Cloud ? "" : Sp.T("aus", "off"), Norm, Dim, 44, y + h - 122); Painter.Round(g, Bg, new RectangleF(44, y + h - 52, 374, 26), 26); double q = z > 0 ? Math.Min(1, v / z) : 0; if (q > 0.08) Painter.Round(g, c, new RectangleF(44, y + h - 52, (float)(374 * q), 26), 26);
    }
    static Bitmap FertigHoch(string job, DateTime at)
    {
        Graphics g; var b = TallPage(out g); Color green = Color.FromArgb(129, 220, 132); using (g) { Painter.Round(g, Color.FromArgb(18, 46, 30), new RectangleF(20, 20, 422, 1880), 48); using (var q = new SolidBrush(green)) g.FillEllipse(q, 91, 380, 280, 280); using (var p = new Pen(Color.FromArgb(18, 46, 30), 34)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new[] { new Point(163, 525), new Point(213, 577), new Point(301, 467) }); } using (var f = F(104, true)) { C(g, Sp.T("Druck", "Print"), f, Text, 231, 760); C(g, Sp.T("ist", "is"), f, Text, 231, 880); C(g, Sp.T("fertig!", "done!"), f, Text, 231, 1000); } float y = 1200; foreach (string s in Lage.Wrap(delegate(string q) { return W(g, q, Mid); }, job, 380, 4)) { C(g, s, Mid, green, 231, y); y += 58; } C(g, Sp.T("Fertig seit ", "Finished at ") + at.Uhr() + Uhrzeit.Wort, Small, Dim, 231, y + 40); } return b;
    }
}

static partial class Tech
{
    static void RowHoch(Graphics g, float y, float h, string label, string big, Color bc, string small, double bar, Color m, Color m2) { Frame(g, 20, y, 422, h, 18, m, true); T(g, label, Lab, m2, 44, y + 14); if (small != "") T(g, small, Small, Color.FromArgb(225, 225, 230), 418 - W(g, small, Small), y + 16); float my = y + (bar >= 0 ? h - 86 : (h - 40) / 2 + 4); T(g, big, Val, bc, 44, my); if (bar >= 0) Bar(g, 44, y + h - 26, 374, bar, m); }
    static Bitmap DrawHoch(Stats s, DateTime now, Bitmap pic)
    {
        Color m = Accent(false), m2 = Accent(true), white = Color.FromArgb(245, 245, 248); var bmp = new Bitmap(462, 1920, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Color.Black); Frame(g, 20, 22, 422, 262, 30, m, true); string t = now.Uhr(); using (var cf = F(Math.Min(136, 136 * 384 / Math.Max(1, W(g, t, Clock))), FontStyle.Bold)) T(g, t, cf, white, 231 - W(g, t, cf) / 2, 30 + (136 - cf.Size) * 0.6f); string sec = now.ToString("ss", De); T(g, sec, Sec, m, 231 - W(g, sec, Sec) / 2, 200); using (var a = new Pen(Color.FromArgb(110, m), 3)) { g.DrawLine(a, 52, 236, 172, 236); g.DrawLine(a, 290, 236, 410, 236); }
            Frame(g, 20, 306, 422, 134, 22, m, true); T(g, now.ToString(Sp.T("ddd, d. MMMM", "ddd, d MMMM"), De), Day, m2, 46, 318); if (Weather.Now != null) Pages.Line(g, 44, 374, 52); else T(g, now.ToString("yyyy", De), Day, white, 46, 376);
            using (var p = Shape(20, 462, PicW, PicH, 34)) { if (pic != null) { g.SetClip(p); g.DrawImage(pic, new Rectangle(20, 462, PicW, PicH)); g.ResetClip(); } else { float cx = 231, cy = 462 + PicH / 2f; Hex(g, m); using (var b = new SolidBrush(Color.FromArgb(230, 0, 0, 0))) g.FillEllipse(b, cx - 196, cy - 196, 392, 392); Arc(g, cx, cy, 174, 22, s.Cpu, m); Arc(g, cx, cy, 140, 14, s.HasGpu ? s.Gpu : 0, m2); string v = s.Cpu.ToString("0"); float w = W(g, v, Ring); T(g, v, Ring, white, cx - w / 2 - 14, cy - 66); T(g, "%", Day, m, cx + w / 2 - 6, cy - 14); T(g, "CPU", Lab, m2, cx - W(g, "CPU", Lab) / 2, cy + 44); } } Frame(g, 20, 462, PicW, PicH, 34, m, false);
            double ct = Sensors.Cpu, gt = s.GpuTemp > 0 ? s.GpuTemp : Sensors.Gpu; float y = 462 + PicH + 20, h = (Lage.Ende - y - 20 - 4 * 16) / 5f, d = h + 16; RowHoch(g, y, h, "CPU", ct > 0 ? Mass.Pc(ct) : s.Cpu.ToString("0") + " %", Heat(ct, white), ct > 0 ? s.Cpu.ToString("0") + " %" : "", s.Cpu, m, m2); RowHoch(g, y + d, h, Sp.T("GRAFIK", "GRAPHICS"), gt > 0 ? Mass.Pc(gt) : s.HasGpu ? s.Gpu.ToString("0") + " %" : "--", Heat(gt, white), gt > 0 ? s.Gpu.ToString("0") + " %" : "", s.HasGpu ? s.Gpu : 0, m, m2); RowHoch(g, y + 2 * d, h, Sp.T("SPEICHER", "MEMORY"), s.RamUsed.ToString("0.0", De) + " GB", white, s.Ram.ToString("0") + " %", s.Ram, m, m2);
            RowHoch(g, y + 3 * d, h, Sensors.Fan > 0 ? Sp.T("CPU-L\u00dcFTER", "CPU FAN") : "UPLOAD", Sensors.Fan > 0 ? Sensors.Fan.ToString("0") + Sp.T(" U/min", " rpm") : Rate(s.Tx), white, "", -1, m, m2); if (PrintInfo.On) { string pt = PrintInfo.Time(true); RowHoch(g, y + 4 * d, h, Sp.T("3D-DRUCK", "3D PRINT"), pt == "" ? PrintInfo.Pct : pt, white, pt == "" ? "" : PrintInfo.Pct, Printer.Progress, m, m2); } else RowHoch(g, y + 4 * d, h, "DOWNLOAD", Rate(s.Rx), white, "", -1, m, m2);
        }
        return bmp;
    }
    static void Hex(Graphics g, Color m) { using (var a = new Pen(Color.FromArgb(28, m), 2)) for (int y = 0; y < 16; y++) for (int x = 0; x < 9; x++) { float hx = 20 + x * 60 + (y & 1) * 30, hy = 470 + y * 52; var h = new PointF[6]; bool ok = true; for (int i = 0; i < 6; i++) { h[i] = new PointF(hx + 34 * (float)Math.Sin(i * Math.PI / 3), hy + 34 * (float)Math.Cos(i * Math.PI / 3)); if (h[i].X < 27 || h[i].X > 435 || h[i].Y < 470 || h[i].Y > 454 + PicH) ok = false; } if (ok) g.DrawPolygon(a, h); } }
}
