// Bunte Smileys: GDI+ kann das nicht, deshalb zeichnet Direct2D jeden Smiley einmal und das Bild wird gemerkt.
// Ob das auf diesem PC klappt, prueft vorher ein eigener Prozess (--smiley-test). Sonst gibt es sie einfarbig.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Smiley
{
    [DllImport("d2d1.dll")] static extern int D2D1CreateFactory(int type, ref Guid id, IntPtr opt, out IntPtr f); [DllImport("dwrite.dll")] static extern int DWriteCreateFactory(int type, ref Guid id, out IntPtr f); [DllImport("kernel32.dll")] static extern uint SetErrorMode(uint m);
    [StructLayout(LayoutKind.Sequential)] struct Props { public int Type; public uint Format, Alpha; public float DpiX, DpiY; public uint Usage, Level; } [StructLayout(LayoutKind.Sequential)] struct Rc { public int L, T, R, B; } [StructLayout(LayoutKind.Sequential)] struct RcF { public float L, T, R, B; } [StructLayout(LayoutKind.Sequential)] struct Rgba { public float R, G, B, A; }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int MakeRt(IntPtr o, ref Props p, out IntPtr rt); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Bind(IntPtr o, IntPtr dc, ref Rc r); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Begin(IntPtr o); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int End(IntPtr o, IntPtr a, IntPtr b);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Wipe(IntPtr o, ref Rgba c); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Brush(IntPtr o, ref Rgba c, IntPtr p, out IntPtr b); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetInt(IntPtr o, int v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Write(IntPtr o, [MarshalAs(UnmanagedType.LPWStr)] string s, uint n, IntPtr f, ref RcF r, IntPtr b, uint opt, int mode); [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)] delegate int MakeText(IntPtr o, [MarshalAs(UnmanagedType.LPWStr)] string fam, IntPtr col, int weight, int style, int stretch, float size, [MarshalAs(UnmanagedType.LPWStr)] string loc, out IntPtr f);
    static T Fn<T>(IntPtr o, int slot) where T : class { return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size), typeof(T)) as T; }
    static void Ok(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); } static void Free(IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); }

    static readonly object gate = new object(); static IntPtr d2, dw; static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>(); static volatile bool color;
    // Hoch: Smileys aus dem oberen Bereich. Bunt: einfache Symbole, die von Haus aus bunt sind. Schlicht: nur mit Bild-Kennzeichen (FE0F).
    const string Skin = "(?:\\ud83c[\\udffb-\\udfff])?", High = "(?:\\ud83c[\\udc00-\\uddff\\ude00-\\udfff]|[\\ud83d-\\ud83e][\\udc00-\\udfff])";
    const string Bright = "[\\u231a\\u231b\\u23e9-\\u23ec\\u23f0\\u23f3\\u25fd\\u25fe\\u2614\\u2615\\u2648-\\u2653\\u267f\\u2693\\u26a1\\u26aa\\u26ab\\u26bd\\u26be\\u26c4\\u26c5\\u26ce\\u26d4\\u26ea\\u26f2\\u26f3\\u26f5\\u26fa\\u26fd\\u2705\\u270a\\u270b\\u2728\\u274c\\u274e\\u2753-\\u2755\\u2757\\u2795-\\u2797\\u27b0\\u27bf\\u2b1b\\u2b1c\\u2b50\\u2b55]";
    const string Plain = "[\\u203c\\u2049\\u2122\\u2139\\u2194-\\u21aa\\u231a-\\u23ff\\u24c2\\u25aa-\\u25fe\\u2600-\\u27bf\\u2934\\u2935\\u2b05-\\u2b55\\u3030\\u303d\\u3297\\u3299]";
    const string First = "(?:" + High + Skin + "\\ufe0f?|" + Bright + Skin + "\\ufe0f?|" + Plain + Skin + "\\ufe0f)", More = "(?:\\u200d(?:" + High + "|" + Plain + ")" + Skin + "\\ufe0f?)*";
    static readonly Regex find = new Regex("(?:\\ud83c[\\udde6-\\uddff]){2}|[0-9#*]\\ufe0f?\\u20e3|" + First + More, RegexOptions.Compiled);
    static readonly Regex junk = new Regex("[\\u200d\\ufe0e\\ufe0f\\u20e3]", RegexOptions.Compiled);
    public static bool Has(string s) { for (int i = 0; i < s.Length; i++) if (s[i] >= '\u200d' && (char.IsSurrogate(s[i]) || s[i] == '\ufe0f' || s[i] == '\u20e3' || s[i] >= '\u2300' && s[i] < '\u2c00' && s[i] != '\u25cf')) return true; return false; }
    // Zerlegt in Text und Smileys; der Schluessel sagt, ob es ein Smiley ist
    public static List<KeyValuePair<bool, string>> Split(string s)
    {
        var l = new List<KeyValuePair<bool, string>>(); int at = 0; foreach (Match m in find.Matches(s)) { if (m.Index > at) Add(l, s.Substring(at, m.Index - at)); l.Add(new KeyValuePair<bool, string>(true, m.Value)); at = m.Index + m.Length; } if (at < s.Length) Add(l, s.Substring(at)); return l;
    }
    static void Add(List<KeyValuePair<bool, string>> l, string s) { s = junk.Replace(s, ""); if (s != "") l.Add(new KeyValuePair<bool, string>(false, s)); }
    // Kuerzt um ein ganzes Zeichen, damit kein Smiley halbiert wird
    public static string Shorter(string s) { if (s.Length < 2) return ""; if (!Has(s)) return s.Substring(0, s.Length - 1); Match last = null; foreach (Match m in find.Matches(s)) last = m; return last != null && last.Index + last.Length == s.Length ? s.Substring(0, last.Index) : s.Substring(0, s.Length - 1); }

    static int[] Paint(string s, int px, bool white)
    {
        int n = px * 5 / 4; var b = new Bitmap(n, n, PixelFormat.Format32bppRgb); using (b)
        {
            using (var g = Graphics.FromImage(b))
            {
                IntPtr dc = g.GetHdc(), rt = IntPtr.Zero, br = IntPtr.Zero, tf = IntPtr.Zero;
                try
                {
                    var p = new Props { Type = 1, Format = 87, Alpha = 3, DpiX = 96, DpiY = 96 }; Ok(Fn<MakeRt>(d2, 16)(d2, ref p, out rt)); var r = new Rc { R = n, B = n }; Ok(Fn<Bind>(rt, 57)(rt, dc, ref r)); Ok(Fn<MakeText>(dw, 15)(dw, "Segoe UI Emoji", IntPtr.Zero, 400, 0, 5, px * 0.92f, "de-de", out tf)); Fn<SetInt>(tf, 3)(tf, 2); Fn<SetInt>(tf, 4)(tf, 2); Fn<SetInt>(tf, 5)(tf, 1);
                    var ink = new Rgba { R = 1, G = 0.8f, B = 0.2f, A = 1 }; Ok(Fn<Brush>(rt, 8)(rt, ref ink, IntPtr.Zero, out br)); float w = white ? 1 : 0; var bg = new Rgba { R = w, G = w, B = w, A = 1 }; var box = new RcF { R = n, B = n }; Fn<Begin>(rt, 48)(rt); Fn<Wipe>(rt, 47)(rt, ref bg); Fn<Write>(rt, 27)(rt, s, (uint)s.Length, tf, ref box, br, 4, 0); Ok(Fn<End>(rt, 49)(rt, IntPtr.Zero, IntPtr.Zero));
                }
                finally { Free(br); Free(tf); Free(rt); g.ReleaseHdc(dc); }
            }
            return Painter.Pixels(b);
        }
    }
    static Bitmap Make(string s, int px)
    {
        if (d2 == IntPtr.Zero) { var a = new Guid("06152247-6f50-465a-9245-118bfd3b6007"); Ok(D2D1CreateFactory(1, ref a, IntPtr.Zero, out d2)); } if (dw == IntPtr.Zero) { var a = new Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48"); Ok(DWriteCreateFactory(0, ref a, out dw)); }
        // Einmal auf Schwarz, einmal auf Weiss: aus dem Unterschied ergibt sich die Durchsichtigkeit
        int n = px * 5 / 4; return Merge(Paint(s, px, false), Paint(s, px, true), n);
    }
    public static Bitmap Merge(int[] k, int[] w, int n)
    {
        var o = new int[n * n]; for (int i = 0; i < o.Length; i++) { int a = 255 - Math.Max(0, (w[i] >> 8 & 255) - (k[i] >> 8 & 255)); o[i] = a << 24 | Math.Min(a, k[i] >> 16 & 255) << 16 | Math.Min(a, k[i] >> 8 & 255) << 8 | Math.Min(a, k[i] & 255); }
        var b = new Bitmap(n, n, PixelFormat.Format32bppPArgb); var d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); try { for (int y = 0; y < n; y++) Marshal.Copy(o, y * n, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), n); } finally { b.UnlockBits(d); } return b;
    }
    public static float Width(Font f) { return f.Size * 1.28f; }
    public static void Draw(Graphics g, string s, Font f, float x, float y)
    {
        int px = (int)Math.Round(f.Size); if (color) try { lock (gate) { string k = px + "|" + s; Bitmap b; if (!cache.TryGetValue(k, out b)) { if (cache.Count > 300) { foreach (var q in cache.Values) q.Dispose(); cache.Clear(); } cache[k] = b = Make(s, px); } g.DrawImage(b, x + (Width(f) - b.Width) / 2, y + f.Size * 0.62f - b.Height / 2f, b.Width, b.Height); return; } } catch (Exception e) { color = false; Log.Add("Smileys", e); }
        using (var e = new Font("Segoe UI Emoji", f.Size * 0.9f, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(255, 204, 51))) g.DrawString(junk.Replace(s, ""), e, b, x, y + f.Size * 0.05f, StringFormat.GenericTypographic);
    }
    // 0 = es kommt wirklich ein gelber Smiley heraus
    public static int Test()
    {
        SetErrorMode(0x8003); try { using (var b = Make("\ud83d\ude00", 64)) { int n = 0, clear = 0; for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { var c = b.GetPixel(x, y); if (c.A > 200 && c.R > 180 && c.G > 120 && c.B < 120) n++; if (c.A < 10) clear++; } return n > 400 && clear > 400 ? 0 : 3; } } catch (Exception e) { Log.Add("Smiley-Test", e); return 4; }
    }
    public static void Begin2()
    {
        string v = Setup.Version; if (Store.S("SmileyTest", "") == v + "+") { color = true; return; } if (Store.S("SmileyTest", "") == v + "-") return;
        var t = new Thread(delegate() { try { var p = new ProcessStartInfo(Application.ExecutablePath, "--smiley-test"); p.UseShellExecute = false; p.CreateNoWindow = true; using (var r = Process.Start(p)) { bool ok = r.WaitForExit(15000) && r.ExitCode == 0; if (!r.HasExited) r.Kill(); Store.SetS("SmileyTest", v + (ok ? "+" : "-")); color = ok; if (!ok) Log.Add("Smileys", "Test ergab " + (r.HasExited ? r.ExitCode.ToString() : Sp.T("nichts", "nothing"))); } } catch (Exception e) { Log.Add("Smileys", e); } }); t.IsBackground = true; t.Start();
    }
    public static string State { get { return color ? Sp.T("bunt", "colour") : Sp.T("einfarbig", "plain"); } }
}
