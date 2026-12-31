// Langblick - neue Ansichten im kantigen Stil. H ist die nutzbare Hoehe: beim Drucken bleibt unten Platz fuer den Druckbalken.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;

class Tile { public string Title = "", Big = "--", Unit = "", Sub = ""; public Color Col; public double Pct = -1; public double[] Hist; public double Max; }

static partial class Look
{
    static readonly CultureInfo De = Sp.Kultur; static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(); static readonly string face = Face(); public static string Schrift { get { return face; } }
    static string Face() { using (var f = new Font("Bahnschrift", 20, GraphicsUnit.Pixel)) return f.Name == "Bahnschrift" ? "Bahnschrift" : "Segoe UI"; }
    static readonly Color White = Color.FromArgb(245, 245, 248), Dim = Color.FromArgb(165, 170, 184);
    static Color Main { get { return Tech.Accent(false); } } static Color Second { get { return Tech.Accent(true); } }
    static Font F(int px, bool b) { string k = px + (b ? "b" : ""); lock (fonts) { Font f; if (!fonts.TryGetValue(k, out f)) fonts[k] = f = new Font(face, px, b ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); return f; } }
    static float W(Graphics g, string s, Font f) { if (Smiley.Has(s)) { float w = 0; foreach (var k in Smiley.Split(s)) w += k.Key ? Smiley.Width(f) : Part(g, k.Value, f); return w; } return g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width; }
    // Breite eines Textstuecks, Leerzeichen am Rand zaehlen mit
    static float Part(Graphics g, string s, Font f) { using (var q = new StringFormat(StringFormat.GenericTypographic)) { q.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces; return g.MeasureString(s, f, 9999, q).Width; } }
    static void T(Graphics g, string s, Font f, Color c, float x, float y) { if (Smiley.Has(s)) { foreach (var k in Smiley.Split(s)) if (k.Key) { Smiley.Draw(g, k.Value, f, x, y); x += Smiley.Width(f); } else { using (var b = new SolidBrush(c)) g.DrawString(k.Value, f, b, x, y, StringFormat.GenericTypographic); x += Part(g, k.Value, f); } return; } using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic); }
    static void C(Graphics g, string s, Font f, Color c, float mid, float y) { T(g, s, f, c, mid - W(g, s, f) / 2, y); }
    static Font Fit(Graphics g, string s, int px, bool b, float max) { while (px > 16 && W(g, s, F(px, b)) > max) px -= Math.Max(2, px / 14); return F(px, b); }
    static string Cut(Graphics g, string s, Font f, float w) { if (W(g, s, f) <= w) return s; while (s.Length > 1 && W(g, s + "\u2026", f) > w) s = Smiley.Shorter(s); return s.TrimEnd() + "\u2026"; }
    static List<string> Wrap(Graphics g, string s, Font f, float w, int max)
    {
        var l = new List<string>(); string cur = ""; foreach (string x in s.Split(' ')) { string t = cur == "" ? x : cur + " " + x; if (cur != "" && W(g, t, f) > w) { l.Add(cur); cur = x; } else cur = t; } l.Add(cur);
        if (l.Count > max) { string rest = string.Join(" ", l.Skip(max - 1)); l = l.Take(max - 1).ToList(); l.Add(Cut(g, rest, f, w)); } else l[l.Count - 1] = Cut(g, l[l.Count - 1], f, w); return l;
    }
    static Bitmap New(out Graphics g) { var b = new Bitmap(1920, 462, PixelFormat.Format32bppRgb); g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Color.Black); return b; }
    static int H { get { return PrintInfo.On ? 408 : 462; } }
    static void Foot(Graphics g)
    {
        if (!PrintInfo.On) return; var gr = Color.FromArgb(129, 220, 132); string t = PrintInfo.Text; var f = F(32, true); float w = W(g, t, f); T(g, t, f, gr, 28, 414);
        using (var b = new SolidBrush(Color.FromArgb(45, gr))) g.FillRectangle(b, 60 + w, 426, 1832 - w, 14); using (var b = new SolidBrush(gr)) g.FillRectangle(b, 60 + w, 426, (float)((1832 - w) * Printer.Progress / 100), 14);
    }
    static void Graph(Graphics g, double[] v, double max, Color c, RectangleF r)
    {
        if (v == null || v.Length < 2 || max <= 0) return; var p = new PointF[v.Length]; for (int i = 0; i < v.Length; i++) p[i] = new PointF(r.Right - (v.Length - 1 - i) * r.Width / Math.Max(1, Math.Max(20, v.Length) - 1), r.Bottom - (float)(Math.Max(0, Math.Min(1, v[i] / max)) * r.Height));
        var q = new List<PointF>(p); q.Add(new PointF(p[p.Length - 1].X, r.Bottom)); q.Add(new PointF(p[0].X, r.Bottom)); using (var b = new SolidBrush(Color.FromArgb(50, c))) g.FillPolygon(b, q.ToArray()); using (var a = new Pen(c, 4)) { a.LineJoin = LineJoin.Round; g.DrawLines(a, p); }
    }
    static double[] Arr(Queue<double> q) { lock (q) return q.ToArray(); }
    static string N(double v) { return v.ToString("N0", De); }
    public static string Watt(double w, out string unit) { if (Math.Abs(w) >= 1000) { unit = "kW"; return (w / 1000).ToString("0.00", De); } unit = "W"; return w.ToString("0"); }

    public static readonly string[] TileNames = { Sp.T("(leer)", "(empty)"), Sp.T("Uhr", "Clock"), "CPU", Sp.T("Grafikkarte", "Graphics card"), Sp.T("Arbeitsspeicher", "Memory"), "Internet", Sp.T("Wetter", "Weather"), Sp.T("3D-Druck", "3D print"), "YouTube", "Twitch", "Instagram", Sp.T("Eigene Zahl", "Own number"), Sp.T("Musik", "Music"), Sp.T("N\u00e4chster Termin", "Next event"), "Countdown", Sp.T("Solaranlage", "Solar power"), Sp.T("Handy-Akku", "Phone battery"), Sp.T("Spiel-FPS", "Game FPS"), Sp.T("Festplatte C", "Drive C"), Sp.T("CPU-L\u00fcfter", "CPU fan"), Sp.T("Druckkosten", "Print costs"), Sp.T("Mikro", "Mic"), Sp.T("M\u00fcllabfuhr", "Bin collection"), Sp.T("Was bremst?", "What's slow?"), Sp.T("E-Mails", "Emails") };
    // Auswahl fuer die eigene Ansicht; die alten Felder fuer Abo-Zahlen und Countdown gibt es nicht mehr
    public static readonly int[] Pick = { 0, 1, 2, 3, 4, 5, 6, 7, 12, 13, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24 };
    static double disk = -1, diskFree; static DateTime diskAt;
    public static Tile Get(int id, Stats s, DateTime now)
    {
        var t = new Tile { Col = Second, Title = TileNames[Math.Max(0, Math.Min(TileNames.Length - 1, id))].ToUpper(De) }; double ct = Sensors.Cpu, gt = s.GpuTemp > 0 ? s.GpuTemp : Sensors.Gpu;
        switch (id)
        {
            case 1: t.Title = now.ToString("dddd", De).ToUpper(De); t.Big = now.Uhr(); t.Sub = now.ToString(Sp.T("d. MMMM", "d MMMM"), De); break;
            case 2: t.Big = s.Cpu.ToString("0"); t.Unit = "%"; t.Pct = s.Cpu; t.Sub = ct > 0 ? Mass.Pc(ct) : ""; t.Hist = Arr(s.HCpu); t.Max = 100; break;
            case 3: t.Title = Sp.T("GRAFIK", "GRAPHICS"); if (s.HasGpu) { t.Big = s.Gpu.ToString("0"); t.Unit = "%"; t.Pct = s.Gpu; t.Hist = Arr(s.HGpu); t.Max = 100; } t.Sub = gt > 0 ? Mass.Pc(gt) : ""; break;
            case 4: t.Title = Sp.T("SPEICHER", "MEMORY"); t.Big = s.Ram.ToString("0"); t.Unit = "%"; t.Pct = s.Ram; t.Sub = s.RamUsed.ToString("0.0", De) + Sp.T(" von ", " of ") + s.RamTotal.ToString("0") + " GB"; t.Hist = Arr(s.HRam); t.Max = 100; break;
            case 5: { bool mb = s.Rx >= 1e6; t.Big = mb ? (s.Rx / 1e6).ToString(s.Rx >= 1e8 ? "0" : "0.0", De) : (s.Rx / 1e3).ToString("0"); t.Unit = mb ? "MB/s" : "KB/s"; t.Sub = "Upload " + (s.Tx >= 1e6 ? (s.Tx / 1e6).ToString("0.0", De) + " MB/s" : (s.Tx / 1e3).ToString("0") + " KB/s"); t.Hist = Arr(s.HNet); t.Max = Math.Max(1e5, t.Hist.Length > 0 ? t.Hist.Max() : 0); break; }
            case 6: { var w = Weather.Now; if (w == null) { t.Sub = Sp.T("Ort einstellen", "Set location"); break; } t.Title = Weather.City.ToUpper(De); t.Big = Math.Round(Mass.Aussen(w.Temp)).ToString("0").Replace("-0", "0") + "\u00b0"; t.Sub = Weather.Word(w.Code) + (w.Days.Count > 0 ? Sp.T(", bis ", ", up to ") + Math.Round(Mass.Aussen(w.Days[0].Max)).ToString("0") + "\u00b0" : ""); break; }
            case 7: if (PrintInfo.On) { t.Big = Printer.Progress.ToString("0"); t.Unit = "%"; t.Pct = Printer.Progress; t.Sub = PrintInfo.Time(false); } else { t.Big = !Printer.Online ? "--" : Printer.State == "offline" ? Sp.T("aus", "off") : Sp.T("bereit", "ready"); t.Sub = Printer.Online && Printer.State != "offline" && Printer.Nozzle > 0 ? Sp.T("D\u00fcse ", "Nozzle ") + Mass.Duese(Printer.Nozzle).ToString("0") + (Mass.DruckF ? " \u00b0F" : " \u00b0C") : ""; } t.Col = Color.FromArgb(129, 220, 132); break;
            case 12: t.Title = Music.Playing ? Sp.T("MUSIK", "MUSIC") : Sp.T("MUSIK (PAUSE)", "MUSIC (PAUSED)"); if (Music.Title == "") { t.Title = Sp.T("MUSIK", "MUSIC"); t.Sub = Sp.T("nichts l\u00e4uft", "nothing playing"); } else { t.Big = Music.Title; t.Sub = Music.Artist; if (Music.Length > TimeSpan.Zero) t.Pct = 100 * Music.Pos.TotalSeconds / Music.Length.TotalSeconds; } break;
            case 13: { var e = Calendar2.Upcoming(1); t.Title = Sp.T("TERMIN", "EVENT"); if (e.Count == 0) t.Sub = Calendar2.Used ? Sp.T("nichts geplant", "nothing planned") : Sp.T("nicht eingerichtet", "not set up"); else { t.Big = e[0].Title; t.Sub = When(e[0], now); } break; }
            case 14: { var c = Countdown.Active(now); if (c.Count == 0) t.Sub = Sp.T("nichts eingetragen", "nothing entered"); else { var p = Countdown.Parts(c[0].At, now); t.Title = c[0].Name.ToUpper(De); t.Big = p[0]; t.Unit = p[1]; t.Sub = c[0].At.Date == now.Date && c[0].At.TimeOfDay != TimeSpan.Zero ? Sp.T("um ", "at ") + c[0].At.Uhr() + Uhrzeit.Wort : c[0].At.ToString(Sp.T("ddd, d. MMM", "ddd, d MMM"), De); } break; }
            case 15: t.Title = "SOLAR"; t.Col = Color.FromArgb(255, 210, 60); if (!Solar.Ok) t.Sub = Solar.Error == "" ? Sp.T("nicht eingerichtet", "not set up") : Solar.Error; else { string u; t.Big = Watt(Solar.Power, out u); t.Unit = u; t.Sub = Solar.Day >= 0 ? Sp.T("heute ", "today ") + (Solar.Day / 1000).ToString("0.0", De) + " kWh" : ""; t.Hist = Arr(Solar.Hist); t.Max = Solar.Peak; } break;
            case 16: t.Title = Sp.T("HANDY", "PHONE"); if (Phone.Battery < 0) t.Sub = Sp.T("noch keine Daten", "no data yet"); else { t.Big = Phone.Battery.ToString(); t.Unit = "%"; t.Pct = Phone.Battery; t.Col = Phone.Battery <= 15 && !Phone.Charging ? Color.FromArgb(255, 80, 70) : Color.FromArgb(129, 220, 132); t.Sub = Phone.Charging ? Sp.T("l\u00e4dt", "charging") : Phone.Battery <= 15 ? Sp.T("bitte laden", "please charge") : Sp.T("Akku", "Battery"); } break;
            case 17: t.Title = "FPS"; if (Game.Fps >= 0) { t.Big = Game.Fps.ToString("0"); t.Hist = Arr(Game.Hist); t.Max = Math.Max(60, t.Hist.Length > 0 ? t.Hist.Max() : 60); } t.Sub = Game.Running ? (Game.Fps < 0 && Game.Note != "" ? Game.Note : Game.Schoen(Game.Name)) : Sp.T("kein Spiel", "no game"); break;
            case 18: if ((now - diskAt).TotalSeconds > 30) { diskAt = now; try { var d = new DriveInfo("C"); disk = 100.0 * (d.TotalSize - d.AvailableFreeSpace) / d.TotalSize; diskFree = d.AvailableFreeSpace / 1e9; } catch { disk = -1; } } t.Title = Sp.T("FESTPLATTE C", "DRIVE C"); if (disk >= 0) { t.Big = disk.ToString("0"); t.Unit = "%"; t.Pct = disk; t.Sub = N(diskFree) + Sp.T(" GB frei", " GB free"); } break;
            case 19: t.Title = Sp.T("CPU-L\u00dcFTER", "CPU FAN"); if (Sensors.Fan > 0) { t.Big = Sensors.Fan.ToString("0"); t.Unit = Sp.T("U/min", "rpm"); } else t.Sub = Sp.T("keine Daten", "no data"); break;
            case 20: { double st, fi; if (Cost(out st, out fi)) { t.Big = (st + fi).ToString("0.00", De); t.Unit = Geld.Zeichen; t.Sub = fi > 0 ? Sp.T("Strom ", "Power ") + st.ToString("0.00", De) + Sp.T("  Filament ", "  filament ") + fi.ToString("0.00", De) : Sp.T("bisher, nur Strom", "so far, power only"); } else t.Sub = Sp.T("kein Druck", "no print"); t.Col = Color.FromArgb(129, 220, 132); break; }
            case 21: if (!Mic.Found) t.Sub = Sp.T("keins gefunden", "none found"); else { t.Big = Mic.Muted ? Sp.T("STUMM", "MUTED") : Sp.T("AN", "ON"); t.Col = Mic.Muted ? Marks.Red : Color.FromArgb(48, 209, 88); t.Sub = Mic.App == "" ? Sp.T("niemand h\u00f6rt zu", "nobody is listening") : Mic.App; } break;
            case 22: { DateTime d; string w; t.Title = Sp.T("M\u00dcLL", "BINS"); if (!Muell.Next(now, out d, out w)) t.Sub = Sp.T("nicht eingerichtet", "not set up"); else { t.Big = w; t.Sub = Muell.When(d, now); t.Col = Muell.Tint(w); } break; }
            case 24: t.Col = Color.FromArgb(90, 170, 255); if (!Post.An) t.Sub = Sp.T("nicht eingerichtet", "not set up"); else if (!Post.Geladen) t.Sub = Sp.T("wird abgerufen", "checking"); else { var q = Post.Neue; t.Big = Post.Zahl.ToString(); t.Sub = Post.Zahl == 0 ? Sp.T("alles gelesen", "all read") : Post.NurZahl || q.Count == 0 ? Sp.T("ungelesen", "unread") : q[0].Von; } break;
            case 23: { var a = Bremse.Top; t.Title = Sp.T("WAS BREMST?", "WHAT'S SLOW?"); if (a.Count > 0) { t.Big = a[0].Name; t.Sub = a[0].Cpu.ToString("0") + " % CPU"; t.Pct = a[0].Cpu; } break; }
        }
        return t;
    }
    public static Bitmap Bremst(Stats s, DateTime now)
    {
        Program.RamPct = s.Ram; var l = Bremse.Top; if (l.Count == 0) return Painter.Note(Sp.T("Moment \u2026", "One moment \u2026"), Sp.T("Ich schaue, was l\u00e4uft", "Checking what is running")); if (Lage.Hoch) return BremstHoch(s); Graphics g; var b = New(out g); using (g)
        {
            float h = H - 40; Tech.Frame(g, 20, 20, 460, h, 24, Main, true); T(g, Sp.T("WAS BREMST?", "WHAT'S SLOW?"), F(32, true), Second, 48, 42); double c = Bremse.Total; var top = l[0]; bool hard = c >= 88, mid = c >= 50; var col = hard ? Color.FromArgb(255, 80, 70) : mid ? Color.FromArgb(255, 180, 50) : Color.FromArgb(90, 220, 120); string w = s.Ram >= 93 ? Sp.T("Speicher voll", "Memory full") : hard ? Sp.T("Am Limit", "At the limit") : mid ? Sp.T("Gut besch\u00e4ftigt", "Quite busy") : Sp.T("Alles ruhig", "All quiet"); var wf = Fit(g, w, 62, true, 404); T(g, w, wf, col, 48, 96);
            string q = c.ToString("0"); T(g, q, F(110, true), White, 46, 178); T(g, "% CPU", F(38, false), Dim, 60 + W(g, q, F(110, true)), 246); T(g, Sp.T("Speicher ", "Memory ") + s.RamUsed.ToString("0.0", De) + Sp.T(" von ", " of ") + s.RamTotal.ToString("0") + " GB", F(30, false), s.Ram >= 93 ? col : Dim, 48, h - 32);
            List(g, Sp.T("RECHENLEISTUNG", "CPU POWER"), l.Take(5).ToList(), 498, h, delegate(Bremse.App a) { return a.Cpu.ToString(a.Cpu < 9.95 ? "0.0" : "0", De) + " %"; }, delegate(Bremse.App a) { return a.Cpu / 100; }); double mt = Math.Max(1, s.RamTotal); List(g, Sp.T("SPEICHER", "MEMORY"), l.OrderByDescending(delegate(Bremse.App a) { return a.Mem; }).Take(5).ToList(), 1208, h, delegate(Bremse.App a) { return a.Mem.ToString("0.0", De) + " GB"; }, delegate(Bremse.App a) { return a.Mem / mt; }); Foot(g);
        }
        return b;
    }
    static void List(Graphics g, string title, List<Bremse.App> l, float x, float h, Func<Bremse.App, string> val, Func<Bremse.App, double> part)
    {
        Tech.Frame(g, x, 20, 692, h, 24, Main, true); T(g, title, F(32, true), Second, x + 28, 42); float step = (h - 82) / 5; for (int i = 0; i < l.Count; i++) { float y = 88 + i * step; string v = val(l[i]); double k = Math.Max(0, Math.Min(1, part(l[i]))); var f = F(36, i == 0); float vw = W(g, v, f); T(g, Cut(g, l[i].Name, f, 620 - vw), f, i == 0 ? White : Color.FromArgb(215, 220, 232), x + 28, y); T(g, v, f, i == 0 ? White : Dim, x + 664 - vw, y); using (var a = new SolidBrush(Color.FromArgb(40, Main))) g.FillRectangle(a, x + 28, y + 46, 636, 8); using (var a = new SolidBrush(k > 0.5 ? Color.FromArgb(255, 80, 70) : Main)) g.FillRectangle(a, x + 28, y + 46, (float)Math.Max(3, 636 * k), 8); }
    }
    // Strom bis jetzt (Laufzeit mal Durchschnittsleistung) und Filament fuer den ganzen Druck, soweit die Cloud das Gewicht kennt
    public static bool Cost(out double strom, out double filament)
    {
        strom = filament = 0; if (!PrintInfo.On) return false; double h = Printer.Elapsed / 3600; strom = h * Store.I("DruckerWatt", 120) / 1000.0 * Store.I("StromCent100", 3500) / 10000.0; filament = Printer.Grams * Store.I("SpuleCent", 1800) / 100000.0; return true;
    }
    static string When(Event e, DateTime now) { string d = e.Start.Date <= now.Date ? Sp.T("heute", "today") : e.Start.Date == now.Date.AddDays(1) ? Sp.T("morgen", "tomorrow") : e.Start.ToString(Sp.T("ddd, d. MMM", "ddd, d MMM"), De); return e.AllDay ? d : e.Start <= now ? Sp.T("l\u00e4uft bis ", "until ") + e.End.Uhr() : d + " " + e.Start.Uhr(); }

    static void Box(Graphics g, Tile t, float x, float y, float w, float h)
    {
        Tech.Frame(g, x, y, w, h, 24, Main, true); float iw = w - 52, cx = x + w / 2; T(g, Cut(g, t.Title, F(32, true), iw - 60), F(32, true), t.Col, x + 28, y + 22);
        bool words = t.Unit == "" && t.Big.Length > 7 && t.Big.Any(char.IsLetter);
        if (words) { var f = F(44, true); var l = Wrap(g, t.Big, f, iw, 3); for (int i = 0; i < l.Count; i++) T(g, l[i], f, White, x + 26, y + 84 + i * 54); }
        else
        {
            var uf = F(38, false); float uw = t.Unit == "" ? 0 : W(g, t.Unit, uf) + 12; bool under = uw > iw * 0.45f; var f = Fit(g, t.Big, 128, true, under ? iw : iw - uw); float bw = W(g, t.Big, f), bx = cx - (bw + (under ? 0 : uw)) / 2, by = y + 78 + (128 - f.Size) * 0.6f; T(g, t.Big, f, White, bx, by);
            if (uw > 0) { if (under) C(g, t.Unit, uf, Dim, cx, y + 210); else T(g, t.Unit, uf, Dim, bx + bw + 12, by + f.Size * 1.06f - 40); }
        }
        float sy = y + h - (t.Pct >= 0 ? 104 : t.Hist != null ? (Lage.Hoch ? 128 : 172) : 84); if (t.Hist != null && t.Pct < 0) Graph(g, t.Hist, t.Max, t.Col, Lage.Hoch ? new RectangleF(x + 26, y + h - 78, iw, 54) : new RectangleF(x + 26, y + h - 112, iw, 84));
        if (t.Sub != "") { var f = Fit(g, t.Sub, 34, false, iw); C(g, f.Size <= 20 ? Cut(g, t.Sub, f, iw) : t.Sub, f, Dim, cx, sy); }
        if (t.Pct >= 0) { const int n = 20; float s = iw / n; int on = t.Pct <= 0 ? 0 : Math.Max(1, (int)Math.Round(Math.Min(100, t.Pct) / 100 * n)); using (var a = new SolidBrush(t.Col)) using (var b = new SolidBrush(Color.FromArgb(45, t.Col))) for (int i = 0; i < n; i++) { float q = x + 26 + i * s, r = y + h - 48; g.FillPolygon(i < on ? a : b, new[] { new PointF(q + 5, r), new PointF(q + s - 1, r), new PointF(q + s - 6, r + 18), new PointF(q, r + 18) }); } }
    }
    static Bitmap Row(IList<Tile> l) { if (Lage.Hoch) return Stack(l); Graphics g; var b = New(out g); using (g) { int n = Math.Max(1, l.Count); float w = (1880 - (n - 1) * 18) / (float)n; for (int i = 0; i < l.Count; i++) if (l[i] != null) Box(g, l[i], 20 + i * (w + 18), 20, w, H - 40); Foot(g); } return b; }
    public static readonly int[] DefaultSlots = { 1, 2, 3, 6, 7 };
    public static int[] Slots() { var r = new int[5]; for (int i = 0; i < 5; i++) { r[i] = Store.I("Feld" + i, DefaultSlots[i]); if (!Pick.Contains(r[i])) r[i] = i == 3 ? 21 : i == 4 ? 22 : 0; } return r; }
    public static Bitmap Own(Stats s, DateTime now) { return Row(Slots().Select(delegate(int i) { return i == 0 ? null : Get(i, s, now); }).ToList()); }
    public static Bitmap Gaming(Stats s, DateTime now) { return Row(new[] { 17, 2, 3, 4, 1 }.Select(delegate(int i) { return Get(i, s, now); }).ToList()); }

    static string Min(TimeSpan t) { return (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"); }
    // Zwischenspeicher fuer das zweite Display, wenn es anders herum steht
    static Bitmap back2; static Bitmap backOf2; public static void Tausch() { { var t = back; back = back2; back2 = t; } { var t = backOf; backOf = backOf2; backOf2 = t; } }
    static DateTime flug; static float Flug() { var n = DateTime.Now; double d = (n - flug).TotalSeconds; flug = n; return (float)(0.018 / 0.085 * Math.Max(0.01, Math.Min(0.2, d))); }
    static Bitmap back, backOf;
    public static Bitmap Musik(DateTime now)
    {
        if (Music.Title == "") return Painter.Note(Sp.T("Gerade l\u00e4uft keine Musik", "No music playing right now"), Music.Status == Sp.T("l\u00e4uft", "running") ? Sp.T("Starte etwas in Spotify oder im Browser", "Start something in Spotify or in the browser") : Sp.T("Musikanzeige ", "Music display ") + Music.Status); if (Lage.Hoch) return MusikHoch(now);
        Graphics g; var b = New(out g); var cv = Music.Cover; using (var film = Film.Copy()) using (g)
        {
            Color ac = Main; float tx = 60; if (cv != null) lock (cv)
            {
                if (cv != backOf || back == null || back.Width != 1920) { if (back != null) back.Dispose(); back = new Bitmap(1920, 462, PixelFormat.Format32bppRgb); backOf = cv; using (var gb = Graphics.FromImage(back)) {
                using (var sm = new Bitmap(12, 4, PixelFormat.Format32bppRgb)) { using (var q = Graphics.FromImage(sm)) { q.InterpolationMode = InterpolationMode.HighQualityBilinear; q.DrawImage(cv, new Rectangle(0, 0, 12, 4)); } gb.InterpolationMode = InterpolationMode.HighQualityBicubic; gb.DrawImage(sm, new Rectangle(-120, -120, 2160, 700)); }
                using (var d = new SolidBrush(Color.FromArgb(165, 0, 0, 0))) gb.FillRectangle(d, 0, 0, 1920, 462); } }
                g.DrawImage(back, new Rectangle(0, 0, 1920, 462)); if (film == null) { float z = H - 60; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(cv, 40, 30, z * cv.Width / cv.Height, z); tx = 100 + z * cv.Width / cv.Height; }
            }
            if (film != null) { float z = Math.Min(H - 60, 402), fw = z * film.Width / film.Height; if (fw > 860) { z *= 860 / fw; fw = 860; } g.InterpolationMode = InterpolationMode.Bilinear; g.DrawImage(film, 40, 30 + (H - 60 - z) / 2, fw, z); using (var q = new Pen(Color.FromArgb(120, 255, 255, 255), 2)) g.DrawRectangle(q, 40, 30 + (H - 60 - z) / 2, fw, z); tx = 100 + fw; }
            float w = 1860 - tx; var f = Fit(g, Music.Title, 92, true, w); if (f.Size < 56) f = F(56, true); T(g, Cut(g, Music.Title, f, w), f, White, tx, 66 + (92 - f.Size) / 2); T(g, Cut(g, Music.Artist, F(52, false), w), F(52, false), Color.FromArgb(215, 218, 228), tx, 180); string clock = now.Uhr(); T(g, clock, F(40, true), Dim, 1860 - W(g, clock, F(40, true)), 22); if (!Music.Playing) T(g, Sp.T("Pause", "Paused"), F(40, true), ac, tx, 22);
            if (Music.Length > TimeSpan.Zero) { var p = Music.Pos; float y = H - 122; using (var a = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(a, tx, y, w, 14); float pw = (float)(w * p.TotalSeconds / Music.Length.TotalSeconds); using (var a = new SolidBrush(ac)) { g.FillRectangle(a, tx, y, pw, 14); g.FillEllipse(a, tx + pw - 14, y - 7, 28, 28); } T(g, Min(p), F(34, false), White, tx, y + 30); string e = Min(Music.Length); T(g, e, F(34, false), White, 1860 - W(g, e, F(34, false)), y + 30); }
            Foot(g);
        }
        return b;
    }
    static void DateBox(Graphics g, DateTime now) { float h = H - 40; Tech.Frame(g, 20, 20, 400, h, 28, Main, true); C(g, now.ToString("dddd", De), F(42, true), Second, 220, 38); C(g, now.Day.ToString(), F(H > 420 ? 170 : 140, true), White, 220, 84); C(g, now.ToString("MMMM", De) + "  " + now.Uhr(), F(38, false), Dim, 220, H - 94); }
    public static Bitmap Kalender(DateTime now)
    {
        if (!Calendar2.Used) return Painter.Note(Sp.T("Noch kein Kalender verbunden", "No calendar connected yet"), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eInhalte\u201c", "Click the eye next to the clock, then \u201cContent\u201d on the left")); if (Simple) return KalenderEinfach(now); if (Lage.Hoch) return KalenderHoch(now); var l = Calendar2.Upcoming(6); Graphics g; var b = New(out g);
        using (g)
        {
            DateBox(g, now); if (l.Count == 0) T(g, Calendar2.Error != "" ? Sp.T("Kalender ", "Calendar ") + Calendar2.Error : Sp.T("Keine Termine in den n\u00e4chsten 60 Tagen", "No events in the next 60 days"), F(48, true), White, 480, H / 2 - 30);
            float h = (H - 40 - 28) / 3f; for (int i = 0; i < l.Count; i++) { float x = 440 + i / 3 * 737, y = 20 + i % 3 * (h + 14); bool today = l[i].Start.Date <= now.Date; Tech.Frame(g, x, y, 723, h, 18, today ? Main : Color.FromArgb(120, 128, 150), true); T(g, When(l[i], now), F(32, true), today ? Second : Dim, x + 26, y + 12); T(g, Cut(g, l[i].Title, F(44, true), 670), F(44, true), White, x + 26, y + h / 2 - 8); } Foot(g);
        }
        return b;
    }
    public static Bitmap Nachrichten(DateTime now)
    {
        var l = News.Items; if (l.Count == 0) return Painter.Note(News.Error == "" ? Sp.T("Nachrichten werden geladen \u2026", "Loading news \u2026") : Sp.T("Nachrichten ", "News ") + News.Error, ""); if (Lage.Hoch) return NachrichtenHoch(now); int i = (int)(now.Ticks / 10000000 / 12 % Math.Min(10, l.Count)); Graphics g; var b = New(out g);
        using (g)
        {
            Tech.Frame(g, 20, 20, 1880, H - 40, 34, Main, true); T(g, Cut(g, News.Source, F(36, true), 1200), F(36, true), Second, 64, 42); string r = (l[i][1] == "" ? "" : l[i][1] + "   ") + now.Uhr(); T(g, r, F(36, false), Dim, 1740 - W(g, r, F(36, false)), 42);
            var f = F(76, true); var z = Wrap(g, l[i][0], f, 1780, 99); if (z.Count > 2) { f = F(60, true); } z = Wrap(g, l[i][0], f, 1780, 3); float lh = f.Size * 1.2f, y = 100 + (H - 200 - z.Count * lh) / 2; foreach (string t in z) { T(g, t, f, White, 64, y); y += lh; }
            int n = Math.Min(10, l.Count); for (int k = 0; k < n; k++) using (var a = new SolidBrush(k == i ? Main : Color.FromArgb(60, Main))) g.FillRectangle(a, 64 + k * 46, H - 54, 36, 8); Foot(g);
        }
        return b;
    }
    public static Bitmap Sonne(DateTime now)
    {
        if (!Solar.Ok) return Painter.Note(Store.I("SolarArt", 0) == 0 ? Sp.T("Solaranlage noch nicht eingerichtet", "Solar power not set up yet") : Sp.T("Solaranlage ", "Solar power ") + (Solar.Error == "" ? Sp.T("wird geladen \u2026", "loading \u2026") : Solar.Error), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eGer\u00e4te\u201c", "Click the eye next to the clock, then \u201cDevices\u201d on the left")); if (Lage.Hoch) return SonneHoch(now); Graphics g; var b = New(out g); Color y = Color.FromArgb(255, 210, 60);
        using (g)
        {
            Tech.Frame(g, 20, 20, 760, H - 40, 34, y, true); T(g, Sp.T("Solaranlage", "Solar power"), F(40, true), y, 64, 42); string u, t = Look.Watt(Solar.Power, out u); T(g, t, F(190, true), White, 60, 100); T(g, u, F(64, true), Dim, 80 + W(g, t, F(190, true)), 216); T(g, Solar.Power > 5 ? Sp.T("wird gerade erzeugt", "being produced now") : Sp.T("gerade keine Sonne", "no sun right now"), F(38, false), Dim, 64, H - 92);
            Tech.Frame(g, 800, 20, 1100, H - 40, 34, y, true); Graph(g, Arr(Solar.Hist), Solar.Peak, y, new RectangleF(840, 130, 1020, H - 190)); string d = Solar.Day >= 0 ? Sp.T("Heute ", "Today ") + (Solar.Day / 1000).ToString("0.0", De) + " kWh" : Sp.T("Letzte 10 Minuten", "Last 10 minutes"); T(g, d, F(44, true), White, 844, 40);
            if (!double.IsNaN(Solar.Grid)) { string q = Look.Watt(Math.Abs(Solar.Grid), out u); q = (Solar.Grid < 0 ? Sp.T("Einspeisung ", "Feeding in ") : Sp.T("Aus dem Netz ", "From the grid ")) + q + " " + u; T(g, q, F(38, true), Solar.Grid < 0 ? Color.FromArgb(129, 220, 132) : Dim, 1730 - W(g, q, F(38, true)), 44); } Foot(g);
        }
        return b;
    }
    public static Bitmap Handy(Stats s, DateTime now)
    {
        var p = Lage.Hoch ? Phone.Tall : Phone.Picture; if (p != null) { Bitmap c; lock (p) c = new Bitmap(p); return PrintInfo.Badge(c); }
        if (Phone.Battery >= 0) return Row(new[] { Get(16, s, now), Get(1, s, now), Get(13, s, now) }); return Painter.Note(Sp.T("Noch nichts vom Handy", "Nothing from the phone yet"), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eGer\u00e4te\u201c", "Click the eye next to the clock, then \u201cDevices\u201d on the left"));
    }
    public static Bitmap Hinweis()
    {
        if (Lage.Hoch) return HinweisHoch();
        Graphics g; var b = New(out g); using (g) { var c = Alert.Col; using (var q = new LinearGradientBrush(new Rectangle(0, 0, 1920, 462), Color.FromArgb(c.R / 3, c.G / 3, c.B / 3), Color.FromArgb(c.R / 9, c.G / 9, c.B / 9), 0f)) g.FillRectangle(q, 0, 0, 1920, 462); Tech.Frame(g, 20, 20, 1880, 422, 44, c, false); bool only = Alert.Text == ""; var f = Fit(g, Alert.Title, 130, true, 1760); C(g, Alert.Title, f, White, 960, only ? 231 - f.Size * 0.66f : 74 + (130 - f.Size) / 2); if (!only) { var h = F(60, false); var l = Wrap(g, Alert.Text, h, 1740, 2); for (int i = 0; i < l.Count; i++) C(g, l[i], h, Color.FromArgb(225, 228, 236), 960, (l.Count == 1 ? 280 : 250) + i * 72); } } return b;
    }

    // Zwei Spielereien zum Entspannen
    static readonly Random rnd = new Random(); static float[][] star;
    public static Bitmap Regen() { var b = Rain.Frame(DateTime.Now); if (PrintInfo.On) using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; if (Lage.Hoch) UnderDark(g); else Foot2(g); } return b; }
    public static Bitmap Sterne()
    {
        if (star == null) { star = new float[260][]; for (int i = 0; i < star.Length; i++) star[i] = new[] { (float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() }; } if (Lage.Hoch) return SterneHoch(); Graphics g; var b = New(out g);
        using (g) { float dz = Flug(); foreach (var s in star) { float z0 = s[2]; s[2] -= dz; if (s[2] < 0.03f) { s[0] = (float)rnd.NextDouble() * 2 - 1; s[1] = (float)rnd.NextDouble() * 2 - 1; s[2] = 1; continue; } float x = 960 + s[0] * 500 / s[2], y = 231 + s[1] * 260 / s[2]; if (x < -50 || x > 1970 || y < -50 || y > 512) { s[2] = 0; continue; } int a = (int)(255 * Math.Min(1, 1.15 - s[2])); using (var p = new Pen(Color.FromArgb(Math.Max(20, a), s[0] > 0.6 ? Second : White), Math.Max(1.5f, 5 * (1 - s[2])))) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 960 + s[0] * 500 / z0, 231 + s[1] * 260 / z0, x, y); } } Foot2(g); } return b;
    }
    static void Foot2(Graphics g) { if (!PrintInfo.On) return; using (var k = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(k, 0, 408, 1920, 54); Foot(g); }
}
