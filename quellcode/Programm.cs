// Langblick, Copyright (C) 2026 Steffo
// SPDX-License-Identifier: GPL-3.0-or-later
// Freie Software ohne Garantie, die Lizenz steht in der Datei LICENSE. Das kostenlose Original: https://github.com/Langblick/langblick
// Anzeige fuer das upHere D92 (USB 2100:0006). Protokoll nach der Dokumentation von
// github.com/nomunomu0504/sub-screen-player (MIT/Apache-2.0).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
[assembly: System.Reflection.AssemblyTitle("Langblick")]
[assembly: System.Reflection.AssemblyProduct("Langblick")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]


static class Hid
{
    [StructLayout(LayoutKind.Sequential)] struct IfData { public int cb; public Guid g; public int flags; public IntPtr res; }
    [StructLayout(LayoutKind.Sequential)] struct Caps
    {
        public ushort Usage, UsagePage, InLen, OutLen, FeatLen;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Res;
        public ushort a, b, c, d, e, f, g, h, i, j;
    }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Caps c);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr w, int f);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref IfData o);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref IfData d, IntPtr b, int n, out int need, IntPtr x);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string n, uint a, uint s, IntPtr x, uint c, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteFile(SafeFileHandle h, byte[] b, int n, out int w, IntPtr o);

    public static List<string> Paths()
    {
        var list = new List<string>();
        Guid g; HidD_GetHidGuid(out g);
        IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (set == new IntPtr(-1)) return list;
        try
        {
            for (int i = 0; ; i++)
            {
                var d = new IfData(); d.cb = Marshal.SizeOf(typeof(IfData));
                if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) break;
                int need;
                SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
                if (need <= 0) continue;
                IntPtr buf = Marshal.AllocHGlobal(need);
                try
                {
                    Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetail(set, ref d, buf, need, out need, IntPtr.Zero))
                        list.Add(Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4)));
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return list;
    }

    // Oeffnet das D92 oder liefert null; "why" sagt, woran es lag.
    public static SafeFileHandle Open(out int outLen, out string why)
    {
        outLen = 0; why = Sp.T("Display nicht gefunden", "Display not found");
        bool mine = Akp.Other; if (!mine) why = Sp.T("upHere ist f\u00fcr andere Software freigegeben", "upHere is left to other software");
        foreach (string p in Paths())
        {
            if (!mine || p.ToLowerInvariant().IndexOf("vid_2100&pid_0006") < 0) continue;
            var h = CreateFile(p, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h.IsInvalid) { why = Sp.T("Display gefunden, l\u00e4sst sich aber nicht \u00f6ffnen (Fehler ", "Display found, but it can't be opened (error ") + Marshal.GetLastWin32Error() + ")"; continue; }
            IntPtr pre; Caps c = new Caps();
            if (HidD_GetPreparsedData(h, out pre)) { HidP_GetCaps(pre, out c); HidD_FreePreparsedData(pre); }
            if (c.UsagePage == 0xFFA0 && c.OutLen == 1025) { outLen = c.OutLen; why = Sp.T("Display verbunden", "Display connected"); return h; }
            why = Sp.T("Anderer Ger\u00e4tetyp (Seite ", "Different type of device (page ") + c.UsagePage.ToString("X4") + Sp.T(", L\u00e4nge ", ", length ") + c.OutLen + ")";
            h.Close();
        }
        var other = Akp.Open(ref why); if (other != null) outLen = 1025; return other;
    }

    [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadFile(SafeFileHandle h, byte[] b, int n, out int r, IntPtr o); [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h, IntPtr o);
    public static bool Read(SafeFileHandle h, byte[] b, out int n) { return ReadFile(h, b, b.Length, out n, IntPtr.Zero); }
    public static void Cancel(SafeFileHandle h) { CancelIoEx(h, IntPtr.Zero); }
    public static SafeFileHandle OpenPath(string p, out int inLen, out int outLen, out int page)
    {
        inLen = outLen = page = 0; var h = CreateFile(p, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h.IsInvalid) { h.Close(); return null; } IntPtr pre; Caps c = new Caps(); if (HidD_GetPreparsedData(h, out pre)) { HidP_GetCaps(pre, out c); HidD_FreePreparsedData(pre); } inLen = c.InLen; outLen = c.OutLen; page = c.UsagePage; return h;
    }
    public static void Write(SafeFileHandle h, byte[] report)
    {
        int w;
        if (!WriteFile(h, report, report.Length, out w, IntPtr.Zero)) throw new IOException(Sp.T("USB-Fehler ", "USB error ") + Marshal.GetLastWin32Error());
    }
}

static class D92
{
    // Der Befehl "SCREEN" wird bewusst nie gesendet: er haengt das Geraet auf.
    public static byte[] Command(string word, params byte[] args)
    {
        var r = new byte[1024];
        r[0] = (byte)'C'; r[1] = (byte)'R'; r[2] = (byte)'T';
        Encoding.ASCII.GetBytes(word).CopyTo(r, 5);
        args.CopyTo(r, 5 + word.Length);
        return r;
    }
    public static byte[] Frame(byte[] jpeg)
    {
        int total = 32 + jpeg.Length;
        var r = new byte[(total + 1023) / 1024 * 1024];
        Command("DRA", (byte)(total >> 24), (byte)(total >> 16), (byte)(total >> 8), (byte)total, 0xB1).CopyTo(r, 0);
        jpeg.CopyTo(r, 32);
        return r;
    }
    // Messwerte fuer die Diagnose: Dauer und Groesse je Bild, Bilder je Sekunde
    public static double Ms, Kb; public static volatile int Bilder, Pro;
    public static void Send(SafeFileHandle h, byte[] data)
    {
        if (Akp.Is(h)) { Akp.Send(h, data); return; } Akp.Copy(data);
        var rep = new byte[1025]; // Byte 0 = Report-ID 0
        var w = Stopwatch.StartNew(); for (int o = 0; o < data.Length; o += 1024) { Buffer.BlockCopy(data, o, rep, 1, 1024); Hid.Write(h, rep); } if (data.Length > 1024) { Ms = Ms * 0.9 + w.Elapsed.TotalMilliseconds * 0.1; Kb = Kb * 0.9 + data.Length / 10240.0; Bilder++; }
    }
}

// CPU-Temperatur: Windows gibt sie normalen Programmen nicht. Das freie Programm
// LibreHardwareMonitor liest sie aus und stellt sie auf diesem PC unter Port 8085 bereit.
static class Sensors
{
    public static volatile string Status = Sp.T("nicht eingerichtet", "not set up"); public static double Cpu = -1, Gpu = -1, Fan = -1;
    static readonly string[] Best = { "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "Core (Tctl)", "Core Average", "Core Max" };

    static double fan;
    static double Val(Dictionary<string, object> n)
    {
        double v = Net.N(Net.V(n, "RawValue"));
        if (!(v > 0))
        {
            string t = Net.S(Net.V(n, "Value")); var m = Regex.Match(t, "-?[0-9]+([.,][0-9]+)?"); if (!m.Success) return -1;
            v = Net.N(m.Value.Replace(',', '.')); if (t.IndexOf('F') >= 0) v = (v - 32) / 1.8;
        }
        return v > 0 && v < 150 ? v : -1;
    }
    static void Walk(Dictionary<string, object> n, string hw, bool temp, Dictionary<string, double> cpu, Dictionary<string, double> gpu)
    {
        string img = Net.S(Net.V(n, "ImageURL")).ToLowerInvariant(), txt = Net.S(Net.V(n, "Text")), id = Net.S(Net.V(n, "SensorId")).ToLowerInvariant(), type = Net.S(Net.V(n, "Type"));
        if (img.Contains("cpu")) hw = "cpu"; else if (img.Contains("nvidia") || img.Contains("ati") || img.Contains("gpu")) hw = "gpu"; else if (img.Contains("mainboard") || img.Contains("ram") || img.Contains("hdd") || img.Contains("nic") || img.Contains("chip")) hw = "";
        if (id.StartsWith("/intelcpu") || id.StartsWith("/amdcpu")) hw = "cpu"; else if (id.StartsWith("/gpu")) hw = "gpu"; else if (id != "") hw = "";
        if (img.Contains("temperature")) temp = true; else if (img.Contains("images_icon")) temp = false;
        if (type != "") temp = type == "Temperature";
        var kids = Net.V(n, "Children") as object[];
        if (kids != null && kids.Length > 0) { foreach (object k in kids) { var d = k as Dictionary<string, object>; if (d != null) Walk(d, hw, temp, cpu, gpu); } return; }
        if (id.StartsWith("/lpc") && id.Contains("/fan/")) { var fm = Regex.Match(Net.S(Net.V(n, "Value")), "[0-9]+"); double f = Net.N(Net.V(n, "RawValue")); if (!(f > 0) && fm.Success) f = Net.N(fm.Value); if (f > 0 && f < 20000 && (fan < 0 || txt == "CPU Fan" || txt == "CPU")) fan = f; return; }
        if (!temp || hw == "" || txt.Contains("Distance")) return;
        double v = Val(n); if (v > 0) (hw == "cpu" ? cpu : gpu)[txt] = v;
    }
    // Zuerst der eingebaute Messdienst, sonst ein von Hand gestartetes LibreHardwareMonitor
    public static string Url; // nur fuer Tests
    public static void Read() { if (Url != null) { Read(0); return; } try { Read(Messdienst.Port); } catch (WebException) { Read(8085); } }
    public static void Read(int port)
    {
        var c = new Dictionary<string, double>(); var g = new Dictionary<string, double>(); fan = -1; Walk(Net.Json(Net.Http("GET", Url ?? "http://127.0.0.1:" + port + "/data.json")), "", false, c, g); Fan = fan;
        double v = -1, x; foreach (string b in Best) if (c.TryGetValue(b, out x)) { v = x; break; }
        if (v < 0) foreach (double y in c.Values) v = Math.Max(v, y);
        Cpu = v; Gpu = g.TryGetValue("GPU Core", out x) ? x : -1;
        Status = v > 0 ? Sp.T("l\u00e4uft, CPU hat ", "running, CPU is at ") + Mass.Pc(v) : Sp.T("Messdienst l\u00e4uft, bekommt aber keine CPU-Temperatur. Wurde der Treiber PawnIO installiert?", "The sensor service is running but gets no CPU temperature. Is the PawnIO driver installed?");
    }
    public static void Loop()
    {
        while (true)
        {
            int wait = 2000;
            try { Read(); }
            catch (WebException) { Cpu = Gpu = Fan = -1; Status = Messdienst.Installed ? Sp.T("Messdienst antwortet gerade nicht", "Sensor service isn't responding right now") : Sp.T("nicht eingerichtet", "not set up"); wait = 10000; }
            catch (Exception e) { Cpu = Gpu = Fan = -1; Status = e.Message; wait = 10000; }
            Thread.Sleep(wait);
        }
    }
}

// 4. Bildschirm: Der freie "Virtual Display Driver" stellt Windows einen Monitor bereit, hier wird er an- und
// abgemeldet und abfotografiert. Andere Monitore werden nie veraendert.
static class Extra
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Dev { public int cb; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Text; public int Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Mode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public ushort Spec, Drv, Size, Extra; public uint Fields; public int X, Y; public uint Orient, Fixed; public short Color, Duplex, YRes, TT, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form; public ushort LogPix; public uint Bpp, W, H, Flags, Hz, a, b, c, d, e, f, g, h;
    }
    [StructLayout(LayoutKind.Sequential)] struct Cur { public int cb, Flags; public IntPtr H; public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct IconInfo { public int Icon, HX, HY; public IntPtr Mask, Color; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string n, int i, ref Dev d, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsEx(string n, int i, ref Mode m, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string n, ref Mode m, IntPtr h, int f, IntPtr p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string n, IntPtr m, IntPtr h, int f, IntPtr p);
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref Cur c);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h, out IconInfo i);
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr h, int w, int hh, int s, IntPtr b, int f);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);

    public static int Sizes() { return Marshal.SizeOf(typeof(Dev)) * 1000 + Marshal.SizeOf(typeof(Mode)); }
    public static void Physical() { try { SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { } }
    static Mode New() { var m = new Mode(); m.Size = (ushort)Marshal.SizeOf(typeof(Mode)); return m; }

    // Nur der Monitor vom Zusatztreiber; null, wenn der Treiber fehlt.
    static string Find(out bool on)
    {
        on = false; string hit = null;
        for (int i = 0; i < 64; i++)
        {
            var d = new Dev(); d.cb = Marshal.SizeOf(typeof(Dev)); if (!EnumDisplayDevices(null, i, ref d, 0)) break;
            string t = (d.Text + " " + d.Id).ToLowerInvariant(); if (!t.Contains("virtual display driver") && !t.Contains("mttvdd")) continue;
            bool a = (d.Flags & 1) != 0; if ((d.Flags & 4) != 0) continue; // nie den Hauptbildschirm
            if (a) { on = true; return d.Name; } if (hit == null) hit = d.Name;
        }
        return hit;
    }
    public static bool Installed { get { bool on; try { return Find(out on) != null; } catch { return false; } } }

    // Meldet den Monitor an und liefert null oder eine Fehlermeldung.
    public static string Attach(int x, int y)
    {
        bool on; string n = Find(out on); if (n == null) return Sp.T("Zusatztreiber fehlt", "Extra driver missing");
        var best = New(); int score = -1;
        for (int i = 0; ; i++)
        {
            var m = New(); if (!EnumDisplaySettingsEx(n, i, ref m, 0)) break; if (m.Bpp != 32) continue; if (m.W < m.H) { uint sw = m.W; m.W = m.H; m.H = sw; }
            int p = m.W == 1920 && m.H == 462 ? 100000 : m.W == 1920 && m.H == 480 ? 90000 : m.W == 1920 ? 50000 - (int)m.H : 1; if (m.Hz >= 50 && m.Hz <= 75) p += 1;
            if (p > score) { score = p; best = m; }
        }
        if (score < 0) return Sp.T("Der Zusatztreiber bietet keine Aufl\u00f6sung an", "The extra driver offers no resolution");
        var c = New(); bool cur = on && EnumDisplaySettingsEx(n, -1, ref c, 0);
        if (Lage.Hoch) { uint sw = best.W; best.W = best.H; best.H = sw; } best.Orient = Lage.Hoch ? 1u : 0u; if (!(cur && c.W == best.W && c.H == best.H))
        {
            best.Fields = 0x20 | 0x80 | 0x40000 | 0x80000 | 0x100000 | 0x400000; if (cur) { x = c.X; y = c.Y; } best.X = x; best.Y = y;
            int e = ChangeDisplaySettingsEx(n, ref best, IntPtr.Zero, 1 | 0x10000000, IntPtr.Zero); if (e == 0) e = ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
            if (e != 0) return Sp.T("Windows lehnt den Bildschirm ab (", "Windows rejects the screen (") + e + ")";
        }
        return null;
    }
    public static bool Bounds(out Rectangle r)
    {
        r = Rectangle.Empty; bool on; string n = Find(out on); var m = New(); if (n == null || !on || !EnumDisplaySettingsEx(n, -1, ref m, 0) || m.W == 0) return false;
        r = new Rectangle(m.X, m.Y, (int)m.W, (int)m.H); return true;
    }
    public static void Detach()
    {
        bool on; string n = Find(out on); if (n == null || !on) return;
        var m = New(); m.Fields = 0x20 | 0x80000 | 0x100000; // Groesse 0 = abmelden
        if (ChangeDisplaySettingsEx(n, ref m, IntPtr.Zero, 1 | 0x10000000, IntPtr.Zero) == 0) ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
    }
    public static Bitmap Grab(Rectangle r)
    {
        var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(b))
        {
            g.CopyFromScreen(r.X, r.Y, 0, 0, r.Size, CopyPixelOperation.SourceCopy);
            var c = new Cur(); c.cb = Marshal.SizeOf(typeof(Cur));
            if (GetCursorInfo(ref c) && c.Flags == 1 && r.Contains(c.X, c.Y))
            {
                IconInfo i; int hx = 0, hy = 0; if (GetIconInfo(c.H, out i)) { hx = i.HX; hy = i.HY; if (i.Mask != IntPtr.Zero) DeleteObject(i.Mask); if (i.Color != IntPtr.Zero) DeleteObject(i.Color); }
                IntPtr dc = g.GetHdc(); try { DrawIconEx(dc, c.X - r.X - hx, c.Y - r.Y - hy, c.H, 0, 0, 0, IntPtr.Zero, 3); } finally { g.ReleaseHdc(dc); }
            }
        }
        if (r.Width == Lage.W && r.Height == Lage.H) return b; using (b) return Painter.Fit(b, true);
    }
}

class Stats
{
    [StructLayout(LayoutKind.Sequential)] class Mem { public int len = 64; public uint load; public ulong total, avail, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] Mem m);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    public double Cpu, Ram, RamUsed, RamTotal, Rx, Tx;
    public volatile bool HasGpu; public double Gpu; public double GpuTemp = -1, VUsed, VTotal;
    public readonly Queue<double> HCpu = new Queue<double>(), HRam = new Queue<double>(), HGpu = new Queue<double>(), HNet = new Queue<double>();
    long li, lk, lu, lrx = -1, ltx; DateTime lt;
    Process smi;

    public static void Push(Queue<double> q, double v) { q.Enqueue(v); while (q.Count > 60) q.Dequeue(); }

    public void StartGpu()
    {
        string exe = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
        if (File.Exists(exe))
        {
            try
            {
                var si = new ProcessStartInfo(exe, "--query-gpu=utilization.gpu,temperature.gpu,memory.used,memory.total --format=csv,noheader,nounits -l 2");
                si.UseShellExecute = false; si.CreateNoWindow = true; si.RedirectStandardOutput = true;
                smi = new Process(); smi.StartInfo = si;
                smi.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    var p = e.Data.Split(','); double u, t, a, b;
                    if (p.Length < 4 || !Num(p[0], out u)) return;
                    Gpu = u; GpuTemp = Num(p[1], out t) ? t : -1;
                    if (Num(p[2], out a) && Num(p[3], out b)) { VUsed = a / 1024; VTotal = b / 1024; }
                    HasGpu = true;
                };
                smi.Start(); smi.BeginOutputReadLine();
                return;
            }
            catch { smi = null; }
        }
        var th = new Thread(CounterLoop); th.IsBackground = true; th.Start();
    }
    static bool Num(string s, out double v) { return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v); }

    // Ohne NVIDIA-Karte: Auslastung aus den Windows-Leistungsdaten (keine Temperatur).
    void CounterLoop()
    {
        var old = new Dictionary<string, CounterSample>();
        while (true)
        {
            try
            {
                var data = new PerformanceCounterCategory("GPU Engine").ReadCategory();
                var col = data["Utilization Percentage"];
                var now = new Dictionary<string, CounterSample>(); double sum = 0;
                foreach (InstanceData d in col.Values)
                {
                    if (!d.InstanceName.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase)) continue;
                    now[d.InstanceName] = d.Sample; CounterSample o;
                    if (old.TryGetValue(d.InstanceName, out o)) sum += CounterSample.Calculate(o, d.Sample);
                }
                old = now; Gpu = Math.Min(100, sum); HasGpu = true;
            }
            catch { return; }
            Thread.Sleep(2000);
        }
    }
    public void Stop() { try { if (smi != null) smi.Kill(); } catch { } }

    public void Sample()
    {
        long i, k, u;
        if (GetSystemTimes(out i, out k, out u))
        {
            long all = (k - lk) + (u - lu);
            if (lk != 0 && all > 0) Cpu = Math.Max(0, Math.Min(100, 100.0 * (all - (i - li)) / all));
            li = i; lk = k; lu = u;
        }
        var m = new Mem();
        if (GlobalMemoryStatusEx(m)) { RamTotal = m.total / 1073741824.0; RamUsed = (m.total - m.avail) / 1073741824.0; Ram = m.load; }
        try
        {
            long rx = 0, tx = 0;
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (n.GetIPProperties().GatewayAddresses.Count == 0) continue;
                var s = n.GetIPv4Statistics(); rx += s.BytesReceived; tx += s.BytesSent;
            }
            var t = DateTime.UtcNow; double sec = (t - lt).TotalSeconds;
            if (lrx >= 0 && sec > 0.2) { Rx = Math.Max(0, (rx - lrx) / sec); Tx = Math.Max(0, (tx - ltx) / sec); }
            lrx = rx; ltx = tx; lt = t;
        }
        catch { }
        Push(HCpu, Cpu); Push(HRam, Ram); if (HasGpu) Push(HGpu, Gpu); Push(HNet, Rx);
    }
}

static partial class Painter
{
    static readonly CultureInfo De = Sp.Kultur;
    static readonly Color Bg = Color.FromArgb(9, 13, 22), CardFull = Color.FromArgb(20, 27, 42), Text = Color.FromArgb(238, 242, 251), Dim = Color.FromArgb(150, 162, 186);
    static readonly Font FClock = F(150, true), FBig = F(330, true), FBigDate = F(84, false), FDate = F(42, false), FLabel = F(34, true), FVal = F(104, true), FNet = F(58, true), FInfo = F(32, false), FTemp = F(46, true);
    static Font F(float px, bool b) { return new Font("Segoe UI", px, b ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }

    public static void Round(Graphics g, Color c, RectangleF r, float d)
    {
        using (var p = new GraphicsPath()) using (var b = new SolidBrush(c))
        {
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); g.FillPath(b, p);
        }
    }
    static void T(Graphics g, string s, Font f, Color c, float x, float y)
    {
        using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic);
    }
    static float W(Graphics g, string s, Font f) { return g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width; }

    static void Graph(Graphics g, Queue<double> q, double max, Color c, RectangleF r)
    {
        var v = q.ToArray(); if (v.Length < 2 || max <= 0) return;
        var pts = new PointF[v.Length];
        for (int i = 0; i < v.Length; i++)
            pts[i] = new PointF(r.Right - (v.Length - 1 - i) * r.Width / 59f, r.Bottom - (float)(Math.Min(1, v[i] / max) * r.Height));
        var poly = new List<PointF>(pts); poly.Add(new PointF(pts[pts.Length - 1].X, r.Bottom)); poly.Add(new PointF(pts[0].X, r.Bottom));
        using (var b = new SolidBrush(Color.FromArgb(55, c))) g.FillPolygon(b, poly.ToArray());
        using (var p = new Pen(c, 4)) { p.LineJoin = LineJoin.Round; g.DrawLines(p, pts); }
    }
    static Color Card = CardFull;
    static void Panel(Graphics g, float x, string label, string val, string info, Color c, Queue<double> q, double temp)
    {
        const float w = 324;
        Round(g, Card, new RectangleF(x, 20, w, 422), 36);
        T(g, label, FLabel, c, x + 28, 38);
        T(g, val, FVal, Text, x + 26, 78);
        if (val != "--") T(g, "%", FDate, Dim, x + 34 + W(g, val, FVal), 142);
        if (temp > 0)
        {
            string d = Mass.Pc(temp); T(g, d, FTemp, temp >= 85 ? Color.FromArgb(255, 95, 86) : temp >= 75 ? Color.FromArgb(255, 183, 77) : Text, x + 28, 208);
            T(g, info, FInfo, Dim, x + 44 + W(g, d, FTemp), 218);
        }
        else T(g, info, FInfo, Dim, x + 28, 218);
        Graph(g, q, 100, c, new RectangleF(x + 28, 290, w - 56, 126));
    }
    static string Rate(double b)
    {
        if (b >= 1e6) return (b / 1e6).ToString(b >= 1e8 ? "0" : "0.0", De) + " MB/s";
        return (b / 1e3).ToString("0", De) + " KB/s";
    }

    public static Color Misch(Color a, Color b, double t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    public static Bitmap Clock(DateTime now)
    {
        if (Lage.Hoch) return ClockHoch(now);
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Bg);
            string t = now.UhrG(); T(g, t, FBig, Look.Hell(Text), 70, (462 - FBig.GetHeight(g)) / 2);
            float x = 70 + W(g, t, FBig) + 90; if (Uhrzeit.H12) { T(g, Uhrzeit.Halb(now), FBigDate, Dim, x, 26); }
            T(g, now.ToString("dddd", De), FBigDate, Look.Hell(Color.FromArgb(96, 180, 255)), x, 122);
            T(g, now.ToString(Sp.T("d. MMMM", "d MMMM"), De), FBigDate, Dim, x, 226);
            Pages.Line(g, x, 338, 84); PrintInfo.Line(g, x, 48, 52, 1890 - x);
        }
        return bmp;
    }
    public static Bitmap Note(string a, string b)
    {
        if (Lage.Hoch) return NoteHoch(a, b);
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bmp)) { g.Clear(Bg); T(g, a, FBigDate, Text, 70, 120); T(g, b, FDate, Dim, 74, 250); }
        return bmp;
    }
    public static Bitmap Plain(int[] p, int w, int h)
    {
        var m = new Bitmap(w, h, PixelFormat.Format32bppRgb); var d = m.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb); Marshal.Copy(p, 0, d.Scan0, p.Length); m.UnlockBits(d); return m;
    }
    public static int[] Pixels(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var p = new int[b.Width * b.Height];
        Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d); return p;
    }
    // Mischt zwei gleich grosse Bilder Punkt fuer Punkt, k = 0 (nur a) bis 256 (nur b).
    public static Bitmap Mix(int[] a, int[] b, int w, int h, int k)
    {
        var o = new int[a.Length]; int n = 256 - k;
        for (int i = 0; i < o.Length; i++)
        {
            int p = a[i], q = b[i]; if (((p ^ q) & 0xFFFFFF) == 0) { o[i] = p | -16777216; continue; }
            int rb = (((p & 0xFF00FF) * n + (q & 0xFF00FF) * k) >> 8) & 0xFF00FF, g = (((p & 0xFF00) >> 8) * n + ((q & 0xFF00) >> 8) * k) & 0xFF00;
            o[i] = -16777216 | rb | g;
        }
        var m = new Bitmap(w, h, PixelFormat.Format32bppRgb); var d = m.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        Marshal.Copy(o, 0, d.Scan0, o.Length); m.UnlockBits(d); return m;
    }
    // Bringt ein Bild auf Displaygroesse: fuellend (Rand wird abgeschnitten) oder ganz mit Rand.
    public static Bitmap Fit(Image im, bool whole) { return Fit(im, whole, Lage.W, Lage.H); }
    public static Bitmap Fit(Image im, bool whole, int bw, int bh)
    {
        var bmp = new Bitmap(bw, bh, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            double a = (double)bw / im.Width, b = (double)bh / im.Height, k = whole ? Math.Min(a, b) : Math.Max(a, b);
            float w = (float)(im.Width * k), h = (float)(im.Height * k);
            g.DrawImage(im, new RectangleF((bw - w) / 2, (bh - h) / 2, w, h));
        }
        return bmp;
    }

    public static Bitmap Draw(Stats s, DateTime now, Bitmap back)
    {
        Card = back == null ? CardFull : Color.FromArgb(185, 12, 17, 28); if (Lage.Hoch) return DrawHoch(s, now, back);
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Bg);
            if (back != null) { g.DrawImage(back, new Rectangle(0, 0, 1920, 462)); Round(g, Card, new RectangleF(20, 20, 480, 422), 36); }
            string t = now.UhrG();
            T(g, t, FClock, Text, 40, 70);
            PrintInfo.Line(g, 46, 28, 33, 450);
            T(g, now.ToString("dddd", De), FDate, Color.FromArgb(96, 180, 255), 46, 262);
            T(g, now.ToString(Sp.T("d. MMMM yyyy", "d MMMM yyyy"), De), FDate, Dim, 46, 316);
            Pages.Line(g, 44, 380, 50);
            Panel(g, 520, "CPU", s.Cpu.ToString("0"), Sensors.Cpu > 0 ? "" : Sp.T("Auslastung", "Usage"), Color.FromArgb(77, 208, 225), s.HCpu, Sensors.Cpu);
            double gt = s.GpuTemp > 0 ? s.GpuTemp : Sensors.Gpu; string gi = !s.HasGpu ? Sp.T("keine Daten", "no data") : s.VTotal > 0 ? s.VUsed.ToString("0.0", De) + " GB" : gt > 0 ? "" : Sp.T("Auslastung", "Usage");
            Panel(g, 864, Sp.T("GRAFIK", "GRAPHICS"), s.HasGpu ? s.Gpu.ToString("0") : "--", gi, Color.FromArgb(129, 220, 132), s.HGpu, gt);
            Panel(g, 1208, "RAM", s.Ram.ToString("0"), s.RamUsed.ToString("0.0", De) + " / " + s.RamTotal.ToString("0", De) + " GB", Color.FromArgb(186, 147, 255), s.HRam, -1);
            Color nc = Color.FromArgb(255, 183, 77);
            Round(g, Card, new RectangleF(1552, 20, 348, 422), 36);
            T(g, "INTERNET", FLabel, nc, 1580, 38);
            T(g, "Download", FInfo, Dim, 1580, 88); T(g, Rate(s.Rx), FNet, Text, 1580, 118);
            T(g, "Upload", FInfo, Dim, 1580, 192); T(g, Rate(s.Tx), FNet, Text, 1580, 222);
            double max = 100000; foreach (double v in s.HNet) max = Math.Max(max, v);
            Graph(g, s.HNet, max, nc, new RectangleF(1580, 318, 292, 98));
        }
        return bmp;
    }

    // Das Display erwartet das Bild hochkant: 90 Grad im Uhrzeigersinn, kopfueber 270 Grad.
    public static Bitmap Rotate(Bitmap b, bool other)
    {
        int w = b.Width, h = b.Height;
        var src = new int[w * h];
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        Marshal.Copy(d.Scan0, src, 0, src.Length); b.UnlockBits(d);
        return Rotate(src, w, h, other);
    }
    public static Bitmap Rotate(int[] src, int w, int h, bool other)
    {
        // Hochkant-Bilder passen schon, sie werden hoechstens auf den Kopf gestellt
        if (w < h) { if (other) { src = (int[])src.Clone(); Array.Reverse(src); } return Plain(src, w, h); }
        var dst = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                dst[other ? (w - 1 - x) * h + y : x * h + h - 1 - y] = src[y * w + x];
        var r = new Bitmap(h, w, PixelFormat.Format32bppRgb);
        var d = r.LockBits(new Rectangle(0, 0, h, w), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        Marshal.Copy(dst, 0, d.Scan0, dst.Length); r.UnlockBits(d);
        return r;
    }

    // Das Display nimmt hoechstens 512 KB; bei sehr feinen Bildern sinkt die Qualitaet.
    public static byte[] Jpeg(Bitmap b, long q)
    {
        while (true) { var j = Encode(b, q); if (j.Length < 500000 || q <= 40) return j; q -= 10; }
    }
    static byte[] Encode(Bitmap b, long q)
    {
        foreach (var c in ImageCodecInfo.GetImageEncoders())
            if (c.MimeType == "image/jpeg")
                using (var ms = new MemoryStream()) using (var p = new EncoderParameters(1))
                {
                    p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q);
                    b.Save(ms, c, p); return ms.ToArray();
                }
        throw new Exception(Sp.T("JPEG fehlt", "JPEG missing"));
    }
}

static class Net
{
    public static Dictionary<string, object> Json(string s) { return new JavaScriptSerializer().DeserializeObject(s) as Dictionary<string, object>; }
    public static string Http(string method, string url)
    {
        var r = (HttpWebRequest)WebRequest.Create(url); r.Method = method; r.Timeout = 10000; r.UserAgent = "Langblick"; r.Proxy = url.StartsWith("https") ? r.Proxy : null; if (url.StartsWith("https://api.brightsky.dev/")) r.AutomaticDecompression = System.Net.DecompressionMethods.GZip; /* nur das Radar verlangt gepackte Daten, der Wetterdienst laeuft ohne */
        if (method == "POST") { r.ContentType = "application/json"; r.ContentLength = 0; }
        using (var a = r.GetResponse()) using (var t = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return t.ReadToEnd();
    }
    public static object V(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) ? o : null; }
    public static Dictionary<string, object> D(Dictionary<string, object> d, string k) { return V(d, k) as Dictionary<string, object>; }
    public static double N(object o) { double v; return o != null && double.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0; }
    public static string S(object o) { return o == null ? "" : Convert.ToString(o, CultureInfo.InvariantCulture); }
}

// Wetter von open-meteo.com (kostenlos fuer private Nutzung, ohne Anmeldung).
class Weather
{
    public class Day { public DateTime Date; public int Code; public double Min, Max, Rain; }
    public class Data { public double Temp, Feels, Wind; public int Code; public List<Day> Days = new List<Day>(); }
    public static volatile Data Now; public static volatile string City = "", Lat = "", Lon = "", Error = ""; public static volatile bool Refresh = true;

    public static Data Parse(string json)
    {
        var r = Net.Json(json); var c = Net.D(r, "current"); var d = Net.D(r, "daily");
        var x = new Data(); x.Temp = Net.N(Net.V(c, "temperature_2m")); x.Feels = Net.N(Net.V(c, "apparent_temperature")); x.Wind = Net.N(Net.V(c, "wind_speed_10m")); x.Code = (int)Net.N(Net.V(c, "weather_code"));
        var t = (object[])Net.V(d, "time"); var k = (object[])Net.V(d, "weather_code"); var a = (object[])Net.V(d, "temperature_2m_min"); var b = (object[])Net.V(d, "temperature_2m_max"); var p = (object[])Net.V(d, "precipitation_probability_max");
        for (int i = 0; i < t.Length; i++)
        {
            var y = new Day(); y.Date = DateTime.ParseExact((string)t[i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            y.Code = (int)Net.N(k[i]); y.Min = Net.N(a[i]); y.Max = Net.N(b[i]); y.Rain = Net.N(p[i]); x.Days.Add(y);
        }
        return x;
    }
    public static void Loop()
    {
        long next = 0; var w = Stopwatch.StartNew();
        while (true)
        {
            if (Lat != "" && (Refresh || w.ElapsedMilliseconds >= next))
            {
                Refresh = false;
                try
                {
                    Now = Parse(Net.Http("GET", "https://api.open-meteo.com/v1/forecast?latitude=" + Lat + "&longitude=" + Lon + "&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&forecast_days=5"));
                    Error = ""; next = w.ElapsedMilliseconds + 15 * 60000;
                }
                catch (Exception e) { Error = e.Message; Log.Add("Wetter", e); next = w.ElapsedMilliseconds + 60000; }
            }
            Thread.Sleep(500);
        }
    }
    public static string Word(int c)
    {
        if (c == 0) return Sp.T("Klar", "Clear"); if (c == 1) return Sp.T("Meist klar", "Mostly clear"); if (c == 2) return Sp.T("Leicht bew\u00f6lkt", "Partly cloudy"); if (c == 3) return Sp.T("Bedeckt", "Overcast");
        if (c <= 48) return Sp.T("Nebel", "Fog"); if (c <= 55) return Sp.T("Nieselregen", "Drizzle"); if (c <= 57 || c == 66 || c == 67) return Sp.T("Eisregen", "Freezing rain"); if (c <= 65) return Sp.T("Regen", "Rain");
        if (c <= 77) return Sp.T("Schnee", "Snow"); if (c <= 82) return Sp.T("Schauer", "Showers"); if (c <= 86) return Sp.T("Schneeschauer", "Snow showers"); return Sp.T("Gewitter", "Thunderstorm");
    }
}

// Liest nur den Status eines Anycubic Kobra 3 im LAN-Modus, steuert nichts.
// Ablauf nach github.com/rvanderp3/kobra-connect (Apache-2.0).
static partial class Printer
{
    public static volatile string Host = "", Status = Sp.T("Noch nicht verbunden", "Not connected yet"), State = "", Job = "";
    public static double Progress, Layer, Layers, Remain, Nozzle, NozzleT, Bed, BedT; public static volatile bool Online, Restart; public static volatile int Unit; // Unit: 1 Sekunden, 60 Minuten, 0 unbekannt
    public static volatile bool Cloud; public static double Elapsed, Grams;
    // Restzeit in Sekunden; die Cloud liefert immer Minuten.
    public static double Secs { get { return Cloud ? Remain * 60 : Make > 0 ? Remain : Remain * Unit; } }
    public static Action<int> UnitFound; static double t0 = -1; static Stopwatch tw; static volatile SslStream live;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static bool Printing { get { return Online && (State == "printing" || State == "paused" || State == "preheating" || State == "checking" || State == "warmingup"); } }

    static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
    static string Md5(string s) { using (var m = MD5.Create()) return Hex(m.ComputeHash(Encoding.UTF8.GetBytes(s))); }

    // --- Zertifikat des Druckers (PEM) in ein Windows-Zertifikat umwandeln
    static byte[] Pem(string s, string kind)
    {
        var m = Regex.Match(s, "-----BEGIN " + kind + "-----(.*?)-----END", RegexOptions.Singleline);
        return m.Success ? Convert.FromBase64String(Regex.Replace(m.Groups[1].Value, "\\s", "")) : null;
    }
    static byte[] Tlv(byte[] d, ref int p, int tag)
    {
        if (d[p++] != tag) throw new Exception(Sp.T("Schl\u00fcsselformat unbekannt", "Unknown key format"));
        int n = d[p++]; if (n > 127) { int k = n & 127; n = 0; while (k-- > 0) n = n << 8 | d[p++]; }
        var r = new byte[n]; Buffer.BlockCopy(d, p, r, 0, n); p += n; return r;
    }
    static byte[] Size(byte[] v, int n)
    {
        int s = 0; while (s < v.Length - 1 && v[s] == 0) s++;
        var r = new byte[n]; Buffer.BlockCopy(v, s, r, n - (v.Length - s), v.Length - s); return r;
    }
    static X509Certificate2 Cert(string crt, string key)
    {
        var raw = Pem(crt, "CERTIFICATE"); if (raw == null) return null;
        var c = new X509Certificate2(raw);
        var k = Pem(key, "RSA PRIVATE KEY"); int p = 0;
        if (k == null)
        {
            k = Pem(key, "PRIVATE KEY"); if (k == null) return null;
            k = Tlv(k, ref p, 0x30); p = 0; Tlv(k, ref p, 2); Tlv(k, ref p, 0x30); k = Tlv(k, ref p, 4); p = 0;
        }
        k = Tlv(k, ref p, 0x30); p = 0; Tlv(k, ref p, 2);
        var v = new byte[8][]; for (int i = 0; i < 8; i++) v[i] = Tlv(k, ref p, 2);
        int n = v[0].Length; if (v[0][0] == 0) n--;
        var r = new RSAParameters(); int h = (n + 1) / 2;
        r.Modulus = Size(v[0], n); r.Exponent = Size(v[1], v[1].Length); r.D = Size(v[2], n); r.P = Size(v[3], h); r.Q = Size(v[4], h); r.DP = Size(v[5], h); r.DQ = Size(v[6], h); r.InverseQ = Size(v[7], h);
        var csp = new CspParameters(24, null, "LangblickDrucker"); // fester Behaelter, wird jedes Mal ueberschrieben
        var rsa = new RSACryptoServiceProvider(csp); rsa.ImportParameters(r); c.PrivateKey = rsa; return c;
    }

    // --- MQTT 3.1.1, nur das Noetigste
    static void Str(MemoryStream m, string s) { var b = Encoding.UTF8.GetBytes(s); m.WriteByte((byte)(b.Length >> 8)); m.WriteByte((byte)b.Length); m.Write(b, 0, b.Length); }
    static void Packet(SslStream s, byte head, byte[] body)
    {
        var m = new MemoryStream(); m.WriteByte(head); int n = body.Length;
        do { int b = n & 127; n >>= 7; m.WriteByte((byte)(n > 0 ? b | 128 : b)); } while (n > 0);
        m.Write(body, 0, body.Length); var a = m.ToArray(); lock (s) { s.Write(a, 0, a.Length); s.Flush(); }
    }
    static byte[] Read(Stream s, int n) { var b = new byte[n]; int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) throw new IOException(Sp.T("Verbindung getrennt", "Connection lost")); o += k; } return b; }
    static byte[] Next(Stream s, out int type)
    {
        type = Read(s, 1)[0]; int n = 0, sh = 0, b;
        do { b = Read(s, 1)[0]; n |= (b & 127) << sh; sh += 7; } while (b > 127 && sh < 28);
        if (n > 4000000) throw new IOException(Sp.T("Paket zu gro\u00df", "Packet too large")); return Read(s, n);
    }

    static void Run(string host)
    {
        var info = Net.Json(Net.Http("GET", "http://" + host + ":18910/info"));
        if (Net.S(Net.V(info, "ctrlType")) == "cloud") throw new Exception(Sp.T("Drucker ist im Cloud-Modus. Bitte am Drucker den LAN-Modus einschalten.", "The printer is in cloud mode. Please turn on LAN mode on the printer."));
        string tok = Net.S(Net.V(info, "token")), url = Net.S(Net.V(info, "ctrlInfoUrl")), model = Net.S(Net.V(info, "modelId"));
        if (tok.Length < 32 || url == "" || model == "") throw new Exception(Sp.T("Der Drucker antwortet anders als erwartet.", "The printer's reply was not as expected."));
        string ts = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString(Inv), nonce = Guid.NewGuid().ToString("N").Substring(0, 6);
        url += "?ts=" + ts + "&nonce=" + nonce + "&sign=" + Md5(Md5(tok.Substring(0, 16)) + ts + nonce) + "&did=" + Guid.NewGuid().ToString("N").ToUpperInvariant();
        var ctrl = Net.Json(Net.Http("POST", url)); if (Net.N(Net.V(ctrl, "code")) != 200) throw new Exception(Sp.T("Der Drucker lehnt die Verbindung ab: ", "The printer refuses the connection: ") + Net.S(Net.V(ctrl, "message")));
        var cd = Net.D(ctrl, "data"); string plain;
        using (var aes = Aes.Create())
        {
            var iv = new byte[16]; var lt = Encoding.UTF8.GetBytes(Net.S(Net.V(cd, "token"))); Buffer.BlockCopy(lt, 0, iv, 0, Math.Min(16, lt.Length));
            aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7; aes.Key = Encoding.UTF8.GetBytes(tok.Substring(16, 16)); aes.IV = iv;
            var enc = Convert.FromBase64String(Net.S(Net.V(cd, "info"))); using (var x = aes.CreateDecryptor()) plain = Encoding.UTF8.GetString(x.TransformFinalBlock(enc, 0, enc.Length));
        }
        var q = Net.Json(plain); var m = Regex.Match(Net.S(Net.V(q, "broker")), "^mqtts?://([^:]+):(\\d+)"); if (!m.Success) throw new Exception(Sp.T("Keine Adresse vom Drucker erhalten.", "The printer sent no address."));
        string dev = Net.S(Net.V(q, "deviceId")), pre = "anycubic/anycubicCloud/v1/";
        var certs = new X509CertificateCollection(); var cert = Cert(Net.S(Net.V(q, "devicecrt")), Net.S(Net.V(q, "devicepk"))); if (cert != null) certs.Add(cert);
        using (var tcp = new TcpClient())
        {
            tcp.Connect(m.Groups[1].Value, int.Parse(m.Groups[2].Value, Inv)); tcp.ReceiveTimeout = 45000; tcp.SendTimeout = 10000;
            // Der Drucker hat ein selbst ausgestelltes Zertifikat, das kann Windows nicht pruefen.
            using (var s = new SslStream(tcp.GetStream(), false, delegate { return true; }, delegate { return cert; }))
            {
                s.AuthenticateAsClient(m.Groups[1].Value, certs, SslProtocols.Tls12, false);
                var b = new MemoryStream(); Str(b, "MQTT"); b.WriteByte(4); b.WriteByte(0xC2); b.WriteByte(0); b.WriteByte(60);
                Str(b, "langblick-" + nonce); Str(b, Net.S(Net.V(q, "username"))); Str(b, Net.S(Net.V(q, "password"))); Packet(s, 0x10, b.ToArray());
                int type; var a = Next(s, out type); if (type >> 4 != 2 || a.Length < 2 || a[1] != 0) throw new Exception(Sp.T("Der Drucker lehnt die Anmeldung ab.", "The printer refuses the login."));
                b = new MemoryStream(); b.WriteByte(0); b.WriteByte(1); Str(b, pre + "printer/public/" + model + "/" + dev + "/#"); b.WriteByte(0); Packet(s, 0x82, b.ToArray());
                live = s;
                TimerCallback ask = delegate
                {
                    try
                    {
                        var o = new MemoryStream(); Str(o, pre + "web/printer/" + model + "/" + dev + "/info");
                        var j = Encoding.UTF8.GetBytes("{\"type\":\"info\",\"action\":\"query\",\"timestamp\":" + ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString(Inv) + ",\"msgid\":\"" + Guid.NewGuid().ToString("N") + "\",\"data\":null}");
                        o.Write(j, 0, j.Length); Packet(s, 0x30, o.ToArray()); Packet(s, 0xC0, new byte[0]);
                    }
                    catch { }
                };
                using (new System.Threading.Timer(ask, null, 300, 5000))
                    while (!Restart)
                    {
                        a = Next(s, out type); if (type >> 4 != 3) continue;
                        int tl = a[0] << 8 | a[1], off = 2 + tl + ((type & 6) != 0 ? 2 : 0); string topic = Encoding.UTF8.GetString(a, 2, tl);
                        if ((type & 6) == 2) Packet(s, 0x40, new[] { a[2 + tl], a[3 + tl] });
                        if (topic.EndsWith("/info/report")) try { Take(Net.D(Net.Json(Encoding.UTF8.GetString(a, off, a.Length - off)), "data")); } catch (ArgumentException) { }
                    }
            }
        }
    }
    static void Take(Dictionary<string, object> d)
    {
        if (d == null) return;
        var t = Net.D(d, "temp"); Nozzle = Net.N(Net.V(t, "curr_nozzle_temp")); NozzleT = Net.N(Net.V(t, "target_nozzle_temp")); Bed = Net.N(Net.V(t, "curr_hotbed_temp")); BedT = Net.N(Net.V(t, "target_hotbed_temp"));
        var p = Net.D(d, "project"); string st = Net.S(Net.V(d, "state"));
        if (p != null)
        {
            string ps = Net.S(Net.V(p, "state")); if (ps != "") st = ps; if (Net.N(Net.V(p, "pause")) == 1) st = "paused";
            string f = Net.S(Net.V(p, "filename")); f = f.Substring(f.LastIndexOf('/') + 1); Job = Regex.Replace(f, "(\\.gcode)?(\\.3mf)?$", "", RegexOptions.IgnoreCase);
            Progress = Math.Max(0, Math.Min(100, Net.N(Net.V(p, "progress")))); Layer = Net.N(Net.V(p, "curr_layer")); Layers = Net.N(Net.V(p, "total_layers")); Remain = Net.N(Net.V(p, "remain_time"));
            double pt = Net.N(Net.V(p, "print_time")); Elapsed = pt * Math.Max(1, Unit); Grams = 0;
            // Sekunden oder Minuten? Einmal messen, wie schnell die Druckzeit hochzaehlt.
            if (Unit == 0 && st == "printing")
            {
                if (t0 < 0 || pt < t0) { t0 = pt; tw = Stopwatch.StartNew(); }
                else if (pt - t0 >= 15) { Unit = 1; if (UnitFound != null) UnitFound(1); }
                else if (tw.Elapsed.TotalSeconds > 130 && pt - t0 >= 1) { Unit = 60; if (UnitFound != null) UnitFound(60); }
            }
            else t0 = -1;
        }
        State = st; Cloud = false; Online = true; Status = Sp.T("Drucker verbunden", "Printer connected");
    }
    public static void Loop()
    {
        while (true)
        {
            string h = Host; Restart = false;
            if (h != "")
            {
                try { if (Make == 0) Run(h); else RunOther(); }
                catch (WebException) { Status = Trouble(); }
                catch (SocketException) { Status = Trouble(); }
                catch (Exception e) { Status = e.Message; }
                live = null; Online = false;
            }
            string tk = CloudApi.Token; int wait = 150;
            if (h == "" && tk != "")
            {
                try { CloudApi.Poll(tk); wait = Printing ? 300 : 600; }
                catch (Exception e) { Status = CloudApi.Explain(e); Online = false; wait = 600; }
            }
            for (int i = 0; i < wait && !Restart && (h != "" || Host == ""); i++) Thread.Sleep(100);
        }
    }
    public static void Reconnect(string host) { Host = host; Status = Sp.T("Verbinde \u2026", "Connecting \u2026"); Restart = true; var s = live; if (s != null) try { s.Close(); } catch { } }

    public static void UseCloud(string token) { CloudApi.Token = token; Online = false; Reconnect(""); }

    // Sucht im eigenen Heimnetz nach einem Geraet, das wie der Drucker antwortet.
    public static string Find()
    {
        foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (n.OperationalStatus != OperationalStatus.Up || n.GetIPProperties().GatewayAddresses.Count == 0) continue;
            foreach (var u in n.GetIPProperties().UnicastAddresses)
            {
                if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                string pre = u.Address.ToString(); pre = pre.Substring(0, pre.LastIndexOf('.') + 1);
                var open = new List<KeyValuePair<string, TcpClient>>(); string hit = null;
                for (int i = 1; i < 255; i++) { var c = new TcpClient(); try { c.BeginConnect(IPAddress.Parse(pre + i), 18910, delegate(IAsyncResult r) { try { c.EndConnect(r); } catch { } }, null); open.Add(new KeyValuePair<string, TcpClient>(pre + i, c)); } catch { c.Close(); } }
                Thread.Sleep(2500);
                foreach (var o in open)
                {
                    bool ok = false; try { ok = o.Value.Connected; } catch { }
                    if (ok && hit == null) try { if (Net.V(Net.Json(Net.Http("GET", "http://" + o.Key + ":18910/info")), "modelId") != null) hit = o.Key; } catch { }
                    try { o.Value.Close(); } catch { }
                }
                if (hit != null) return hit;
            }
        }
        return null;
    }
}

// Liest den Status ueber die Anycubic-Cloud, mit der eigenen Anmeldung des Nutzers. Nur lesen, nichts steuern.
// Kein offizieller Zugang: Anycubic kann ihn jederzeit aendern. Ablauf nach WaresWichall/hass-anycubic_cloud.
static class CloudApi
{
    public static volatile string Token = ""; public static string Base = "https://cloud-universe.anycubic.com/p/p/workbench/api";
    const string App = "f9b3528877c94d5c9c5af32245db46ef", Ver = "1.0.0", Web = "0cf75926606049a3937f56b0373b99fb";
    class LoginException : Exception { public LoginException(string m) : base(m) { } }

    static object Get(string path, string token)
    {
        string ts = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString(CultureInfo.InvariantCulture), nonce = Guid.NewGuid().ToString(), sig;
        using (var m = MD5.Create()) sig = BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(App + ts + Ver + Web + nonce + App))).Replace("-", "").ToLowerInvariant();
        var q = (HttpWebRequest)WebRequest.Create(Base + path); q.Timeout = 20000; q.ContentType = "application/json"; q.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Langblick";
        q.Headers["Xx-Device-Type"] = "web"; q.Headers["Xx-Is-Cn"] = "1"; q.Headers["Xx-Nonce"] = nonce; q.Headers["Xx-Signature"] = sig; q.Headers["Xx-Timestamp"] = ts; q.Headers["Xx-Version"] = Ver; q.Headers["XX-Token"] = token; q.Headers["XX-LANGUAGE"] = "US";
        string body; using (var a = q.GetResponse()) using (var t = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) body = t.ReadToEnd();
        var d = Net.Json(body); object o = Net.V(d, "data");
        if (o == null || o is string) throw new LoginException(Net.S(Net.V(d, "msg")));
        return o;
    }
    public static string Explain(Exception e)
    {
        var w = e as WebException; var h = w == null ? null : w.Response as HttpWebResponse;
        if (e is LoginException || h != null && ((int)h.StatusCode == 401 || (int)h.StatusCode == 403)) return Sp.T("Anmeldung abgelaufen oder ung\u00fcltig. Bitte neu verbinden.", "Login expired or invalid. Please connect again.") + (e is LoginException && e.Message != "" ? " (" + e.Message + ")" : "");
        if (w != null) return Sp.T("Anycubic-Cloud nicht erreichbar", "Anycubic cloud can't be reached"); return Sp.T("Unerwartete Antwort der Cloud: ", "Unexpected reply from the cloud: ") + e.Message;
    }
    static Dictionary<string, object> Sub(object o) { var d = o as Dictionary<string, object>; if (d != null) return d; var t = o as string; try { return string.IsNullOrEmpty(t) ? null : Net.Json(t); } catch (ArgumentException) { return null; } }

    public static void Poll(string token)
    {
        Dictionary<string, object> pr = null;
        foreach (object o in (object[])Get("/work/printer/getPrinters", token))
        {
            var d = o as Dictionary<string, object>; if (d == null) continue;
            if (pr == null || Rank(d) > Rank(pr)) pr = d;
        }
        if (pr == null) throw new Exception(Sp.T("In diesem Konto ist kein Drucker.", "There is no printer in this account."));
        string id = Net.S(Net.V(pr, "id")); bool on = Net.N(Net.V(pr, "device_status")) == 1;
        double n = -1, nt = 0, b = -1, bt = 0; var pa = Sub(Net.V(pr, "parameter"));
        if (on && pa == null) try { pa = Sub(Net.V(Get("/v2/printer/info?id=" + id, token) as Dictionary<string, object>, "parameter")); } catch (WebException) { } catch (LoginException) { }
        // Ist der Drucker aus, liefert die Cloud noch die letzten Temperaturen von vorher
        if (on && pa != null && Net.V(pa, "curr_nozzle_temp") != null) { n = Net.N(Net.V(pa, "curr_nozzle_temp")); b = Net.N(Net.V(pa, "curr_hotbed_temp")); }

        Dictionary<string, object> job = null; string st = on ? "free" : "offline";
        if (on) foreach (object o in (object[])Get("/work/project/getProjects?page=1&limit=20", token))
        {
            var d = o as Dictionary<string, object>; if (d != null && Net.S(Net.V(d, "printer_id")) == id) { job = d; break; }
        }
        if (job != null)
        {
            int ps = (int)Net.N(Net.V(job, "print_status")); var set = Sub(Net.V(job, "settings"));
            double end = Net.N(Net.V(job, "end_time")), now = (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
            if (ps == 1) st = Net.N(Net.V(job, "pause")) == 1 ? "paused" : "printing"; else if (ps == 4 || ps == 5) st = "checking"; else if (ps == 6) st = "preheating"; else if (ps == 2 && now - end < 6 * 3600) st = "finished";
            Printer.Job = Regex.Replace(Net.S(Net.V(job, "gcode_name")), "(\\.gcode)?(\\.3mf)?$", "", RegexOptions.IgnoreCase);
            Printer.Progress = Math.Max(0, Math.Min(100, Net.N(Net.V(job, "progress")))); Printer.Remain = Math.Max(0, Net.N(Net.V(job, "remain_time")));
            Printer.Elapsed = Math.Max(0, Net.N(Net.V(job, "print_time"))) * 60; double gr = 0; var inf = Net.V(Sub(Net.V(job, "slice_param")), "paint_infos") as object[]; if (inf != null) foreach (object q in inf) gr += Net.N(Net.V(q as Dictionary<string, object>, "filament_used")); Printer.Grams = gr;
            Printer.Layer = Net.N(Net.V(set, "curr_layer")); Printer.Layers = Net.N(Net.V(set, "total_layers"));
            var tt = Sub(Net.V(set, "temp")); 
            if (ps == 1 || ps == 5 || ps == 6)
            {
                if (tt == null) try { tt = Sub(Net.V(Get("/v2/project/info?id=" + Net.S(Net.V(job, "id")), token) as Dictionary<string, object>, "temp")); } catch (WebException) { } catch (LoginException) { }
                nt = Net.N(Net.V(tt, "target_nozzle_temp")); bt = Net.N(Net.V(tt, "target_hotbed_temp"));
            }
        }
        if (token != Token || Printer.Host != "") return; // inzwischen umgestellt
        Druckbild.Hol(job != null && (st == "printing" || st == "paused" || st == "preheating" || st == "checking" || st == "finished") ? Net.S(Net.V(job, "img")) : "");
        Printer.Nozzle = n; Printer.NozzleT = nt; Printer.Bed = b; Printer.BedT = bt; Printer.State = st; Printer.Cloud = true; Printer.Online = true;
        Printer.Status = Sp.T("\u00dcber die Cloud verbunden: ", "Connected through the cloud: ") + Net.S(Net.V(pr, "name"));
    }
    static int Rank(Dictionary<string, object> d) { return (Net.N(Net.V(d, "is_printing")) == 2 ? 4 : 0) + (Net.N(Net.V(d, "device_status")) == 1 ? 2 : 0) + ((Net.S(Net.V(d, "model")) + Net.S(Net.V(d, "name"))).IndexOf("Kobra", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0); }
}

// Kurzer Druckstatus fuer alle Ansichten; leer, wenn nichts gedruckt wird.
static class PrintInfo
{
    static readonly Font Big = new Font("Segoe UI", 38, FontStyle.Bold, GraphicsUnit.Pixel);
    public static bool On { get { return Printer.Printing; } }
    public static string Pct { get { return Printer.Progress.ToString("0") + " %"; } }
    public static string Time(bool brief)
    {
        if (Printer.State == "paused") return brief ? Sp.T("Pause", "Paused") : Sp.T("pausiert", "paused"); if (Printer.State == "preheating" || Printer.State == "warmingup") return Sp.T("heizt auf", "heating up"); if (Printer.State == "checking") return brief ? Sp.T("pr\u00fcft", "checking") : Sp.T("pr\u00fcft gerade", "checking");
        double sec = Printer.Secs; if (sec <= 0) return ""; var t = TimeSpan.FromSeconds(Math.Max(60, sec)); int h = (int)t.TotalHours;
        return brief ? (h > 0 ? h + " h " : "") + t.Minutes + " min" : Sp.T("noch ", "Left: ") + (h > 0 ? h + Sp.T(" Std ", " h ") : "") + t.Minutes + Sp.T(" Min", " min");
    }
    public static string Text { get { if (!On) return ""; string t = Time(false); return Sp.T("Druck ", "Print ") + Pct + (t == "" ? "" : "  \u00b7  " + t); } }
    public static void Line(Graphics g, float x, float y, float px, float max)
    {
        if (!On) return; using (var p = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel)) { float l = g.MeasureString(Text, p, 9999, StringFormat.GenericTypographic).Width; if (l > max) { y += px * (1 - max / l) / 2; px *= max / l; } }
        using (var f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(129, 220, 132))) g.DrawString(Text, f, b, x, y, StringFormat.GenericTypographic);
    }
    // Schild unten links fuer Bilder und Videos
    public static Bitmap Badge(Bitmap b)
    {
        Marks.Draw(b); string t = Text; if (t == "") return b; if (Lage.Hoch) { using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; Painter.Round(g, Color.FromArgb(190, 0, 0, 0), new RectangleF(16, 16, 430, 60), 40); Line(g, 36, 24, 34, 390); } return b; }
        using (var g = Graphics.FromImage(b)) using (var w = new SolidBrush(Color.FromArgb(129, 220, 132)))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; float l = g.MeasureString(t, Big, 9999, StringFormat.GenericTypographic).Width;
            Painter.Round(g, Color.FromArgb(190, 0, 0, 0), new RectangleF(24, 372, l + 56, 66), 40); g.DrawString(t, Big, w, 52, 379, StringFormat.GenericTypographic);
        }
        return b;
    }
}

static partial class Pages
{
    static readonly CultureInfo De = Sp.Kultur;
    static readonly Color Bg = Color.FromArgb(9, 13, 22), Card = Color.FromArgb(20, 27, 42), Text = Color.FromArgb(238, 242, 251), Dim = Color.FromArgb(150, 162, 186), Blue = Color.FromArgb(96, 180, 255), Sun = Color.FromArgb(255, 200, 70);
    static readonly Font Huge = F(190, true), Big = F(76, true), Mid = F(46, true), Norm = F(38, false), Small = F(32, false), Tiny = F(27, false);
    static Font F(float px, bool b) { return new Font("Segoe UI", px, b ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
    static void T(Graphics g, string s, Font f, Color c, float x, float y) { using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic); }
    static float W(Graphics g, string s, Font f) { return g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width; }
    static void C(Graphics g, string s, Font f, Color c, float mid, float y) { T(g, s, f, c, mid - W(g, s, f) / 2, y); }
    static string Cut(Graphics g, string s, Font f, float w) { if (W(g, s, f) <= w) return s; while (s.Length > 1 && W(g, s + "\u2026", f) > w) s = s.Substring(0, s.Length - 1); return s + "\u2026"; }
    static Graphics Start(Bitmap b) { var g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Bg); return g; }
    static void Deg(Graphics g, double t, out string s) { Deg0(g, Mass.Aussen(t), out s); }
    static void Deg0(Graphics g, double t, out string s) { s = Math.Round(t).ToString("0", De) + "\u00b0"; if (s == "-0\u00b0") s = "0\u00b0"; }

    static void Icon(Graphics g, int c, float x, float y, float z)
    {
        var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(z / 100, z / 100);
        bool sun = c <= 2, cloud = c >= 2;
        if (sun) Gestirn.Klein(g, cloud ? 66 : 50, cloud ? 32 : 50, cloud ? 22 : 31);
        if (cloud)
        {
            float o = c > 3 ? -14 : 4; Gestirn.Wolke(g, o, c > 3);
            bool fog = c == 45 || c == 48, snow = c >= 71 && c <= 77 || c == 85 || c == 86, storm = c >= 95;
            using (var p = new Pen(fog ? Dim : Blue, 6)) using (var w = new SolidBrush(Color.White)) using (var y2 = new SolidBrush(Sun))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                if (fog) { g.DrawLine(p, 14, 74, 86, 74); g.DrawLine(p, 24, 88, 76, 88); }
                else if (snow) for (int i = 0; i < 3; i++) { g.FillEllipse(w, 22 + i * 23, 70, 10, 10); g.FillEllipse(w, 32 + i * 18, 86, 10, 10); }
                else if (storm) g.FillPolygon(y2, new[] { new PointF(54, 62), new PointF(34, 84), new PointF(47, 84), new PointF(41, 101), new PointF(64, 77), new PointF(51, 77) });
                else if (c > 48) for (int i = 0; i < 3; i++) g.DrawLine(p, 32 + i * 21, 72, 25 + i * 21, 90);
            }
        }
        g.Restore(st);
    }
    // Kleine Wetterzeile fuer Uhr und Werte
    public static void Line(Graphics g, float x, float y, float size)
    {
        var w = Weather.Now; if (w == null) return; string t; Deg(g, w.Temp, out t); Icon(g, w.Code, x, y, size);
        using (var f = F(size * 0.62f, false)) T(g, t + "  " + Weather.Word(w.Code), f, Text, x + size * 1.2f, y + size * 0.1f);
    }
    public static Bitmap Wetter(DateTime now)
    {
        var w = Weather.Now;
        if (w == null) return Painter.Note(Weather.Lat == "" ? Sp.T("Noch kein Ort eingestellt", "No location set yet") : Weather.Error != "" ? Sp.T("Wetter gerade nicht erreichbar", "Weather can't be reached right now") : Sp.T("Wetter wird geladen \u2026", "Loading weather \u2026"), Weather.Lat == "" ? Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eWetter und M\u00fcll\u201c", "Click the eye next to the clock, then \u201cWeather, bins\u201d on the left") : Weather.City);
        if (Look.Simple && w.Days.Count > 1) return Look.WetterEinfach(now); if (Himmel.On) return Living(w, now); if (Lage.Hoch) { Graphics gh; var bh = TallPage(out gh); using (gh) WetterHoch(gh, w, now, Card); return bh; } var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb); using (var g = Start(bmp)) WetterInfo(g, w, now, Card); return bmp;
    }
// Zwischenspeicher fuer das zweite Display, wenn es anders herum steht
    static Bitmap info2; static string infoKey2 = ""; public static void Tausch() { { var t = info; info = info2; info2 = t; } { var t = infoKey; infoKey = infoKey2; infoKey2 = t; } }
    static Bitmap info; static string infoKey = "";
    // Himmel in Bewegung, die Schrift liegt als fertige Folie darueber und wird nur bei Aenderung neu gemalt
    static Bitmap Living(Weather.Data w, DateTime now)
    {
        string k = now.ToString("yyyyMMddHHmm") + w.GetHashCode() + PrintInfo.Text + Weather.City + (Lage.Hoch ? Lage.Boden : 0); if (k != infoKey) { if (info != null && info.Width != Lage.W) { info.Dispose(); info = null; } if (info == null) info = new Bitmap(Lage.W, Lage.H, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(info)) { g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; }
            using (var t = new Bitmap(Lage.W, Lage.H, PixelFormat.Format32bppPArgb))
            {
                // Erst die Kaesten, dann ein weicher Schatten der Schrift, dann die Schrift selbst
                using (var g = Graphics.FromImage(t)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; if (Lage.Hoch) WetterHoch(g, w, now, Color.FromArgb(0, 0, 0, 0)); else WetterInfo(g, w, now, Color.FromArgb(0, 0, 0, 0)); }
                using (var g = Graphics.FromImage(info)) { g.SmoothingMode = SmoothingMode.AntiAlias; for (int i = 0; i < 5 && i < w.Days.Count; i++) { float dh = (Lage.Boden - 876) / 5f; Painter.Round(g, Color.FromArgb(88, 10, 16, 34), Lage.Hoch ? new RectangleF(16, 860 + i * dh, 430, dh - 12) : new RectangleF(780 + i * 226, 20, 214, 422), 36); } using (var a = new ImageAttributes()) { var m = new ColorMatrix(new[] { new float[5], new float[5], new float[5], new[] { 0, 0, 0, 0.16f, 0 }, new[] { 0, 0, 0.02f, 0, 1f } }); a.SetColorMatrix(m); for (int d = 0; d < 8; d++) g.DrawImage(t, new Rectangle((int)(Math.Cos(d * Math.PI / 4) * 4), 2 + (int)(Math.Sin(d * Math.PI / 4) * 4), Lage.W, Lage.H), 0, 0, Lage.W, Lage.H, GraphicsUnit.Pixel, a); } g.DrawImage(t, new Rectangle(0, 0, Lage.W, Lage.H)); }
            }
            infoKey = k;
        }
        var b = Himmel.Draw(w, now); using (var g = Graphics.FromImage(b)) { g.DrawImage(info, new Rectangle(0, 0, Lage.W, Lage.H)); Himmel.Front(g); } return b;
    }
    static void WetterInfo(Graphics g, Weather.Data w, DateTime now, Color card)
    {
        Color Dim = card.A == 255 ? Pages.Dim : Color.FromArgb(205, 214, 232), Blue = card.A == 255 ? Pages.Blue : Color.FromArgb(150, 208, 255);
        {
            bool live = card.A == 0; float ox = live ? -284 : 0; string t; Deg(g, w.Temp, out t); if (!live) Icon(g, w.Code, 36, 96, 250); T(g, t, Huge, Text, 320 + ox, 60);
            T(g, Cut(g, Weather.City, Norm, 400), Norm, Blue, 40, 26);
            T(g, Weather.Word(w.Code), Mid, Text, 326 + ox, 280); string fl; Deg(g, w.Feels, out fl);
            T(g, Sp.T("gef\u00fchlt ", "feels like ") + fl + "  \u00b7  " + Sp.T("Wind ", "Wind ") + Mass.Wind(w.Wind), Small, Dim, 326 + ox, 344);
            string z = now.Uhr(); T(g, z, Norm, Dim, 720 - W(g, z, Norm), 26);
            PrintInfo.Line(g, 40, 398, 36, 700);
            for (int i = 0; i < 5 && i < w.Days.Count; i++)
            {
                var d = w.Days[i]; float x = 780 + i * 226, m = x + 107; if (!live) Painter.Round(g, card, new RectangleF(x, 20, 214, 422), 36);
                C(g, d.Date.Date == now.Date ? Sp.T("Heute", "Today") : d.Date.ToString("dddd", De), i == 0 ? Norm : Small, d.Date.Date == now.Date ? Blue : Text, m, 42);
                Icon(g, d.Code, m - 60, 98, 120); string hi, lo; Deg(g, d.Max, out hi); Deg(g, d.Min, out lo);
                C(g, hi, Big, Text, m, 226); C(g, lo, Norm, Dim, m, 316); C(g, d.Rain.ToString("0", De) + (d.Code >= 71 && d.Code <= 77 || d.Code == 85 || d.Code == 86 ? Sp.T(" % Schnee", " % snow") : Sp.T(" % Regen", " % rain")), Tiny, Blue, m, 374);
            }
        }
    }
    static string StateWord(string s)
    {
        switch (s) { case "printing": return Sp.T("Druckt", "Printing"); case "paused": return Sp.T("Pausiert", "Paused"); case "preheating": case "warmingup": return Sp.T("Heizt auf", "Heating up"); case "checking": return Sp.T("Pr\u00fcft", "Checking"); case "free": return Sp.T("Bereit", "Ready"); case "offline": return "Offline"; case "finished": case "complete": case "completed": return Sp.T("Fertig!", "Done!"); case "busy": return Sp.T("Besch\u00e4ftigt", "Busy"); case "error": return Sp.T("St\u00f6rung", "Error"); default: return s; }
    }
    public static Bitmap Drucker(DateTime now)
    {
        if (Printer.Printing && Druckbild.An && !Lage.Hoch) return DruckerBild(now); if (!Printer.Online) return Painter.Note(Printer.Host == "" && CloudApi.Token == "" ? Sp.T("Noch kein Drucker verbunden", "No printer connected yet") : Sp.T("Der Drucker ist nicht verbunden", "The printer is not connected"), Printer.Host == "" && CloudApi.Token == "" ? Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eGer\u00e4te\u201c", "Click the eye next to the clock, then \u201cDevices\u201d on the left") : Printer.Status); if (Lage.Hoch) return DruckerHoch(now);
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb); Color green = Color.FromArgb(129, 220, 132), orange = Color.FromArgb(255, 183, 77);
        using (var g = Start(bmp))
        {
            string st = Printer.State; bool on = Printer.Printing; Color c = st == "paused" ? orange : green;
            T(g, Printer.Title, Mid, Blue, 48, 34); T(g, StateWord(st), Mid, c, 48 + W(g, Printer.Title, Mid) + 36, 34);
            string z = now.Uhr(); T(g, z, Mid, Dim, 1340 - W(g, z, Mid), 34);
            if (on)
            {
                T(g, Cut(g, Printer.Job, Norm, 1290), Norm, Text, 48, 104);
                string p = Printer.Progress.ToString("0", De); T(g, p, Huge, Text, 42, 138); T(g, "%", Big, Dim, 56 + W(g, p, Huge), 236);
                string l = Printer.Layers > 0 ? Sp.T("Schicht ", "Layer ") + Printer.Layer.ToString("0", De) + Sp.T(" von ", " of ") + Printer.Layers.ToString("0", De) : "", r = "", e = "";
                if (Printer.Secs > 0)
                {
                    var rem = TimeSpan.FromSeconds(Printer.Secs); r = Sp.T("noch ", "Left: ") + (rem.TotalHours >= 1 ? (int)rem.TotalHours + Sp.T(" Std ", " h ") : "") + rem.Minutes + Sp.T(" Min", " min");
                    var end = now + rem; e = Sp.T("fertig um ", "done at ") + end.Uhr() + (end.Date > now.Date.AddDays(1) ? end.ToString(Sp.T(" (d.M.)", " (d MMM)"), De) : end.Date > now.Date ? Sp.T(" (morgen)", " (tomorrow)") : "");
                }
                else if (Printer.Remain > 0) r = Sp.T("Restzeit wird gemessen \u2026", "Measuring time left \u2026");
                T(g, r, Mid, Text, 640, 180); T(g, e, Norm, Dim, 640, 242); T(g, l, Norm, Dim, 640, 292);
                Painter.Round(g, Card, new RectangleF(48, 382, 1292, 36), 36); if (Printer.Progress >= 3) Painter.Round(g, c, new RectangleF(48, 382, (float)(12.92 * Printer.Progress), 36), 36);
            }
            else { T(g, st == "offline" ? Sp.T("Drucker ist aus", "Printer is off") : st == "finished" ? Cut(g, Printer.Job, Big, 1290) : Sp.T("Kein Druck l\u00e4uft", "Nothing is printing"), Big, Text, 48, 170); T(g, now.ToString(Sp.T("dddd, d. MMMM", "dddd, d MMMM"), De), Norm, Dim, 50, 280); }
            Temp(g, 1400, Sp.T("D\u00dcSE", "NOZZLE"), Printer.Nozzle, Printer.NozzleT, orange); Temp(g, 1656, Sp.T("BETT", "BED"), Printer.Bed, Printer.BedT, Color.FromArgb(77, 208, 225));
        }
        return bmp;
    }
    public static Bitmap Fertig(string job, DateTime at)
    {
        if (Lage.Hoch) return FertigHoch(job, at);
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb); Color green = Color.FromArgb(129, 220, 132);
        using (var g = Start(bmp))
        {
            Painter.Round(g, Color.FromArgb(18, 46, 30), new RectangleF(20, 20, 1880, 422), 48);
            using (var b = new SolidBrush(green)) g.FillEllipse(b, 80, 91, 280, 280);
            using (var p = new Pen(Color.FromArgb(18, 46, 30), 34)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new[] { new Point(152, 236), new Point(202, 288), new Point(290, 178) }); }
            string df = Sp.T("Druck ist fertig!", "Print finished!"); using (var f0 = F(150, true)) using (var f = F(Math.Min(150, (int)(150 * 1420 / Math.Max(1, W(g, df, f0)))), true)) T(g, df, f, Text, 430, 82 + (150 - f.Size) * 0.6f);
            T(g, Cut(g, job, Mid, 1400), Mid, green, 438, 278); T(g, Sp.T("Fertig seit ", "Finished at ") + at.Uhr() + Uhrzeit.Wort, Norm, Dim, 438, 346);
        }
        return bmp;
    }
    static void Temp(Graphics g, float x, string n, double v, double z, Color c)
    {
        Painter.Round(g, Card, new RectangleF(x, 20, 244, 422), 36); T(g, n, Norm, c, x + 28, 44); string s; Deg0(g, Mass.Duese(v), out s); if (v < 0) s = "--"; T(g, s, Big, Text, x + 26, 130);
        string t; Deg0(g, Mass.Duese(z), out t); T(g, z > 0 ? Sp.T("Ziel ", "Target ") + t : Printer.Cloud ? "" : Sp.T("aus", "off"), Norm, Dim, x + 28, 236);
        Painter.Round(g, Bg, new RectangleF(x + 28, 360, 188, 24), 24); double q = z > 0 ? Math.Min(1, v / z) : 0; if (q > 0.13) Painter.Round(g, c, new RectangleF(x + 28, 360, (float)(188 * q), 24), 24);
    }
}

// Videos ueber den eingebauten Windows-Abspieler, ohne Ton.
class Video
{
    static readonly string[] Ext = { ".mp4", ".mov", ".wmv", ".avi", ".mkv", ".m4v" };
    public static bool Is(string f) { return Array.IndexOf(Ext, Path.GetExtension(f).ToLowerInvariant()) >= 0; }
    public volatile string Error; public volatile bool Ended; int[] frame; readonly object gate = new object();
    public int[] Take() { lock (gate) { var f = frame; frame = null; return f; } }
    void Put(int[] f) { lock (gate) frame = f; }
#if VIDEO
    System.Windows.Threading.Dispatcher disp;
    public Video(string file, bool whole, bool loop)
    {
        int vw = Lage.W, vh = Lage.H; var th = new Thread(delegate()
        {
            try
            {
                disp = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                var p = new System.Windows.Media.MediaPlayer(); p.Volume = 0; p.IsMuted = true;
                var rt = new System.Windows.Media.Imaging.RenderTargetBitmap(vw, vh, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                var tm = new System.Windows.Threading.DispatcherTimer(); tm.Interval = TimeSpan.FromMilliseconds(40);
                p.MediaFailed += delegate(object s, System.Windows.Media.ExceptionEventArgs e) { Error = e.ErrorException == null ? Sp.T("unbekannt", "unknown") : e.ErrorException.Message; };
                p.MediaEnded += delegate { Ended = true; if (loop) { p.Position = TimeSpan.Zero; p.Play(); } };
                p.MediaOpened += delegate { if (p.NaturalVideoWidth == 0) Error = Sp.T("kein Bild im Video", "no picture in the video"); else tm.Start(); };
                tm.Tick += delegate
                {
                    lock (gate) if (frame != null) return;
                    double a = (double)vw / p.NaturalVideoWidth, b = (double)vh / p.NaturalVideoHeight, k = whole ? Math.Min(a, b) : Math.Max(a, b), w = p.NaturalVideoWidth * k, h = p.NaturalVideoHeight * k;
                    var v = new System.Windows.Media.DrawingVisual();
                    using (var d = v.RenderOpen()) d.DrawVideo(p, new System.Windows.Rect((vw - w) / 2, (vh - h) / 2, w, h));
                    rt.Clear(); rt.Render(v); var px = new int[vw * vh]; rt.CopyPixels(px, vw * 4, 0); Put(px);
                };
                p.Open(new Uri(file)); p.Play();
                System.Windows.Threading.Dispatcher.Run(); tm.Stop(); p.Close();
            }
            catch (Exception e) { Error = e.Message; }
        });
        th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Start();
    }
    public void Stop() { var d = disp; if (d != null) d.BeginInvokeShutdown(System.Windows.Threading.DispatcherPriority.Send); }
#else
    public Video(string file, bool whole, bool loop) { Error = Sp.T("Videos gehen auf diesem PC nicht", "Videos don't work on this PC"); }
    public void Stop() { }
#endif
}

// Das kantige Design: Uhr, eigenes Bild, Werte. Alles selbst gezeichnet.
static partial class Tech
{
    public static int PicW { get { return Lage.Hoch ? 422 : 760; } } public static int PicH { get { return Lage.Hoch ? 620 : 422; } }
    public static readonly string[] Names = { Sp.T("Gold", "Gold"), Sp.T("Blau", "Blue"), Sp.T("Rot", "Red"), Sp.T("Gr\u00fcn", "Green"), Sp.T("Lila", "Purple"), "Orange", Sp.T("T\u00fcrkis", "Turquoise"), "Pink", "Mint", Sp.T("Silber", "Silver"), "Neon", Sp.T("Feuer", "Fire"), "Lava", Sp.T("Eis", "Ice"), Sp.T("Regenbogen", "Rainbow"), Sp.T("Eigene Farbe \u2026", "Custom colour \u2026") };
    static readonly Color[] Main = { Color.FromArgb(255, 176, 0), Color.FromArgb(0, 190, 255), Color.FromArgb(255, 62, 62), Color.FromArgb(60, 230, 110), Color.FromArgb(190, 110, 255), Color.FromArgb(255, 128, 20), Color.FromArgb(20, 220, 205), Color.FromArgb(255, 80, 170), Color.FromArgb(130, 255, 200), Color.FromArgb(190, 198, 212), Color.FromArgb(255, 50, 190), Color.FromArgb(255, 60, 30), Color.FromArgb(255, 110, 20), Color.FromArgb(225, 242, 255) };
    static readonly Color[] Second = { Color.FromArgb(255, 226, 60), Color.FromArgb(120, 230, 255), Color.FromArgb(255, 150, 90), Color.FromArgb(180, 255, 120), Color.FromArgb(255, 130, 230), Color.FromArgb(255, 205, 110), Color.FromArgb(150, 255, 235), Color.FromArgb(255, 185, 225), Color.FromArgb(225, 255, 170), Color.FromArgb(245, 247, 252), Color.FromArgb(40, 235, 255), Color.FromArgb(255, 215, 40), Color.FromArgb(190, 90, 255), Color.FromArgb(90, 175, 255) };
    public static volatile int Own = Color.FromArgb(0, 190, 255).ToArgb();
    public static volatile int Theme;
    static readonly CultureInfo De = Sp.Kultur;
    static Font F(float px, FontStyle st) { var f = new Font("Bahnschrift", px, st, GraphicsUnit.Pixel); return f.Name == "Bahnschrift" ? f : new Font("Segoe UI", px, st, GraphicsUnit.Pixel); }
    static readonly Font Clock = F(136, FontStyle.Bold), Sec = F(58, FontStyle.Bold), Day = F(38, FontStyle.Regular), Lab = F(30, FontStyle.Bold), Val = F(44, FontStyle.Bold), Small = F(28, FontStyle.Regular), Ring = F(96, FontStyle.Bold);
    static void T(Graphics g, string s, Font f, Color c, float x, float y) { using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic); }
    static float W(Graphics g, string s, Font f) { return g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width; }

    static GraphicsPath Shape(float x, float y, float w, float h, float c)
    {
        var p = new GraphicsPath(); p.AddPolygon(new[] { new PointF(x + c, y), new PointF(x + w, y), new PointF(x + w, y + h - c), new PointF(x + w - c, y + h), new PointF(x, y + h), new PointF(x, y + c) }); return p;
    }
    // Farbton 0 bis 360, kraeftig und hell genug fuer schwarzen Grund
    static Color Hue(double h, double soft) { h = (h % 360 + 360) % 360 / 60; double x = 1 - Math.Abs(h % 2 - 1); double[] q = h < 1 ? new[] { 1, x, 0 } : h < 2 ? new[] { x, 1, 0 } : h < 3 ? new[] { 0, 1, x } : h < 4 ? new[] { 0, x, 1 } : h < 5 ? new[] { x, 0, 1.0 } : new[] { 1, 0, x }; Func<double, int> f = delegate(double v) { return (int)(255 * (soft + (1 - soft) * v)); }; return Color.FromArgb(f(q[0]), f(q[1]), f(q[2])); }
    public static Color Accent(bool second)
    {
        int k = Math.Max(0, Math.Min(Names.Length - 1, Theme)); if (k < Main.Length) return second ? Second[k] : Main[k];
        if (k == Main.Length) { double h = DateTime.Now.TimeOfDay.TotalSeconds * 6; return second ? Hue(h + 50, 0.35) : Hue(h, 0.12); }
        var o = Color.FromArgb(Own); int top = Math.Max(o.R, Math.Max(o.G, o.B)); if (top < 40) o = Color.FromArgb(200, 200, 200); else if (top < 170) o = Color.FromArgb(o.R * 170 / top, o.G * 170 / top, o.B * 170 / top); return second ? Color.FromArgb(o.R + (255 - o.R) * 9 / 20, o.G + (255 - o.G) * 9 / 20, o.B + (255 - o.B) * 9 / 20) : Color.FromArgb(255, o);
    }
    public static void Frame(Graphics g, float x, float y, float w, float h, float c, Color m, bool fill)
    {
        using (var p = Shape(x, y, w, h, c))
        {
            if (fill) using (var b = new LinearGradientBrush(new RectangleF(x, y, w, h), Color.FromArgb(38, m), Color.FromArgb(8, m), 90f)) g.FillPath(b, p);
            using (var a = new Pen(Color.FromArgb(50, m), 9)) g.DrawPath(a, p); using (var a = new Pen(Color.FromArgb(150, m), 2.5f)) g.DrawPath(a, p);
        }
        // Kraeftige Ecken und Schraffur
        using (var a = new Pen(m, 7))
        {
            float l = Math.Min(70, w / 5), q = Math.Min(34, h / 2.6f);
            g.DrawLines(a, new[] { new PointF(x, y + c + q), new PointF(x, y + c), new PointF(x + c, y), new PointF(x + c + l, y) });
            g.DrawLines(a, new[] { new PointF(x + w, y + h - c - q), new PointF(x + w, y + h - c), new PointF(x + w - c, y + h), new PointF(x + w - c - l, y + h) });
        }
        using (var a = new Pen(m, 5)) for (int i = 0; i < 5; i++) g.DrawLine(a, x + w - 92 + i * 14, y + 5, x + w - 84 + i * 14, y - 5);
    }
    static void Bar(Graphics g, float x, float y, float w, double v, Color c)
    {
        const int n = 24; float s = w / n; int on = v <= 0 ? 0 : Math.Max(1, (int)Math.Round(Math.Min(100, v) / 100 * n));
        using (var a = new SolidBrush(c)) using (var b = new SolidBrush(Color.FromArgb(45, c))) for (int i = 0; i < n; i++) g.FillPolygon(i < on ? a : b, new[] { new PointF(x + i * s + 4, y), new PointF(x + i * s + s - 1, y), new PointF(x + i * s + s - 5, y + 11), new PointF(x + i * s, y + 11) });
    }
    static Color Heat(double t, Color n) { return t >= 85 ? Color.FromArgb(255, 70, 60) : t >= 75 ? Color.FromArgb(255, 140, 40) : n; }
    static void Row(Graphics g, int i, string label, string big, Color bc, string small, double bar, Color m, Color m2)
    {
        float x = 1290, y = 22 + i * 85.5f, w = 608; Frame(g, x, y, w, 72, 16, m, true); T(g, label, Lab, m2, x + 24, y + (bar >= 0 ? 9 : 19));
        float r = x + w - 24 - W(g, big, Val); T(g, big, Val, bc, r, y + 10); if (small != "") T(g, small, Small, Color.FromArgb(225, 225, 230), r - 22 - W(g, small, Small), y + 24);
        if (bar >= 0) Bar(g, x + 24, y + 50, 250, bar, m);
    }
    static string Rate(double b) { return b >= 1e6 ? (b / 1e6).ToString(b >= 1e8 ? "0" : "0.0", De) + " MB/s" : (b / 1e3).ToString("0", De) + " KB/s"; }

    public static Bitmap Draw(Stats s, DateTime now, Bitmap pic)
    {
        if (Lage.Hoch) return DrawHoch(s, now, pic); Color m = Accent(false), m2 = Accent(true), white = Color.FromArgb(245, 245, 248);
        var bmp = new Bitmap(1920, 462, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Color.Black);
            // Uhr
            Frame(g, 22, 22, 456, 262, 30, m, true); string t = now.UhrG(); T(g, t, Clock, white, 250 - W(g, t, Clock) / 2, 30);
            string sec = now.ToString("ss", De); T(g, sec, Sec, m, 250 - W(g, sec, Sec) / 2, 200);
            using (var a = new Pen(Color.FromArgb(110, m), 3)) { g.DrawLine(a, 60, 236, 190, 236); g.DrawLine(a, 310, 236, 440, 236); }
            Frame(g, 22, 306, 456, 134, 22, m, true); string d = now.ToString(Sp.T("ddd, d. MMMM", "ddd, d MMMM"), De); T(g, d, Day, m2, 50, 318); 
            if (Weather.Now != null) Pages.Line(g, 48, 374, 52); else T(g, now.ToString("yyyy", De), Day, white, 50, 376);
            // Mitte: eigenes Bild oder Auslastungsring
            using (var p = Shape(505, 20, PicW, PicH, 34))
            {
                if (pic != null) { g.SetClip(p); g.DrawImage(pic, new Rectangle(505, 20, PicW, PicH)); g.ResetClip(); } else Core(g, s, m, m2, white);
            }
            Frame(g, 505, 20, PicW, PicH, 34, m, false);
            // Werte
            double ct = Sensors.Cpu, gt = s.GpuTemp > 0 ? s.GpuTemp : Sensors.Gpu;
            Row(g, 0, "CPU", ct > 0 ? Mass.Pc(ct) : s.Cpu.ToString("0") + " %", Heat(ct, white), ct > 0 ? s.Cpu.ToString("0") + " %" : "", s.Cpu, m, m2);
            Row(g, 1, Sp.T("GRAFIK", "GRAPHICS"), gt > 0 ? Mass.Pc(gt) : s.HasGpu ? s.Gpu.ToString("0") + " %" : "--", Heat(gt, white), gt > 0 ? s.Gpu.ToString("0") + " %" : "", s.HasGpu ? s.Gpu : 0, m, m2);
            Row(g, 2, Sp.T("SPEICHER", "MEMORY"), s.RamUsed.ToString("0.0", De) + " GB", white, s.Ram.ToString("0") + " %", s.Ram, m, m2);
            Row(g, 3, Sensors.Fan > 0 ? Sp.T("CPU-L\u00dcFTER", "CPU FAN") : "UPLOAD", Sensors.Fan > 0 ? Sensors.Fan.ToString("0") + Sp.T(" U/min", " rpm") : Rate(s.Tx), white, "", -1, m, m2);
            if (PrintInfo.On) { string pt = PrintInfo.Time(true); Row(g, 4, Sp.T("3D-DRUCK", "3D PRINT") + (pt == "" ? "" : "  " + PrintInfo.Pct), pt == "" ? PrintInfo.Pct : pt, white, "", Printer.Progress, m, m2); }
            else Row(g, 4, "DOWNLOAD", Rate(s.Rx), white, "", -1, m, m2);
        }
        return bmp;
    }
    static void Core(Graphics g, Stats s, Color m, Color m2, Color white)
    {
        float cx = 505 + PicW / 2f, cy = 20 + PicH / 2f;
        using (var a = new Pen(Color.FromArgb(28, m), 2)) for (int y = -1; y < 9; y++) for (int x = -1; x < 14; x++)
        {
            float hx = 505 + x * 60 + (y & 1) * 30, hy = 24 + y * 52; var h = new PointF[6]; for (int i = 0; i < 6; i++) h[i] = new PointF(hx + 34 * (float)Math.Sin(i * Math.PI / 3), hy + 34 * (float)Math.Cos(i * Math.PI / 3));
            bool inside = true; foreach (var q in h) if (q.X < 512 || q.X > 1258 || q.Y < 26 || q.Y > 436) inside = false; if (inside) g.DrawPolygon(a, h);
        }
        using (var b = new SolidBrush(Color.FromArgb(230, 0, 0, 0))) g.FillEllipse(b, cx - 190, cy - 190, 380, 380);
        Arc(g, cx, cy, 172, 22, s.Cpu, m); Arc(g, cx, cy, 138, 14, s.HasGpu ? s.Gpu : 0, m2);
        string t = s.Cpu.ToString("0"); float w = W(g, t, Ring); T(g, t, Ring, white, cx - w / 2 - 14, cy - 66); T(g, "%", Day, m, cx + w / 2 - 6, cy - 14); T(g, "CPU", Lab, m2, cx - W(g, "CPU", Lab) / 2, cy + 44);
    }
    static void Arc(Graphics g, float cx, float cy, float r, float w, double v, Color c)
    {
        using (var a = new Pen(Color.FromArgb(45, c), w)) g.DrawArc(a, cx - r, cy - r, 2 * r, 2 * r, 135, 270);
        if (v >= 1) using (var a = new Pen(c, w)) g.DrawArc(a, cx - r, cy - r, 2 * r, 2 * r, 135, (float)(2.7 * Math.Min(100, v)));
    }
}

// Ein geladenes Bild: ein Paket, bei animierten GIFs mehrere.
class Picture
{
    public Bitmap Face; public string Note = ""; public readonly List<byte[]> Packets = new List<byte[]>(); public readonly List<int> Delays = new List<int>();

    static Image Open(string file)
    {
        var im = Image.FromStream(new MemoryStream(File.ReadAllBytes(file)));
        try
        {
            if (Array.IndexOf(im.PropertyIdList, 0x112) >= 0)
            {
                int o = BitConverter.ToUInt16(im.GetPropertyItem(0x112).Value, 0);
                if (o == 3) im.RotateFlip(RotateFlipType.Rotate180FlipNone);
                if (o == 6) im.RotateFlip(RotateFlipType.Rotate90FlipNone);
                if (o == 8) im.RotateFlip(RotateFlipType.Rotate270FlipNone);
            }
        }
        catch { }
        return im;
    }
    public static Bitmap Still(string file, bool whole) { using (var im = Open(file)) return Painter.Fit(im, whole); }
    public static Bitmap Still(string file, bool whole, int w, int h) { using (var im = Open(file)) return Painter.Fit(im, whole, w, h); }

    public static Picture Load(string file, bool whole, bool flip, Action alive)
    {
        var p = new Picture();
        using (var im = Open(file))
        {
            int n = 1; byte[] d = null;
            if (file.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
            {
                n = Math.Min(400, im.GetFrameCount(FrameDimension.Time));
                try { d = im.GetPropertyItem(0x5100).Value; } catch { }
            }
            for (int i = 0; i < n; i++)
            {
                if (alive != null && i % 10 == 9) alive(); // sonst startet das Display nach 8 s neu
                if (n > 1) im.SelectActiveFrame(FrameDimension.Time, i);
                var f = Painter.Fit(im, whole); using (var q = Painter.Rotate(f, flip)) p.Packets.Add(D92.Frame(Painter.Jpeg(q, n > 1 ? 75 : 90)));
                if (i == 0) p.Face = f; else f.Dispose();
                int ms = d != null && d.Length >= i * 4 + 4 ? BitConverter.ToInt32(d, i * 4) * 10 : 100;
                p.Delays.Add(ms < 20 ? 100 : ms);
            }
        }
        return p;
    }
}

// Sprache: 0 Deutsch, 1 Englisch, 2 Polnisch. Ohne Auswahl gilt die Sprache von Windows; wer Langblick schon laenger nutzt, behaelt Deutsch.
static class Sp
{
    public static readonly CultureInfo Deutsch = new CultureInfo("de-DE");
    public static readonly string[] Namen = { "Deutsch", "English", "Polski" }; static readonly string[] kuerzel = { "de-DE", "en-GB", "pl-PL" };
    public static readonly int Art = Lesen();
    public static readonly bool En = Art == 1;
    public static readonly CultureInfo Kultur = Art == 0 ? Deutsch : new CultureInfo(kuerzel[Art]);
    static readonly Dictionary<string, string> worte = Laden();
    static int Lesen()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Langblick")) if (k != null) { object o = k.GetValue("Sprache"); if (o != null) return Math.Max(0, Math.Min(Namen.Length - 1, Convert.ToInt32(o))); if (k.GetValue("Ansicht") != null) return 0; } } catch (Exception) { }
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? 0 : 1;
    }
    static Dictionary<string, string> Laden() { if (Art < 2) return null; var d = new Dictionary<string, string>(); var z = Sprachen.Pl; for (int i = 0; i + 1 < z.Length; i += 2) d[z[i]] = z[i + 1]; return d; }
    // Fehlt eine Uebersetzung, steht dort der englische Text
    public static string T(string de, string en) { if (Art == 0) return de; if (Art == 1) return en; string s; return worte.TryGetValue(de, out s) || worte.TryGetValue(de + "\n\n" + en, out s) ? s : en; }
}
static partial class Program
{
    const string Key = @"Software\Langblick", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "Langblick";
    static volatile bool stop, flip; static volatile int bright = 80; static volatile string status = Sp.T("Display wird gesucht \u2026", "Looking for the display \u2026");

    static int Get(string n, int d) { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? d : Convert.ToInt32(k.GetValue(n, d)); } catch { return d; } }
    static void Set(string n, int v) { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(n, v); }

    // Ansicht: 0 Werte, 1 grosse Uhr, 2 Bilder, 3 Werte ueber Bild, 4 Wetter, 5 Drucker, 6 kantiges Design
    static volatile int mode, every = 30, rev; static volatile bool whole, autoPrint, soft = true; static volatile string[] files = new string[0];

    // Automatischer Wechsel: Sekunden pro Ansicht (0 = aus) und welche Ansichten mitmachen (ein Bit je Ansicht)
    static Bitmap plain; // Grundbild unter den Feiertags-Teilchen
    static volatile int cycle, cycleSet = 1 << 6 | 1 << 4 | 1 << 5;
    static int NextView(int cur) { return NextView(cur, cycleSet, files); }
    static int NextView(int cur, int set, string[] own)
    {
        int p = Array.IndexOf(Order, cur); for (int i = 1; i <= Order.Length; i++) { int v = Order[(p + i) % Order.Length]; if (Ready(v, set, own)) return v; } return cur;
    }

    // Nachtmodus und "Druck ist fertig"
    static volatile bool doneOn = true, nightOn; static volatile int nightFrom = 22, nightTo = 7, nightLight = 10;
    static DateTime doneUntil = DateTime.MinValue, doneAt; static string doneJob = ""; static bool wasPrinting; static double lastPct;
    static bool IsNight(DateTime t) { int h = t.Hour; return nightFrom == nightTo ? false : nightFrom < nightTo ? h >= nightFrom && h < nightTo : h >= nightFrom || h < nightTo; }
    public static bool JustDone { get { return DateTime.Now < doneAt.AddMinutes(10) && doneAt > DateTime.MinValue; } }
    static void CheckDone()
    {
        if (!Printer.Online) return; // kurze Aussetzer nicht als Ende werten
        if (Printer.Printing) { wasPrinting = true; lastPct = Printer.Progress; doneJob = Printer.Job; doneUntil = DateTime.MinValue; return; }
        if (!wasPrinting) return; wasPrinting = false; string st = Printer.State; if (st == "finished" || st == "complete" || st == "completed" || st == "free" && lastPct >= 99) { Licht.Los(1, Sp.T("Druck ist fertig!", "Print finished!"), Color.FromArgb(110, 220, 120)); Tier.Geschenk(3); Jahr.Plus("fertig", 1); Jahr.Plus("gramm", Printer.Grams); }
        if (doneOn && (st == "finished" || st == "complete" || st == "completed" || st == "free" && lastPct >= 99)) { doneAt = DateTime.Now; doneUntil = doneAt.AddMinutes(10); }
    }

    // Kleine Vorschau fuer das Einstellungsfenster
    static volatile bool wantPreview; static readonly object pvLock = new object(); static Bitmap pv;
    static void Preview(Bitmap b)
    {
        if (!wantPreview || zDraw != (Z && zAlone)) return; bool up = b.Width < b.Height; int tw = up ? 136 : 640, th = up ? 566 : 154; var t = new Bitmap(tw, th, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(t)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(b, new Rectangle(0, 0, tw, th)); }
        lock (pvLock) { if (pv != null) pv.Dispose(); pv = t; }
    }

    // Ein Klick, eine Vierteldrehung
    public static void Turn() { bool h2, k2; Lage.Next(Lage.Wunsch, flip, out h2, out k2); flip = k2; Lage.Wunsch = h2; Set("Gedreht", k2 ? 1 : 0); Set("Hochkant", h2 ? 1 : 0); rev++; }
    public static void Choose(int w)
    {
        if (w == 7 && !Extra.Installed) { SetupExtra(); return; }
        doneUntil = DateTime.MinValue; mode = w; if (w != 7) Set("Ansicht", w); rev++;
        if ((w == 2 || w == 3) && files.Length == 0) PickFiles(); if (w == 4 && Weather.Lat == "") PickCity(); if (w == 5 && Printer.Host == "" && CloudApi.Token == "") PickCloud();
    }
    static bool Autostart
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(Name) != null; }
        set { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue(Name, "\"" + Application.ExecutablePath + "\" --still"); else k.DeleteValue(Name, false); }
    }
    static string Span(int v) { return v < 60 ? v + Sp.T(" Sekunden", " seconds") : v == 60 ? Sp.T("1 Minute", "1 minute") : v / 60 + Sp.T(" Minuten", " minutes"); }

    static Form win;
    static void OpenSettings()
    {
        if (win != null) { if (win.WindowState == FormWindowState.Minimized) win.WindowState = FormWindowState.Normal; win.Activate(); return; }
        bool full = fullOnce; fullOnce = false; win = Look.Simple && !full ? BuildSimple() : BuildSettings(); win.FormClosed += delegate { wantPreview = false; win.Dispose(); win = null; }; win.Show(); win.Activate();
    }
    static Panel[] pages;
    static Form BuildSettings()
    {
        Color bg = Stil.Grund, side = Stil.Leiste, card = Stil.Feld, acc = Stil.Akzent, white = Stil.Text, dim = Stil.Leise, gold = Stil.Gold;
        var f = new Form(); f.Text = "Langblick"; f.FormBorderStyle = FormBorderStyle.FixedSingle; f.MaximizeBox = false; f.StartPosition = FormStartPosition.CenterScreen; f.AutoScaleMode = AutoScaleMode.None;
        Stil.Fenster(f); f.ClientSize = new Size(944, 704); f.BackColor = bg; f.ForeColor = white; f.Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel); try { f.Icon = Symbol.Get(); } catch { }
        var head = new Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel); var bold = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel); f.Disposed += delegate { head.Dispose(); bold.Dispose(); };
        var nav = new Panel(); nav.SetBounds(0, 0, 212, 704); nav.BackColor = side; f.Controls.Add(nav);
        var box = new PictureBox(); box.SetBounds(236, 16, 520, 125); box.BackColor = Color.Black; f.Controls.Add(box);
        var hint = new Label(); hint.SetBounds(236, 50, 520, 80); hint.ForeColor = dim; hint.Text = Sp.T("Das Display steht hochkant, die Vorschau ist rechts.\r\nMit \u201eDisplay drehen\u201c unter \u201eAnsicht\u201c drehst du weiter, immer um 90 Grad.", "The display is upright, the preview is on the right.\r\nUse \u201cRotate display\u201d under \u201cView\u201d to keep turning, always by 90 degrees."); hint.Visible = false; f.Controls.Add(hint);
        var state = new Label(); state.SetBounds(236, 148, 684, 22); state.ForeColor = dim; f.Controls.Add(state);
        // Rohseiten: 0 Ansicht, 1 Bilder, 2 Wetter und Drucker, 3 Helligkeit, 4 System, 5 Eigene Ansicht, 6 Haustier, 7 Termine und News, 8 Solar und Kosten, 9 Handy, 10 Mikro und Warnung, 11 Muellabfuhr, 12 Feste und Wetter, 13 Aussehen, 14 Wechseln
        var pg = new Panel[19]; pages = pg; var refresh = new List<Action>(); bool busy = false; for (int i = 0; i < pg.Length; i++) { pg[i] = new Panel(); pg[i].Size = new Size(650, 430); }
        var vl = new Label(); vl.Text = "Version 1.1"; vl.ForeColor = dim; vl.SetBounds(22, 670, 170, 22); nav.Controls.Add(vl); var man = new Knopf(); man.Text = Sp.T("Anleitung", "Guide"); man.FlatStyle = FlatStyle.Flat; man.FlatAppearance.BorderSize = 0; man.BackColor = card; man.ForeColor = white; man.SetBounds(12, 584, 188, 36); man.Click += delegate { Anleitung.Open(); }; nav.Controls.Add(man); Update.Button(nav, card, white, acc);
        Func<int, string, int, int, int, int, Label> lbl = delegate(int p, string t, int x, int y, int w, int h) { var l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); pg[p].Controls.Add(l); return l; };
        Action<int, string, int> title = delegate(int p, string t, int y) { var l = lbl(p, t, 0, y, 640, 30); l.Font = head; l.ForeColor = gold; };
        Func<int, string, int, int, int, Action, Button> btn = delegate(int p, string t, int x, int y, int w, Action a) { var b = new Knopf(); b.Text = t; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Stil.Rand; b.BackColor = card; b.ForeColor = white; b.SetBounds(x, y, w, 34); b.Click += delegate { a(); foreach (var q in refresh) q(); }; pg[p].Controls.Add(b); return b; };
        Action<int, string, int, Func<bool>, Action<bool>> chk = delegate(int p, string t, int y, Func<bool> get, Action<bool> set)
        {
            var c = new Schalter(); c.Text = t; c.SetBounds(2, y, p == 4 ? 420 : 630, 28); c.Checked = get(); pg[p].Controls.Add(c); c.CheckedChanged += delegate { if (!busy) set(c.Checked); }; refresh.Add(delegate { busy = true; c.Checked = get(); busy = false; });
        };
        Action<int, int, int, int, int[], Func<int, string>, Func<int>, Action<int>> cmb = delegate(int p, int x, int y, int w, int[] vals, Func<int, string> name, Func<int> get, Action<int> set)
        {
            var c = new Liste(); c.DropDownStyle = ComboBoxStyle.DropDownList; c.FlatStyle = FlatStyle.Flat; c.BackColor = card; c.ForeColor = white; foreach (int v in vals) c.Items.Add(name(v)); c.SetBounds(x, y, w, 28); pg[p].Controls.Add(c);
            Action sync = delegate { busy = true; int best = 0; for (int i = 0; i < vals.Length; i++) if (Math.Abs(vals[i] - get()) < Math.Abs(vals[best] - get())) best = i; if (!c.DroppedDown && c.SelectedIndex != best) c.SelectedIndex = best; busy = false; };
            sync(); refresh.Add(sync); c.SelectedIndexChanged += delegate { if (!busy) set(vals[c.SelectedIndex]); };
        };

        // Ansicht
        int gy = 0; foreach (var gr in Gruppen)
        {
            var gl = lbl(0, gr.Name, 0, gy, 400, 24); gl.ForeColor = dim; gy += 26;
            for (int i = 0; i < gr.Views.Length; i++)
            {
                int w = gr.Views[i]; var b = btn(0, ViewNames[w], (i % 4) * 160, gy + i / 4 * 36, 152, delegate { if (Z) ChooseZ(w); else Choose(w); }); b.Height = 32; b.Padding = Padding.Empty;
                Action paint = delegate { b.BackColor = (Z ? zMode : mode) == w ? acc : card; }; paint(); refresh.Add(paint);
            }
            gy += (gr.Views.Length + 3) / 4 * 36 + 8;
        }
        btn(0, Sp.T("Einrichtungshilfe \u2026", "Setup assistant \u2026"), 0, 362, 200, Guide);
        var turnB = btn(0, "", 320, 362, 312, delegate { if (Z) TurnZ(); else Turn(); }); turnB.Height = 34; turnB.Padding = Padding.Empty; Action turned = delegate { turnB.Text = Sp.T("Display drehen (", "Rotate display (") + Lage.Name(Z ? zHoch : Lage.Wunsch, Z ? zFlip : flip) + ")"; bool up = Z ? zHoch : Lage.Wunsch; int want = up ? 1104 : 944; if (f.ClientSize.Width != want) f.ClientSize = new Size(want, 704); box.SetBounds(up ? 944 : 236, 16, up ? 136 : 520, up ? 566 : 125); using (var rp = Stil.Rund(new RectangleF(0, 0, box.Width, box.Height), 20)) { var ar = box.Region; box.Region = new Region(rp); if (ar != null) ar.Dispose(); } box.SizeMode = PictureBoxSizeMode.Zoom; hint.Visible = up; }; turned(); refresh.Add(turned);
        title(13, Sp.T("Farbe", "Colour"), 0); lbl(13, Sp.T("Farbe vom Design:", "Design colour:"), 0, 42, 146, 24); int[] cols = Enumerable.Range(0, Tech.Names.Length).ToArray();
        cmb(13, 150, 38, 150, cols, delegate(int v) { return Tech.Names[v]; }, delegate { return Tech.Theme; }, delegate(int v) { if (v == Tech.Names.Length - 1) using (var cd = new ColorDialog()) { cd.FullOpen = true; cd.Color = Color.FromArgb(255, Color.FromArgb(Tech.Own)); if (cd.ShowDialog(f) == DialogResult.OK) { Tech.Own = cd.Color.ToArgb(); Set("FarbeEigen", Tech.Own); } } Tech.Theme = v; Set("Farbe", v); Marks.Kick = true; });
        title(14, Sp.T("Automatisch wechseln", "Switch automatically"), 0); var cy = lbl(14, "", 0, 38, 600, 24); Action cyr = delegate { int cc = Z ? zCycle : cycle; cy.Text = cc > 0 ? Sp.T("An, alle ", "On, every ") + Span(cc) : Sp.T("Aus, es bleibt immer bei einer Ansicht", "Off, it always stays on one view"); }; cyr(); refresh.Add(cyr);
        btn(14, Sp.T("Einstellen \u2026", "Set up \u2026"), 0, 70, 200, PickCycle);

        // Bilder
        title(1, Sp.T("Bilder und Videos", "Pictures and videos"), 0); var pc = lbl(1, "", 0, 40, 630, 24); Action pcr = delegate { var fl = Z ? zFiles : files; pc.Text = fl.Length == 0 ? Sp.T("Noch nichts ausgew\u00e4hlt", "Nothing selected yet") : fl.Length == 1 ? Sp.T("1 Datei: ", "1 file: ") + Path.GetFileName(fl[0]) : fl.Length + Sp.T(" Dateien aus dem Ordner \u201e", " files from the folder \u201c") + Path.GetFileName(Path.GetDirectoryName(fl[0])) + "\u201c"; }; pcr(); refresh.Add(pcr);
        btn(1, Sp.T("Ausw\u00e4hlen \u2026", "Choose \u2026"), 0, 72, 200, delegate { PickFiles(Z); });
        lbl(1, Sp.T("Mehrere Dateien: Strg gedr\u00fcckt halten oder Strg + A dr\u00fccken.", "Several files: hold Ctrl or press Ctrl + A."), 214, 79, 430, 24).ForeColor = dim;
        lbl(1, Sp.T("Bild wechseln alle:", "Change picture every:"), 0, 132, 160, 24); int[] ev = { 5, 10, 20, 30, 60, 120, 300, 600, 1800 }; cmb(1, 166, 128, 170, ev, Span, delegate { return every; }, delegate(int v) { every = v; Set("Wechsel", v); rev++; });
        chk(1, Sp.T("Bilder weich \u00fcberblenden", "Fade smoothly between pictures"), 178, delegate { return soft; }, delegate(bool v) { soft = v; Set("Weich", v ? 1 : 0); });
        chk(1, Sp.T("Ganzes Bild zeigen, dann eventuell mit schwarzem Rand", "Show the whole picture, possibly with black borders"), 212, delegate { return whole; }, delegate(bool v) { whole = v; Set("GanzesBild", v ? 1 : 0); rev++; });
        lbl(1, Sp.T("Beste Bildgr\u00f6\u00dfe: 1920 \u00d7 462 Pixel f\u00fcrs ganze Display, 760 \u00d7 422 f\u00fcrs kantige Design. Lass die Dateien in ihrem Ordner liegen, das Programm l\u00e4dt sie von dort.", "Best picture size: 1920 \u00d7 462 pixels for the whole display, 760 \u00d7 422 for the angular design. Leave the files in their folder, the program loads them from there."), 0, 260, 630, 48).ForeColor = dim;

        // Wetter und Drucker
        title(2, Sp.T("Wetter", "Weather"), 0); var wt = lbl(2, "", 0, 33, 400, 24); Action wtr = delegate { wt.Text = Weather.Lat == "" ? Sp.T("Noch kein Ort eingestellt", "No location set yet") : Weather.City + (Weather.Error != "" ? Sp.T(", gerade nicht erreichbar", ", can't be reached right now") : ""); }; wtr(); refresh.Add(wtr); btn(2, Sp.T("Ort \u00e4ndern \u2026", "Change location \u2026"), 440, 31, 200, PickCity);
        title(2, Sp.T("3D-Drucker", "3D printer"), 92); var ds = lbl(2, "", 0, 130, 630, 44); Action dsr = delegate { ds.Text = Printer.Host == "" && CloudApi.Token == "" ? Sp.T("Nicht verbunden", "Not connected") : Printer.Status + (PrintInfo.On ? "\r\n" + PrintInfo.Text : ""); }; dsr(); refresh.Add(dsr);
        btn(2, Sp.T("\u00dcber die Cloud \u2026", "Through the cloud \u2026"), 0, 182, 200, PickCloud); btn(2, Sp.T("Eigenes Netzwerk \u2026", "Own network \u2026"), 214, 182, 200, PickPrinter);
        btn(2, Sp.T("Trennen", "Disconnect"), 430, 182, 200, delegate { if ((Printer.Host != "" || CloudApi.Token != "") && MessageBox.Show(f, Sp.T("Den Drucker wirklich vom Display trennen?", "Really disconnect the printer from the display?"), "Langblick", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { SetS("Drucker", ""); SaveToken(""); Printer.UseCloud(""); Printer.Status = Sp.T("Nicht verbunden", "Not connected"); } });
        chk(2, Sp.T("Beim Drucken automatisch den Drucker zeigen", "Show the printer automatically while printing"), 236, delegate { return autoPrint; }, delegate(bool v) { autoPrint = v; Set("DruckerAutomatisch", v ? 1 : 0); });
        chk(2, Sp.T("\u201eDruck ist fertig!\u201c gro\u00df anzeigen (10 Minuten lang)", "Show \u201cPrint finished!\u201d in large letters (for 10 minutes)"), 270, delegate { return doneOn; }, delegate(bool v) { doneOn = v; Set("DruckFertig", v ? 1 : 0); if (!v) doneUntil = DateTime.MinValue; });
        btn(2, Sp.T("Fertig-Meldung ausprobieren", "Try the finished message"), 0, 312, 260, delegate { if (doneJob == "") doneJob = Sp.T("Beispiel", "Example"); doneAt = DateTime.Now; doneUntil = doneAt.AddSeconds(10); });

        // Helligkeit
        title(3, Sp.T("Helligkeit", "Brightness"), 0); var hl = lbl(3, "", 570, 46, 70, 24); var tb = new Regler(); tb.Minimum = 1; tb.Maximum = 20; tb.SetBounds(0, 38, 560, 36); pg[3].Controls.Add(tb);
        Action hr = delegate { busy = true; int br = Z ? zBright : bright; tb.Value = Math.Max(1, Math.Min(20, br / 5)); busy = false; hl.Text = br + " %"; }; hr(); refresh.Add(hr); tb.ValueChanged += delegate { if (!busy) { int br = tb.Value * 5; if (Z) { zBright = br; Set("AjazzHelligkeit", br); } else { bright = br; Set("Helligkeit", br); } hl.Text = br + " %"; } };
        title(3, Sp.T("Nachts", "At night"), 104); chk(3, Sp.T("Nachts dunkler machen oder ausschalten", "Dim or turn off at night"), 142, delegate { return nightOn; }, delegate(bool v) { nightOn = v; Set("Nacht", v ? 1 : 0); });
        var hrs = new int[24]; for (int i = 0; i < 24; i++) hrs[i] = i; Func<int, string> uhr = delegate(int v) { return v.ToString("00") + Sp.T(":00 Uhr", ":00"); };
        lbl(3, Sp.T("Von", ""), 0, 188, 40, 24); cmb(3, 44, 184, 120, hrs, uhr, delegate { return nightFrom; }, delegate(int v) { nightFrom = v; Set("NachtVon", v); }); lbl(3, Sp.T("bis", "to"), 180, 188, 34, 24); cmb(3, 218, 184, 120, hrs, uhr, delegate { return nightTo; }, delegate(int v) { nightTo = v; Set("NachtBis", v); });
        lbl(3, Sp.T("Dann:", "Then:"), 0, 232, 50, 24); int[] nl = { 0, 5, 10, 20, 30, 40 }; cmb(3, 56, 228, 190, nl, delegate(int v) { return v == 0 ? Sp.T("Display aus", "Display off") : v + Sp.T(" % Helligkeit", " % brightness"); }, delegate { return nightLight; }, delegate(int v) { nightLight = v; Set("NachtHell", v); });
        title(3, Sp.T("Ausrichtung", "Orientation"), 288); chk(3, Sp.T("Bild auf den Kopf drehen", "Turn the picture upside down"), 326, delegate { return Z ? zFlip : flip; }, delegate(bool v) { if (Z) { zFlip = v; Set("AjazzGedreht", v ? 1 : 0); zRev++; } else { flip = v; Set("Gedreht", v ? 1 : 0); rev++; } });

        // System
        title(4, "Start", 0); btn(4, Sp.T("Symbol auf den Desktop", "Desktop shortcut"), 430, 396, 200, delegate { MessageBox.Show(f, Link(Environment.SpecialFolder.DesktopDirectory, Application.ExecutablePath) ? Sp.T("Das Auge liegt jetzt auf deinem Desktop.", "The eye is now on your desktop.") : Sp.T("Das hat leider nicht geklappt.", "Sorry, that didn't work."), "Langblick"); });
        chk(4, Sp.T("Neue Versionen im Internet suchen", "Look for new versions online"), 59, delegate { return Store.B("UpdateSuche", true); }, delegate(bool v) { Store.SetB("UpdateSuche", v); }); chk(4, Sp.T("Mit Windows starten", "Start with Windows"), 34, delegate { return Autostart; }, delegate(bool v) { Autostart = v; });
        title(4, Sp.T("CPU-Temperatur und FPS", "CPU temperature and FPS"), 86); var cs = lbl(4, "", 0, 124, 410, 48); Action csr = delegate { cs.Text = Sensors.Cpu > 0 ? Sp.T("L\u00e4uft, gerade ", "Running, currently ") + Mass.Pc(Sensors.Cpu) : Sensors.Status; }; csr(); refresh.Add(csr); btn(4, Sp.T("Einrichten \u2026", "Set up \u2026"), 430, 120, 200, SetupTemp);
        title(4, Sp.T("4. Bildschirm (f\u00fcr Bastler, selbst einrichten)", "4th screen (for tinkerers, set up yourself)"), 186); var es = lbl(4, "", 0, 224, 410, 24); bool? exi = null; int exn = 0; Action esr = delegate { if (exi == null || exn++ % 20 == 0) exi = Extra.Installed; es.Text = exi.Value ? Sp.T("Zusatztreiber ist installiert", "Extra driver is installed") : Sp.T("Fremder Zusatztreiber n\u00f6tig, siehe Anleitung", "Third-party driver needed, see guide"); }; esr(); refresh.Add(esr); btn(4, Sp.T("Einrichten \u2026", "Set up \u2026"), 430, 218, 200, SetupExtra);
        title(4, Sp.T("Hilfe", "Help"), 284); lbl(4, Sp.T("Klappt etwas nicht? Der Knopf sammelt alles Wichtige, ohne pers\u00f6nliche Daten.", "Something not working? The button collects what matters, without personal data."), 0, 322, 630, 24);
        btn(4, Sp.T("Fehler melden \u2026", "Report a problem \u2026"), 0, 354, 200, Melden); btn(4, Sp.T("Einstellungen sichern", "Back up settings"), 214, 354, 200, Backup); btn(4, Sp.T("Sicherung laden", "Load backup"), 430, 354, 200, Restore); btn(4, Sp.T("Was ist neu?", "What's new?"), 0, 396, 200, delegate { ZeigNeues(""); }); var vb = btn(4, "", 214, 396, 200, Zurueck.Fragen); Action vbr = delegate { vb.Visible = Zurueck.Da; if (vb.Visible) vb.Text = Zurueck.Knopf; }; vbr(); refresh.Add(vbr);
        title(4, Sp.T("Sprache / Language", "Sprache / Language"), 454); cmb(4, 0, 492, 200, new[] { 0, 1, 2 }, delegate(int v) { return Sp.Namen[v]; }, delegate { return Sp.Art; }, delegate(int v) { SetLanguage(v); }); cmb(4, 214, 492, 240, new[] { 0, 1, 2 }, delegate(int v) { return Stil.Namen[v]; }, delegate { return Store.I("FensterArt", 0); }, delegate(int v) { Store.SetI("FensterArt", v); f.BeginInvoke((MethodInvoker)delegate { Stil.Laden(); var ort = f.Location; f.Close(); fullOnce = true; OpenSettings(); if (win != null) win.Location = ort; }); }); title(15, Sp.T("Welche Displays steuert Langblick?", "Which displays does Langblick control?"), 0); chk(15, "upHere D92", 38, delegate { return Akp.Other; }, delegate(bool v) { Store.SetB("UpHereMit", v); }); chk(15, "AJAZZ AKP02", 66, delegate { return Akp.Mine; }, delegate(bool v) { Store.SetB("AjazzMit", v); });
        lbl(15, Sp.T("Ausgeschaltet l\u00e4sst Langblick das Display in Ruhe. Dann kannst du dort die Software vom Hersteller benutzen. Auf einem Display darf immer nur ein Programm laufen.", "Switched off, Langblick leaves the display alone, so you can use the manufacturer's software there. Only one program may use a display at a time."), 0, 100, 630, 48).ForeColor = dim; NewPages(pg, refresh, head); Arrange(f, nav, pg); Chooser(f, refresh, card, acc);

        var tm = new System.Windows.Forms.Timer(); tm.Interval = 500; Action live = delegate
        {
            foreach (var q in refresh) q(); state.Text = (Akp.Both && !status.StartsWith(Sp.T("Display verbunden", "Display connected")) ? Sp.T("AJAZZ verbunden", "AJAZZ connected") + "  \u00b7  " + status : Akp.Both ? status.Replace(Sp.T("Display verbunden", "Display connected"), Sp.T("Beide Displays verbunden", "Both displays connected")) : status) + (DateTime.Now < doneUntil ? "" : (Z ? zCycle : cycle) > 0 && (Z || mode != 7) ? Sp.T("  \u00b7  wechselt automatisch", "  \u00b7  switches automatically") : "") + (nightOn && IsNight(DateTime.Now) ? Sp.T("  \u00b7  Nachtmodus", "  \u00b7  night mode") : "");
            lock (pvLock) if (pv != null) { var old = box.Image; box.Image = new Bitmap(pv); if (old != null) old.Dispose(); }
        };
        tm.Tick += delegate { live(); }; tm.Start(); f.Disposed += delegate { tm.Dispose(); }; wantPreview = true; live(); return f;
    }
    static string Diagnose() { return "Version 1.1\r\nStatus: " + status + "\r\nDrucker: " + Printer.Status + " (" + Printer.State + ")\r\nCPU-Temperatur: " + Sensors.Status + "\r\nSpiel: " + (Game.Name == "" ? "keins" : Game.Name) + ", FPS " + Game.Fps.ToString("0") + ", " + Game.Stand + "\r\nWetter: " + (Weather.Error == "" ? "ok" : Weather.Error) + "\r\nRegen: " + Schauer.Quelle + ", " + Schauer.State + "\r\nSmileys: " + Smiley.State + "\r\nMikro: " + Mic.State + "\r\nMaono: " + Maono.Report + "\r\nMusik: " + Music.Status + "\r\nHandy: " + Phone.Status + "\r\nAJAZZ-Display: " + Akp.State + "\r\nTempo: upHere " + D92.Pro + " Bilder/s, " + D92.Ms.ToString("0") + " ms, " + D92.Kb.ToString("0") + " KB; AJAZZ " + Akp.Pro + " Bilder/s, " + Akp.Ms.ToString("0") + " ms, " + Akp.Kb.ToString("0") + " KB; Zeichnen " + zMs.ToString("0") + " ms" + "\r\n4. Bildschirm: " + (Extra.Installed ? "Treiber da" : "kein Treiber") + "\r\n" + string.Join("\r\n", Hid.Paths().ToArray()) + "\r\n--- Protokoll\r\n" + Log.Tail(); }

    // GIFs sind fertig verpackt: Bild auspacken, zurueckdrehen, Schilder malen, wieder einpacken
    static byte[] Marked(byte[] pack, bool other)
    {
        int i = 0; while (i < 64 && !(pack[i] == 0xFF && pack[i + 1] == 0xD8)) i++; if (i == 64) return pack;
        using (var im = Image.FromStream(new MemoryStream(pack, i, pack.Length - i))) using (var n = new Bitmap(im.Width, im.Height, PixelFormat.Format32bppRgb))
        {
            using (var g = Graphics.FromImage(n)) g.DrawImage(im, new Rectangle(0, 0, n.Width, n.Height)); int w = n.Width, h = n.Height; int[] a = Painter.Pixels(n), o = new int[a.Length]; bool up = Lage.Hoch;
            if (up) { o = a; if (other) Array.Reverse(o); } else for (int y = 0; y < w; y++) for (int x = 0; x < h; x++) o[y * h + x] = a[other ? (h - 1 - x) * w + y : x * w + w - 1 - y];
            using (var b = up ? Painter.Plain(o, w, h) : Painter.Plain(o, h, w)) { Marks.Draw(b); using (var q = Painter.Rotate(b, other)) return D92.Frame(Painter.Jpeg(q, 78)); }
        }
    }
    static void Show(SafeFileHandle h, Bitmap b)
    {
        Marks.Draw(b, Alert.For(false)); Preview(b); using (b) using (var q = Painter.Rotate(b, flip)) D92.Send(h, D92.Frame(Painter.Jpeg(q, Akp.Both && Live(shownView) ? 78 : 88)));
    }

    // Das ganze Displaybild mit "pic", fertig gedreht, als Bildpunkte
    static int[] Full(Bitmap pic, int m, Stats s, DateTime now, bool other)
    {
        if (m == 2) using (var c = PrintInfo.Badge(new Bitmap(pic))) using (var q = Painter.Rotate(c, other)) return Painter.Pixels(q);
        using (var f = m == 6 ? Tech.Draw(s, now, pic) : Painter.Draw(s, now, pic)) using (var q = Painter.Rotate(Marks.Draw(f), other)) return Painter.Pixels(q);
    }
    // Es gehen immer ganze Bilder raus, genau wie sonst auch (Teilbilder stehen im Verdacht, falsche Farben zu machen).
    static void Fade(SafeFileHandle h, Bitmap a, Bitmap b, int m, Stats s)
    {
        if (!soft || a == null || b == null) return;
        const int ms = 1500; int rv = rev, sec = -1; bool other = flip; int[] pa = null, pb = null; var w = Stopwatch.StartNew();
        while (!stop && rv == rev)
        {
            var now = DateTime.Now; if (pa == null || m != 2 && now.Second != sec) { sec = now.Second; bool first = pa == null; pa = Full(a, m, s, now, other); pb = Full(b, m, s, now, other); if (first) w = Stopwatch.StartNew(); }
            float t = w.ElapsedMilliseconds / (float)ms; if (t >= 1) break; t = t * t * (3 - 2 * t);
            using (var x = Painter.Mix(pa, pb, 462, 1920, (int)(t * 256))) D92.Send(h, D92.Frame(Painter.Jpeg(x, 88)));
            Thread.Sleep(8);
        }
    }

    static void Worker()
    {
        // Zwei Programme gleichzeitig bringen das Display durcheinander, dann hilft nur noch das Kabel. Darum schreibt immer nur eins.
        var guard = new Mutex(false, "D92DisplayBelegt"); bool own = false; Extra.Physical(); string exErr = null; bool exOn = false; long nextGrab = 0, nextTry = 0; Rectangle exR = Rectangle.Empty;
        Akp.Start(); var s = new Stats(); s.StartGpu(); s.Sample();
        SafeFileHandle h = null; int len, sent = -1, seen = -1, idx = 0, frame = 0, bad = 0; string why;
        Picture pic = null; Bitmap back = null; Video vid = null; int lastMode = -1; Bitmap fadeA = null;
        int cur = mode, chosen = mode, pace = cycle; long nextView = cycle * 1000L; bool viewOnly = false;
        var clock = Stopwatch.StartNew(); long nextTick = 0, nextPic = 0, nextFrame = 0, nextOpen = 1500; // nach einem Update braucht das Display kurz Ruhe
        while (!stop)
        {
            try
            {
                long now = clock.ElapsedMilliseconds;
                if (h == null && now >= nextOpen)
                {
                    nextOpen = now + 1000;
                    if (!own) try { own = guard.WaitOne(0); } catch (AbandonedMutexException) { own = true; }
                    if (own) { h = Hid.Open(out len, out why); status = why; if (h != null) Log.Add("Display", Akp.Is(h) ? "verbunden (AJAZZ)" : Sp.T("verbunden", "connected")); } else status = Sp.T("Ein anderes Programm benutzt gerade das Display", "Another program is using the display right now");
                    if (h != null) { D92.Send(h, D92.Command("DIS")); sent = -1; nextFrame = 0; }
                }
                if (Lage.Hoch != Lage.Wunsch) { Lage.Hoch = Lage.Wunsch; rev++; if (plain != null) { plain.Dispose(); plain = null; } nextTick = 0; exOn = false; nextTry = 0; exR = Rectangle.Empty; } bool tick = now >= nextTick;
                if (tick)
                {
                    nextTick = now + 1020 - DateTime.Now.Millisecond; D92.Pro = D92.Bilder; D92.Bilder = 0; Akp.Pro = Akp.Bilder; Akp.Bilder = 0; s.Sample(); // genau zum Sekundenwechsel
                    if (h != null && !Akp.Is(h) && !Akp.Other) { D92.Send(h, D92.Command("CLE", 0, 0, (byte)'D', (byte)'C')); Thread.Sleep(300); h.Close(); h = null; Akp.Lost(); nextOpen = now + 300; if (exOn) { exOn = false; Leave(); } Log.Add("Display", "freigegeben"); }
                    if (Akp.Yield(h)) { h.Close(); h = null; Akp.Lost(); nextOpen = now + 300; }
                    if (h != null) D92.Send(h, D92.Command("CONNECT"));
                }
                if (h != null)
                {
                    if (Marks.Kick) { Marks.Kick = false; tick = true; }
                    if (tick) { RamPct = s.Ram; Game.Grad = s.GpuTemp > 0 ? s.GpuTemp : Sensors.Gpu; CheckDone(); Countdown.Tick(DateTime.Now); }
                    bool night = nightOn && mode != 7 && !Party.Full && IsNight(DateTime.Now); int b = Licht.An ? 100 : night ? nightLight : bright;
                    if (b == 0) { if (sent != 0) { D92.Send(h, D92.Command("HAN")); sent = 0; } }
                    else if (sent == 0) { D92.Send(h, D92.Command("DIS")); sent = -1; }
                    if (b != sent) { D92.Send(h, D92.Command("LIG", 0, 0, (byte)b)); sent = b; }
                    if (chosen != mode || pace != cycle || seen != rev) { chosen = cur = mode; pace = cycle; nextView = now + cycle * 1000L; }
                    else if (cycle > 0 && now >= nextView) { cur = NextView(cur); nextView = now + cycle * 1000L; }
                    int below = runde >= 0 ? runde : DateTime.Now < doneUntil ? 8 : autoPrint && Printer.Printing ? 5 : gameAuto && Game.Running ? 17 : cycle > 0 ? cur : mode, m = mode == 7 ? 7 : Party.Full ? 21 : Licht.An ? 29 : Auftakt.An(0) ? 26 : Alert.For(false) ? 20 : Tier.Da ? 23 : Tier.Ansicht(0, below, zOn && Akp.Both); string[] fs = files;
                    bool swap = seen != rev; if (m != lastMode) { lastMode = m; if (!swap) { swap = true; viewOnly = true; } }
                    if (swap) { nextFrame = 0; seen = rev; idx = viewOnly ? idx + 1 : 0; viewOnly = false; bad = 0; pic = null; if (vid != null) vid.Stop(); vid = null; if (back != null) back.Dispose(); back = null; tick = true; }
                    if (m != 7 && exOn) { exOn = false; Leave(); }
                    if (m == 7)
                    {
                        if (tick && now >= nextTry)
                        {
                            Rectangle q; if (!exOn || !Extra.Bounds(out q)) { exErr = Extra.Attach(Get("ExtraX", 0), Get("ExtraY", Below())); if (exErr == null) exOn = true; nextTry = now + 3000; Thread.Sleep(300); }
                            if (!Extra.Bounds(out exR)) exR = Rectangle.Empty;
                            if (exErr != null || exR.IsEmpty) Show(h, Painter.Note(exErr ?? Sp.T("Bildschirm wird angemeldet \u2026", "Registering screen \u2026"), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eSystem\u201c", "Click the eye next to the clock, then \u201cSystem\u201d on the left")));
                        }
                        if (exErr == null && !exR.IsEmpty && now >= nextGrab)
                        {
                            nextGrab = now + 45; Bitmap sh = null; try { sh = Extra.Grab(exR); } catch (System.ComponentModel.Win32Exception) { nextGrab = now + 500; } // z. B. bei gesperrtem PC
                            if (sh != null) Marks.Draw(sh, true); if (sh != null && tick) Preview(sh); if (sh != null) using (sh) using (var q = Painter.Rotate(sh, flip)) D92.Send(h, D92.Frame(Painter.Jpeg(q, 82)));
                        }
                    }
                    if (m == 2 || m == 3 || m == 6)
                    {
                        bool have = m == 2 ? pic != null || vid != null : back != null;
                        if (vid != null && vid.Error != null) { status = Sp.T("Video geht nicht: ", "Video doesn't work: ") + vid.Error; vid.Stop(); vid = null; have = false; bad++; idx++; }
                        if (fs.Length > 0 && bad < fs.Length && (!have || (fs.Length > 1 && (vid != null ? vid.Ended : now >= nextPic))))
                        {
                            if (have) idx++;
                            string file = fs[idx % fs.Length];
                            try
                            {
                                if (m == 2 && Video.Is(file)) { pic = null; if (vid != null) vid.Stop(); vid = new Video(file, whole, fs.Length == 1); }
                                else if (m == 2) { if (vid != null) vid.Stop(); vid = null; var np = Picture.Load(file, whole, flip, delegate { D92.Send(h, D92.Command("CONNECT")); }); var of = pic == null ? null : pic.Face; pic = np; frame = 0; nextFrame = 0; fadeA = of; }
                                else { var nb = m == 6 ? Picture.Still(file, whole, Tech.PicW, Tech.PicH) : Picture.Still(file, whole); fadeA = back; back = nb; }
                                if (vid == null) { bad = 0; status = Sp.T("Display verbunden", "Display connected"); }
                            }
                            catch { bad++; idx++; status = Sp.T("Bild geht nicht: ", "Picture doesn't work: ") + Path.GetFileName(file); }
                            if (fadeA != null)
                            {
                                var fa = fadeA; fadeA = null;
                                using (fa) Fade(h, fa, m == 2 ? (pic == null ? null : pic.Face) : back, m, s); tick = true;
                            }
                            nextPic = clock.ElapsedMilliseconds + every * 1000L;
                        }
                        if (m == 2 && vid != null)
                        {
                            var px = vid.Take();
                            if (px != null && (PrintInfo.On || Marks.Any)) using (var vb = Painter.Plain(px, Lage.W, Lage.H)) px = Painter.Pixels(PrintInfo.Badge(vb));
                            if (px != null) { bad = 0; status = Sp.T("Display verbunden", "Display connected"); using (var q = Painter.Rotate(px, Lage.W, Lage.H, flip)) D92.Send(h, D92.Frame(Painter.Jpeg(q, 72))); }
                        }
                        else if (m == 2 && pic != null)
                        {
                            // Einzelbild: neu bauen, sobald sich der Druckstatus aendert (bei GIFs nicht)
                            if (pic.Packets.Count == 1 && pic.Face != null && pic.Note != PrintInfo.Text + Marks.Key)
                            {
                                pic.Note = PrintInfo.Text + Marks.Key; nextFrame = 0;
                                using (var c = PrintInfo.Badge(new Bitmap(pic.Face))) using (var q = Painter.Rotate(c, flip)) pic.Packets[0] = D92.Frame(Painter.Jpeg(q, 90));
                            }
                            if (tick && pic.Face != null) Preview(pic.Face);
                            now = clock.ElapsedMilliseconds;
                            if (now >= nextFrame)
                            {
                                D92.Send(h, pic.Packets.Count > 1 && Marks.Any ? Marked(pic.Packets[frame], flip) : pic.Packets[frame]);
                                nextFrame = pic.Packets.Count > 1 ? Math.Max(now + pic.Delays[frame], clock.ElapsedMilliseconds + 5) : now + 5000;
                                frame = (frame + 1) % pic.Packets.Count;
                            }
                        }
                        else if (m == 2 && tick && (fs.Length == 0 || bad >= fs.Length))
                            Show(h, Painter.Note(fs.Length == 0 ? Sp.T("Noch kein Bild da", "No picture yet") : Sp.T("Das l\u00e4sst sich nicht zeigen", "This can't be shown"), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eInhalte\u201c", "Click the eye next to the clock, then \u201cContent\u201d on the left")));
                    }
                    shownView = m; bool deco = Party.Deco(m); if (!deco && plain != null) { plain.Dispose(); plain = null; }
                    if (m == 26 || m == 29 || m == 27 || m == 18 || m == 19 || m == 21 || m == 23 || m == 11 && Film.On || m == 1 && Look.UhrLebt || m == 4 && Himmel.On && Weather.Now != null && !Look.Simple) { if (now >= nextFrame) { nextFrame = now + (m == 26 ? 45 : 70); var nv = m == 26 ? Auftakt.Bild(0) : m == 1 ? Look.Uhr(DateTime.Now) : m == 4 ? Pages.Wetter(DateTime.Now) : m == 21 ? Party.Fire(DateTime.Now) : NewView(m, s); if (deco) using (var ng = Graphics.FromImage(nv)) Party.Paint(ng, DateTime.Now); Show(h, nv); } }
                    else if (tick && m != 2 && m != 7) { var nb = m >= 9 ? NewView(m, s) : m == 8 ? Pages.Fertig(doneJob, doneAt) : m == 6 ? Tech.Draw(s, DateTime.Now, back) : m == 4 ? Pages.Wetter(DateTime.Now) : m == 5 ? Pages.Drucker(DateTime.Now) : m == 1 ? Look.Uhr(DateTime.Now) : Painter.Draw(s, DateTime.Now, m == 3 ? back : null); if (deco) { if (plain != null) plain.Dispose(); plain = nb; } else Show(h, nb); }
                    // Feiertag: das Grundbild bleibt eine Sekunde stehen, nur die Teilchen bewegen sich
                    if (deco && plain != null && m != 18 && m != 19 && now >= nextFrame) { nextFrame = now + 80; Show(h, Party.Over(plain)); }
                    if (!Akp.Is(h)) StepZ(s, m, below, tick, night, clock.ElapsedMilliseconds);
                }
                else if (zOn && Akp.Mine)
                {
                    Akp.Solo(); if (Marks.Kick) { Marks.Kick = false; tick = true; } if (tick) { RamPct = s.Ram; CheckDone(); Countdown.Tick(DateTime.Now); }
                    StepZ(s, -1, -1, tick, nightOn && !Party.Full && IsNight(DateTime.Now), clock.ElapsedMilliseconds);
                }
            }
            catch (Exception e) { Lage.Override(null); zDraw = false; status = e.Message; Log.Add("Display", e); if (h != null) h.Close(); h = null; Akp.Lost(); nextOpen = clock.ElapsedMilliseconds + 1000; }
            Thread.Sleep(10);
        }
        Akp.End(); try { if (h != null) { D92.Send(h, D92.Command("CLE", 0, 0, (byte)'D', (byte)'C')); Thread.Sleep(300); h.Close(); Log.Add("Display", "sauber getrennt"); } } catch { }
        if (own) try { guard.ReleaseMutex(); } catch (ApplicationException) { }
        if (vid != null) vid.Stop(); ClearZ(); s.Stop(); if (exOn) Leave();
    }
    // Merkt sich, wo der Bildschirm in Windows angeordnet war, und meldet ihn ab.
    static void Leave()
    {
        try { Rectangle q; if (Extra.Bounds(out q)) { Set("ExtraX", q.X); Set("ExtraY", q.Y); } Extra.Detach(); } catch { }
    }
    static int Below() { return Screen.PrimaryScreen.Bounds.Bottom; }

    static Form Box(string title, int height)
    {
        var f = new Form(); f.Text = title; f.TopMost = true; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false;
        f.StartPosition = FormStartPosition.CenterScreen; f.AutoScaleMode = AutoScaleMode.None; f.ClientSize = new Size(480, height); f.Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel); f.BackColor = Stil.Karte; f.ForeColor = Stil.Text; Stil.Fenster(f); return f;
    }
    static void SetS(string n, string v) { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(n, v); }
    static string GetS(string n) { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? "" : k.GetValue(n) as string ?? ""; } catch { return ""; } }

    static void PickCycle()
    {
        bool z = Z; int nowSet = z ? zSet : cycleSet, nowSec = z ? zCycle : cycle;
        using (var f = Box(Sp.T("Ansicht automatisch wechseln", "Switch views automatically"), 466))
        {
            var l = new Label(); l.Text = Sp.T("Diese Ansichten abwechselnd zeigen:", "Take turns showing these views:"); l.SetBounds(16, 14, 450, 24); f.Controls.Add(l);
            var list = new CheckedListBox(); list.CheckOnClick = true; list.IntegralHeight = false; list.SetBounds(16, 42, 448, 270); f.Controls.Add(list);
            foreach (int v in Order) list.Items.Add(ViewNames[v], (nowSet & 1 << v) != 0);
            var l2 = new Label(); l2.Text = Sp.T("Wechseln alle:", "Switch every:"); l2.SetBounds(16, 329, 120, 24); f.Controls.Add(l2);
            int[] sec = { 0, 30, 60, 120, 180, 300, 600, 900 }; string[] txt = { Sp.T("Aus (nicht wechseln)", "Off (don't switch)"), Sp.T("30 Sekunden", "30 seconds"), Sp.T("1 Minute", "1 minute"), Sp.T("2 Minuten", "2 minutes"), Sp.T("3 Minuten", "3 minutes"), Sp.T("5 Minuten", "5 minutes"), Sp.T("10 Minuten", "10 minutes"), Sp.T("15 Minuten", "15 minutes") };
            var time = new Liste(); time.DropDownStyle = ComboBoxStyle.DropDownList; time.Items.AddRange(txt); time.SelectedIndex = Math.Max(0, Array.IndexOf(sec, nowSec == 0 && Get(z ? "AjazzWechsel" : "AutoWechsel", -1) < 0 ? 120 : nowSec)); time.SetBounds(146, 326, 220, 28); f.Controls.Add(time);
            var info = new Label(); info.Text = Sp.T("Ansichten ohne Daten werden \u00fcbersprungen, zum Beispiel Musik, wenn nichts l\u00e4uft.", "Views without data are skipped, for example Music when nothing is playing."); info.SetBounds(16, 366, 450, 44); f.Controls.Add(info);
            var ok = new Knopf(); ok.Text = Sp.T("Speichern", "Save"); ok.SetBounds(324, 420, 140, 32); f.Controls.Add(ok); f.AcceptButton = ok;
            ok.Click += delegate
            {
                int set = 0, n = 0; for (int i = 0; i < Order.Length; i++) if (list.GetItemChecked(i)) { set |= 1 << Order[i]; n++; }
                int c = sec[time.SelectedIndex]; if (c > 0 && n < 2) { info.Text = Sp.T("Bitte mindestens zwei Ansichten ankreuzen.", "Please tick at least two views."); return; }
                if (z) { zSet = set; zCycle = c; Set("AjazzAnsichten", set); Set("AjazzWechsel", c); zRev++; f.Close(); if (c > 0 && (set & 12) != 0 && zFiles.Length == 0) PickFiles(true); return; }
                cycleSet = set; cycle = c; Set("AutoAnsichten", set); Set("AutoWechsel", c); f.Close();
                if (c > 0 && (set & 12) != 0 && files.Length == 0) PickFiles();
            };
            f.ShowDialog();
        }
    }

    static void PickCity()
    {
        using (var f = Box(Sp.T("Ort f\u00fcr Wetter", "Location for the weather"), 300))
        {
            var hits = new List<string[]>();
            var l = new Label(); l.Text = Sp.T("Ort oder Postleitzahl, nur f\u00fcrs Wetter. Dann auf Suchen klicken:", "Town or postcode, only for the weather. Then click Search:"); l.SetBounds(16, 14, 450, 24); f.Controls.Add(l);
            var t = new TextBox(); t.SetBounds(16, 42, 330, 28); f.Controls.Add(t);
            var go = new Knopf(); go.Text = Sp.T("Suchen", "Search"); go.SetBounds(356, 40, 108, 30); f.Controls.Add(go);
            var list = new ListBox(); list.SetBounds(16, 82, 448, 160); f.Controls.Add(list);
            var ok = new Knopf(); ok.Text = Sp.T("\u00dcbernehmen", "Apply"); ok.SetBounds(324, 254, 140, 32); ok.Enabled = false; f.Controls.Add(ok); f.AcceptButton = go;
            go.Click += delegate
            {
                list.Items.Clear(); hits.Clear(); ok.Enabled = false; f.Cursor = Cursors.WaitCursor;
                try
                {
                    foreach (var o in Orte.Find(t.Text)) { hits.Add(new[] { o[0], o[1], o[2] }); list.Items.Add(o[3]); }
                    if (hits.Count > 0) { list.SelectedIndex = 0; ok.Enabled = true; } else list.Items.Add(Sp.T("Nichts gefunden", "Nothing found"));
                }
                catch (Exception e) { list.Items.Add(Sp.T("Das ging nicht: ", "That didn't work: ") + e.Message); }
                f.Cursor = Cursors.Default;
            };
            ok.Click += delegate
            {
                if (list.SelectedIndex < 0 || list.SelectedIndex >= hits.Count) return; var c = hits[list.SelectedIndex];
                SetS("Ort", c[0]); SetS("Breite", c[1]); SetS("Laenge", c[2]); Weather.Now = null; Weather.City = c[0]; Weather.Lon = c[2]; Weather.Lat = c[1]; Weather.Refresh = true; f.Close();
            };
            f.ShowDialog();
        }
    }
    static void SetupExtra()
    {
        using (var f = Box(Sp.T("4. Bildschirm einrichten (f\u00fcr Bastler)", "Set up 4th screen (for tinkerers)"), 620))
        {
            Action<string, int, int> txt = delegate(string t, int y, int h) { var l = new Label(); l.UseMnemonic = false; l.Text = t; l.SetBounds(16, y, 446, h); f.Controls.Add(l); };
            txt(Sp.T("Das musst du selbst einrichten. N\u00f6tig ist der fremde, kostenlose \u201eVirtual Display Driver\u201c. Er kommt nicht von Langblick, ist auf Englisch und noch eine Testversion. Langblick l\u00e4uft vollst\u00e4ndig ohne ihn. Mehr dazu steht in der Anleitung.", "You have to set this up yourself. It needs the free third-party \u201cVirtual Display Driver\u201d. It is not made by Langblick and is still a test version. Langblick works completely without it. The guide has more details."), 12, 110);
            var open = new Knopf(); open.Text = Sp.T("1. Download-Seite \u00f6ffnen", "1. Open download page"); open.SetBounds(16, 138, 300, 32); f.Controls.Add(open);
            txt(Sp.T("2. Unter \u201eAssets\u201c (= Dateien) \u201eVirtual Driver Control\u201c laden, falls n\u00f6tig entpacken und starten.", "2. Under \u201cAssets\u201d, download \u201cVirtual Driver Control\u201d, unzip it if necessary and start it."), 180, 44);
            txt(Sp.T("3. Links \u201eDashboard\u201c (= \u00dcbersicht), dann \u201eDownload & install\u201c (= laden und installieren) anklicken und die Windows-Frage mit Ja best\u00e4tigen. Warten, bis \u201eDriver online\u201c (= Treiber l\u00e4uft) da steht.", "3. Click \u201cDashboard\u201d on the left, then \u201cDownload & install\u201d, and answer Yes when Windows asks. Wait until it says \u201cDriver online\u201d."), 230, 84);
            txt(Sp.T("4. Eine eigene Aufl\u00f6sung anlegen (\u201ecustom resolution\u201c): Breite 1920, H\u00f6he 462, 60 Hz. Die Anzahl der Bildschirme (\u201edisplay count\u201c) bleibt auf 1.", "4. Create a custom resolution: width 1920, height 462, 60 Hz. Leave the display count at 1."), 320, 64);
            txt(Sp.T("5. Hier pr\u00fcfen. Danach im Men\u00fc \u201e4. Bildschirm\u201c anklicken. W\u00e4hlst du eine andere Ansicht, meldet sich der Bildschirm wieder ab.", "5. Check here. Then click \u201c4th screen\u201d in the menu. When you choose another view, the screen signs off again."), 390, 64);
            var ok = new Knopf(); ok.Text = Sp.T("Pr\u00fcfen", "Check"); ok.SetBounds(16, 462, 300, 32); f.Controls.Add(ok);
            var info = new Label(); info.SetBounds(16, 506, 446, 100); f.Controls.Add(info);
            open.Click += delegate { try { Process.Start("https://github.com/VirtualDrivers/Virtual-Display-Driver/releases/latest"); } catch (Exception e) { info.Text = e.Message; } };
            var man = new Knopf(); man.Text = Sp.T("Anleitung", "Guide"); man.SetBounds(330, 138, 132, 32); man.Click += delegate { Anleitung.Open(); }; f.Controls.Add(man);
            ok.Click += delegate { info.Text = Extra.Installed ? Sp.T("Super, der Treiber ist da! Jetzt im Men\u00fc \u201e4. Bildschirm\u201c anklicken.", "Great, the driver is there! Now click \u201c4th screen\u201d in the menu.") : Sp.T("Windows meldet den Treiber noch nicht. Steht im anderen Programm \u201eDriver online\u201c?", "Windows doesn't report the driver yet. Does the other program say \u201cDriver online\u201d?"); };
            f.ShowDialog();
        }
    }

    static void SetupTemp()
    {
        using (var d = new Dlg(Sp.T("CPU-Temperatur und FPS", "CPU temperature and FPS"), 430))
        {
            d.T(Sp.T("Langblick kann Temperatur und FPS in Spielen selbst messen, das Programm LibreHardwareMonitor brauchst du dann nicht mehr. Es wird beendet und aus dem Autostart genommen, sobald die eigene Messung l\u00e4uft.", "Langblick can measure temperature and game FPS itself, so you no longer need the program LibreHardwareMonitor. It will be closed and removed from startup as soon as Langblick's own measurement is running."), 12, 88);
            d.T(Sp.T("Windows fragt dabei einmal um Erlaubnis und nennt den Herausgeber unbekannt. Das ist normal, weil das Programm auf deinem PC gebaut wurde.", "Windows asks for permission once and calls the publisher unknown. That is normal, because the program was built on your PC."), 104, 66);
            d.B(Messdienst.Installed ? Sp.T("Neu einbauen", "Reinstall") : Sp.T("Einbauen", "Install"), 16, 178, 214, delegate { d.Run(Sp.T("Wird eingebaut, das dauert bis zu 20 Sekunden \u2026", "Installing, this takes up to 20 seconds \u2026"), delegate { return Messdienst.Ask(Application.ExecutablePath, true); }, delegate(string r) { d.Info.Text = r == "" ? Sp.T("Super, die Messung l\u00e4uft!", "Great, the measurement is running!") : r; }); });
            d.B(Sp.T("Ausbauen", "Remove"), 248, 178, 214, delegate { if (!Messdienst.Installed) { d.Info.Text = Sp.T("Es ist nichts eingebaut.", "Nothing is installed."); return; } d.Run(Sp.T("Wird entfernt \u2026", "Removing \u2026"), delegate { return Messdienst.Ask(Application.ExecutablePath, false); }, delegate(string r) { d.Info.Text = r == "" ? Sp.T("Der Messdienst ist entfernt.", "The sensor service has been removed.") : r; }); });
            d.T(Sp.T("Fehlt der Treiber PawnIO, hol ihn hier und installiere ihn. Die Seite ist auf Englisch, der Knopf hei\u00dft \u201eDownload\u201c.", "If the PawnIO driver is missing, get it here and install it. The button is called \u201cDownload\u201d."), 226, 46); d.B(Sp.T("PawnIO-Seite \u00f6ffnen", "Open PawnIO page"), 16, 278, 214, delegate { try { Process.Start("https://pawnio.eu/"); } catch (Exception e) { d.Info.Text = e.Message; } }); d.B(Sp.T("Schlie\u00dfen", "Close"), 342, 384, 120, delegate { d.F.Close(); }); d.F.ShowDialog();
        }
    }

    // Die Anmeldung wird mit dem Windows-Konto verschluesselt gespeichert.
    static void SaveToken(string t) { SetS("Cloud", t == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(t), null, DataProtectionScope.CurrentUser))); }
    static string LoadToken() { try { string t = GetS("Cloud"); return t == "" ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(t), null, DataProtectionScope.CurrentUser)); } catch { return ""; } }

    static void PickCloud()
    {
        using (var f = Box(Sp.T("3D-Drucker \u00fcber die Cloud verbinden", "Connect 3D printer through the cloud"), 470))
        {
            Action<string, int, int> txt = delegate(string t, int y, int h) { var l = new Label(); l.Text = t; l.SetBounds(16, y, 450, h); f.Controls.Add(l); };
            Func<string, int, Button> btn = delegate(string t, int y) { var b = new Knopf(); b.Text = t; b.SetBounds(16, y, 300, 32); f.Controls.Add(b); return b; };
            txt(Sp.T("1. Seite \u00f6ffnen und mit deinem Anycubic-Konto anmelden. Warte, bis du deine Dateien siehst.", "1. Open the page and sign in with your Anycubic account. Wait until you see your files."), 12, 42);
            var open = btn(Sp.T("Anycubic-Seite \u00f6ffnen", "Open Anycubic page"), 56);
            txt(Sp.T("2. Befehl kopieren. Dann auf der Anycubic-Seite F12 dr\u00fccken, oben auf \u201eKonsole\u201c klicken, unten mit Strg+V einf\u00fcgen und Enter dr\u00fccken.", "2. Copy the command. Then press F12 on the Anycubic page, click \u201cConsole\u201d at the top, paste at the bottom with Ctrl+V and press Enter."), 100, 64);
            var copy = btn(Sp.T("Befehl kopieren", "Copy command"), 166);
            txt(Sp.T("Der Browser warnt beim ersten Einf\u00fcgen. Tipp dann von Hand ein, was er dort verlangt, und f\u00fcg den Befehl nochmal ein.", "The browser shows a warning the first time you paste. Type what it asks for by hand, then paste the command again."), 204, 44);
            txt(Sp.T("3. Zur\u00fcck hierher und auf Verbinden klicken.", "3. Come back here and click Connect."), 262, 24);
            var ok = btn(Sp.T("Verbinden", "Connect"), 288); var info = new Label(); info.SetBounds(16, 328, 450, 48); f.Controls.Add(info);
            txt(Sp.T("Wichtig: Der Befehl kopiert deinen Anmelde-Schl\u00fcssel in die Zwischenablage. Gib ihn niemandem weiter, auch nicht im Chat. Er bleibt verschl\u00fcsselt auf diesem PC und geht nur an Anycubic. F\u00fcg in die Konsole nie Befehle ein, die dir jemand schickt.", "Important: the command copies your login key to the clipboard. Don't give it to anyone, not even in a chat. It stays encrypted on this PC and only goes to Anycubic. Never paste commands into the console that somebody sends you."), 380, 84);
            open.Click += delegate { try { Process.Start("https://cloud-universe.anycubic.com/file"); } catch (Exception e) { info.Text = e.Message; } };
            copy.Click += delegate { try { Clipboard.SetText("copy(localStorage['XX-Token'])"); info.Text = Sp.T("Befehl ist kopiert.", "Command copied."); } catch (Exception e) { info.Text = e.Message; } };
            ok.Click += delegate
            {
                string t = ""; try { t = Clipboard.GetText().Trim().Trim('"', '\''); } catch { }
                if (t.Length < 60 || t.IndexOf(' ') >= 0 || t.IndexOf('(') >= 0) { info.Text = Sp.T("In der Zwischenablage ist noch kein Schl\u00fcssel. Hast du den Befehl in der Konsole mit Enter best\u00e4tigt?", "There is no key in the clipboard yet. Did you confirm the command in the console with Enter?"); return; }
                f.Cursor = Cursors.WaitCursor; info.Text = Sp.T("Verbinde \u2026", "Connecting \u2026"); f.Update();
                string oh = Printer.Host, ot = CloudApi.Token; Printer.Host = ""; CloudApi.Token = t;
                try { CloudApi.Poll(t); }
                catch (Exception e) { Printer.Host = oh; CloudApi.Token = ot; info.Text = CloudApi.Explain(e); f.Cursor = Cursors.Default; return; }
                try { Clipboard.Clear(); } catch { }
                SaveToken(t); SetS("Drucker", ""); Printer.UseCloud(t); mode = 5; Set("Ansicht", 5); rev++; f.Cursor = Cursors.Default; f.Close();
            };
            f.ShowDialog();
        }
    }
    static void PickFiles() { PickFiles(false); }
    static void PickFiles(bool z)
    {
        using (var owner = new Form()) using (var d = new OpenFileDialog())
        {
            owner.TopMost = true; owner.ShowInTaskbar = false;
            d.Title = Sp.T("Bilder oder Videos ausw\u00e4hlen (mehrere mit gedr\u00fcckter Strg-Taste)", "Choose pictures or videos (hold Ctrl for several)"); d.Multiselect = true;
            d.Filter = Sp.T("Bilder, GIFs und Videos|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.tif;*.tiff;*.mp4;*.mov;*.wmv;*.avi;*.mkv;*.m4v", "Pictures, GIFs and videos|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.tif;*.tiff;*.mp4;*.mov;*.wmv;*.avi;*.mkv;*.m4v");
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            if (z) { zFiles = d.FileNames; using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("AjazzBilder", d.FileNames, RegistryValueKind.MultiString); if (zMode != 3 && zMode != 6) { zMode = 2; Set("AjazzAnsicht", 2); } zRev++; return; }
            files = d.FileNames;
            using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(Sp.T("Bilder", "Pictures"), d.FileNames, RegistryValueKind.MultiString);
            if (mode != 3 && mode != 6) { mode = 2; Set("Ansicht", 2); }
            rev++;
        }
    }

    static Icon MakeIcon()
    {
        using (var b = new Bitmap(32, 32)) using (var g = Graphics.FromImage(b))
        {
            g.FillRectangle(Brushes.DodgerBlue, 0, 8, 32, 16);
            using (var p = new Pen(Color.White, 3)) g.DrawLines(p, new[] { new Point(3, 19), new Point(11, 13), new Point(18, 19), new Point(29, 12) });
            return Icon.FromHandle(b.GetHicon());
        }
    }

    [STAThread]
    static void Main(string[] a)
    {
        if (a.Length == 1 && a[0] == "--smiley-test") Environment.Exit(Smiley.Test());
        if (a.Length >= 2 && a[1] == "--still" && (a[0] == "--installieren" || a[0] == "--update")) { Setup.Still(); return; }
        if (a.Length == 1 && Messdienst.Command(a[0])) return;
        // Heisst die Datei "...Setup...", ist sie das Installationsprogramm. Setup, Programm und Entfernen sind dieselbe Datei, so gilt eine Signatur fuer alles.
        if ((a.Length == 0 || a[0] == "--update") && Path.GetFileName(Application.ExecutablePath).IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            bool only; using (var one = new Mutex(true, "LangblickSetup", out only)) { Application.EnableVisualStyles(); if (only) Application.Run(Setup.InstallForm(a.Length > 0)); else MessageBox.Show(Sp.T("Das Installationsfenster ist schon offen. Bitte dort weitermachen.", "The setup window is already open. Please continue there."), "Langblick"); } return;
        }
        if (a.Length >= 1 && (a[0] == "--installieren" || a[0] == "--entfernen")) { Application.EnableVisualStyles(); Application.Run(a[0] == "--entfernen" ? Setup.RemoveForm() : Setup.InstallForm(a.Length > 1 && a[1] == "--update")); return; }
        // Das Setup beendet ein laufendes Programm hierueber sauber, damit sich auch der 4. Bildschirm abmeldet.
        var quit = new EventWaitHandle(false, EventResetMode.AutoReset, "LangblickBeenden"); var open = new EventWaitHandle(false, EventResetMode.AutoReset, "LangblickFenster");
        bool first; var mutex = new Mutex(true, "Langblick", out first);
        if (a.Length == 1 && a[0] == "--beenden") { if (!first) quit.Set(); return; }
if (!first) { open.Set(); return; }
        Application.EnableVisualStyles(); Zurueck.Wache(); quit.Reset(); open.Reset(); bool neu = Store.S("NeuAb", "") != ""; bool fresh = Fresh || Store.B("HilfeOffen", false); Store.SetB("HilfeOffen", false); try { File.Delete(Path.Combine(Setup.Data, "neu.exe")); } catch (Exception) { } if (a.Length >= 1 && a[0] == "--fenster") open.Set(); var qt = new System.Windows.Forms.Timer(); qt.Interval = 300; qt.Tick += delegate { if (quit.WaitOne(0)) Application.Exit(); else if (Klang.Laeuft) return; else if (fresh) { fresh = false; open.Reset(); Guide(); } else if (open.WaitOne(0)) { if (neu) { neu = false; string na = Store.S("NeuAb", ""); Store.SetS("NeuAb", ""); ZeigNeues(na); } else OpenSettings(); } }; qt.Start();
        bright = Math.Max(5, Math.Min(100, Get("Helligkeit", 80))); flip = Get("Gedreht", 0) == 1; Lage.Hoch = Lage.Wunsch = Get("Hochkant", 0) == 1;
        mode = Get("Ansicht", 0); if (mode != 7 && !Order2.Contains(mode)) mode = 9; every = Math.Max(5, Get("Wechsel", 30)); whole = Get("GanzesBild", 0) == 1;
        try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var f = k == null ? null : k.GetValue("Bilder") as string[]; if (f != null) files = f; } } catch { }
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
        autoPrint = Get("DruckerAutomatisch", 0) == 1; Weather.City = GetS("Ort"); Weather.Lon = GetS("Laenge"); Weather.Lat = GetS("Breite");
        Printer.LoadMake(); Printer.Host = GetS("Drucker"); CloudApi.Token = LoadToken(); Printer.Unit = Get("DruckerZeit", 0); Printer.UnitFound = delegate(int u) { Set("DruckerZeit", u); };
        foreach (ThreadStart loop in new ThreadStart[] { Weather.Loop, Printer.Loop, Sensors.Loop }) { var bg = new Thread(loop); bg.IsBackground = true; bg.Start(); }
        Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Log.Add("Fenster", e.Exception.ToString()); }; AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { Log.Add("Absturz", Convert.ToString(e.ExceptionObject)); };
        Smiley.Begin2(); StartServices(); HotKey.Apply();
        var menu = new ContextMenuStrip();
        var st = new ToolStripMenuItem(status); st.Enabled = false; menu.Items.Add(st); var ein = new ToolStripMenuItem(Sp.T("Einstellungen \u2026", "Settings \u2026")); ein.Font = new Font(ein.Font, FontStyle.Bold); ein.Click += delegate { OpenSettings(); }; menu.Items.Add(ein); menu.Items.Add(new ToolStripSeparator());
        var views = new List<ToolStripMenuItem>(); 
        foreach (var gr in Gruppen)
        {
            var top = new ToolStripMenuItem(gr.Name); menu.Items.Add(top); foreach (int id in gr.Views) { int w = id; var it = new ToolStripMenuItem(ViewNames[w]); it.Tag = w; views.Add(it); top.DropDownItems.Add(it); it.Click += delegate { Choose(w); }; }
        }
        LoadZ(); TrayZ(menu); cycle = Math.Max(0, Get("AutoWechsel", 0)); cycleSet = Get("AutoAnsichten", cycleSet) & ~(1 << 10 | 1 << 13); Tech.Theme = Get("Farbe", 0); Tech.Own = Get("FarbeEigen", Tech.Own); soft = Get("Weich", 1) == 1;
        doneOn = Get("DruckFertig", 1) == 1; nightOn = Get("Nacht", 0) == 1; nightFrom = Get("NachtVon", 22); nightTo = Get("NachtBis", 7); nightLight = Get("NachtHell", 10);
        menu.Items.Add(new ToolStripSeparator()); var mi = new ToolStripMenuItem(Sp.T("Mikro stumm", "Mute mic")); mi.Click += delegate { Mic.Flip(); }; menu.Items.Add(mi); var mu = new ToolStripMenuItem(Sp.T("M\u00fclltonne steht drau\u00dfen", "The bin is out")); mu.Click += delegate { Muell.Finish(); }; menu.Items.Add(mu); menu.Opening += delegate { mi.Checked = Mic.Muted; mi.Enabled = Mic.Found; mu.Visible = Muell.Due(DateTime.Now) != ""; }; menu.Items.Add(Sp.T("Display drehen", "Rotate display"), null, delegate { Turn(); }); var sm = new ToolStripMenuItem(Sp.T("Haustier streicheln", "Stroke pet")); sm.Click += delegate { Tier.Pet(); }; menu.Items.Add(sm); menu.Opening += delegate { sm.Visible = Showing(23); }; var um = new ToolStripMenuItem("Update"); um.Font = new Font(um.Font, FontStyle.Bold); um.Click += delegate { Update.Go(); }; menu.Items.Insert(2, um); menu.Opening += delegate { um.Visible = Update.Ready != ""; um.Text = Sp.T("Update auf ", "Install update ") + Update.Ready + Sp.T(" installieren", ""); };
        var icon = new NotifyIcon(); try { icon.Icon = Symbol.Tray(); } catch { icon.Icon = MakeIcon(); } icon.Text = "Langblick"; icon.ContextMenuStrip = menu; icon.Visible = true; Update.Watch(icon); icon.BalloonTipClicked += delegate { if (Selbst.Geklickt()) { neu = false; string na = Store.S("NeuAb", ""); Store.SetS("NeuAb", ""); ZeigNeues(na); } }; icon.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenSettings(); };
        menu.Opening += delegate
        {
            st.Text = status; for (int i = 0; i < views.Count; i++) views[i].Checked = (int)views[i].Tag == mode;
        };
        var ms = new System.Windows.Forms.Timer(); ms.Interval = 250; ms.Tick += delegate { try { Schild.Tick(); Leuchtrand.Tick(); Selbst.Tick(icon); } catch (Exception e) { Log.Add("Schild", e); ms.Stop(); } }; ms.Start(); var th = new Thread(Worker); th.IsBackground = true; th.Start();
        // Startet Windows das Programm, bleiben Monitor und Ton aus. Aeltere Eintraege im Autostart kennen das noch nicht
        try { if (Autostart) Autostart = true; } catch (Exception e) { Log.Add("Autostart", e); } if (!a.Contains("--still")) Klang.Start();
        menu.Items.Add(Sp.T("Anleitung", "Guide"), null, delegate { Anleitung.Open(); }); menu.Items.Add(Sp.T("Beenden", "Exit"), null, delegate { Application.Exit(); });
        var tm = new System.Windows.Forms.Timer(); tm.Interval = 5000;
        tm.Tick += delegate { tm.Stop(); icon.ShowBalloonTip(5000, "Langblick", status, ToolTipIcon.Info); }; tm.Start();
        Application.Run();
        Zurueck.Gut(); stop = true; Jahr.Speichern(); Phone.Stop(); th.Join(3000); icon.Visible = false; mutex.ReleaseMutex(); mutex.Close(); if (Restart) Process.Start(Application.ExecutablePath, "--fenster --still");
    }

}
