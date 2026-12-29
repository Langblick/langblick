// Zweites unterstuetztes Display: AJAZZ AKP02 (USB 0300:3017), 9,2 Zoll, 1920 x 462.
// Es versteht fast dieselben Befehle wie das D92. Unterschiede: kein Kennbyte im Bildkopf, nach jedem Bild ein "STP",
// und ohne regelmaessiges "CONNECT" schlaeft es ein. Aufbau nach der Beschreibung von https://github.com/deonspengler/akp02
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

static class Akp
{
    public const string Id = "vid_0300&pid_3017";
    // Austauschbar fuer Tests ohne Geraet
    public static Func<List<string>> Paths = Hid.Paths; public static Func<string, SafeFileHandle> Opener = OpenPath; public static Action<SafeFileHandle, byte[]> Out = Hid.Write;
    static readonly object gate = new object(), box = new object(); static readonly AutoResetEvent news = new AutoResetEvent(false);
    static SafeFileHandle main, twin; static byte[] last, main1; static bool fresh, alone; static int light = -1; static volatile bool ready, stop; static string trouble = "";
    public static string State = Sp.T("nicht angesteckt", "not plugged in"); public static bool Both { get { return twin != null; } }

    // Haken aus: Langblick laesst das Display in Ruhe, dann kann die Software vom Hersteller es benutzen
    public static bool Mine { get { return Store.B("AjazzMit", true); } } public static bool Other { get { return Store.B("UpHereMit", true); } }
    // Das AJAZZ laeuft allein mit eigenen Einstellungen, auch wenn gerade kein upHere da ist
    public static void Solo() { if (!ready) { ready = true; news.Set(); } }
    static string Find() { foreach (string p in Paths()) if (p.ToLowerInvariant().IndexOf(Id) >= 0) return p; return null; }
    static SafeFileHandle OpenPath(string p)
    {
        int i, o, page; var h = Hid.OpenPath(p, out i, out o, out page); if (h == null) throw new IOException(Sp.T("AJAZZ-Display gefunden, l\u00e4sst sich aber nicht \u00f6ffnen (Fehler ", "AJAZZ display found, but it can't be opened (error ") + Marshal.GetLastWin32Error() + ")");
        if (o != 1025) { h.Close(); throw new IOException(Sp.T("AJAZZ-Display mit anderer Bauart (Seite ", "AJAZZ display of a different type (page ") + page.ToString("X4") + Sp.T(", L\u00e4nge ", ", length ") + o + ")"); } return h;
    }
    // Nur wenn kein D92 da ist, wird das AJAZZ zum Hauptdisplay
    public static SafeFileHandle Open(ref string why)
    {
        if (!Mine) { State = Sp.T("f\u00fcr andere Software freigegeben", "left to other software"); return null; } if (Program.ZOwn) return null;
        string p = Find(); if (p == null) { State = Sp.T("nicht angesteckt", "not plugged in"); return null; }
        lock (gate) { Drop(); try { main = Opener(p); State = Sp.T("verbunden", "connected"); why = Sp.T("Display verbunden", "Display connected"); return main; } catch (IOException e) { State = why = e.Message; return null; } }
    }
    public static bool Is(SafeFileHandle h) { return h != null && ReferenceEquals(h, main); }
    // Ein D92 wurde angesteckt, waehrend das AJAZZ Hauptdisplay ist
    static DateTime looked; public static bool Yield(SafeFileHandle h) { if (!Is(h)) return false; if (Program.ZOwn || !Mine) return true; if (!Other || (DateTime.Now - looked).Duration().TotalSeconds < 4) return false; looked = DateTime.Now; foreach (string p in Paths()) if (p.ToLowerInvariant().IndexOf("vid_2100&pid_0006") >= 0) return true; return false; }

    static byte[] Order(string word, params byte[] args) { return D92.Command(word, args); }
    static bool Word(byte[] d, string w) { for (int i = 0; i < w.Length; i++) if (d[5 + i] != w[i]) return false; return true; }
    static void Raw(SafeFileHandle h, byte[] d) { var rep = new byte[1025]; for (int o = 0; o < d.Length; o += 1024) { Array.Clear(rep, 0, 1025); Buffer.BlockCopy(d, o, rep, 1, Math.Min(1024, d.Length - o)); Out(h, rep); } }
    // Uebersetzt ein fertiges D92-Paket
    public static void Send(SafeFileHandle h, byte[] d)
    {
        if (Word(d, "DRA")) { var c = (byte[])d.Clone(); c[12] = 0; Raw(h, c); Raw(h, Order("STP")); }
        else if (Word(d, "CLE")) Raw(h, Order("HAN")); // beim Beenden nur dunkel schalten
        else Raw(h, d);
    }
    // Alles, was ans D92 geht, landet hier als Kopie. Es zaehlt nur das neueste Bild, so wird das D92 nie gebremst.
    public static void Copy(byte[] d)
    {
        lock (box)
        {
            if (Word(d, "DRA")) { main1 = d; if (!alone) { last = d; fresh = true; } } else if (Word(d, "HAN")) { if (!split) light = 0; } else if (Word(d, "LIG")) { mainLight = d[10]; if (!split) light = d[10]; } else return;
        }
        ready = true; news.Set();
    }
    // Eigene Steuerung: follow = Bild vom Hauptdisplay uebernehmen, b = eigene Helligkeit (split) oder 0 beim gemeinsamen Betrieb
    static bool split; static int mainLight = -1;
    public static void Follow(bool follow, int b, bool own)
    {
        lock (box) { if (own) { split = true; if (light != b) { light = b; news.Set(); } } else if (split) { split = false; light = mainLight; } if (alone == follow) { alone = !follow; if (follow) Forget(); if (follow && main1 != null) { last = main1; fresh = true; news.Set(); } } }
    }
    // Drehen und Verpacken uebernimmt der eigene Thread hier, so bleibt das erste Display fluessig
    static System.Drawing.Bitmap raw; static bool rawFlip; static long rawQ; static void Forget() { if (raw != null) raw.Dispose(); raw = null; }
    public static double Ms, Kb; public static volatile int Bilder, Pro;
    public static void Put(byte[] d) { lock (box) { Forget(); last = d; fresh = true; } news.Set(); }
    public static void Put(System.Drawing.Bitmap b, bool flip, long q) { lock (box) { Forget(); raw = b; rawFlip = flip; rawQ = q; fresh = true; } news.Set(); }
    static void Drop() { if (twin == null) return; try { twin.Close(); } catch (Exception) { } twin = null; }
    // Das Hauptdisplay ist weg oder wurde geschlossen
    public static void Lost() { ready = false; main = null; }
    public static void Start()
    {
        stop = false; var t = new Thread(delegate()
        {
            int shown = -1; DateTime alive = DateTime.MinValue, next = DateTime.MinValue;
            while (!stop)
            {
                news.WaitOne(500); var now = DateTime.Now;
                lock (gate) try
                {
                    if (stop) break; bool mine = Mine; if (main != null || !ready || !mine) { if (twin != null) { Drop(); Log.Add("AJAZZ-Display", mine ? "Pause" : "freigegeben"); } if (main == null) State = mine ? Sp.T("Pause", "Paused") : Sp.T("f\u00fcr andere Software freigegeben", "left to other software"); continue; }
                    if (twin == null)
                    {
                        if (now < next && next - now < TimeSpan.FromSeconds(5)) continue; next = now.AddSeconds(3); string p = Find(); if (p == null) { State = Sp.T("nicht angesteckt", "not plugged in"); continue; }
                        twin = Opener(p); Raw(twin, Order("DIS")); shown = -1; alive = DateTime.MinValue; lock (box) fresh = last != null; State = Sp.T("verbunden", "connected"); trouble = ""; Log.Add("AJAZZ-Display", Sp.T("verbunden", "connected"));
                    }
                    if ((now - alive).Duration().TotalSeconds >= 2) { alive = now; Raw(twin, Order("CONNECT")); }
                    byte[] f = null; int b; System.Drawing.Bitmap r = null; bool rf = false; long rq = 0; lock (box) { b = light; if (fresh && b != 0) { fresh = false; if (raw != null) { r = raw; rf = rawFlip; rq = rawQ; raw = null; } else f = last; } }
                    if (r != null) { using (r) using (var t2 = Painter.Rotate(r, rf)) f = D92.Frame(Painter.Jpeg(t2, rq)); lock (box) if (alone) last = f; }
                    if (b >= 0 && b != shown) { if (b == 0) Raw(twin, Order("HAN")); else { if (shown == 0) { Raw(twin, Order("DIS")); lock (box) if (f == null) f = last; } Raw(twin, Order("LIG", 0, 0, (byte)b)); } shown = b; }
                    if (f != null) { var w = System.Diagnostics.Stopwatch.StartNew(); Send(twin, f); Ms = Ms * 0.9 + w.Elapsed.TotalMilliseconds * 0.1; Kb = Kb * 0.9 + f.Length / 10240.0; Bilder++; Thread.Sleep(5); }
                }
                catch (Exception e) { Drop(); State = e.Message; if (trouble != e.Message) { trouble = e.Message; Log.Add("AJAZZ-Display", e); } }
            }
        }); t.IsBackground = true; t.Start();
    }
    public static void End() { stop = true; news.Set(); if (Monitor.TryEnter(gate, 800)) try { if (twin != null) { Raw(twin, Order("HAN")); Thread.Sleep(100); Drop(); } } catch (Exception) { } finally { Monitor.Exit(gate); } }
}
