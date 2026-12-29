// Stumm-Taste an Maono-Mikrofonen (PD100X, PD200X ...): das Mikro sagt es ueber seinen eigenen USB-Kanal.
// Aufbau der Pakete nach dem freien Treiber "pd200x" (MIT, github.com/advnpzn/pd200x). Es wird nur gefragt, nie etwas verstellt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Win32.SafeHandles;

static class Maono
{
    const int Mute = 0x2022; public static volatile bool Present, Muted; static long heard; public static volatile string Info = Sp.T("nicht gefunden", "not found"); static readonly Dictionary<string, string> seen = new Dictionary<string, string>();
    // Antwortet das Mikro gerade?
    public static bool Known { get { return Present && Interlocked.Read(ref heard) != 0 && (DateTime.UtcNow.Ticks - Interlocked.Read(ref heard)) < TimeSpan.TicksPerSecond * 4; } }
    static int Sum(byte[] p, int end) { int s = 0; for (int i = 1; i < end; i++) s += p[i]; return -s & 0xFFFF; }
    public static byte[] Ask(int len) { var p = new byte[Math.Max(12, len)]; new byte[] { 0x4B, 0xC4, 9, 0, 0, 4, Mute & 255, Mute >> 8 }.CopyTo(p, 0); int c = Sum(p, 8); p[8] = (byte)c; p[9] = (byte)(c >> 8); return p; }
    // Liefert -1, wenn das Paket nichts ueber die Stummschaltung sagt
    public static int Parse(byte[] p, int n) { if (n < 12 || p[0] != 0x4B || p[1] != 0xC4 || (p[6] | p[7] << 8) != Mute || (p[10] | p[11] << 8) != Sum(p, 10)) return -1; return (p[8] | p[9] << 8) != 0 ? 1 : 0; }
    static void Note(byte[] p, int n) { if (n < 12) return; string k = BitConverter.ToString(p, 0, 8); lock (seen) if (seen.Count < 12 || seen.ContainsKey(k)) seen[k] = BitConverter.ToString(p, 0, Math.Min(n, 14)); }
    static void Reader(SafeFileHandle h, int len, int[] alive)
    {
        var b = new byte[Math.Max(12, len)]; int n; while (Hid.Read(h, b, out n)) { Note(b, n); int m = Parse(b, n); if (m < 0) continue; bool now = m == 1; Interlocked.Exchange(ref heard, DateTime.UtcNow.Ticks); Muted = now; if (Store.I("MaonoGefunden", 0) == 0) { Store.SetI("MaonoGefunden", 1); Store.SetB("MikroGeraet", true); } } alive[0] = 0;
    }
    public static void Loop()
    {
        while (true)
        {
            bool any = false; string info = Sp.T("nicht gefunden", "not found");
            foreach (string path in Hid.Paths().Where(delegate(string q) { return q.IndexOf("vid_352f", StringComparison.OrdinalIgnoreCase) >= 0; }))
            {
                any = true; Present = true; int inn, outt, page; string id = path.Substring(path.IndexOf("vid_", StringComparison.OrdinalIgnoreCase), Math.Min(17, path.Length - path.IndexOf("vid_", StringComparison.OrdinalIgnoreCase)));
                using (var r = Hid.OpenPath(path, out inn, out outt, out page)) using (var w = Hid.OpenPath(path, out inn, out outt, out page))
                {
                    if (r == null || w == null) { info = id + Sp.T(" l\u00e4sst sich nicht \u00f6ffnen", " can't be opened"); Info = info; continue; } if (inn < 12 || outt < 12) { info = id + Sp.T(" Seite ", " page ") + page.ToString("X4") + " " + inn + "/" + outt; continue; }
                    // Lesen und Fragen brauchen getrennte Zugriffe, sonst wartet das eine auf das andere
                    var alive = new[] { 1 }; int len = inn; var h = r; var t = new Thread(delegate() { try { Reader(h, len, alive); } catch (Exception) { alive[0] = 0; } }); t.IsBackground = true; t.Start(); var ask = Ask(outt); int tries = 0; Info = id + Sp.T(" Seite ", " page ") + page.ToString("X4") + " " + inn + "/" + outt + Sp.T(", wird gefragt", ", asking"); string err = null;
                    while (alive[0] == 1) { try { Hid.Write(w, ask); } catch (Exception e) { err = e.Message; break; } Thread.Sleep(250); if (Known) { tries = 0; Info = id + Sp.T(" antwortet", " responds"); } else if (++tries > 40) break; }
                    info = id + Sp.T(" Seite ", " page ") + page.ToString("X4") + " " + inn + "/" + outt + (err == null ? Sp.T(", keine Antwort", ", no reply") : ", " + err); Info = info; Hid.Cancel(r); t.Join(1000);
                }
            }
            Present = any; Info = info; Thread.Sleep(any ? 5000 : 10000);
        }
    }
    public static string Report { get { lock (seen) return Info + (seen.Count == 0 ? "" : "\r\n   " + string.Join("\r\n   ", seen.Values.ToArray())); } }
}
