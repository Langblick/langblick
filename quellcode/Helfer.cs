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

// Celsius oder Fahrenheit. Gerechnet und gespeichert wird immer in Celsius, umgerechnet erst beim Anzeigen.
static class Mass
{
    // Der Drucker meldet immer Celsius, unabhaengig vom Slicer
    static int druck = -1; public static bool DruckF { get { if (druck < 0) druck = Store.B("DruckerFahrenheit", false) ? 1 : 0; return druck == 1; } set { druck = value ? 1 : 0; Store.SetB("DruckerFahrenheit", value); } }
    public static double Duese(double c) { return DruckF ? F(c) : c; }
    public static readonly string[] Namen = { Sp.T("Celsius (\u00b0C)", "Celsius (\u00b0C)"), Sp.T("Fahrenheit (\u00b0F) nur beim Wetter", "Fahrenheit (\u00b0F) for weather only"), Sp.T("Fahrenheit (\u00b0F) \u00fcberall", "Fahrenheit (\u00b0F) everywhere") };
    static int art = -1; public static event Action Neu;
    // Ohne eigene Wahl: Fahrenheit beim Wetter nur, wenn Windows auf USA eingestellt ist
    public static int Art { get { if (art < 0) { int d = 0; try { if (RegionInfo.CurrentRegion.TwoLetterISORegionName == "US") d = 1; } catch (ArgumentException) { } art = Math.Max(0, Math.Min(2, Store.I("Einheit", d))); } return art; } set { Store.SetI("Einheit", value); art = value; if (Neu != null) Neu(); } }
    public static bool PcF { get { return Art == 2; } }
    static double F(double c) { return c * 1.8 + 32; }
    public static double Aussen(double c) { return Art > 0 ? F(c) : c; }
    public static double PcWert(double c) { return PcF ? F(c) : c; }
    public static string Pc(double c) { return PcWert(c).ToString("0") + (PcF ? " \u00b0F" : " \u00b0C"); }
    public static string Wind(double kmh) { return Art > 0 ? (kmh * 0.621371).ToString("0") + " mph" : kmh.ToString("0") + " km/h"; }
}

// Waehrung fuer die Druckkosten. Es wird nichts umgerechnet, nur das Zeichen und die Beschriftung wechseln.
static class Geld
{
    static readonly string[][] Liste =
    {
        new[] { "EUR", "\u20ac", "Euro (\u20ac)", "Euro (\u20ac)", "Cent", "cents" }, new[] { "USD", "$", "Dollar ($)", "Dollar ($)", "Cent", "cents" }, new[] { "GBP", "\u00a3", "Pfund (\u00a3)", "Pound (\u00a3)", "Pence", "pence" }, new[] { "CHF", "CHF", "Franken (CHF)", "Franc (CHF)", "Rappen", "centimes" },
        new[] { "PLN", "z\u0142", "Zloty (z\u0142)", "Zloty (z\u0142)", "Groszy", "groszy" }, new[] { "CZK", "K\u010d", "Tschechische Krone (K\u010d)", "Czech koruna (K\u010d)", "Heller", "haler" }, new[] { "SEK", "kr", "Krone (kr)", "Krone/krona (kr)", "\u00d6re", "\u00f8re" }
    };
    public static readonly string[] Namen = Liste.Select(delegate(string[] z) { return Sp.T(z[2], z[3]); }).ToArray(); static int art = -1;
    static int Land() { try { string l = RegionInfo.CurrentRegion.ISOCurrencySymbol; if (l == "NOK" || l == "DKK") l = "SEK"; if (l == "CAD" || l == "AUD" || l == "NZD") l = "USD"; return Math.Max(0, Array.FindIndex(Liste, delegate(string[] z) { return z[0] == l; })); } catch (ArgumentException) { return 0; } }
    public static int Art { get { if (art < 0) art = Math.Max(0, Math.Min(Liste.Length - 1, Store.I("Waehrung", Land()))); return art; } set { art = value; Store.SetI("Waehrung", value); } }
    public static string Zeichen { get { return Liste[Art][1]; } } public static string Klein { get { return Sp.T(Liste[Art][4], Liste[Art][5]); } }
}

static class Schauer
{
    public class Slot { public DateTime From; public double Wet, Min = 15; public bool Snow; } static volatile List<Slot> slots = new List<Slot>(); static volatile int sure; public static volatile string Quelle = ""; static DateTime got = DateTime.MinValue; public static volatile string Error = "";
    public static List<Slot> Parse(string json)
    {
        var m = Net.D(Net.Json(json), "minutely_15"); var t = (object[])Net.V(m, "time"); var p = (object[])Net.V(m, "precipitation"); var s = Net.V(m, "snowfall") as object[]; var l = new List<Slot>();
        // Die Menge gilt jeweils fuer die 15 Minuten davor
        for (int i = 0; i < t.Length; i++) { double mm = p[i] == null ? 0 : Net.N(p[i]), sn = s == null || s[i] == null ? 0 : Net.N(s[i]); l.Add(new Slot { From = DateTime.ParseExact((string)t[i], "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture).AddMinutes(-15), Wet = Math.Max(mm, sn), Snow = sn > 0 && sn >= mm * 0.5 }); } return l;
    }
    // Ein paar Tropfen zaehlen nicht: Modell ab 0,2 mm je Viertelstunde, Radar ab 0,04 mm je 5 Minuten (etwa ein halber Millimeter pro Stunde)
    // Drei Stufen: schon bei Niesel, normal, nur bei richtigem Regen (Radar ab 0,15 mm je 5 Minuten, das sind knapp 2 mm pro Stunde)
    public static readonly string[] Stufen = { Sp.T("schon bei Niesel", "even for drizzle"), Sp.T("normal", "normal"), Sp.T("nur bei richtigem Regen", "only for real rain") }; static int stufe = -1; public static int Stufe { get { if (stufe < 0) stufe = Math.Max(0, Math.Min(2, Store.I("RegenStufe", 1))); return stufe; } set { stufe = value; Store.SetI("RegenStufe", value); Marks.Kick = true; } }
    static readonly double[] jeRadar = { 0.015, 0.04, 0.15 }, jeModell = { 0.1, 0.2, 0.5 };
    static bool Wet(Slot s) { return s.Wet >= (s.Min < 10 ? jeRadar : jeModell)[Stufe]; }
    // Der DWD misst mit Radar und rechnet zwei Stunden voraus, aber nur fuer Deutschland und den Rand. Ausserhalb liefert er immer 0, deshalb der Kasten.
    public static bool Land(string lat, string lon) { double a, o; var i = CultureInfo.InvariantCulture; return double.TryParse(lat, NumberStyles.Float, i, out a) && double.TryParse(lon, NumberStyles.Float, i, out o) && a > 47.2 && a < 55.1 && o > 5.8 && o < 15.1; }
    public static List<Slot> Radar(string json, DateTime now, bool cold)
    {
        var d = Net.Json(json) as Dictionary<string, object>; var all = (object[])Net.V(d, "radar"); var at = Net.D(d, "latlon_position"); int cx = (int)Math.Round(Net.N(Net.V(at, "x"))), cy = (int)Math.Round(Net.N(Net.V(at, "y"))); var l = new List<Slot>();
        foreach (Dictionary<string, object> b in all)
        {
            var g = (object[])Net.V(b, "precipitation_5"); double sum = 0; int n = 0; for (int y = Math.Max(0, cy - 1); y <= cy + 1 && y < g.Length; y++) { var z = (object[])g[y]; for (int x = Math.Max(0, cx - 1); x <= cx + 1 && x < z.Length; x++) { sum += Net.N(z[x]); n++; } }
            if (n == 0) throw new Exception("Radar ohne Werte"); l.Add(new Slot { From = DateTimeOffset.Parse((string)Net.V(b, "timestamp"), CultureInfo.InvariantCulture).LocalDateTime.AddMinutes(-5), Wet = sum / n / 100, Min = 5, Snow = cold });
        }
        if (l.Count < 6 || l[l.Count - 1].From < now.AddMinutes(40)) throw new Exception("Radar zu alt"); return l;
    }
    // Minuten bis zum naechsten Regen: 0 = regnet jetzt, -1 = trocken. "end" = wann es wieder aufhoert (Minimum, falls die Vorhersage dort endet)
    public static int In(List<Slot> l, DateTime now, out bool snow, out DateTime end, out bool open)
    {
        snow = false; end = now; open = false; int i = l.FindIndex(delegate(Slot s) { return s.From.AddMinutes(s.Min) > now; }); if (i < 0) return -1; int a = i, gap = (int)(15 / l[i].Min); double min = l[i].Min; while (a < l.Count && !(Wet(l[a]) && (min > 10 || a == i || a + 1 >= l.Count || Wet(l[a + 1])))) a++; if (a >= l.Count) return -1; snow = l[a].Snow; int e = a;
        // Eine Pause bis zu einer Viertelstunde beendet den Regen noch nicht
        while (e < l.Count && l.Skip(e).Take(gap + 1).Any(Wet)) e++; open = e >= l.Count; end = open ? l[l.Count - 1].From.AddMinutes(min) : l[e].From; return Math.Max(0, (int)Math.Round((l[a].From - now).TotalMinutes));
    }
    static bool Fresh { get { return (DateTime.Now - got).TotalMinutes < 90; } } public static int Lead { get { return Store.I("RegenVorher", 45); } }
    static int Round(int m) { return m <= 5 ? 5 : (m + 2) / 5 * 5; }
    public static string Pill(DateTime now) { if (!Fresh || !Store.B("RegenWarnung", true)) return ""; bool s, o; DateTime e; int m = In(slots, now, out s, out e, out o); if (m == 0 && Store.B("RegenBis", true) && (now - got).TotalMinutes < 25) return o ? (s ? Sp.T("NOCH L\u00c4NGER SCHNEE", "SNOW FOR LONGER") : Sp.T("NOCH L\u00c4NGER REGEN", "RAIN FOR LONGER")) : (s ? Sp.T("SCHNEE BIS ", "SNOW UNTIL ") : Sp.T("REGEN BIS ", "RAIN UNTIL ")) + e.AddMinutes((5 - e.Minute % 5) % 5).Uhr(); return m > 0 && m <= Lead && (sure > 1 || m <= 10) ? (s ? Sp.T("SCHNEE IN ", "SNOW IN ") : Sp.T("REGEN IN ", "RAIN IN ")) + Round(m) + " MIN" : ""; }
    public static string State { get { if (Weather.Lat == "") return ""; if (!Fresh) return Error == "" ? Sp.T("Regen wird abgefragt \u2026", "Checking for rain \u2026") : Sp.T("Regen gerade nicht abrufbar", "Rain data not available right now"); bool s, o; DateTime e; int m = In(slots, DateTime.Now, out s, out e, out o); string w = s ? Sp.T("Schnee", "Snow") : Sp.T("Regen", "Rain"); return m < 0 ? Sp.T("Trocken bis ", "Dry until ") + slots[slots.Count - 1].From.AddMinutes(slots[slots.Count - 1].Min).Uhr() : m == 0 ? w + (o ? Sp.T(", h\u00f6rt so bald nicht auf", ", won't stop any time soon") : Sp.T(" bis etwa ", " until about ") + e.Uhr()) : w + Sp.T(" in etwa ", " in about ") + (m > 90 ? Math.Round(m / 60.0) + Sp.T(" Std", " h") : Round(m) + Sp.T(" Min", " min")); } }
    // Der Ort geht nur auf etwa einen Kilometer gerundet hinaus
    public static string Adresse(string lat, string lon, DateTime utc) { var i = CultureInfo.InvariantCulture; return "https://api.brightsky.dev/radar?format=plain&distance=2000&lat=" + double.Parse(lat, i).ToString("0.00", i) + "&lon=" + double.Parse(lon, i).ToString("0.00", i) + "&date=" + utc.AddMinutes(-10).ToString("yyyy-MM-dd'T'HH:mm'Z'", i) + "&last_date=" + utc.AddMinutes(120).ToString("yyyy-MM-dd'T'HH:mm'Z'", i); }
    // Lehnt der Dienst ab, steht der Grund im Antworttext. Dann ein zweiter Versuch ohne Zeitangaben
    static string RadarText(string url)
    {
        try { return Net.Http("GET", url); }
        catch (WebException e) { if (e.Response == null) throw; string t = ""; try { using (var r = new System.IO.StreamReader(e.Response.GetResponseStream())) t = r.ReadToEnd(); } catch (Exception) { } t = System.Text.RegularExpressions.Regex.Replace(t, "<[^>]*>|\\s+", " ").Trim(); Log.Add("Radar-Antwort", t.Length > 220 ? t.Substring(0, 220) : t); int i = url.IndexOf("&date="); return Net.Http("GET", i < 0 ? url : url.Substring(0, i)); }
    }
    public static void Loop()
    {
        DateTime next = DateTime.MinValue, dry = DateTime.MinValue; bool told = false; string place = "";
        while (true)
        {
            var now = DateTime.Now; if (Weather.Lat != "" && (now > next || next > now.AddHours(1) || place != Weather.Lat + Weather.Lon))
            {
                if (place != Weather.Lat + Weather.Lon) { place = Weather.Lat + Weather.Lon; slots = new List<Slot>(); got = DateTime.MinValue; told = false; sure = 0; }
                try { bool radar = false; if (Land(Weather.Lat, Weather.Lon)) try { slots = Radar(RadarText(Adresse(Weather.Lat, Weather.Lon, DateTime.UtcNow)), now, Weather.Now != null && Weather.Now.Temp <= 0.5); radar = true; } catch (Exception x) { Log.Add("Regenradar", x); } if (!radar) slots = Parse(Net.Http("GET", "https://api.open-meteo.com/v1/forecast?latitude=" + Weather.Lat + "&longitude=" + Weather.Lon + "&minutely_15=precipitation,snowfall&past_minutely_15=2&forecast_minutely_15=24&timezone=auto")); got = now; Error = ""; Quelle = radar ? "Radar" : "Modell"; next = now.AddMinutes(radar ? 5 : 10);
                    /* erst glauben, wenn zwei Abfragen nacheinander Regen melden */ bool s1, o1; DateTime e1; int m1 = In(slots, now, out s1, out e1, out o1); sure = m1 > 0 && m1 <= Lead ? Math.Min(9, sure + 1) : 0; } catch (Exception e) { Error = e.Message; Log.Add("Regen", e); next = now.AddMinutes(2); }
            }
            if (Fresh)
            {
                bool s, o; DateTime e; int m = In(slots, now, out s, out e, out o); if (m < 0 || m > 75) told = false; if (m == 0) told = true; // regnet schon, das sieht man selbst
                if (!told && m > 0 && m <= Lead && (sure > 1 || m <= 10) && Store.B("RegenWarnung", true) && !Alert.On && !Party.Full) { told = true; Licht.Los(3, s ? Sp.T("Gleich kommt Schnee!", "Snow is coming!") : Sp.T("Gleich kommt Regen!", "Rain is coming!"), Color.FromArgb(90, 170, 255)); Alert.Show((s ? Sp.T("Schnee", "Snow") : Sp.T("Regen", "Rain")) + Sp.T(" in etwa ", " in about ") + Round(m) + Sp.T(" Min", " min"), o ? Sp.T("Es bleibt l\u00e4nger nass. Schirm mitnehmen!", "It stays wet for longer. Take an umbrella!") : Sp.T("Ungef\u00e4hr bis ", "Until about ") + e.Uhr() + Uhrzeit.Wort, Color.FromArgb(90, 170, 255), 12); }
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
        var l = new List<string[]>(); var a = Net.V(Net.Json(Get("https://geocoding-api.open-meteo.com/v1/search?count=" + (state == "" ? 10 : 50) + "&language=" + (Sp.Art == 0 ? "de" : "en") + (land == "" ? "" : "&countryCode=" + land) + "&name=" + Uri.EscapeDataString(name))), "results") as object[]; if (a == null) return l;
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
