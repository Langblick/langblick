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
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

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
                    k.ReceiveTimeout = k.SendTimeout = 2000; var s = k.GetStream(); var buf = new byte[2048]; s.Read(buf, 0, buf.Length); if ((DateTime.Now - at).TotalMilliseconds > 900 || DateTime.Now < at) { text = Json(c, lib); at = DateTime.Now; }
                    var d = Encoding.UTF8.GetBytes(text); var h = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + d.Length + "\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(d, 0, d.Length);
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
        Run("schtasks.exe", "/end /tn \"" + Task + "\""); foreach (var p in Process.GetProcessesByName("LangblickSensor")) try { p.Kill(); p.WaitForExit(4000); } catch (Exception) { }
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
            var p = new ProcessStartInfo(exe, build ? "--sensor-einbauen" : "--sensor-weg"); p.UseShellExecute = true; p.Verb = "runas"; using (var r = Process.Start(p)) { if (!r.WaitForExit(90000)) return Sp.T("Das dauert zu lange. Bitte den PC neu starten und noch einmal versuchen.", "This is taking too long. Please restart the PC and try again."); if (r.ExitCode == 0) return ""; if (r.ExitCode == 2) return Sp.T("Der Messdienst l\u00e4uft, bekommt aber keine CPU-Temperatur. Meist fehlt der Treiber PawnIO.", "The sensor service is running but gets no CPU temperature. Usually the PawnIO driver is missing."); return build ? Sp.T("Der Messdienst lie\u00df sich nicht einbauen. Klick unter System auf \u201eDiagnose kopieren\u201c und melde es auf der Projektseite.", "The sensor service could not be installed. Click \u201cCopy diagnostics\u201d under System and report it on the project page.") : Sp.T("Der Messdienst lie\u00df sich nicht ganz entfernen.", "The sensor service could not be removed completely."); }
        }
        catch (Win32Exception e) { return e.NativeErrorCode == 1223 ? Sp.T("Ohne deine Erlaubnis bleibt die Temperatur, wie sie war.", "Without your permission the temperature stays as it was.") : e.Message; }
    }
    public static bool Command(string a)
    {
        if (a == "--sensor") { try { Serve(AppDomain.CurrentDomain.BaseDirectory); } catch (Exception e) { Log.Add("Messdienst", e.InnerException ?? e); Environment.Exit(1); } return true; }
        if (a == "--sensor-einbauen") Environment.Exit(Build()); if (a == "--sensor-weg") Environment.Exit(Tear()); return false;
    }
}
