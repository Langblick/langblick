// Gruener Zeichenregen wie im Film: gespiegelte Halbbreite-Katakana und Ziffern, helle Koepfe, nachleuchtende Spuren, zwei Ebenen.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;

class Rain
{
    static int W { get { return Lage.W; } } static int H { get { return Lage.H; } } static readonly Random rnd = new Random();
    readonly int cw, ch, cols, rows, pad; readonly float dim; readonly byte[][] atlas, halo; readonly float[] pos, speed, len, wait; readonly float[] glow; readonly int[] sign; readonly bool[] tip;
    static string face; static string Chars = "0123456789Z:.=*+-<>|";
    static string Face()
    {
        if (face != null) return face; string[] all; using (var i = new InstalledFontCollection()) all = i.Families.Select(delegate(FontFamily f) { return f.Name; }).ToArray();
        foreach (string n in new[] { "MS Gothic", "Yu Gothic", "Yu Gothic UI", "Meiryo", "Noto Sans CJK JP" }) if (all.Contains(n)) { face = n; for (char c = '\uff66'; c <= '\uff9d'; c++) Chars += c; return n; } return face = "Consolas";
    }
    public Rain(int px, float dim)
    {
        this.dim = dim; string f = Face(); cw = px * 5 / 8 + 2; ch = px + 1; pad = Math.Max(3, px / 4); cols = W / cw + 1; rows = H / ch + 2; atlas = new byte[Chars.Length][]; halo = new byte[Chars.Length][];
        int aw = cw + 2 * pad, ah = ch + 2 * pad; using (var b = new Bitmap(aw, ah, PixelFormat.Format32bppRgb)) using (var g = Graphics.FromImage(b)) using (var font = new Font(f, px, FontStyle.Bold, GraphicsUnit.Pixel))
            for (int i = 0; i < Chars.Length; i++)
            {
                g.ResetTransform(); g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; string s = Chars[i].ToString(); var z = g.MeasureString(s, font, 999, StringFormat.GenericTypographic); g.TranslateTransform(aw / 2f, ah / 2f); g.ScaleTransform(-1, 1); g.DrawString(s, font, Brushes.White, -z.Width / 2, -z.Height / 2, StringFormat.GenericTypographic);
                var d = b.LockBits(new Rectangle(0, 0, aw, ah), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var a = new int[aw * ah]; try { for (int y = 0; y < ah; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), a, y * aw, aw); } finally { b.UnlockBits(d); }
                atlas[i] = a.Select(delegate(int v) { return (byte)(v & 255); }).ToArray(); halo[i] = Blur(atlas[i], aw, ah, pad - 1);
            }
        pos = new float[cols]; speed = new float[cols]; len = new float[cols]; wait = new float[cols]; glow = new float[cols * rows]; sign = new int[cols * rows]; tip = new bool[cols * rows]; for (int i = 0; i < sign.Length; i++) sign[i] = rnd.Next(Chars.Length); for (int x = 0; x < cols; x++) { Reset(x); pos[x] = rnd.Next(-rows, rows); }
    }
    static byte[] Blur(byte[] a, int w, int h, int r)
    {
        var t = new float[a.Length]; var o = new byte[a.Length]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float s = 0; for (int k = -r; k <= r; k++) { int q = x + k; if (q >= 0 && q < w) s += a[y * w + q]; } t[y * w + x] = s / (2 * r + 1); }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float s = 0; for (int k = -r; k <= r; k++) { int q = y + k; if (q >= 0 && q < h) s += t[q * w + x]; } o[y * w + x] = (byte)Math.Min(255, s / (2 * r + 1) * 1.6f); } return o;
    }
    void Reset(int x) { pos[x] = -1; speed[x] = 7 + (float)rnd.NextDouble() * 15; len[x] = 0.7f + (float)rnd.NextDouble() * 1.6f; wait[x] = (float)rnd.NextDouble() * 1.4f; }
    // Laeuft nach der Uhr, damit das Tempo auf jedem PC gleich ist
    public void Step(float dt)
    {
        for (int x = 0; x < cols; x++)
        {
            float fade = (float)Math.Pow(0.05, dt / len[x]); for (int y = 0; y < rows; y++) { int i = y * cols + x; glow[i] *= fade; tip[i] = false; if (glow[i] > 0.06f && rnd.NextDouble() < dt * 1.1) sign[i] = rnd.Next(Chars.Length); }
            if (wait[x] > 0) { wait[x] -= dt; continue; } int old = (int)Math.Floor(pos[x]); pos[x] += speed[x] * dt; int now = (int)Math.Floor(pos[x]); for (int y = Math.Max(0, old + 1); y <= now && y < rows; y++) { int i = y * cols + x; glow[i] = 1; sign[i] = rnd.Next(Chars.Length); } if (now >= 0 && now < rows) { tip[now * cols + x] = true; glow[now * cols + x] = 1; } if (now >= rows) Reset(x);
        }
    }
    public void Draw(int[] px)
    {
        int aw = cw + 2 * pad, ah = ch + 2 * pad, W = Lage.W, H = Lage.H;
        for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++)
        {
            int i = y * cols + x; float v = glow[i]; if (v < 0.03f) continue; bool t = tip[i]; byte[] a = atlas[sign[i]], l = halo[sign[i]]; float k = v * dim; int r = t ? (int)(215 * dim) : (int)(70 * k * k), g = t ? (int)(255 * dim) : (int)(255 * k), b = t ? (int)(225 * dim) : (int)(95 * k); int lg = (int)((t ? 190 : 75) * k), lr = t ? lg / 4 : 0, lb = lg / 3; int x0 = x * cw - pad, y0 = y * ch - pad;
            for (int q = Math.Max(0, -y0); q < ah && y0 + q < H; q++) for (int p = Math.Max(0, -x0); p < aw && x0 + p < W; p++)
            {
                int m = a[q * aw + p], n = l[q * aw + p]; if (m == 0 && n < 4) continue; int c = (y0 + q) * W + x0 + p, o = px[c]; int rr = (o >> 16 & 255) + (r * m + lr * n >> 8), gg = (o >> 8 & 255) + (g * m + lg * n >> 8), bb = (o & 255) + (b * m + lb * n >> 8); px[c] = (rr > 255 ? 255 : rr) << 16 | (gg > 255 ? 255 : gg) << 8 | (bb > 255 ? 255 : bb);
            }
        }
    }
    static Rain far, near; static int made; static DateTime last; static int[] buf;
    // Zwischenspeicher fuer das zweite Display, wenn es anders herum steht
    static Rain far2; static Rain near2; static int made2; static DateTime last2; static int[] buf2; public static void Tausch() { { var t = far; far = far2; far2 = t; } { var t = near; near = near2; near2 = t; } { var t = made; made = made2; made2 = t; } { var t = last; last = last2; last2 = t; } { var t = buf; buf = buf2; buf2 = t; } }
    public static Bitmap Frame(DateTime now)
    {
        if (near == null || made != W) { made = W; far = new Rain(17, 0.38f); near = new Rain(29, 1f); buf = new int[W * H]; for (int i = 0; i < 60; i++) { far.Step(0.07f); near.Step(0.07f); } last = now; }
        float dt = (float)Math.Max(0.01, Math.Min(0.2, (now - last).TotalSeconds)); last = now; far.Step(dt * 0.7f); near.Step(dt); Array.Clear(buf, 0, buf.Length); far.Draw(buf); near.Draw(buf);
        var o = new Bitmap(W, H, PixelFormat.Format32bppRgb); var d = o.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb); try { for (int y = 0; y < H; y++) Marshal.Copy(buf, y * W, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), W); } finally { o.UnlockBits(d); } return o;
    }
}
