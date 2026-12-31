// Bild vom Modell auf der Druckseite: unten schon farbig, oben noch blass, passend zum Fortschritt.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;

static class Druckbild
{
    static volatile Bitmap bunt, blass; static volatile string da = "", laed = ""; public static bool An { get { return bunt != null && Store.B("Druckbild", true); } } public static Bitmap Bunt { get { return bunt; } } public static Bitmap Blass { get { return blass; } }
    // Holt das Bild einmal je Druck. Nur verschluesselt oder aus dem eigenen Netz, hoechstens 6 MB
    public static void Hol(string url)
    {
        if (string.IsNullOrEmpty(url)) { Weg(); return; } if (url == da || url == laed) return; laed = url;
        var t = new Thread(delegate()
        {
            try
            {
                Uri u; if (!Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https" && !(u.Scheme == "http" && u.Host == Printer.Host)) throw new Exception("Adresse"); var r = (HttpWebRequest)WebRequest.Create(u); r.Timeout = r.ReadWriteTimeout = 20000; r.UserAgent = "Langblick/2.0"; var m = new MemoryStream();
                using (var a = r.GetResponse()) using (var s = a.GetResponseStream()) { var b = new byte[16384]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 6000000) throw new Exception("zu gross"); } }
                m.Position = 0; using (var i = Image.FromStream(m)) Setz(i); if (laed == url) da = url;
            }
            catch (Exception e) { Log.Add("Druckbild", e); Weg(); da = url; } finally { if (laed == url) laed = ""; }
        }); t.IsBackground = true; t.Start();
    }
    static void Weg() { bunt = blass = null; da = ""; }
    // Einfarbigen Hintergrund vom Rand her entfernen und auf das Modell zuschneiden
    public static void Setz(Image i)
    {
        double q = Math.Min(1, 640.0 / Math.Max(i.Width, i.Height)); int w = Math.Max(8, (int)(i.Width * q)), h = Math.Max(8, (int)(i.Height * q)); var p = new int[w * h];
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) { using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(i, 0, 0, w, h); } var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d); }
        int c = p[2 * w + 2]; if ((c >> 24 & 255) > 200)
        {
            var st = new Stack<int>(); var schon = new bool[w * h]; Action<int> hin = delegate(int k) { if (schon[k]) return; schon[k] = true; int a = p[k]; if (Math.Abs((a >> 16 & 255) - (c >> 16 & 255)) + Math.Abs((a >> 8 & 255) - (c >> 8 & 255)) + Math.Abs((a & 255) - (c & 255)) < 36) st.Push(k); };
            for (int x = 0; x < w; x++) { hin(x); hin((h - 1) * w + x); } for (int y = 0; y < h; y++) { hin(y * w); hin(y * w + w - 1); } while (st.Count > 0) { int k = st.Pop(), x = k % w; p[k] = 0; if (x > 0) hin(k - 1); if (x < w - 1) hin(k + 1); if (k >= w) hin(k - w); if (k < (h - 1) * w) hin(k + w); }
        }
        int l = w, r = -1, o = h, u = -1; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if ((p[y * w + x] >> 24 & 255) > 40) { if (x < l) l = x; if (x > r) r = x; if (y < o) o = y; if (y > u) u = y; } if (r - l < 8 || u - o < 8) { l = o = 0; r = w - 1; u = h - 1; }
        int bw = r - l + 1, bh = u - o + 1; int[] f = new int[bw * bh], g2 = new int[bw * bh]; for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) { int a = p[(y + o) * w + x + l]; f[y * bw + x] = a; int gr = ((a >> 16 & 255) * 3 + (a >> 8 & 255) * 6 + (a & 255)) / 10; gr = 70 + gr / 3; g2[y * bw + x] = (a >> 24 & 255) * 2 / 5 << 24 | gr << 16 | gr << 8 | Math.Min(255, gr + 14); }
        blass = Mach(g2, bw, bh); bunt = Mach(f, bw, bh);
    }
    static Bitmap Mach(int[] p, int w, int h) { var b = new Bitmap(w, h, PixelFormat.Format32bppArgb); var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(p, 0, d.Scan0, p.Length); b.UnlockBits(d); return b; }
    // Anteil der Hoehe, der schon steht: Schichten sind genauer als Prozent der Zeit
    public static double Stand { get { return Printer.State == "finished" || Printer.State == "complete" ? 1 : Printer.Layers > 0 ? Math.Min(1, Printer.Layer / Printer.Layers) : Printer.Progress / 100; } }
    public static void Zeichne(Graphics g, RectangleF r, double stand, Color c)
    {
        var a = bunt; var b = blass; if (a == null || b == null) return; float z = Math.Min(r.Width / a.Width, r.Height / a.Height), w = a.Width * z, h = a.Height * z, x = r.X + (r.Width - w) / 2, y = r.Y + (r.Height - h) / 2, k = y + h * (float)(1 - Math.Max(0, Math.Min(1, stand))); var s = g.Save(); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SetClip(new RectangleF(x - 2, y - 2, w + 4, k - y + 2), CombineMode.Intersect); g.DrawImage(b, x, y, w, h); g.Restore(s); s = g.Save(); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SetClip(new RectangleF(x - 2, k, w + 4, y + h - k + 4), CombineMode.Intersect); g.DrawImage(a, x, y, w, h); g.Restore(s);
        // Leuchtende Linie, wo die Duese gerade arbeitet
        if (stand > 0.002 && stand < 0.999) { using (var p = new Pen(Color.FromArgb(60, c), 12)) g.DrawLine(p, r.X + 6, k, r.Right - 6, k); using (var p = new Pen(c, 3)) g.DrawLine(p, r.X + 6, k, r.Right - 6, k); }
    }
}

static partial class Pages
{
    static Bitmap DruckerBild(DateTime now)
    {
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb); Color green = Color.FromArgb(129, 220, 132), orange = Color.FromArgb(255, 183, 77); using (var g = Start(bmp))
        {
            string st = Printer.State; Color c = st == "paused" ? orange : green; Painter.Round(g, Card, new RectangleF(24, 20, 424, 422), 40); Druckbild.Zeichne(g, new RectangleF(48, 42, 376, 378), Druckbild.Stand, c);
            T(g, StateWord(st), Mid, c, 488, 30); string z = now.Uhr(); T(g, z, Mid, Dim, 1340 - W(g, z, Mid), 30); T(g, Cut(g, Printer.Job, Norm, 850), Norm, Text, 488, 98); string p = Printer.Progress.ToString("0", De); using (var f = F(170, true)) { T(g, p, f, Text, 480, 136); T(g, "%", Big, Dim, 494 + W(g, p, f), 216); }
            string r, e; Rest(now, out r, out e); string l = Schichten; float x = 880; using (var f = F(52, true)) { T(g, r, f, Text, x, 168); } T(g, e, Norm, Dim, x, 234); T(g, l, Norm, Dim, x, 284);
            Painter.Round(g, Card, new RectangleF(488, 386, 852, 34), 34); if (Printer.Progress >= 4) Painter.Round(g, c, new RectangleF(488, 386, (float)(8.52 * Printer.Progress), 34), 34);
            Temp(g, 1400, Sp.T("D\u00dcSE", "NOZZLE"), Printer.Nozzle, Printer.NozzleT, orange); Temp(g, 1656, Sp.T("BETT", "BED"), Printer.Bed, Printer.BedT, Color.FromArgb(77, 208, 225));
        }
        return bmp;
    }
    static string Schichten { get { return Printer.Layers > 0 ? Sp.T("Schicht ", "Layer ") + Printer.Layer.ToString("0", De) + Sp.T(" von ", " of ") + Printer.Layers.ToString("0", De) : ""; } }
    static void Rest(DateTime now, out string r, out string e)
    {
        r = e = ""; if (Printer.Secs > 0) { var rem = TimeSpan.FromSeconds(Printer.Secs); r = Sp.T("noch ", "Left: ") + (rem.TotalHours >= 1 ? (int)rem.TotalHours + Sp.T(" Std ", " h ") : "") + rem.Minutes + Sp.T(" Min", " min"); var end = now + rem; e = Sp.T("fertig um ", "done at ") + end.Uhr() + (end.Date > now.Date.AddDays(1) ? end.ToString(Sp.T(" (d.M.)", " (d MMM)"), De) : end.Date > now.Date ? Sp.T(" (morgen)", " (tomorrow)") : ""); }
        else if (Printer.Remain > 0) r = Sp.T("Restzeit wird gemessen \u2026", "Measuring time left \u2026");
    }
}
