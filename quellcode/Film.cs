// Musikvideo mitlaufen lassen: sucht das Fenster, das gerade den Titel spielt, und findet das Video darin an der Bewegung.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Merkt sich je Kaestchen (8 Pixel), wie oft sich dort etwas bewegt, und liefert das groesste zusammenhaengende Feld.
class Motion
{
    public const int Cell = 8; readonly int w, h; readonly byte[] last; readonly float[] heat; int fed; Rectangle box; int quiet;
    public Motion(int w, int h) { this.w = w; this.h = h; last = new byte[w * h]; heat = new float[w * h]; }
    public Rectangle Box { get { return box; } }
    public void Feed(byte[] lum)
    {
        int inside = 0, all = 0; if (fed > 0) for (int i = 0; i < lum.Length; i++) { bool mv = Math.Abs(lum[i] - last[i]) > 7; heat[i] = heat[i] * 0.997f + (mv ? 1 : 0); if (mv) { last[i] = lum[i]; all++; if (box.Contains(i % w, i / w)) inside++; } }
        else Buffer.BlockCopy(lum, 0, last, 0, lum.Length); fed++;
        if (box.IsEmpty ? fed >= 10 && fed % 5 == 0 : fed % 20 == 0) { var n = Find(); if (box.IsEmpty) box = n; else if (!n.IsEmpty && n.IntersectsWith(box)) box = Rectangle.Union(box, n); }
        // Bewegt sich nur noch ausserhalb etwas, wurde wohl gescrollt: neu suchen
        quiet = !box.IsEmpty && inside == 0 && all > w * h / 50 ? quiet + 1 : 0; if (quiet > 25) { box = Rectangle.Empty; Array.Clear(heat, 0, heat.Length); fed = 1; quiet = 0; }
    }
    Rectangle Find()
    {
        // Kleine Luecken schliessen, sonst zerfaellt ein ruhiges Video in viele Teile
        var on = new bool[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (heat[y * w + x] >= 2.5f) for (int b = Math.Max(0, y - 2); b <= Math.Min(h - 1, y + 2); b++) for (int a = Math.Max(0, x - 2); a <= Math.Min(w - 1, x + 2); a++) on[b * w + a] = true;
        var best = Rectangle.Empty; int most = 0; var st = new Stack<int>();
        for (int s = 0; s < on.Length; s++)
        {
            if (!on[s]) continue; on[s] = false; st.Push(s); int n = 0, l = w, r = 0, t = h, u = 0;
            while (st.Count > 0) { int i = st.Pop(), x = i % w, y = i / w; n++; if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > u) u = y; if (x > 0 && on[i - 1]) { on[i - 1] = false; st.Push(i - 1); } if (x < w - 1 && on[i + 1]) { on[i + 1] = false; st.Push(i + 1); } if (y > 0 && on[i - w]) { on[i - w] = false; st.Push(i - w); } if (y < h - 1 && on[i + w]) { on[i + w] = false; st.Push(i + w); } }
            int bw = r - l + 1 - 4, bh = u - t + 1 - 4; if (n > most && bw >= 26 && bh >= 18 && n > (bw + 4) * (bh + 4) * 0.45) { most = n; best = Rectangle.FromLTRB(l + (l > 0 ? 2 : 0), t + (t > 0 ? 2 : 0), r + 1 - (r < w - 1 ? 2 : 0), u + 1 - (u < h - 1 ? 2 : 0)); }
        }
        return best;
    }
}

static class Film
{
    [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Ri, B; }
    delegate bool Each(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr p); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder b, int n);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int f); [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int p);
    static readonly object gate = new object(); static Bitmap frame; static DateTime at; public static volatile bool Enabled = true;
    public static bool On { get { lock (gate) return frame != null && (DateTime.Now - at).TotalSeconds < 2; } }
    public static Bitmap Copy() { lock (gate) return frame == null || (DateTime.Now - at).TotalSeconds >= 2 ? null : new Bitmap(frame); }
    public static void Put(Bitmap b) { lock (gate) { if (frame != null) frame.Dispose(); frame = b; at = DateTime.Now; } }
    static string Norm(string s) { return Regex.Replace(s.ToLowerInvariant(), "[^\\p{L}\\p{N}]+", " ").Trim(); }
    // Der Fenstertitel muss den Musiktitel enthalten; sehr kurze Titel nur zusammen mit dem Interpreten oder einer Videoseite
    public static bool Match(string win, string title, string artist)
    {
        string a = " " + Norm(win) + " ", b = Norm(title), c = Norm(artist); if (b == "") return false; if (b.Length > 40) b = b.Substring(0, 40); else b += " "; if (!a.Contains(" " + b)) return false; b = b.Trim(); return b.Length >= 8 || c != "" && a.Contains(" " + c + " ") || a.Contains(" youtube ");
    }
    static IntPtr Search()
    {
        IntPtr hit = IntPtr.Zero; int me = Process.GetCurrentProcess().Id; string t = Music.Title, a = Music.Artist; if (t == "") return hit;
        EnumWindows(delegate(IntPtr h, IntPtr p) { if (!IsWindowVisible(h) || IsIconic(h)) return true; var b = new StringBuilder(512); if (GetWindowText(h, b, 512) == 0 || !Match(b.ToString(), t, a)) return true; int id; GetWindowThreadProcessId(h, out id); R r; if (id == me || !GetWindowRect(h, out r) || r.Ri - r.L < 400 || r.B - r.T < 300) return true; hit = h; return false; }, IntPtr.Zero); return hit;
    }
    static Bitmap Shot(IntPtr h, R r)
    {
        var b = new Bitmap(r.Ri - r.L, r.B - r.T, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); bool ok; try { ok = PrintWindow(h, dc, 2); } finally { g.ReleaseHdc(dc); } if (!ok) { b.Dispose(); return null; } } return b;
    }
    public static byte[] Lum(Bitmap b, int gw, int gh)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var o = new byte[gw * gh]; var line = new int[b.Width];
        try { for (int y = 0; y < gh; y++) { Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)(y * Motion.Cell + 4) * d.Stride), line, 0, b.Width); for (int x = 0; x < gw; x++) { int c = line[x * Motion.Cell + 4]; o[y * gw + x] = (byte)(((c >> 16 & 255) * 3 + (c >> 8 & 255) * 6 + (c & 255)) / 10); } } } finally { b.UnlockBits(d); } return o;
    }
    public static Bitmap Crop(Bitmap b, Rectangle cells)
    {
        var s = new Rectangle(cells.X * Motion.Cell, cells.Y * Motion.Cell, cells.Width * Motion.Cell, cells.Height * Motion.Cell); s.Intersect(new Rectangle(0, 0, b.Width, b.Height)); double k = Math.Min(402.0 / s.Height, 860.0 / s.Width); var o = new Bitmap(Math.Max(1, (int)(s.Width * k)), Math.Max(1, (int)(s.Height * k)), PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(o)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; g.DrawImage(b, new Rectangle(0, 0, o.Width, o.Height), s, GraphicsUnit.Pixel); } return o;
    }
    public static void Loop()
    {
        Extra.Physical(); IntPtr h = IntPtr.Zero; Motion m = null; string song = ""; int gw = 0, gh = 0; DateTime look = DateTime.MinValue;
        while (true)
        {
            if (!Enabled || !Program.Showing(11) || !Music.Playing) { h = IntPtr.Zero; m = null; Thread.Sleep(400); continue; }
            var w = Stopwatch.StartNew();
            try
            {
                if (song != Music.Title || (DateTime.Now - look).TotalSeconds > 3) { look = DateTime.Now; var n = Search(); if (n != h || song != Music.Title) m = null; h = n; song = Music.Title; }
                R r; if (h == IntPtr.Zero || IsIconic(h) || !GetWindowRect(h, out r)) { m = null; Thread.Sleep(500); continue; }
                int a = (r.Ri - r.L) / Motion.Cell, b = (r.B - r.T) / Motion.Cell; if (a < 40 || b < 30) { Thread.Sleep(500); continue; } if (m == null || a != gw || b != gh) { m = new Motion(a, b); gw = a; gh = b; }
                using (var s = Shot(h, r)) if (s != null) { m.Feed(Lum(s, gw, gh)); if (!m.Box.IsEmpty) Put(Crop(s, m.Box)); }
            }
            catch (Exception e) { Log.Add("Musikvideo", e); m = null; Thread.Sleep(2000); }
            Thread.Sleep((int)Math.Max(15, 90 - w.ElapsedMilliseconds));
        }
    }
}
