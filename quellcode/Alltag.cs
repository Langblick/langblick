// Mikro-Anzeige, Warnungen und Muellabfuhr. Dazu die kleinen Schilder, die ueber jeder Ansicht liegen.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Marks
{
    public static volatile bool Kick; public static readonly Color Red = Color.FromArgb(255, 59, 48);
    static readonly Font Bold = new Font("Segoe UI", 32, FontStyle.Bold, GraphicsUnit.Pixel);
    // Bei zwei Displays waehlbar: 0 beide, 1 nur upHere, 2 nur AJAZZ, 3 keins
    public static int Ort { get { return !Akp.Both ? 0 : (Store.B("MikroUpHere", true) ? 0 : 2) + (Store.B("MikroAjazz", true) ? 0 : 1); } }
    public static bool Hier(bool zwei) { int o = Ort; return o == 0 || o == (zwei ? 2 : 1); } static bool Stumm { get { return Mic.Warn && Hier(Program.ZDraw); } }
    static List<KeyValuePair<string, Color>> List()
    {
        var l = new List<KeyValuePair<string, Color>>(); if (Stumm) l.Add(new KeyValuePair<string, Color>(Sp.T("MIKRO STUMM", "MIC MUTED"), Red)); if (Guard.Offline) l.Add(new KeyValuePair<string, Color>(Sp.T("INTERNET WEG", "NO INTERNET"), Color.FromArgb(255, 159, 10))); string rn = Schauer.Pill(DateTime.Now); if (rn != "") l.Add(new KeyValuePair<string, Color>(rn, Color.FromArgb(90, 170, 255))); string sy = Party.Pill(DateTime.Now); if (sy != "") l.Add(new KeyValuePair<string, Color>(sy, Color.FromArgb(255, 200, 60))); string t = Muell.Due(DateTime.Now); if (t != "") l.Add(new KeyValuePair<string, Color>(t, Muell.Tint(t))); if (Countdown.TimerEnd > DateTime.Now) { var r = Countdown.TimerEnd - DateTime.Now; l.Insert(0, new KeyValuePair<string, Color>("TIMER " + (r.TotalHours >= 1 ? (int)r.TotalHours + ":" + r.Minutes.ToString("00") : r.Minutes.ToString()) + ":" + r.Seconds.ToString("00"), Color.FromArgb(255, 176, 0))); } return l;
    }
    public static string Key { get { return string.Join("|", List().Select(delegate(KeyValuePair<string, Color> k) { return k.Key; })); } }
    public static int Rows { get { return List().Count; } }
    public static bool Any { get { return Key != ""; } }
    public static Bitmap Draw(Bitmap b) { return Draw(b, false); }
    // Der Mikro-Hinweis bleibt auch dort sichtbar, wo die anderen Schilder nur stoeren wuerden (Nachrichten, 4. Bildschirm)
    public static Bitmap Draw(Bitmap b, bool mic)
    {
        var l = List(); if (mic) l = l.Where(delegate(KeyValuePair<string, Color> k) { return k.Value == Red; }).ToList(); if (l.Count == 0) return b;
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; if (Stumm) using (var p = new Pen(Red, 12)) g.DrawRectangle(p, 6, 6, b.Width - 12, b.Height - 12);
            if (b.Width < b.Height) { float y = 1912; foreach (var k in Enumerable.Reverse(l)) { float px = 32; Font f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); try { while (px > 15 && g.MeasureString(k.Key, f, 9999, StringFormat.GenericTypographic).Width > 380) { f.Dispose(); px -= 1.5f; f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); } y -= 60; float w0 = g.MeasureString(k.Key, f, 9999, StringFormat.GenericTypographic).Width; Painter.Round(g, k.Value, new RectangleF(20, y, 422, 52), 26); using (var c = new SolidBrush(k.Value == Red ? Color.White : Color.Black)) g.DrawString(k.Key, f, c, 231 - w0 / 2, y + 26 - px * 0.66f, StringFormat.GenericTypographic); } finally { f.Dispose(); } } return b; }
            float gap = 16, w = l.Sum(delegate(KeyValuePair<string, Color> k) { return Width(g, k.Key); }) + gap * (l.Count - 1), x = 1896 - w;
            foreach (var k in l) { float q = Width(g, k.Key); Painter.Round(g, k.Value, new RectangleF(x, 396, q, 52), 26); using (var c = new SolidBrush(k.Value == Red ? Color.White : Color.Black)) g.DrawString(k.Key, Bold, c, x + 26, 401, StringFormat.GenericTypographic); x += q + gap; }
        }
        return b;
    }
    static float Width(Graphics g, string t) { return g.MeasureString(t, Bold, 9999, StringFormat.GenericTypographic).Width + 52; }
}

// Zustand des Windows-Mikrofons. Umgeschaltet wird in Windows selbst, also fuer alle Programme.
static class Mic
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IDevices list); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); }
    [StructLayout(LayoutKind.Sequential)] struct PKey { public Guid F; public int P; } [StructLayout(LayoutKind.Sequential)] struct PVar { public short T, A, B, C; public IntPtr V, W; } [DllImport("ole32.dll")] static extern int PropVariantClear(ref PVar v);
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out PKey k); [PreserveSig] int GetValue(ref PKey k, out PVar v); }
    static string NameOf(IDevice d)
    {
        IStore p = null; try { if (d.OpenPropertyStore(0, out p) != 0 || p == null) return Sp.T("Mikrofon", "Microphone"); var k = new PKey { F = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), P = 14 }; PVar v; if (p.GetValue(ref k, out v) != 0) return Sp.T("Mikrofon", "Microphone"); string t = v.T == 31 ? Marshal.PtrToStringUni(v.V) : null; PropVariantClear(ref v); return string.IsNullOrEmpty(t) ? Sp.T("Mikrofon", "Microphone") : t; } finally { Free(p); }
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice { [PreserveSig] int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int a, out IStore s); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr p); [PreserveSig] int UnregisterControlChangeNotify(IntPtr p); [PreserveSig] int GetChannelCount(out int n); [PreserveSig] int SetMasterVolumeLevel(float f, ref Guid c); [PreserveSig] int SetMasterVolumeLevelScalar(float f, ref Guid c); [PreserveSig] int GetMasterVolumeLevel(out float f); [PreserveSig] int GetMasterVolumeLevelScalar(out float f);
        [PreserveSig] int SetChannelVolumeLevel(int n, float f, ref Guid c); [PreserveSig] int SetChannelVolumeLevelScalar(int n, float f, ref Guid c); [PreserveSig] int GetChannelVolumeLevel(int n, out float f); [PreserveSig] int GetChannelVolumeLevelScalar(int n, out float f); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid c); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevices { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IDevice d); }
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter { [PreserveSig] int GetPeakValue(out float f); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessions { [PreserveSig] int GetAudioSessionControl(IntPtr a, int b, out IntPtr c); [PreserveSig] int GetSimpleAudioVolume(IntPtr a, int b, out IntPtr c); [PreserveSig] int GetSessionEnumerator(out ISessionList l); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessionList { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, out ISession s); }
    [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession { [PreserveSig] int GetState(out int s); }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession2
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName(out IntPtr p); [PreserveSig] int SetDisplayName(IntPtr p, IntPtr g); [PreserveSig] int GetIconPath(out IntPtr p); [PreserveSig] int SetIconPath(IntPtr p, IntPtr g); [PreserveSig] int GetGroupingParam(out Guid g); [PreserveSig] int SetGroupingParam(IntPtr a, IntPtr b); [PreserveSig] int RegisterAudioSessionNotification(IntPtr p); [PreserveSig] int UnregisterAudioSessionNotification(IntPtr p);
        [PreserveSig] int GetSessionIdentifier(out IntPtr p); [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr p); [PreserveSig] int GetProcessId(out int id);
    }
    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient
    {
        [PreserveSig] int Initialize(int share, uint flags, long buffer, long period, IntPtr format, IntPtr session); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n); [PreserveSig] int IsFormatSupported(int share, IntPtr format, out IntPtr near); [PreserveSig] int GetMixFormat(out IntPtr format); [PreserveSig] int GetDevicePeriod(out long a, out long b);
        [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    }
    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICapture { [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out long a, out long b); [PreserveSig] int ReleaseBuffer(uint n); [PreserveSig] int GetNextPacketSize(out uint n); }
    // Hoert selbst hin, damit der Pegel auch ohne Discord messbar ist. Die Aufnahme wird sofort verworfen, es zaehlt nur die Lautstaerke.
    class Ear
    {
        public string Id; IClient c; ICapture k; bool flt; int bytes, block; byte[] buf = new byte[0]; public float Peak = -1;
        public static Ear Open(IDevice d, string id)
        {
            var e = new Ear { Id = id }; IntPtr f = IntPtr.Zero; try { e.c = (IClient)Part(d, typeof(IClient)); if (e.c == null) throw new Exception(Sp.T("Das Mikro l\u00e4sst sich nicht \u00f6ffnen.", "The mic can't be opened.")); Must(e.c.GetMixFormat(out f)); int tag = Marshal.ReadInt16(f) & 0xffff; if (tag == 0xfffe) tag = Marshal.ReadInt32(f, 24); e.flt = tag == 3; e.block = Marshal.ReadInt16(f, 12); e.bytes = Marshal.ReadInt16(f, 14) / 8; Must(e.c.Initialize(0, 0, 10000000, 0, f, IntPtr.Zero)); object o; var g = typeof(ICapture).GUID; Must(e.c.GetService(ref g, out o)); e.k = (ICapture)o; Must(e.c.Start()); EarError = ""; return e; }
            catch (Exception x) { e.Close(); EarError = x is UnauthorizedAccessException ? Sp.T("Windows verbietet den Zugriff. Schalte unter Einstellungen, Datenschutz, Mikrofon den Zugriff f\u00fcr Desktop-Apps ein.", "Windows denies access. Under Settings, Privacy, Microphone, allow access for desktop apps.") : x.Message; return null; } finally { if (f != IntPtr.Zero) Marshal.FreeCoTaskMem(f); }
        }
        static void Must(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
        // Holt alles Neue ab und merkt sich nur die Lautstaerke (halber Abstand zwischen hoechstem und tiefstem Wert)
        public bool Drain()
        {
            uint n; float lo = 9, hi = -9; bool any = false; for (int i = 0; i < 500; i++)
            {
                if (k.GetNextPacketSize(out n) < 0) return false; if (n == 0) break; IntPtr p; uint m, fl; long a, b; if (k.GetBuffer(out p, out m, out fl, out a, out b) < 0) return false; int len = (int)m * block; any |= m > 0;
                if ((fl & 2) != 0 || p == IntPtr.Zero) { lo = Math.Min(lo, 0); hi = Math.Max(hi, 0); } else { if (buf.Length < len) buf = new byte[len]; Marshal.Copy(p, buf, 0, len); Range(buf, len, bytes, flt, ref lo, ref hi); } k.ReleaseBuffer(m);
            }
            if (any) Peak = hi < lo ? 0 : (hi - lo) / 2; return true;
        }
        public static void Range(byte[] d, int len, int bytes, bool flt, ref float lo, ref float hi) { for (int i = 0; i + bytes <= len; i += bytes) { float v = flt ? BitConverter.ToSingle(d, i) : bytes == 2 ? BitConverter.ToInt16(d, i) / 32768f : bytes == 3 ? ((d[i] << 8 | d[i + 1] << 16 | d[i + 2] << 24) >> 8) / 8388608f : BitConverter.ToInt32(d, i) / 2147483648f; if (v < lo) lo = v; if (v > hi) hi = v; } }
        public void Close() { if (c != null) c.Stop(); Free(k); Free(c); k = null; c = null; }
    }
    static readonly Dictionary<string, Ear> ears = new Dictionary<string, Ear>(); public class Info { public string Id, Name; public float Level; } public static volatile List<Info> All = new List<Info>(); public static string Pick { get { return Store.S("MikroWahl", ""); } }
    public static volatile string EarError = ""; public static volatile bool Learn; static bool Always { get { return Store.B("MikroImmer", false); } }
    // Die Taste am Geraet meldet Windows nichts, es kommt nur kein einziger Ton mehr an. Ein offenes Mikro rauscht immer ein wenig.
    public class Silence { DateTime since = DateTime.MaxValue; public bool Check(float peak, float limit, DateTime now) { if (peak > limit) { since = DateTime.MaxValue; return false; } if (since == DateTime.MaxValue || since > now) since = now; return (now - since).TotalSeconds >= 1.5; } }
    class Unit { public string Id, Name; public IVolume Vol; public IMeter Meter; public bool Default, Active; }
    // Grenze zwischen "offen" und "stumm" aus zwei Messreihen; kleiner als 0 = nicht zu unterscheiden
    public static float Border(IList<float> open, IList<float> shut)
    {
        var a = open.OrderBy(delegate(float v) { return v; }).ToArray(); var b = shut.OrderBy(delegate(float v) { return v; }).ToArray(); if (a.Length < 8 || b.Length < 8) return -1; float o = a[a.Length / 2], s = b[(int)(b.Length * 0.9)]; if (o < 0.000003f || s > o * 0.6f) return -1; return s < o / 50 ? o / 7 : (float)Math.Sqrt(o * s);
    }
    public static volatile bool Button; public static volatile float Level = -1;
    public static volatile bool Found, Muted; public static volatile string App = ""; static int flips; public static volatile string KeyError = "";
    public static bool Warn { get { return Found && Muted && (App != "" || Always || Button && Maono.Known) && Store.B("MikroRand", true); } }
    public static void Flip() { Interlocked.Increment(ref flips); }

    // Welches Programm hoert gerade zu? Windows schreibt das fuer sein Mikrofon-Symbol selbst mit.
    static string User()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone"))
            {
                if (k == null) return Sp.T("ein Programm", "a program"); foreach (string n in k.GetSubKeyNames()) { if (n == "NonPackaged") continue; using (var q = k.OpenSubKey(n)) if (Busy(q)) return Nice(n.Split('_')[0].Split('.').Last()); }
                using (var np = k.OpenSubKey("NonPackaged")) if (np != null) foreach (string n in np.GetSubKeyNames()) using (var q = np.OpenSubKey(n)) if (!n.EndsWith("Langblick.exe", StringComparison.OrdinalIgnoreCase) && Busy(q)) return Nice(Path.GetFileNameWithoutExtension(n.Split('#').Last()));
            }
            return "";
        }
        catch (Exception) { return Sp.T("ein Programm", "a program"); }
    }
    static bool Busy(RegistryKey k) { if (k == null) return false; object a = k.GetValue("LastUsedTimeStart"), b = k.GetValue("LastUsedTimeStop"); return a is long && b is long && (long)a != 0 && (long)b == 0; }
    static string Nice(string s) { return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : Sp.T("ein Programm", "a program"); }

    static object Part(IDevice d, Type t) { object o; var g = t.GUID; return d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 ? o : null; }
    static void Free(object o) { if (o != null) Marshal.ReleaseComObject(o); }
    // Benutzt gerade ein Programm genau dieses Mikrofon?
    static bool Busy(IDevice d)
    {
        var m = (ISessions)Part(d, typeof(ISessions)); if (m == null) return false; ISessionList l = null; try { if (m.GetSessionEnumerator(out l) != 0 || l == null) return false; int n; l.GetCount(out n); for (int i = 0; i < n; i++) { ISession s; if (l.GetSession(i, out s) != 0 || s == null) continue; int st, pid = 0; bool on = s.GetState(out st) == 0 && st == 1; if (on) { var s2 = s as ISession2; if (s2 != null && s2.GetProcessId(out pid) >= 0 && pid == me) on = false; } Free(s); if (on) return true; } return false; } finally { Free(l); Free(m); }
    }
    static readonly int me = System.Diagnostics.Process.GetCurrentProcess().Id;
    static List<Unit> Devices()
    {
        var r = new List<Unit>(); var ids = new List<string>(); var e = (IEnum)new Enumerator(); IDevices l = null; bool own = Store.B("MikroGeraet", true) && !Maono.Present;
        try
        {
            foreach (int role in new[] { 2, 0 }) { IDevice d; if (e.GetDefaultAudioEndpoint(1, role, out d) != 0 || d == null) continue; string id; d.GetId(out id); ids.Add(id ?? ""); Free(d); }
            int n = 0; if (e.EnumAudioEndpoints(1, 1, out l) == 0 && l != null) l.GetCount(out n); var keep = new List<IDevice>();
            for (int i = 0; i < n; i++) { IDevice d; if (l.Item(i, out d) != 0 || d == null) continue; string id; d.GetId(out id); var u = new Unit { Id = id ?? "", Name = NameOf(d), Default = ids.Contains(id ?? ""), Active = Busy(d) }; u.Vol = (IVolume)Part(d, typeof(IVolume)); u.Meter = (IMeter)Part(d, typeof(IMeter)); if (u.Vol == null) { Free(u.Meter); Free(d); continue; } r.Add(u); keep.Add(d); }
            // Selbst hinhoeren: beim Anlernen auf alle, sonst nur auf das eine Mikro und nur, wenn es ohnehin gerade benutzt wird oder so eingestellt ist
            var main = Main(r, ids); for (int i = 0; i < r.Count; i++) { var u = r[i]; bool want = Learn || own && u == main && (Always || u.Active); Ear q; bool has = ears.TryGetValue(u.Id, out q); if (want && !has) { q = Ear.Open(keep[i], u.Id); if (q != null) ears[u.Id] = q; } else if (!want && has) { q.Close(); ears.Remove(u.Id); } Free(keep[i]); }
            foreach (string id in ears.Keys.ToArray()) if (!r.Any(delegate(Unit u) { return u.Id == id; })) { ears[id].Close(); ears.Remove(id); }
        }
        finally { Free(l); Free(e); } defaults = ids; return r;
    }
    static List<string> defaults = new List<string>();
    // Das ausgewaehlte Mikro, sonst das gerade benutzte, sonst das Standard-Mikro
    static Unit Main(List<Unit> l, List<string> ids)
    {
        string p = Pick; return l.FirstOrDefault(delegate(Unit u) { return p != "" && u.Id == p; }) ?? l.FirstOrDefault(delegate(Unit u) { return u.Active; }) ?? l.FirstOrDefault(delegate(Unit u) { return ids.Count > 0 && u.Id == ids[0]; }) ?? l.FirstOrDefault(delegate(Unit u) { return u.Default; });
    }
    public static void Loop()
    {
        var l = new List<Unit>(); var at = DateTime.MinValue; var none = Guid.Empty; bool known = false, learn = false; var quiet = new Silence(); string which = "";
        while (true)
        {
            var t = DateTime.Now; foreach (string id in ears.Keys.ToArray()) if (!ears[id].Drain()) { ears[id].Close(); ears.Remove(id); at = DateTime.MinValue; }
            if ((t - at).TotalSeconds > 2 || at > t || learn != Learn) { learn = Learn; at = t; foreach (var u in l) { Free(u.Vol); Free(u.Meter); } l = Devices(); App = User(); }
            var main = Main(l, defaults); bool any = false, all = false; float peak = -1; if (main != null) { bool m; if (main.Vol.GetMute(out m) == 0) { any = true; all = m; } else at = DateTime.MinValue; Ear q; if (ears.TryGetValue(main.Id, out q)) peak = q.Peak; if (which != main.Id) { which = main.Id; Name = main.Name; quiet = new Silence(); } }
            if (learn) { var v = new List<Info>(); foreach (var u in l) { Ear q; v.Add(new Info { Id = u.Id, Name = u.Name, Level = ears.TryGetValue(u.Id, out q) ? q.Peak : -1 }); } All = v; }
            int n = Interlocked.Exchange(ref flips, 0); if (n % 2 == 1 && any) { all = !all; foreach (var u in l) if (u == main || u.Default || u.Active) u.Vol.SetMute(all, ref none); }
            else if (n > 0 && !any) Alert.Show(Sp.T("Kein Mikrofon", "No microphone"), Sp.T("Windows findet gerade keins", "Windows can't find one right now"), Color.Gray, 4);
            Level = peak; bool hard = false; if (Maono.Known) hard = any && !all && Maono.Muted && Store.B("MikroGeraet", true); else if (any && !all && peak >= 0 && !learn && !Maono.Present && Store.B("MikroGeraet", true)) hard = quiet.Check(peak, Store.I("MikroSchwelle", 200) / 1e7f, t); else quiet = new Silence();
            bool now = any && (all || hard), changed = known && any && now != Muted; Button = hard; Muted = now; Found = any; if (any) known = true;
            if (changed) { if (Store.B("MikroMeldung", true)) Alert.Show(now ? Sp.T("Mikro stumm", "Mic muted") : Sp.T("Mikro an", "Mic on"), App == "" ? "" : now ? App + Sp.T(" h\u00f6rt dich nicht", " can't hear you") : App + Sp.T(" h\u00f6rt dich", " can hear you"), now ? Marks.Red : Color.FromArgb(48, 209, 88), 3, true); Marks.Kick = true; }
            Thread.Sleep(100);
        }
    }
    public static volatile string Name = "";
    public static string State { get { return !Found ? Sp.T("kein Mikrofon gefunden", "no microphone found") : Name + ": " + (Button ? Sp.T("am Ger\u00e4t stumm", "muted on the device") : Muted ? Sp.T("stumm", "muted") : Sp.T("an", "on")) + (App == "" ? Sp.T(", kein Programm h\u00f6rt zu", ", no program is listening") : ", " + App + Sp.T(" benutzt es", " is using it")) + (Level >= 0 ? Sp.T("  (Pegel ", "  (level ") + (Level * 100).ToString("0.000", Social.De) + " %)" : ""); } }
}

// Taste, die ueberall funktioniert, auch im Spiel
class HotKey : NativeWindow
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int key); [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    public static readonly string[] Names = { Sp.T("keine", "none"), Sp.T("Strg + Alt + M", "Ctrl + Alt + M"), Sp.T("Pause-Taste", "Pause key"), "F9", "F10" }; static readonly int[] Mods = { 0, 3, 0, 0, 0 }, Keys = { 0, 0x4D, 0x13, 0x78, 0x79 }; static HotKey one;
    // Nur aus dem Fenster-Thread aufrufen
    public static void Apply()
    {
        if (one == null) { one = new HotKey(); one.CreateHandle(new CreateParams()); } UnregisterHotKey(one.Handle, 1); Mic.KeyError = ""; int i = Store.I("MikroTaste", 1); if (i <= 0 || i >= Names.Length) return; if (!RegisterHotKey(one.Handle, 1, Mods[i] | 0x4000, Keys[i])) Mic.KeyError = Sp.T("Die Taste ist schon von einem anderen Programm belegt.", "Another program is already using this key.");
    }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312) Mic.Flip(); base.WndProc(ref m); }
}

// Meldet sich nur, wenn etwas nicht stimmt
static class Guard
{
    static volatile bool off; public static bool Offline { get { return off && Store.B("WarnNetz", true); } }
    static void Warn(string t, string x, Color c, int sek) { Licht.Los(3, t, c); Alert.Show(t, x, c, sek); }
    static readonly Color Hot = Color.FromArgb(255, 69, 58), Amber = Color.FromArgb(255, 159, 10), Good = Color.FromArgb(48, 209, 88);
    static bool Reach(string ip) { using (var c = new TcpClient()) try { var r = c.BeginConnect(ip, 443, null, null); if (!r.AsyncWaitHandle.WaitOne(2500)) return false; c.EndConnect(r); return true; } catch (Exception) { return false; } }
    static bool Online() { try { if (!NetworkInterface.GetIsNetworkAvailable()) return false; } catch (Exception) { } return Reach("1.1.1.1") || Reach("8.8.8.8"); }

    // Heiss erst nach 10 Sekunden am Stueck, danach hoechstens alle 10 Minuten
    public class Heat
    {
        DateTime since = DateTime.MaxValue, told = DateTime.MinValue; public bool Check(double t, double limit, DateTime now) { if (t < limit) { if (t < limit - 4 || since == DateTime.MaxValue) since = DateTime.MaxValue; return false; } if (since == DateTime.MaxValue) since = now; if ((now - since).TotalSeconds < 10 || (now - told).TotalMinutes < 10) return false; told = now; return true; }
    }
    public static bool Full(long free, long total) { return total > 0 && free < total / 10; }
    static void Disks()
    {
        foreach (var d in DriveInfo.GetDrives()) try
        {
            if (d.DriveType != DriveType.Fixed || !d.IsReady || !Full(d.AvailableFreeSpace, d.TotalSize)) continue; string key = "Voll" + d.Name[0]; int day = Muell.Num(DateTime.Today); if (Store.I(key, 0) == day) continue; Store.SetI(key, day);
            Warn(Sp.T("Laufwerk ", "Drive ") + d.Name[0] + Sp.T(" fast voll", " almost full"), Sp.T("Nur noch ", "Only ") + (d.AvailableFreeSpace / 1e9).ToString("0") + Sp.T(" GB frei", " GB free"), Amber, 15); return;
        }
        catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    public static void Loop()
    {
        var cpu = new Heat(); var gpu = new Heat(); DateTime disk = DateTime.Now.AddMinutes(2), net = DateTime.Now.AddSeconds(20), last = DateTime.Now, gone = DateTime.Now; bool seen = false; int miss = 0;
        while (true)
        {
            var now = DateTime.Now; if ((now - last).TotalSeconds > 60 || now < last) { miss = 0; off = false; seen = false; net = now.AddSeconds(20); } last = now; // PC war im Ruhezustand
            if (Store.B("WarnHitze", true)) { int lim = Store.I("WarnGrad", 90); double c = Sensors.Cpu, g = Sensors.Gpu; if (cpu.Check(c, lim, now)) Warn(Sp.T("CPU ist hei\u00df: ", "CPU is hot: ") + Mass.Pc(c), Sp.T("L\u00e4uft der L\u00fcfter? Sind die Schlitze frei?", "Is the fan running? Are the vents clear?"), Hot, 15); else if (gpu.Check(g, lim, now)) Warn(Sp.T("Grafikkarte ist hei\u00df: ", "Graphics card is hot: ") + Mass.Pc(g), Sp.T("L\u00e4uft der L\u00fcfter? Sind die Schlitze frei?", "Is the fan running? Are the vents clear?"), Hot, 15); }
            if (now > disk) { disk = now.AddMinutes(5); if (Store.B("WarnPlatte", true)) Disks(); }
            if (!Store.B("WarnNetz", true)) { off = false; miss = 0; }
            else if (now > net)
            {
                if (Online()) { if (off) Warn(Sp.T("Internet ist wieder da", "Internet is back"), Sp.T("War ", "Was gone for ") + Math.Max(1, (int)Math.Round((DateTime.Now - gone).TotalMinutes)) + Sp.T(" Min weg", " min"), Good, 6); off = false; miss = 0; seen = true; net = DateTime.Now.AddSeconds(15); }
                else { if (miss++ == 0) gone = now; net = DateTime.Now.AddSeconds(4); if (seen && miss >= 3 && !off) { off = true; Marks.Kick = true; Warn(Sp.T("Internet ist weg", "Internet is down"), Sp.T("Ich sag Bescheid, sobald es wieder geht", "I'll tell you as soon as it's back"), Amber, 8); } }
            }
            Thread.Sleep(2000);
        }
    }
}

static class Muell
{
    public static readonly string[] Bins = { Sp.T("Restm\u00fcll", "General waste"), Sp.T("Papiertonne", "Paper bin"), Sp.T("Gelbe Tonne", "Yellow bin"), Sp.T("Biotonne", "Organic bin"), Sp.T("Glas", "Glass"), Sp.T("Eigene Tonne", "Own bin") }, Every = { Sp.T("nie", "never"), Sp.T("jede Woche", "every week"), Sp.T("alle 2 Wochen", "every 2 weeks"), Sp.T("alle 3 Wochen", "every 3 weeks"), Sp.T("alle 4 Wochen", "every 4 weeks") };
    static volatile List<KeyValuePair<DateTime, string>> dates = new List<KeyValuePair<DateTime, string>>(); public static volatile bool Refresh; public static volatile string Error = ""; static string File2 { get { return Path.Combine(Setup.Data, "Muell.ics"); } }
    public static int Num(DateTime d) { return d.Year * 10000 + d.Month * 100 + d.Day; }
    public static DateTime Day(int n) { try { return new DateTime(n / 10000, n / 100 % 100, n % 100); } catch (ArgumentException) { return DateTime.Today; } }
    // Jede Tonne kann einen eigenen Namen und eine eigene Farbe haben, denn die sind in jeder Stadt und jedem Land anders
    static readonly Color[] Paint = { Color.FromArgb(205, 210, 222), Color.FromArgb(64, 156, 255), Color.FromArgb(255, 214, 10), Color.FromArgb(150, 200, 80), Color.FromArgb(60, 200, 170), Color.FromArgb(190, 130, 255) };
    public static string Bin(int i) { string n = Store.S("MuellName" + i, ""); return n == "" ? Bins[i] : n; }
    public static Color Farbe(int i) { return Color.FromArgb(255, Color.FromArgb(Store.I("MuellFarbe" + i, Paint[i].ToArgb()))); }
    // Dunkle Farben (schwarze Tonne) werden aufgehellt, sonst sieht man die Schrift auf dem Display nicht
    public static Color Hell(Color c) { double l = 0.3 * c.R + 0.59 * c.G + 0.11 * c.B; if (l >= 105) return c; double k = (105 - l) / (255 - l); return Color.FromArgb((int)(c.R + (255 - c.R) * k), (int)(c.G + (255 - c.G) * k), (int)(c.B + (255 - c.B) * k)); }
    public static string Name(string s)
    {
        string t = s.ToLowerInvariant(); for (int i = 0; i < Bins.Length; i++) { string n = Store.S("MuellName" + i, ""); if (n != "" && t.Contains(n.ToLowerInvariant())) return n; } if (Regex.IsMatch(t, "weihnacht|tannen|christb")) return Sp.T("Weihnachtsbaum", "Christmas tree"); if (t.Contains("schadstoff") || t.Contains("problem")) return Sp.T("Schadstoffe", "Hazardous waste"); if (t.Contains("sperr")) return Sp.T("Sperrm\u00fcll", "Bulky waste"); if (t.Contains("papier") || t.Contains("blaue")) return Bin(1); if (t.Contains("gelber sack") || t.Contains("gelbe s")) return Sp.T("Gelber Sack", "Yellow bag"); if (Regex.IsMatch(t, "gelb|wertstoff|lvp|verpack|\\bdsd\\b")) return Bin(2); if (Regex.IsMatch(t, "\\bbio|braune")) return Bin(3); if (Regex.IsMatch(t, "\\brest|hausm|graue|schwarze")) return Bin(0); if (t.Contains("glas")) return Bin(4); s = s.Trim(); return s.Length > 24 ? s.Substring(0, 23) + "\u2026" : s;
    }
    public static Color Tint(string t)
    {
        var teile = t.Substring(t.IndexOf(": ") + 1).Split('+').Select(delegate(string x) { return x.Trim(); }).ToArray(); foreach (int i in new[] { 1, 2, 3, 4, 5 }) if (teile.Contains(Bin(i))) return Hell(Farbe(i));
        return t.Contains(Sp.T("Papier", "Paper")) ? Color.FromArgb(64, 156, 255) : t.Contains(Sp.T("Gelb", "Yellow")) ? Color.FromArgb(255, 214, 10) : t.Contains(Sp.T("Bio", "Organic")) ? Color.FromArgb(150, 200, 80) : teile.Contains(Bin(0)) ? Hell(Farbe(0)) : Color.FromArgb(205, 210, 222);
    }
    static string Text(byte[] b) { try { return new UTF8Encoding(false, true).GetString(b); } catch (DecoderFallbackException) { return Encoding.GetEncoding(1252).GetString(b); } }
    public static void Load(string file) { string t = Text(File.ReadAllBytes(file)); Check(t); Directory.CreateDirectory(Setup.Data); File.WriteAllText(File2, t, new UTF8Encoding(false)); Store.SetSecret("MuellAdresse", ""); Build(); }
    public static void Link(string url) { string t = Web.Get(Regex.Replace(url, "^webcals?:", "https:")); Check(t); Directory.CreateDirectory(Setup.Data); File.WriteAllText(File2, t, new UTF8Encoding(false)); Store.SetSecret("MuellAdresse", url); Build(); }
    static void Check(string t) { if (!t.Contains("BEGIN:VCALENDAR")) throw new Exception(Sp.T("Das ist keine Kalenderdatei (ICS).", "This is not a calendar file (ICS).")); if (Calendar2.Parse(t, DateTime.Today, DateTime.Today.AddDays(400)).Count == 0) throw new Exception(Sp.T("In der Datei stehen keine kommenden Termine. Vielleicht ist sie vom alten Jahr?", "There are no upcoming dates in the file. Maybe it is last year's?")); }
    public static void Clear() { try { File.Delete(File2); } catch (IOException) { } Store.SetSecret("MuellAdresse", ""); Build(); }
    public static bool HasFile { get { return File.Exists(File2); } }
    public static List<KeyValuePair<DateTime, string>> Plan(string ics, DateTime today)
    {
        var l = new List<KeyValuePair<DateTime, string>>(); if (ics != "") foreach (var e in Calendar2.Parse(ics, today, today.AddDays(120))) if (e.Start.Date >= today) l.Add(new KeyValuePair<DateTime, string>(e.Start.Date, Name(e.Title)));
        for (int i = 0; i < Bins.Length; i++) { int w = Store.I("MuellWochen" + i, 0); if (w <= 0) continue; var d = Day(Store.I("MuellTag" + i, Num(today))); if (d < today) d = d.AddDays(Math.Ceiling((today - d).TotalDays / (7 * w)) * 7 * w); for (int k = 0; k < 6; k++) l.Add(new KeyValuePair<DateTime, string>(d.AddDays(k * 7 * w), Bin(i))); }
        return l.GroupBy(delegate(KeyValuePair<DateTime, string> k) { return k.Key.Ticks + k.Value; }).Select(delegate(IGrouping<string, KeyValuePair<DateTime, string>> g) { return g.First(); }).OrderBy(delegate(KeyValuePair<DateTime, string> k) { return k.Key; }).ToList();
    }
    public static void Build() { string t = ""; try { if (File.Exists(File2)) t = File.ReadAllText(File2); } catch (IOException) { } dates = Plan(t, DateTime.Today); Marks.Kick = true; }
    static string On(DateTime d) { return string.Join(" + ", dates.Where(delegate(KeyValuePair<DateTime, string> k) { return k.Key == d; }).Select(delegate(KeyValuePair<DateTime, string> k) { return k.Value; }).ToArray()); }
    static bool Done(DateTime d) { return Store.I("MuellErledigt", 0) >= Num(d); }
    // Schild: am Vorabend ab der eingestellten Zeit und am Morgen der Abholung bis 9 Uhr
    public static string Due(DateTime now)
    {
        if (dates.Count == 0) return ""; if (now.Hour < 9 && !Done(now.Date)) { string h = On(now.Date); if (h != "") return Sp.T("HEUTE: ", "TODAY: ") + h; } if (now.TimeOfDay.TotalMinutes >= Store.I("MuellZeit", 1080) && !Done(now.Date.AddDays(1))) { string m = On(now.Date.AddDays(1)); if (m != "") return Sp.T("MORGEN: ", "TOMORROW: ") + m; } return "";
    }
    public static void Finish() { string t = Due(DateTime.Now); if (t == "") return; Store.SetI("MuellErledigt", Num(t.StartsWith(Sp.T("HEUTE", "TODAY")) ? DateTime.Today : DateTime.Today.AddDays(1))); Alert.Hide(); Marks.Kick = true; }
    public static bool Next(DateTime now, out DateTime day, out string what) { foreach (var k in dates) if (k.Key >= now.Date && !(k.Key == now.Date && now.Hour >= 9)) { day = k.Key; what = On(k.Key); return true; } day = now; what = ""; return false; }
    public static string When(DateTime d, DateTime now) { int n = (d - now.Date).Days; return n == 0 ? Sp.T("heute", "today") : n == 1 ? Sp.T("morgen", "tomorrow") : n < 7 ? d.ToString("dddd", Social.De) : d.ToString(Sp.T("ddd, d. MMM", "ddd, d MMM"), Social.De); }
    public static void Loop()
    {
        Build(); DateTime told = DateTime.MinValue, web = DateTime.Now.AddMinutes(1), day = DateTime.Today; string last = "";
        while (true)
        {
            var now = DateTime.Now; if (now.Date != day) { day = now.Date; Build(); } string url = Store.Secret("MuellAdresse");
            if (url != "" && now > web) { web = now.AddHours(24); try { Link(url); Error = ""; } catch (Exception e) { Error = Web.Nice(e); web = now.AddHours(1); Log.Add("M\u00fcllabfuhr", e); } }
            string t = Due(now); if (t != "" && (t != last || (now - told).TotalMinutes >= 60)) { told = now; Show(t); } last = t; Thread.Sleep(5000);
        }
    }
    public static void Show(string t) { int i = t.IndexOf(": "); Licht.Los(3, t, Color.FromArgb(255, 214, 60)); Tier.Melden(1, t.Substring(i + 2), t.StartsWith(Sp.T("HEUTE", "TODAY")) ? Sp.T("wird heute abgeholt. Steht die Tonne drau\u00dfen?", "is collected today. Is the bin outside?") : Sp.T("wird morgen abgeholt. Bitte rausstellen!", "is collected tomorrow. Please put it out!"), Tint(t), 15); }
}

static partial class Program
{
    static void PageMikro(Ui u)
    {
        u.Title(Sp.T("Mikro", "Mic"), 0); u.Live(delegate { return Mic.State; }, 0, 38, 620, 24); u.Btn(Sp.T("Mikro an/aus", "Mic on/off"), 0, 68, 160, Mic.Flip); u.Text(Sp.T("Taste daf\u00fcr:", "Hotkey:"), 184, 74, 90, 24, false); u.Cmb(278, 70, 160, HotKey.Names, Store.I("MikroTaste", 1), delegate(int v) { Store.SetI("MikroTaste", v); HotKey.Apply(); });
        u.Chk(Sp.T("\u00dcberall roten Rand und \u201eMikro stumm\u201c zeigen", "Show red border and \u201cMic muted\u201d everywhere"), 0, 108, 440, "MikroRand", true, null); u.Btn(Sp.T("Platz w\u00e4hlen \u2026", "Choose position \u2026"), 450, 106, 172, PickSpots).Height = 30; u.Chk(Sp.T("Auch auf den Monitoren zeigen", "Also show on the monitors"), 330, 136, 270, "MikroMonitor", false, null); u.Chk(Sp.T("Stumm-Taste am Mikro erkennen", "Detect the mic's mute button"), 0, 136, 320, "MikroGeraet", true, null); u.Btn(Sp.T("Mikro ausw\u00e4hlen \u2026", "Choose mic \u2026"), 450, 68, 172, LearnMic); u.Live(delegate { return Mic.KeyError != "" ? Mic.KeyError : Maono.Known ? Sp.T("Die Taste an deinem Maono-Mikro wird direkt \u00fcber USB erkannt. Anlernen ist nicht n\u00f6tig.", "The button on your Maono mic is detected directly via USB. No teaching needed.") : Maono.Present ? Sp.T("Ein Maono-Mikro ist da, verr\u00e4t seine Stumm-Taste aber nicht. Klick unter System auf \u201eFehler melden\u201c und melde es auf der Projektseite.", "There is a Maono mic, but it doesn't reveal its mute button. Click \u201cReport a problem\u201d under System and report it on the project page.") : Sp.T("Erkennt Langblick die Taste an deinem Mikro nicht, klick auf \u201eMikro ausw\u00e4hlen\u201c. Den Stumm-Knopf in Discord kann es nicht sehen.", "If Langblick doesn't detect the button on your mic, click \u201cChoose mic\u201d. It can't see the mute button in Discord."); }, 0, 168, 630, 44);
        // Wird immer angelegt und nur gezeigt, wenn zwei Displays da sind: das zweite kann auch spaeter dazukommen
        Action neu = delegate { zRev++; Marks.Kick = true; }; var ol = u.Text(Sp.T("Hinweis zeigen auf:", "Show the hint on:"), 0, 219, 150, 24, false); var o1 = u.Chk("upHere", 154, 216, 90, "MikroUpHere", true, neu); var o2 = u.Chk("AJAZZ", 254, 216, 90, "MikroAjazz", true, neu);
        var on = u.Text("", 356, 219, 284, 24, true); Action see = delegate { bool two = Akp.Both; ol.Visible = o1.Visible = o2.Visible = on.Visible = two; string z = Store.B("MikroRand", true) ? "" : Sp.T("Schalte daf\u00fcr oben die erste Option ein.", "Turn on the first option above for this."); if (on.Text != z) on.Text = z; }; see(); u.Refresh(see);
        u.Title(Sp.T("Warnungen", "Warnings"), 220); u.Chk(Sp.T("CPU oder Grafikkarte zu hei\u00df, ab", "CPU or graphics card too hot, from"), 0, 258, 280, "WarnHitze", true, null); Func<string> wg = delegate { return Math.Round(Mass.PcWert(Store.I("WarnGrad", 90))).ToString("0"); }; var wb = u.Box(290, 258, 50, wg(), delegate(string t) { int n; if (!int.TryParse(t, out n)) return wg(); if (t == wg()) return t; if (Mass.PcF) n = (int)Math.Round((n - 32) / 1.8); if (n >= 50 && n <= 110) Store.SetI("WarnGrad", n); return wg(); }); u.Live(delegate { return Mass.PcF ? "\u00b0F" : "\u00b0C"; }, 346, 262, 40, 24); Mass.Neu += delegate { if (!wb.IsDisposed) wb.Text = wg(); };
        u.Chk(Sp.T("Festplatte fast voll (weniger als 10 % frei)", "Drive almost full (less than 10 % free)"), 0, 290, 500, "WarnPlatte", true, null); u.Chk(Sp.T("Internet ausgefallen", "Internet down"), 0, 322, 400, "WarnNetz", true, null); u.Chk(Sp.T("Ein Programm bremst den PC oder der Speicher ist fast voll", "A program slows down the PC or the memory is almost full"), 0, 354, 560, "WarnBremse", true, null); u.Btn(Sp.T("Ausprobieren", "Try it out"), 0, 392, 160, delegate { Alert.Show(Sp.T("CPU ist hei\u00df: ", "CPU is hot: ") + Mass.Pc(93), Sp.T("Nur ein Test, alles gut", "Just a test, all good"), Color.FromArgb(255, 69, 58), 6); });
    }
    // Erst das richtige Mikro finden, dann einmal offen und einmal stumm messen
    static void LearnMic()
    {
        using (var d = new Dlg(Sp.T("Mikro ausw\u00e4hlen und Stumm-Taste anlernen", "Choose mic and teach the mute button"), 590))
        {
            d.T(Sp.T("1. Sprich etwas. Welches Mikro schl\u00e4gt aus? Klick es an:", "1. Say something. Which mic reacts? Click it:"), 12, 24); var list = new ListBox(); list.SetBounds(16, 40, 446, 112); list.IntegralHeight = false; list.DrawMode = DrawMode.OwnerDrawFixed; list.ItemHeight = 27; d.F.Controls.Add(list); var shown = new List<Mic.Info>(); string sel = Mic.Pick; bool byHand = sel != "", fill = false; var top = new Dictionary<string, float>();
            list.DrawItem += delegate(object o, DrawItemEventArgs e) { if (e.Index < 0 || e.Index >= shown.Count) return; var q = shown[e.Index]; bool on = q.Id == sel; e.Graphics.FillRectangle(on ? Brushes.LightSkyBlue : Brushes.White, e.Bounds); using (var c = new StringFormat()) { c.Trimming = StringTrimming.EllipsisCharacter; c.FormatFlags = StringFormatFlags.NoWrap; e.Graphics.DrawString(q.Name, d.F.Font, Brushes.Black, new RectangleF(e.Bounds.X + 4, e.Bounds.Y + 4, 270, 22), c); } float k = q.Level <= 0 ? 0 : Math.Max(0, Math.Min(1, (float)(1 + Math.Log10(q.Level) / 4))); e.Graphics.FillRectangle(Brushes.Gainsboro, e.Bounds.X + 284, e.Bounds.Y + 8, 140, 11); e.Graphics.FillRectangle(k > 0.75f ? Brushes.OrangeRed : Brushes.LimeGreen, e.Bounds.X + 284, e.Bounds.Y + 8, 140 * k, 11); };
            list.MouseClick += delegate(object o, MouseEventArgs e) { int i = list.IndexFromPoint(e.Location); if (i >= 0 && i < shown.Count) { sel = shown[i].Id; byHand = true; Store.SetS("MikroWahl", sel); list.Invalidate(); } }; var tm = new System.Windows.Forms.Timer(); tm.Interval = 150;
            tm.Tick += delegate { var a = Mic.All; shown = a; foreach (var q in a) { float m; if (!top.TryGetValue(q.Id, out m) || q.Level > m) top[q.Id] = q.Level; } if (!byHand && a.Count > 0) { var w = a.OrderByDescending(delegate(Mic.Info q) { return top[q.Id]; }).First(); if (top[w.Id] > 0.02f && w.Id != sel) { sel = w.Id; Store.SetS("MikroWahl", sel); } } if (list.Items.Count != a.Count && !fill) { fill = true; list.Items.Clear(); foreach (var q in a) list.Items.Add(q.Name); fill = false; } list.Invalidate(); }; tm.Start();
            List<float> open = null; Button two = null;
            Func<List<float>> take = delegate { if (sel == "") throw new Exception(Sp.T("Bitte erst oben dein Mikro anklicken.", "Please click your mic above first.")); Thread.Sleep(1500); var l = new List<float>(); for (int i = 0; i < 40; i++) { Thread.Sleep(100); var q = Mic.All.FirstOrDefault(delegate(Mic.Info z) { return z.Id == sel; }); if (q != null && q.Level >= 0) l.Add(q.Level); } if (l.Count < 8) throw new Exception(Mic.EarError != "" ? Mic.EarError : Sp.T("Von diesem Mikro kommt nichts an.", "Nothing is coming from this mic.")); return l; };
            Func<List<float>, string> pc = delegate(List<float> l) { var s = l.OrderBy(delegate(float v) { return v; }).ToArray(); return (s[s.Length / 2] * 100).ToString("0.0000", Social.De) + " %"; };
            d.T(Sp.T("2. Mikro AN lassen, jetzt nichts sagen, dann klicken:", "2. Leave the mic ON, stay silent now, then click:"), 170, 24); d.B(Sp.T("Mikro ist an", "Mic is on"), 16, 196, 214, delegate { List<float> l = null; d.Run(Sp.T("H\u00f6re hin, bitte leise sein \u2026", "Listening, please be quiet \u2026"), delegate { l = take(); return ""; }, delegate { open = l; two.Enabled = true; d.Info.Text = Sp.T("Gut. Jetzt die Taste am Mikro dr\u00fccken und Schritt 3.", "Good. Now press the button on the mic and do step 3."); }); });
            d.T(Sp.T("3. Taste am Mikro dr\u00fccken, sodass es stumm ist, dann klicken:", "3. Press the button on the mic so it is muted, then click:"), 242, 24); two = d.B(Sp.T("Mikro ist stumm", "Mic is muted"), 16, 268, 214, delegate { List<float> l = null; d.Run(Sp.T("H\u00f6re hin \u2026", "Listening \u2026"), delegate { l = take(); return ""; }, delegate { d.Info.Text = Verdict(open, l, top.ContainsKey(sel) ? top[sel] : 0, pc); }); }); two.Enabled = false;
            var ch = new Schalter(); ch.Text = Sp.T("Auch erkennen, wenn kein Programm zuh\u00f6rt", "Also detect when no program is listening"); ch.SetBounds(16, 316, 446, 26); ch.Checked = Store.B("MikroImmer", false); ch.CheckedChanged += delegate { Store.SetB("MikroImmer", ch.Checked); }; d.F.Controls.Add(ch); d.T(Sp.T("Langblick h\u00f6rt dann dauernd selbst hin. Es wird nichts gespeichert oder verschickt, aber Windows zeigt st\u00e4ndig das Mikrofon-Symbol.", "Langblick then listens all the time. Nothing is stored or sent, but Windows permanently shows the microphone icon."), 344, 62).ForeColor = Stil.Leise;
            d.Info.SetBounds(16, 416, 446, 118); d.B(Sp.T("Wieder automatisch w\u00e4hlen", "Choose automatically again"), 16, 546, 230, delegate { Store.SetS("MikroWahl", ""); sel = ""; byHand = false; top.Clear(); }); d.B(Sp.T("Schlie\u00dfen", "Close"), 342, 546, 120, delegate { d.F.Close(); }); Mic.Learn = true; try { d.F.ShowDialog(); } finally { Mic.Learn = false; tm.Dispose(); }
        }
    }
    static string Verdict(List<float> open, List<float> shut, float loud, Func<List<float>, string> pc)
    {
        float g = Mic.Border(open, shut); string m = Sp.T("\r\nWerte: an ", "\r\nValues: on ") + pc(open) + Sp.T(", stumm ", ", muted ") + pc(shut) + Sp.T(", beim Sprechen ", ", speaking ") + (loud * 100).ToString("0.00", Social.De) + " %";
        if (g >= 0) { Store.SetI("MikroSchwelle", Math.Max(1, (int)(g * 1e7f))); Store.SetB("MikroGeraet", true); return Sp.T("Gelernt! Dr\u00fcck die Taste ruhig ein paar Mal zum Testen, nachdem du das Fenster geschlossen hast.", "Learned! Close this window and press the button a few times to test it.") + m; }
        if (loud < 0.003f) return Sp.T("Von diesem Mikro kommt gar kein Ton an. W\u00e4hl oben ein anderes aus.", "No sound at all is coming from this mic. Choose another one above.") + m;
        return Sp.T("Dein Mikro filtert Stille komplett weg. An und stumm sehen deshalb gleich aus, solange du nichts sagst. Nimm lieber Strg + Alt + M.", "Your mic filters out silence completely. On and muted therefore look the same as long as you say nothing. Better use Ctrl + Alt + M.") + m;
    }
    static void PageMuell(Ui u, Panel p)
    {
        u.Title(Sp.T("M\u00fcllabfuhr", "Bin collection"), 0); u.Live(delegate { DateTime d; string w; string e = Muell.Error == "" ? "" : Sp.T("  (Aktualisieren klappt nicht: ", "  (updating doesn't work: ") + Muell.Error + ")"; return (Muell.Next(DateTime.Now, out d, out w) ? Sp.T("N\u00e4chste Abholung: ", "Next collection: ") + w + ", " + Muell.When(d, DateTime.Now) : Sp.T("noch nichts eingetragen", "nothing entered yet")) + e; }, 0, 34, 630, 24);
        u.Text(Sp.T("Am einfachsten geht es mit der Kalenderdatei (ICS) von deiner Stadt oder deinem Entsorger. Such im Internet nach \u201eAbfallkalender\u201c und deinem Ort.", "The easiest way is the calendar file (ICS) from your town or waste company. Search the internet for \u201cwaste collection calendar\u201d and your town."), 0, 58, 630, 44, true); Label info = null;
        u.Btn(Sp.T("Datei laden \u2026", "Load file \u2026"), 0, 104, 150, delegate { using (var d = new OpenFileDialog()) { d.Filter = Sp.T("Kalenderdatei (*.ics)|*.ics|Alle Dateien|*.*", "Calendar file (*.ics)|*.ics|All files|*.*"); if (d.ShowDialog() == DialogResult.OK) try { Muell.Load(d.FileName); info.Text = Sp.T("Geladen.", "Loaded."); } catch (Exception e) { info.Text = e.Message; } } });
        u.Btn(Sp.T("Adresse eintragen \u2026", "Enter address \u2026"), 164, 104, 180, SetupMuell); u.Btn(Sp.T("Entfernen", "Remove"), 358, 104, 110, delegate { info.Text = Muell.HasFile ? Sp.T("Entfernt.", "Removed.") : Sp.T("Es ist keine Datei geladen.", "No file is loaded."); Muell.Clear(); }); info = u.Text("", 480, 102, 150, 44, true);
        u.Text(Sp.T("Farbe und Name kannst du \u00e4ndern. Ohne Datei: Abstand und n\u00e4chsten Termin dazu.", "You can change colour and name. Without a file: add interval and next date."), 0, 146, 630, 24, false);
        for (int i = 0; i < Muell.Bins.Length; i++)
        {
            int k = i, y = 172 + i * 32; Button f = null; f = u.Btn("", 0, y, 30, delegate { using (var cd = new ColorDialog()) { cd.FullOpen = true; cd.Color = Muell.Farbe(k); if (cd.ShowDialog(f.FindForm()) != DialogResult.OK) return; Store.SetI("MuellFarbe" + k, cd.Color.ToArgb()); f.BackColor = Muell.Farbe(k); Marks.Kick = true; } }); f.Height = 26; f.BackColor = Muell.Farbe(k); f.AccessibleName = Sp.T("Farbe von ", "Colour of ") + Muell.Bin(k);
            u.Box(38, y, 160, Muell.Bin(k), delegate(string t) { t = Regex.Replace(t, "[+:\\s]+", " ").Trim(); if (t.Length > 24) t = t.Substring(0, 24).Trim(); Store.SetS("MuellName" + k, t == Muell.Bins[k] ? "" : t); Muell.Build(); return Muell.Bin(k); });
            var d = new Datum(); d.Format = DateTimePickerFormat.Custom; d.CustomFormat = Sp.T("ddd, dd.MM.yyyy", "ddd, d MMM yyyy"); d.SetBounds(368, y, 180, 28); d.Value = Muell.Day(Store.I("MuellTag" + k, Muell.Num(DateTime.Today))); d.ValueChanged += delegate { Store.SetI("MuellTag" + k, Muell.Num(d.Value)); Muell.Build(); }; p.Controls.Add(d); d.Enabled = Store.I("MuellWochen" + k, 0) > 0;
            u.Cmb(208, y, 150, Muell.Every, Store.I("MuellWochen" + k, 0), delegate(int v) { Store.SetI("MuellWochen" + k, v); if (v > 0) Store.SetI("MuellTag" + k, Muell.Num(d.Value)); d.Enabled = v > 0; Muell.Build(); });
        }
        u.Text(Sp.T("Am Abend vorher ab:", "The evening before from:"), 0, 376, 210, 24, false); u.Time(214, 372, "MuellZeit", 1080); u.Btn(Sp.T("Steht drau\u00dfen", "It's outside"), 320, 366, 140, Muell.Finish); u.Btn(Sp.T("Ausprobieren", "Try it out"), 474, 366, 140, delegate { Muell.Show(Sp.T("MORGEN: ", "TOMORROW: ") + Muell.Bin(1)); });
    }
    static void SetupMuell()
    {
        using (var d = new Dlg(Sp.T("Abfallkalender als Adresse", "Waste calendar as address"), 260))
        {
            d.T(Sp.T("Bietet dein Entsorger einen iCal- oder Abo-Link an, f\u00fcg ihn hier ein. Langblick holt sich neue Termine dann von selbst.", "If your waste company offers an iCal or subscription link, paste it here. Langblick then fetches new dates by itself."), 12, 66); var t = d.E(84, Store.Secret("MuellAdresse"), false);
            d.B(Sp.T("Speichern", "Save"), 322, 216, 140, delegate { string a = t.Text.Trim(); if (!Regex.IsMatch(a, "^(https?|webcals?)://")) { d.Info.Text = Sp.T("Die Adresse muss mit https:// oder webcal:// anfangen.", "The address must start with https:// or webcal://."); return; } d.Run(Sp.T("Pr\u00fcfe \u2026", "Checking \u2026"), delegate { Muell.Link(a); return ""; }, delegate { d.F.Close(); }); }); d.B(Sp.T("Abbrechen", "Cancel"), 188, 216, 120, delegate { d.F.Close(); }); d.F.ShowDialog();
        }
    }
}

// Rotes Schild "MIKRO STUMM" auf den Monitoren. Man kann hindurchklicken, es nimmt nie den Fokus weg.
class Schild : Form
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    static readonly List<Schild> all = new List<Schild>(); static string layout = ""; static int beat; public static bool Test;
    public static readonly string[] Sizes = { Sp.T("Klein", "Small"), "Normal", Sp.T("Gro\u00df", "Large") }; static readonly int[] Px = { 14, 20, 32 };
    public static int Size0 { get { return Math.Max(0, Math.Min(2, Store.I("SchildGroesse", 1))); } }
    // Platz je Monitor: 0 bis 8 von oben links nach unten rechts, -1 = dort nicht zeigen. Ohne Eintrag: oben Mitte
    public static int Spot(string screen) { foreach (string s in Store.S("SchildOrte", "").Split('|')) { int i = s.LastIndexOf('='), v; if (i > 0 && s.Substring(0, i) == screen && int.TryParse(s.Substring(i + 1), out v) && v >= -1 && v <= 8) return v; } return 1; }
    public static void SetSpot(string screen, int v) { var l = Store.S("SchildOrte", "").Split('|').Where(delegate(string s) { return s != "" && !s.StartsWith(screen + "="); }).ToList(); l.Add(screen + "=" + v); Store.SetS("SchildOrte", string.Join("|", l.ToArray())); }
    public static Screen[] Monitors() { return Screen.AllScreens.Where(delegate(Screen q) { return Math.Min(q.Bounds.Width, q.Bounds.Height) > 500; }).ToArray(); }
    // Unten und an den Seiten zaehlt die Flaeche ohne Taskleiste
    public static Rectangle Place(Rectangle a, int spot, int w, int h) { const int m = 8; int c = spot % 3, r = spot / 3; return new Rectangle(c == 0 ? a.X + m : c == 1 ? a.X + (a.Width - w) / 2 : a.Right - w - m, r == 0 ? a.Y + m : r == 1 ? a.Y + (a.Height - h) / 2 : a.Bottom - h - m, w, h); }
    Schild(Rectangle area, int spot)
    {
        int px = Px[Size0], w = px * 11, h = px * 19 / 10; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; TopMost = true; BackColor = Marks.Red; Opacity = 0.93; Text = Sp.T("Mikro stumm", "Mute mic"); MinimumSize = new Size(1, 1); Bounds = Place(area, spot, w, h);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath()) { p.AddArc(0, 0, h - 1, h - 1, 90, 180); p.AddArc(w - h, 0, h - 1, h - 1, 270, 180); p.CloseFigure(); Region = new Region(p); }
        var l = new Label(); l.Dock = DockStyle.Fill; l.TextAlign = ContentAlignment.MiddleCenter; l.ForeColor = Color.White; l.Font = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); l.Text = Sp.T("MIKRO STUMM", "MIC MUTED"); Controls.Add(l);
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x20 | 0x80 | 0x80000 | 0x8000000; return c; } } // durchklickbar, nicht in Alt+Tab, nie aktiv
    public static void Tick()
    {
        bool want = Test || Mic.Warn && Store.B("MikroMonitor", false); if (!want && all.Count == 0) return; var sc = want ? Monitors() : new Screen[0]; string now = want ? Size0 + string.Join("|", sc.Select(delegate(Screen q) { return q.WorkingArea + "," + Spot(q.DeviceName); }).ToArray()) : "";
        if (now != layout) { layout = now; foreach (var f in all) { f.Close(); f.Dispose(); } all.Clear(); foreach (var q in sc) { int p = Spot(q.DeviceName); if (p < 0) continue; var f = new Schild(q.WorkingArea, p); all.Add(f); f.Show(); } }
        else if (want && ++beat % 8 == 0) foreach (var f in all) SetWindowPos(f.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }
}

static partial class Program
{
    // Verkleinerte Karte der Monitore zum Anklicken
    public static Form BuildSpots()
    {
        var f = Dark(Sp.T("Wo soll \u201eMikro stumm\u201c erscheinen?", "Where should \u201cMic muted\u201d appear?"), 720, 560); f.TopMost = true; Lab(f, Sp.T("Klick auf die Stelle, wo das Schild hin soll. Nochmal klicken nimmt es dort weg.", "Click where the label should go. Click again to remove it there."), 24, 18, 680, 28, 17, false, CWhite);
        var mon = Schild.Monitors(); var map = new PictureBox(); map.SetBounds(24, 56, 672, 380); map.BackColor = Stil.Leiste; f.Controls.Add(map); var u = Rectangle.Empty; foreach (var q in mon) u = u.IsEmpty ? q.Bounds : Rectangle.Union(u, q.Bounds); float k = Math.Min(640f / Math.Max(1, u.Width), 348f / Math.Max(1, u.Height)); float ox = (672 - u.Width * k) / 2, oy = (380 - u.Height * k) / 2;
        Func<Screen, RectangleF> box = delegate(Screen q) { return new RectangleF(ox + (q.Bounds.X - u.X) * k + 3, oy + (q.Bounds.Y - u.Y) * k + 3, q.Bounds.Width * k - 6, q.Bounds.Height * k - 6); }; Func<RectangleF, int, RectangleF> cell = delegate(RectangleF b, int i) { return new RectangleF(b.X + i % 3 * b.Width / 3, b.Y + i / 3 * b.Height / 3, b.Width / 3, b.Height / 3); }; int hs = -1, hc = -1;
        map.Paint += delegate(object o, PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; for (int s = 0; s < mon.Length; s++)
            {
                var b = box(mon[s]); using (var br = new SolidBrush(CCard)) g.FillRectangle(br, b); using (var p = new Pen(Color.FromArgb(110, 114, 130), 2)) g.DrawRectangle(p, b.X, b.Y, b.Width, b.Height); int at = Schild.Spot(mon[s].DeviceName);
                for (int i = 0; i < 9; i++) { var c = cell(b, i); float w = Math.Min(64, c.Width - 12), h = Math.Min(16, c.Height - 8); int col = i % 3, row = i / 3; var r = new RectangleF(col == 0 ? c.X + 6 : col == 1 ? c.X + (c.Width - w) / 2 : c.Right - w - 6, row == 0 ? c.Y + 6 : row == 1 ? c.Y + (c.Height - h) / 2 : c.Bottom - h - 6, w, h); Painter.Round(g, i == at ? Marks.Red : hs == s && hc == i ? Color.FromArgb(150, 90, 95) : Color.FromArgb(66, 69, 80), r, h); }
            }
        };
        Func<Point, bool> hit = delegate(Point p) { hs = hc = -1; for (int s = 0; s < mon.Length; s++) for (int i = 0; i < 9; i++) if (cell(box(mon[s]), i).Contains(p)) { hs = s; hc = i; } return hs >= 0; };
        map.MouseMove += delegate(object o, MouseEventArgs e) { int a = hs, b = hc; map.Cursor = hit(e.Location) ? Cursors.Hand : Cursors.Default; if (a != hs || b != hc) map.Invalidate(); }; map.MouseDown += delegate(object o, MouseEventArgs e) { if (!hit(e.Location)) return; string n = mon[hs].DeviceName; Schild.SetSpot(n, Schild.Spot(n) == hc ? -1 : hc); map.Invalidate(); };
        Lab(f, Sp.T("Gr\u00f6\u00dfe:", "Size:"), 24, 460, 70, 28, 17, false, CWhite); var sb = new List<Button>(); Action paint = delegate { for (int i = 0; i < 3; i++) sb[i].BackColor = Schild.Size0 == i ? CAcc : CCard; }; for (int i = 0; i < 3; i++) { int v = i; sb.Add(Big(f, Schild.Sizes[i], 96 + i * 118, 452, 110, 38, 16, delegate { Store.SetI("SchildGroesse", v); paint(); })); } paint();
        Lab(f, Sp.T("Solange dieses Fenster offen ist, siehst du die Schilder zur Probe.", "While this window is open, you see the labels as a preview."), 24, 514, 480, 28, 15, false, CDim); Big(f, Sp.T("Fertig", "Done"), 556, 504, 140, 40, 17, delegate { f.Close(); }).BackColor = CAcc; return f;
    }
    static void PickSpots() { Schild.Test = true; Store.SetB("MikroMonitor", true); try { using (var f = BuildSpots()) f.ShowDialog(); } finally { Schild.Test = false; } }
}
