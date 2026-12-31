// Lichtsignal fuer Schwerhoerige: Das ganze Display leuchtet langsam auf und ab, wenn etwas Wichtiges passiert. Bewusst sanft und langsam, damit es niemandem schadet.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

static class Licht
{
    const double Dauer = 9, Takt = 0.7; static readonly object schloss = new object(); static int art; static string text = ""; static Color farbe = Color.Orange; static DateTime von = DateTime.MinValue; // Takt: Wellen je Sekunde, weit unter der Grenze von drei Blitzen
    public static bool An { get { lock (schloss) { double t = (DateTime.Now - von).TotalSeconds; return t >= 0 && t < Dauer; } } } public static Color Farbe { get { return farbe; } }
    static readonly string[] Schluessel = { "LichtTimer", "LichtDruck", "LichtPost", "LichtWarn" };
    // was: 0 Timer, 1 Druck fertig, 2 Nachricht oder E-Mail, 3 Warnung, Regen und Muell
    public static void Los(int was, string titel, Color c) { if (!Store.B("Licht", false) || !Store.B(Schluessel[was], true) || Party.Full || was != 0 && Program.Nacht) return; Zeig(was, titel, c); }
    public static void Zeig(int was, string titel, Color c) { lock (schloss) { art = was; text = titel; farbe = c; von = DateTime.Now; } }
    public static double Welle { get { double t; lock (schloss) t = (DateTime.Now - von).TotalSeconds; double rand = Math.Min(1, Math.Min(t / 0.4, (Dauer - t) / 0.6)); return Math.Max(0, rand) * (0.55 - 0.45 * Math.Cos(2 * Math.PI * Takt * t)); } }
    public static Bitmap Bild() { return Look.Lichtbild(art, text, farbe, Welle); }
}

static partial class Look
{
    static Color Stufe(Color c, double k) { return Color.FromArgb((int)(10 + (c.R - 10) * k), (int)(12 + (c.G - 12) * k), (int)(20 + (c.B - 20) * k)); }
    public static Bitmap Lichtbild(int art, string s, Color c, double k)
    {
        bool up = Lage.Hoch; Graphics g; var b = up ? Blank(out g) : New(out g); using (g)
        {
            g.Clear(Stufe(c, k)); var r = up ? new RectangleF(40, 430, 382, 1060) : new RectangleF(110, 62, 1700, 338); Painter.Round(g, Color.FromArgb(12, 14, 24), r, 70); float z = up ? 1.15f : 1.1f, cx = up ? 231 : 330, cy = up ? 640 : 231; Zeichen(g, art, cx, cy, z, Stufe(c, 0.85 + 0.15 * k));
            if (up) { var l = Lines(g, s, F(72, true), 350, 6); float y = 850; foreach (string q in l) { C(g, q, Fit(g, q, 72, true, 356), White, 231, y); y += 90; } } else { var l = W(g, s, F(120, true)) <= 1240 ? new List<string> { s } : Lines(g, s, F(92, true), 1240, 2); int px = l.Count == 1 ? 120 : 92; float y = 231 - l.Count * px * 0.62f; foreach (string q in l) { T(g, q, Fit(g, q, px, true, 1240), White, 500, y); y += px * 1.2f; } }
        }
        return b;
    }
    static void Zeichen(Graphics g, int art, float cx, float cy, float z, Color c)
    {
        var st = g.Save(); g.TranslateTransform(cx, cy); g.ScaleTransform(z, z); using (var p = new Pen(c, 15)) using (var f = new SolidBrush(c))
        {
            p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            if (art == 0) { g.DrawEllipse(p, -82, -70, 164, 164); g.DrawLine(p, 0, 12, 0, -34); g.DrawLine(p, 0, 12, 34, 30); g.DrawLine(p, -26, -100, 26, -100); g.DrawLine(p, 66, -72, 84, -90); }
            else if (art == 1) { g.DrawEllipse(p, -92, -92, 184, 184); g.DrawLines(p, new[] { new PointF(-42, 4), new PointF(-10, 38), new PointF(46, -34) }); }
            else if (art == 2) { using (var q = Stil.Rund(new RectangleF(-100, -68, 200, 136), 34)) g.DrawPath(p, q); g.DrawLines(p, new[] { new PointF(-88, -50), new PointF(0, 20), new PointF(88, -50) }); }
            else { g.DrawPolygon(p, new[] { new PointF(0, -90), new PointF(98, 78), new PointF(-98, 78) }); g.DrawLine(p, 0, -28, 0, 22); g.FillEllipse(f, -10, 40, 20, 20); }
        }
        g.Restore(st);
    }
}

// Leuchtender Rand auf den Monitoren. Man kann hindurchklicken, er nimmt nie den Fokus weg
class Leuchtrand : Form
{
    static readonly List<Leuchtrand> alle = new List<Leuchtrand>(); static readonly System.Windows.Forms.Timer uhr = new System.Windows.Forms.Timer(); static bool bereit;
    Leuchtrand(Rectangle b, Color c) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; TopMost = true; BackColor = c; Opacity = 0; MinimumSize = new Size(1, 1); Bounds = b; }
    protected override bool ShowWithoutActivation { get { return true; } } protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x20 | 0x80 | 0x8 | 0x80000 | 0x8000000; return c; } }
    public static void Tick()
    {
        if (!bereit) { bereit = true; uhr.Interval = 40; uhr.Tick += delegate { Schritt(); }; } if (Licht.An && !uhr.Enabled && Store.B("LichtMonitor", true)) uhr.Start();
    }
    static void Schritt()
    {
        if (!Licht.An) { uhr.Stop(); foreach (var f in alle) { f.Close(); f.Dispose(); } alle.Clear(); return; }
        if (alle.Count == 0) foreach (var s in Schild.Monitors()) { var b = s.Bounds; const int d = 26; foreach (var r in new[] { new Rectangle(b.X, b.Y, b.Width, d), new Rectangle(b.X, b.Bottom - d, b.Width, d), new Rectangle(b.X, b.Y + d, d, b.Height - 2 * d), new Rectangle(b.Right - d, b.Y + d, d, b.Height - 2 * d) }) { var f = new Leuchtrand(r, Licht.Farbe); alle.Add(f); f.Show(); } }
        double w = Math.Min(0.95, Licht.Welle); foreach (var f in alle) { f.Opacity = w; if (f.BackColor != Licht.Farbe) f.BackColor = Licht.Farbe; }
    }
}

static partial class Program
{
    public static bool Nacht { get { return nightOn && IsNight(DateTime.Now); } }
    static void PageLicht(Ui u)
    {
        u.Title(Sp.T("Lichtsignal f\u00fcr Schwerh\u00f6rige", "Light signal for the hard of hearing"), 0); u.Chk(Sp.T("Das ganze Display leuchtet langsam auf und ab bei:", "The whole display slowly glows up and down for:"), 0, 36, 470, "Licht", false, null); int probe = 0; string[] w = { Sp.T("Zeit ist um!", "Time's up!"), Sp.T("Druck ist fertig!", "Print finished!"), Sp.T("Neue E-Mail", "New email"), Sp.T("Regen in 10 Min", "Rain in 10 min") }; Color[] f = { Color.FromArgb(255, 150, 60), Color.FromArgb(110, 220, 120), Color.FromArgb(90, 170, 255), Color.FromArgb(255, 214, 60) };
        u.Btn(Sp.T("Ausprobieren", "Try it out"), 490, 33, 150, delegate { int i = probe++ % 4; Licht.Zeig(i, w[i], f[i]); });
        u.Chk(Sp.T("Timer", "Timer"), 46, 68, 200, "LichtTimer", true, null); u.Chk(Sp.T("Druck fertig", "Print finished"), 300, 68, 200, "LichtDruck", true, null); u.Chk(Sp.T("Nachrichten und E-Mails", "Messages and emails"), 46, 98, 246, "LichtPost", true, null); u.Chk(Sp.T("Warnungen, Regen und M\u00fcll", "Warnings, rain and bins"), 300, 98, 320, "LichtWarn", true, null);
        u.Chk(Sp.T("Auch als leuchtender Rand auf den Monitoren", "Also as a glowing edge on the monitors"), 46, 128, 500, "LichtMonitor", true, null); u.Text(Sp.T("Im Nachtmodus leuchtet nur der Timer. Kein Ersatz f\u00fcr Rauchmelder oder Notrufger\u00e4te!", "At night only the timer lights up. Not a replacement for smoke alarms!"), 0, 162, 640, 24, true);
    }
}
