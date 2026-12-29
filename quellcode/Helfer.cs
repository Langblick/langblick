// Regen-Warnung (15-Minuten-Vorhersage) und "Was bremst?" (welche Programme CPU und Speicher brauchen).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;

static class Schauer
{
    public class Slot { public DateTime From; public double Wet; public bool Snow; } static volatile List<Slot> slots = new List<Slot>(); static DateTime got = DateTime.MinValue; public static volatile string Error = "";
    public static List<Slot> Parse(string json)
    {
        var m = Net.D(Net.Json(json), "minutely_15"); var t = (object[])Net.V(m, "time"); var p = (object[])Net.V(m, "precipitation"); var s = Net.V(m, "snowfall") as object[]; var l = new List<Slot>();
        // Die Menge gilt jeweils fuer die 15 Minuten davor
        for (int i = 0; i < t.Length; i++) { double mm = p[i] == null ? 0 : Net.N(p[i]), sn = s == null || s[i] == null ? 0 : Net.N(s[i]); l.Add(new Slot { From = DateTime.ParseExact((string)t[i], "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture).AddMinutes(-15), Wet = Math.Max(mm, sn), Snow = sn > 0 && sn >= mm * 0.5 }); } return l;
    }
    static bool Wet(Slot s) { return s.Wet >= 0.1; }
    // Minuten bis zum naechsten Regen: 0 = regnet jetzt, -1 = trocken. "end" = wann es wieder aufhoert (Minimum, falls die Vorhersage dort endet)
    public static int In(List<Slot> l, DateTime now, out bool snow, out DateTime end, out bool open)
    {
        snow = false; end = now; open = false; int i = l.FindIndex(delegate(Slot s) { return s.From.AddMinutes(15) > now; }); if (i < 0) return -1; int a = i; while (a < l.Count && !Wet(l[a])) a++; if (a >= l.Count) return -1; snow = l[a].Snow; int e = a;
        // Eine einzelne trockene Viertelstunde beendet den Regen noch nicht
        while (e < l.Count && (Wet(l[e]) || e + 1 < l.Count && Wet(l[e + 1]))) e++; open = e >= l.Count; end = open ? l[l.Count - 1].From.AddMinutes(15) : l[e].From; return Math.Max(0, (int)Math.Round((l[a].From - now).TotalMinutes));
    }
    static bool Fresh { get { return (DateTime.Now - got).TotalMinutes < 90; } } public static int Lead { get { return Store.I("RegenVorher", 45); } }
    static int Round(int m) { return m <= 5 ? 5 : (m + 2) / 5 * 5; }
    public static string Pill(DateTime now) { if (!Fresh || !Store.B("RegenWarnung", true)) return ""; bool s, o; DateTime e; int m = In(slots, now, out s, out e, out o); return m > 0 && m <= Lead ? (s ? Sp.T("SCHNEE IN ", "SNOW IN ") : Sp.T("REGEN IN ", "RAIN IN ")) + Round(m) + " MIN" : ""; }
    public static string State { get { if (Weather.Lat == "") return ""; if (!Fresh) return Error == "" ? Sp.T("Regen wird abgefragt \u2026", "Checking for rain \u2026") : Sp.T("Regen gerade nicht abrufbar", "Rain data not available right now"); bool s, o; DateTime e; int m = In(slots, DateTime.Now, out s, out e, out o); string w = s ? Sp.T("Schnee", "Snow") : Sp.T("Regen", "Rain"); return m < 0 ? Sp.T("Trocken bis ", "Dry until ") + slots[slots.Count - 1].From.AddMinutes(15).ToString("HH:mm") : m == 0 ? w + (o ? Sp.T(", h\u00f6rt so bald nicht auf", ", won't stop any time soon") : Sp.T(" bis etwa ", " until about ") + e.ToString("HH:mm")) : w + Sp.T(" in etwa ", " in about ") + (m > 90 ? Math.Round(m / 60.0) + Sp.T(" Std", " h") : Round(m) + Sp.T(" Min", " min")); } }
    public static void Loop()
    {
        DateTime next = DateTime.MinValue, dry = DateTime.MinValue; bool told = false; string place = "";
        while (true)
        {
            var now = DateTime.Now; if (Weather.Lat != "" && (now > next || next > now.AddHours(1) || place != Weather.Lat + Weather.Lon))
            {
                if (place != Weather.Lat + Weather.Lon) { place = Weather.Lat + Weather.Lon; slots = new List<Slot>(); got = DateTime.MinValue; told = false; }
                try { slots = Parse(Net.Http("GET", "https://api.open-meteo.com/v1/forecast?latitude=" + Weather.Lat + "&longitude=" + Weather.Lon + "&minutely_15=precipitation,snowfall&past_minutely_15=2&forecast_minutely_15=24&timezone=auto")); got = now; Error = ""; next = now.AddMinutes(10); } catch (Exception e) { Error = e.Message; Log.Add("Regen", e); next = now.AddMinutes(2); }
            }
            if (Fresh)
            {
                bool s, o; DateTime e; int m = In(slots, now, out s, out e, out o); if (m < 0 || m > 75) told = false; if (m == 0) told = true; // regnet schon, das sieht man selbst
                if (!told && m > 0 && m <= Lead && Store.B("RegenWarnung", true) && !Alert.On && !Party.Full) { told = true; Alert.Show((s ? Sp.T("Schnee", "Snow") : Sp.T("Regen", "Rain")) + Sp.T(" in etwa ", " in about ") + Round(m) + Sp.T(" Min", " min"), o ? Sp.T("Es bleibt l\u00e4nger nass. Schirm mitnehmen!", "It stays wet for longer. Take an umbrella!") : Sp.T("Ungef\u00e4hr bis ", "Until about ") + e.ToString("HH:mm") + Sp.T(" Uhr", ""), Color.FromArgb(90, 170, 255), 12); }
            }
            Thread.Sleep(15000);
        }
    }
}

static class Bremse
{
    public class App { public string Name; public double Cpu, Mem; public int Count; }
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int c, IntPtr b, int n, out int need); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int p);
    public struct Raw { public int Pid; public string Name; public long Time, Mem; }
    public static volatile List<App> Top = new List<App>(); public static double Total = -1; static readonly Dictionary<string, string> nice = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "System", Sp.T("Windows selbst", "Windows itself") }, { "Memory Compression", Sp.T("Windows-Speicher", "Windows memory") }, { "MsMpEng.exe", Sp.T("Windows-Virenschutz", "Windows antivirus") }, { "svchost.exe", Sp.T("Windows-Dienste", "Windows services") }, { "dwm.exe", Sp.T("Windows-Oberfl\u00e4che", "Windows interface") }, { "explorer.exe", "Windows-Explorer" }, { "Langblick.exe", "Langblick" }, { "LangblickSensor.exe", Sp.T("Langblick-Messung", "Langblick sensors") }, { "chrome.exe", "Chrome" }, { "msedge.exe", "Edge" }, { "firefox.exe", "Firefox" }, { "msedgewebview2.exe", Sp.T("Edge-Bausteine", "Edge components") }, { "TiWorker.exe", "Windows-Update" }, { "SearchIndexer.exe", Sp.T("Windows-Suche", "Windows search") }, { "vmmemWSL", "Linux (WSL)" }, { "vmmem", "Linux (WSL)" }, { "audiodg.exe", Sp.T("Windows-Ton", "Windows audio") }, { "CompatTelRunner.exe", Sp.T("Windows-Diagnose", "Windows diagnostics") }, { "ACE-Guard", Sp.T("Spielschutz", "Game protection") } };
    static string Nice(string s) { string n; if (nice.TryGetValue(s, out n)) return n; if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4); return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : "?"; }
    // Alle Programme in einem Rutsch, auch die, die Windows sonst nicht verraet
    static List<Raw> Query()
    {
        var l = new List<Raw>(); if (IntPtr.Size != 8) { foreach (var p in Process.GetProcesses()) using (p) try { l.Add(new Raw { Pid = p.Id, Name = p.ProcessName + ".exe", Time = p.TotalProcessorTime.Ticks, Mem = p.WorkingSet64 }); } catch (Exception) { } return l; }
        int size = 1 << 20, need; for (int go = 0; go < 6; go++) { IntPtr b = Marshal.AllocHGlobal(size); try { int hr = NtQuerySystemInformation(5, b, size, out need); if (hr == unchecked((int)0xC0000004)) { size = Math.Max(need, size) + (1 << 18); continue; } if (hr != 0) throw new Exception(Sp.T("Fehler ", "Error ") + hr.ToString("X8")); return Read(b, size); } finally { Marshal.FreeHGlobal(b); } } return l;
    }
    public static List<Raw> Read(IntPtr b, int size)
    {
        var l = new List<Raw>(); int o = 0; while (o >= 0 && o + 256 <= size) { int len = Marshal.ReadInt16(b, o + 56) & 0xffff; IntPtr s = Marshal.ReadIntPtr(b, o + 64); int pid = (int)Marshal.ReadInt64(b, o + 80); if (pid != 0) l.Add(new Raw { Pid = pid, Name = len > 0 && s != IntPtr.Zero ? Marshal.PtrToStringUni(s, len / 2) : pid == 4 ? "System" : "?", Time = Marshal.ReadInt64(b, o + 40) + Marshal.ReadInt64(b, o + 48), Mem = Marshal.ReadInt64(b, o + 144) }); int next = Marshal.ReadInt32(b, o); if (next <= 0) break; o += next; } return l;
    }
    static Dictionary<int, long> old = new Dictionary<int, long>();
    public static List<App> Compare(List<Raw> now, double ticks, int cores)
    {
        var r = new Dictionary<string, App>(); var keep = new Dictionary<int, long>(); foreach (var p in now) { long a; double c = old.TryGetValue(p.Pid, out a) && p.Time >= a ? 100.0 * (p.Time - a) / Math.Max(1, ticks * cores) : 0; keep[p.Pid] = p.Time; string n = Nice(p.Name); App q; if (!r.TryGetValue(n, out q)) r[n] = q = new App { Name = n }; q.Cpu += c; q.Mem += p.Mem / 1073741824.0; q.Count++; } old = keep; return r.Values.OrderByDescending(delegate(App q) { return q.Cpu; }).ToList();
    }
    static string Front() { try { int p; GetWindowThreadProcessId(GetForegroundWindow(), out p); using (var q = Process.GetProcessById(p)) return Nice(q.ProcessName + ".exe"); } catch (Exception) { return ""; } }
    // Wer ist schuld? Das Programm im Vordergrund (z. B. das Spiel) darf viel brauchen, gesucht wird der Mitesser
    public static App Blame(List<App> l, double total, string front) { if (total < 88) return null; var a = l.FirstOrDefault(delegate(App q) { return q.Name != front && q.Cpu >= 15 && q.Name != "Langblick"; }); return a; }
    public static void Loop()
    {
        var w = Stopwatch.StartNew(); long last = 0; int hot = 0; DateTime told = DateTime.MinValue, ramTold = DateTime.MinValue; string who = "";
        while (true)
        {
            var raw = Query(); long t = w.Elapsed.Ticks; var l = Compare(raw, t - last, Environment.ProcessorCount); if (last > 0) { Top = l; Total = Math.Min(100, l.Sum(delegate(App q) { return q.Cpu; })); } last = t; var now = DateTime.Now;
            if (Store.B("WarnBremse", true) && Total >= 0)
            {
                var b = Blame(l, Total, Front()); if (b != null && b.Name == who) hot++; else { who = b == null ? "" : b.Name; hot = 0; }
                if (hot >= 7 && (now - told).TotalMinutes > 20) { told = now; hot = 0; Alert.Show(who + Sp.T(" bremst den PC", " slows down the PC"), Sp.T("Braucht gerade ", "Currently using ") + b.Cpu.ToString("0") + Sp.T(" % der Rechenleistung", " % of the CPU"), Color.FromArgb(255, 159, 10), 12); }
                double ram = Program.RamPct; if (ram >= 93 && (now - ramTold).TotalMinutes > 30) { ramTold = now; var m = l.OrderByDescending(delegate(App q) { return q.Mem; }).First(); Alert.Show(Sp.T("Speicher fast voll", "Memory almost full"), m.Name + Sp.T(" braucht am meisten: ", " needs the most: ") + m.Mem.ToString("0.0", Social.De) + " GB", Color.FromArgb(255, 159, 10), 12); }
            }
            Thread.Sleep(2000);
        }
    }
}

static partial class Program { public static double RamPct = -1; }

// Ortssuche fuer das Wetter. Postleitzahlen loest OpenPLZ in Ortsnamen auf, die Koordinaten kommen von Open-Meteo.
static class Orte
{
    public static Func<string, string> Get = delegate(string u) { return Net.Http("GET", u); };
    static object[] List(string json) { return new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json) as object[] ?? new object[0]; }
    static string Plain(string s) { int i = s.IndexOf(','); return (i > 0 ? s.Substring(0, i) : s).Trim(); }
    // Name, Breite, Laenge, Anzeige
    static List<string[]> Search(string name, string land, string state, string plz)
    {
        var l = new List<string[]>(); var a = Net.V(Net.Json(Get("https://geocoding-api.open-meteo.com/v1/search?count=" + (state == "" ? 10 : 50) + "&language=" + (Sp.En ? "en" : "de") + (land == "" ? "" : "&countryCode=" + land) + "&name=" + Uri.EscapeDataString(name))), "results") as object[]; if (a == null) return l;
        foreach (object q in a)
        {
            var o = q as Dictionary<string, object>; string n = Net.S(Net.V(o, "name")), r = Net.S(Net.V(o, "admin1")), k = Plain(Net.S(Net.V(o, "admin4"))); if (state != "" && !r.StartsWith(state, StringComparison.OrdinalIgnoreCase) && !state.StartsWith(r == "" ? "?" : r, StringComparison.OrdinalIgnoreCase)) continue; if (plz != "" && !n.StartsWith(name, StringComparison.OrdinalIgnoreCase)) continue;
            l.Add(new[] { n, Net.S(Net.V(o, "latitude")), Net.S(Net.V(o, "longitude")), (plz == "" ? "" : plz + " ") + n + "  (" + (k != "" && k != n ? k + ", " : "") + r + ", " + Net.S(Net.V(o, "country")) + ")", k });
        }
        return l;
    }
    public static List<string[]> Find(string text)
    {
        text = (text ?? "").Trim(); var m = System.Text.RegularExpressions.Regex.Match(text, "^(?:(D|DE|A|AT|CH)[- ]+)?(\\d{4,5})(?:\\s+(.*))?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase); if (!m.Success) return Search(text, "", "", "");
        string plz = m.Groups[2].Value, rest = m.Groups[3].Value.Trim(); var hits = new List<string[]>(); Exception trouble = null; foreach (string land in plz.Length == 5 ? new[] { "de" } : new[] { "at", "ch" })
        {
            object[] towns; try { towns = List(Get("https://openplzapi.org/" + land + "/Localities?postalCode=" + plz)); } catch (Exception e) { trouble = e; continue; }
            foreach (object q in towns.Take(12))
            {
                var o = q as Dictionary<string, object>; string n = Plain(Net.S(Net.V(o, "name"))), g = Plain(Net.S(Net.V(Net.D(o, land == "ch" ? "commune" : "municipality"), "name"))), st = Net.S(Net.V(Net.D(o, land == "de" ? "federalState" : land == "at" ? "federalProvince" : "canton"), "name")); if (n == "") continue; var r = Search(n, land.ToUpperInvariant(), land == "de" ? st : "", plz); if (r.Count == 0 && g != "" && g != n) r = Search(g, land.ToUpperInvariant(), land == "de" ? st : "", plz);
                // Gibt es den Namen mehrfach im Land, gewinnt der Ort in der passenden Gemeinde
                if (g != "" && r.Count > 1) { var s = r.Where(delegate(string[] x) { return x[4].Equals(g, StringComparison.OrdinalIgnoreCase); }).ToList(); if (s.Count > 0) r = s; r = r.OrderBy(delegate(string[] x) { return x[0].Equals(n, StringComparison.OrdinalIgnoreCase) ? 0 : 1; }).ToList(); }
                foreach (var x in r.Take(n == g ? 1 : 3)) if (!hits.Any(delegate(string[] y) { return y[1] == x[1] && y[2] == x[2]; })) hits.Add(x);
            }
        }
        if (hits.Count == 0) hits = Search(rest != "" ? rest : plz, plz.Length == 5 ? "DE" : "", "", ""); if (hits.Count == 0 && trouble != null) throw trouble; return hits;
    }
}
