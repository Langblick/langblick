// Eingebauter Messdienst: liest CPU, Grafikkarte und Luefter ueber die freie Bibliothek LibreHardwareMonitorLib (MPL 2.0).
// Dafuer braucht Windows Administratorrechte. Deshalb liegt der Dienst im geschuetzten Programme-Ordner und startet als eigene Aufgabe,
// waehrend Langblick selbst ohne besondere Rechte laeuft.
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Zaehlt die Bilder pro Sekunde eines Spiels. Windows meldet jedes ausgegebene Bild selbst (Ereignisse von DXGI und Direct3D 9),
// hier wird nur mitgelesen: Das Spiel wird weder veraendert noch angefasst. Laeuft im Messdienst und nur solange ein Spiel laeuft.
static class Bildzaehler
{
    const string Name = "Langblick FPS"; static readonly Guid Dxgi = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9"), D9 = new Guid("783ACA0A-790E-4D7F-8451-AA850511C6B9");
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate void Ruf(IntPtr rec);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int StartTraceW(out ulong h, string name, IntPtr p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int ControlTraceW(ulong h, string name, IntPtr p, uint code);
    [DllImport("advapi32.dll")] static extern int EnableTraceEx2(ulong h, ref Guid g, uint code, byte level, ulong any, ulong all, uint wait, IntPtr p);
    [DllImport("advapi32.dll", SetLastError = true)] static extern ulong OpenTraceW(IntPtr log);
    [DllImport("advapi32.dll")] static extern int ProcessTrace(ulong[] h, uint n, IntPtr from, IntPtr to);
    [DllImport("advapi32.dll")] static extern int CloseTrace(ulong h);
    static readonly Ruf ruf = Bild; static readonly object tor = new object(); static bool an; static DateTime gefragt; static string stand = "aus";
    static readonly Dictionary<string, Queue<long>> zeiten = new Dictionary<string, Queue<long>>();

    static IntPtr Leer(int n) { IntPtr p = Marshal.AllocHGlobal(n); for (int i = 0; i < n; i++) Marshal.WriteByte(p, i, 0); return p; }
    static IntPtr Plan()
    {
        IntPtr p = Leer(1144); Marshal.WriteInt32(p, 0, 1144); Marshal.WriteInt32(p, 40, 1); Marshal.WriteInt32(p, 44, 0x20000);
        Marshal.WriteInt32(p, 48, 64); Marshal.WriteInt32(p, 52, 4); Marshal.WriteInt32(p, 56, 32); Marshal.WriteInt32(p, 64, 0x100); Marshal.WriteInt32(p, 68, 1); Marshal.WriteInt32(p, 116, 120); return p;
    }
    public static void Stop() { if (IntPtr.Size != 8) return; IntPtr p = Plan(); try { ControlTraceW(0, Name, p, 1); } finally { Marshal.FreeHGlobal(p); } }
    static int An(ulong h, Guid g, params short[] ids)
    {
        IntPtr f = Leer(4 + 2 * ids.Length), d = Leer(16), q = Leer(48);
        try
        {
            Marshal.WriteByte(f, 0, 1); Marshal.WriteInt16(f, 2, (short)ids.Length); for (int i = 0; i < ids.Length; i++) Marshal.WriteInt16(f, 4 + 2 * i, ids[i]);
            Marshal.WriteInt64(d, 0, f.ToInt64()); Marshal.WriteInt32(d, 8, 4 + 2 * ids.Length); Marshal.WriteInt32(d, 12, unchecked((int)0x80000200)); Marshal.WriteInt32(q, 0, 2); Marshal.WriteIntPtr(q, 32, d); Marshal.WriteInt32(q, 40, 1);
            int r = EnableTraceEx2(h, ref g, 1, 5, 0, 0, 0, q); return r == 0 ? 0 : EnableTraceEx2(h, ref g, 1, 5, 0, 0, 0, IntPtr.Zero);
        }
        finally { Marshal.FreeHGlobal(f); Marshal.FreeHGlobal(d); Marshal.FreeHGlobal(q); }
    }
    static void Bild(IntPtr e)
    {
        try
        {
            int id = (ushort)Marshal.ReadInt16(e, 40); int g = Marshal.ReadInt32(e, 24); bool neun = g == 0x783ACA0A; if (!neun && g != unchecked((int)0xCA11C036) || !(neun ? id == 1 : id == 42 || id == 55)) return;
            long kette = 0; int n = (ushort)Marshal.ReadInt16(e, 86); IntPtr u = Marshal.ReadIntPtr(e, 96); if (u != IntPtr.Zero && n >= 8) kette = Marshal.ReadInt64(u); if (id == 42 && n >= 12 && (Marshal.ReadInt32(u, 8) & 1) != 0) return; // nur eine Probe, kein Bild
            Zaehl(Marshal.ReadInt32(e, 12), id, kette, Marshal.ReadInt64(e, 16));
        }
        catch (Exception) { }
    }
    public static void Zaehl(int pid, int id, long kette, long zeit)
    {
        lock (zeiten) { string k = pid + " " + id + " " + kette; Queue<long> q; if (!zeiten.TryGetValue(k, out q)) { if (zeiten.Count > 300) zeiten.Clear(); zeiten[k] = q = new Queue<long>(); } q.Enqueue(zeit); while (q.Count > 2000 || q.Count > 0 && zeit - q.Peek() > 10000000) q.Dequeue(); }
    }
    // Eine Zeile je Programm: Nummer und Bilder pro Sekunde
    public static string Liste(long jetzt)
    {
        var best = new Dictionary<int, double>();
        lock (zeiten) foreach (string k in zeiten.Keys.ToArray())
        {
            var a = zeiten[k].ToArray(); if (a.Length == 0 || jetzt - a[a.Length - 1] > 40000000) { zeiten.Remove(k); continue; } if (a.Length < 2 || a[a.Length - 1] <= a[0]) continue;
            double f = (a.Length - 1) * 10000000.0 / (a[a.Length - 1] - a[0]); int p = int.Parse(k.Split(' ')[0]); double x; if (!best.TryGetValue(p, out x) || f > x) best[p] = f;
        }
        return string.Concat(best.Select(delegate(KeyValuePair<int, double> b) { return b.Key + " " + b.Value.ToString("0.0", CultureInfo.InvariantCulture) + "\n"; }).ToArray());
    }
    public static string Antwort()
    {
        lock (tor) { gefragt = DateTime.UtcNow; if (!an) { an = true; var t = new Thread(Lauf); t.IsBackground = true; t.Start(); } }
        return "FPS1 " + stand + "\n" + Liste(DateTime.UtcNow.ToFileTimeUtc());
    }
    static void Lauf()
    {
        IntPtr p = IntPtr.Zero, l = IntPtr.Zero, n = IntPtr.Zero; ulong h = 0;
        try
        {
            if (IntPtr.Size != 8) { stand = "nur mit 64-Bit-Windows"; Thread.Sleep(60000); return; }
            Stop(); p = Plan(); int r = StartTraceW(out h, Name, p); if (r != 0) { stand = "Start " + r; Thread.Sleep(20000); return; }
            int a = An(h, Dxgi, 42, 55), b = An(h, D9, 1); if (a != 0 && b != 0) { stand = "Quelle " + a + "/" + b; Thread.Sleep(20000); return; }
            n = Marshal.StringToHGlobalUni(Name); l = Leer(448); Marshal.WriteIntPtr(l, 8, n); Marshal.WriteInt32(l, 28, 0x10000100); Marshal.WriteIntPtr(l, 424, Marshal.GetFunctionPointerForDelegate(ruf));
            ulong o = OpenTraceW(l); if (o == ulong.MaxValue) { stand = "Lesen " + Marshal.GetLastWin32Error(); Thread.Sleep(20000); return; } stand = "ok";
            // Fragt 15 Sekunden lang niemand mehr, ist das Spiel zu Ende: Sitzung beenden, dann kehrt ProcessTrace zurueck
            var w = new Thread(delegate() { while (true) { Thread.Sleep(2000); lock (tor) if ((DateTime.UtcNow - gefragt).TotalSeconds > 15) break; } Stop(); }); w.IsBackground = true; w.Start();
            r = ProcessTrace(new[] { o }, 1, IntPtr.Zero, IntPtr.Zero); CloseTrace(o); stand = r == 0 ? "aus" : "Ende " + r; if (r != 0) Thread.Sleep(20000);
        }
        catch (Exception e) { stand = e.GetType().Name; Thread.Sleep(20000); }
        finally { try { if (h != 0) Stop(); } catch (Exception) { } foreach (IntPtr x in new[] { p, l, n }) if (x != IntPtr.Zero) Marshal.FreeHGlobal(x); lock (zeiten) zeiten.Clear(); lock (tor) an = false; }
    }
}

static class Messdienst
{
    public const int Port = 8086; const string Task = "Langblick Temperatur";
    static string Dir { get { string p = Environment.GetEnvironmentVariable("ProgramW6432"); return Path.Combine(string.IsNullOrEmpty(p) ? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) : p, "Langblick Temperatur"); } } static string Exe { get { return Path.Combine(Dir, "LangblickSensor.exe"); } }
    public static bool Installed { get { return File.Exists(Exe); } }

    // ---- Der Dienst selbst (--sensor) ----
    static object Prop(Type t, object o, string n) { return t.GetProperty(n).GetValue(o, null); }
    public static string Json(object computer, Assembly lib)
    {
        var hw = lib.GetType("LibreHardwareMonitor.Hardware.IHardware", true); var se = lib.GetType("LibreHardwareMonitor.Hardware.ISensor", true); var b = new StringBuilder("{\"Children\":["); int n = 0; Action<object> walk = null;
        walk = delegate(object h)
        {
            try { hw.GetMethod("Update").Invoke(h, null); } catch (Exception) { return; }
            foreach (object s in (IEnumerable)Prop(hw, h, "Sensors"))
            {
                string type = Prop(se, s, "SensorType").ToString(); object v = Prop(se, s, "Value"); if (v == null || type != "Temperature" && type != "Fan") continue; float f = (float)v; if (float.IsNaN(f) || float.IsInfinity(f)) continue;
                b.Append(n++ > 0 ? "," : "").Append("{\"Text\":\"").Append(Esc(Convert.ToString(Prop(se, s, "Name")))).Append("\",\"SensorId\":\"").Append(Esc(Convert.ToString(Prop(se, s, "Identifier")))).Append("\",\"Type\":\"").Append(type).Append("\",\"RawValue\":").Append(f.ToString("0.0", CultureInfo.InvariantCulture)).Append("}");
            }
            foreach (object k in (IEnumerable)Prop(hw, h, "SubHardware")) walk(k);
        };
        foreach (object h in ((IEnumerable)Prop(computer.GetType(), computer, "Hardware")).Cast<object>().ToArray()) walk(h); return b.Append("]}").ToString();
    }
    static string Esc(string s) { return new string(s.Where(delegate(char c) { return c >= ' ' && c != '"' && c != '\\' && c < 127; }).ToArray()); }
    public static object Open(string dir, out Assembly lib)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object o, ResolveEventArgs e) { string p = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
        lib = Assembly.LoadFrom(Path.Combine(dir, "LibreHardwareMonitorLib.dll")); var t = lib.GetType("LibreHardwareMonitor.Hardware.Computer", true); object c = Activator.CreateInstance(t); foreach (string p in new[] { "IsCpuEnabled", "IsGpuEnabled", "IsMotherboardEnabled" }) t.GetProperty(p).SetValue(c, true, null); t.GetMethod("Open", Type.EmptyTypes).Invoke(c, null); return c;
    }
    public static void Serve(string dir)
    {
        bool first; using (var mx = new Mutex(true, "LangblickSensor", out first))
        {
            if (!first) return; var l = new TcpListener(IPAddress.Loopback, Port); l.Start(4); Assembly lib; object c = Open(dir, out lib); string text = Json(c, lib); DateTime at = DateTime.Now;
            while (true) try
            {
                using (var k = l.AcceptTcpClient())
                {
                    k.ReceiveTimeout = k.SendTimeout = 2000; var s = k.GetStream(); var buf = new byte[2048]; int got = s.Read(buf, 0, buf.Length); bool fps = Encoding.ASCII.GetString(buf, 0, got).StartsWith("GET /fps "); if (!fps && ((DateTime.Now - at).TotalMilliseconds > 900 || DateTime.Now < at)) { text = Json(c, lib); at = DateTime.Now; }
                    var d = Encoding.UTF8.GetBytes(fps ? Bildzaehler.Antwort() : text); var h = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + d.Length + "\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(d, 0, d.Length);
                }
            }
            catch (IOException) { } catch (SocketException) { Thread.Sleep(200); }
        }
    }

    // ---- Einbau und Ausbau, laufen einmalig mit Administratorrechten ----
    public static void Unpack(string dir)
    {
        using (var z = new BinaryReader(new GZipStream(new MemoryStream(Convert.FromBase64String(string.Concat(Lhm.Data))), CompressionMode.Decompress))) for (int n = z.ReadInt32(); n > 0; n--) { string f = Path.GetFileName(z.ReadString()); File.WriteAllBytes(Path.Combine(dir, f), z.ReadBytes(z.ReadInt32())); }
    }
    static int Run(string exe, string args) { var p = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe), args); p.UseShellExecute = false; p.CreateNoWindow = true; using (var r = Process.Start(p)) { r.WaitForExit(20000); return r.HasExited ? r.ExitCode : -1; } }
    public static string Xml(string user, string exe)
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Description>Liest die Temperaturen f\u00fcr Langblick</Description></RegistrationInfo><Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + user + "</UserId></LogonTrigger></Triggers><Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals><Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><RestartOnFailure><Interval>PT1M</Interval><Count>3</Count></RestartOnFailure></Settings><Actions Context=\"Author\"><Exec><Command>" + System.Security.SecurityElement.Escape(exe) + "</Command><Arguments>--sensor</Arguments></Exec></Actions></Task>";
    }
    static void Halt()
    {
        Run("schtasks.exe", "/end /tn \"" + Task + "\""); foreach (var p in Process.GetProcessesByName("LangblickSensor")) try { p.Kill(); p.WaitForExit(4000); } catch (Exception) { } try { Bildzaehler.Stop(); } catch (Exception) { }
    }
    // 0 = Temperatur da, 2 = laeuft, aber ohne CPU-Wert, 1 = Fehler
    public static int Build()
    {
        try
        {
            Halt(); Directory.CreateDirectory(Dir); Unpack(Dir); File.Copy(Application.ExecutablePath, Exe, true); string x = Path.Combine(Dir, "aufgabe.xml"); File.WriteAllText(x, Xml(WindowsIdentity.GetCurrent().User.Value, Exe), Encoding.Unicode);
            if (Run("schtasks.exe", "/create /f /tn \"" + Task + "\" /xml \"" + x + "\"") != 0) throw new Exception(Sp.T("Die Windows-Aufgabe lie\u00df sich nicht anlegen.", "The Windows task could not be created.")); File.Delete(x); Run("schtasks.exe", "/run /tn \"" + Task + "\"");
            bool answer = false; for (int i = 0; i < 30; i++) { Thread.Sleep(500); try { Sensors.Read(Port); answer = true; if (Sensors.Cpu > 0) break; } catch (Exception) { } }
            if (Sensors.Cpu > 0) { Retire(); return 0; } if (!answer) throw new Exception(Sp.T("Der Messdienst antwortet nicht.", "The sensor service isn't responding.")); return 2;
        }
        catch (Exception e) { Log.Add("Messdienst", e); return 1; }
    }
    // Das alte Extra-Programm wird erst abgeloest, wenn der eigene Dienst nachweislich misst. Geloescht werden keine Dateien.
    static void Retire()
    {
        try
        {
            foreach (var p in Process.GetProcessesByName("LibreHardwareMonitor")) try { p.CloseMainWindow(); if (!p.WaitForExit(2000)) p.Kill(); } catch (Exception) { }
            Run("schtasks.exe", "/delete /f /tn \"LibreHardwareMonitor\""); using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) if (k != null) k.DeleteValue("LibreHardwareMonitor", false);
        }
        catch (Exception e) { Log.Add("Messdienst", e); }
    }
    public static int Tear()
    {
        try
        {
            Halt(); Run("schtasks.exe", "/delete /f /tn \"" + Task + "\""); if (!Directory.Exists(Dir)) return 0;
            foreach (string f in Directory.GetFiles(Dir)) for (int i = 0; ; i++) try { File.Delete(f); break; } catch (Exception) { if (i > 8) throw; Thread.Sleep(400); } Directory.Delete(Dir); return 0;
        }
        catch (Exception e) { Log.Add("Messdienst", e); return 1; }
    }
    // Fragt ueber Windows nach der Erlaubnis und liefert einen Text; leer = alles gut
    public static string Ask(string exe, bool build)
    {
        try
        {
            var p = new ProcessStartInfo(exe, build ? "--sensor-einbauen" : "--sensor-weg"); p.UseShellExecute = true; p.Verb = "runas"; using (var r = Process.Start(p)) { if (!r.WaitForExit(90000)) return Sp.T("Das dauert zu lange. Bitte den PC neu starten und noch einmal versuchen.", "This is taking too long. Please restart the PC and try again."); if (r.ExitCode == 0) return ""; if (r.ExitCode == 2) return Sp.T("Der Messdienst l\u00e4uft, bekommt aber keine CPU-Temperatur. Meist fehlt der Treiber PawnIO.", "The sensor service is running but gets no CPU temperature. Usually the PawnIO driver is missing."); return build ? Sp.T("Der Messdienst lie\u00df sich nicht einbauen. Klick unter System auf \u201eFehler melden\u201c und melde es auf der Projektseite.", "The sensor service could not be installed. Click \u201cReport a problem\u201d under System and report it on the project page.") : Sp.T("Der Messdienst lie\u00df sich nicht ganz entfernen.", "The sensor service could not be removed completely."); }
        }
        catch (Win32Exception e) { return e.NativeErrorCode == 1223 ? Sp.T("Ohne deine Erlaubnis bleibt die Temperatur, wie sie war.", "Without your permission the temperature stays as it was.") : e.Message; }
    }
    public static bool Command(string a)
    {
        if (a == "--sensor") { try { Serve(AppDomain.CurrentDomain.BaseDirectory); } catch (Exception e) { Log.Add("Messdienst", e.InnerException ?? e); Environment.Exit(1); } return true; }
        if (a == "--sensor-einbauen") Environment.Exit(Build()); if (a == "--sensor-weg") Environment.Exit(Tear()); return false;
    }
}
