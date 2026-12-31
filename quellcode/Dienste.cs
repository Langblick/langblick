// Langblick - Datenquellen: Abo-Zahlen, Musik, Kalender, Nachrichten, Solar, Handy, Spiele.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using Microsoft.Win32;

// Einstellungen in der Registry; Schluessel und Anmeldungen werden mit dem Windows-Konto verschluesselt.
static class Store
{
    public const string Key = @"Software\Langblick";
    static readonly string[] Secrets = { "Cloud", "HandyCode", "KalenderAdressen", "MuellAdresse", "DruckerCode", "Postfaecher" };
    public static bool Memory; static readonly Dictionary<string, object> mem = new Dictionary<string, object>(); // nur fuer Tests
    static object Raw(string n) { if (Memory) { object o; lock (mem) return mem.TryGetValue(n, out o) ? o : null; } try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? null : k.GetValue(n); } catch { return null; } }
    static void Put(string n, object v) { if (Memory) { lock (mem) mem[n] = v; return; } try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(n, v); } catch (Exception e) { Log.Add("Speichern", e); } }
    public static int I(string n, int d) { var o = Raw(n); try { return o == null ? d : Convert.ToInt32(o); } catch { return d; } }
    public static void SetI(string n, int v) { Put(n, v); }
    public static bool B(string n, bool d) { return I(n, d ? 1 : 0) == 1; }
    public static void SetB(string n, bool v) { Put(n, v ? 1 : 0); }
    public static string S(string n, string d) { var o = Raw(n) as string; return o ?? d; }
    public static void SetS(string n, string v) { Put(n, v ?? ""); }
    public static string Secret(string n)
    {
        string t = S(n, ""); if (t == "" || Memory) return t;
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(t), null, DataProtectionScope.CurrentUser)); } catch { return ""; }
    }
    public static void SetSecret(string n, string v) { SetS(n, v == "" || Memory ? v : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(v), null, DataProtectionScope.CurrentUser))); }

    // Sicherung ohne Anmeldungen und Schluessel
    public static string Export()
    {
        var b = new StringBuilder("# Langblick Sicherung\r\n");
        using (var k = Registry.CurrentUser.OpenSubKey(Key)) if (k != null) foreach (string n in k.GetValueNames())
        {
            if (Secrets.Contains(n)) continue; var v = k.GetValue(n); string a = v is int ? "i" : v is string[] ? "m" : "s", t = v is string[] ? string.Join("\n", (string[])v) : Convert.ToString(v, CultureInfo.InvariantCulture);
            b.Append(a + "|" + n + "|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(t)) + "\r\n");
        }
        return b.ToString();
    }
    public static int Import(string text)
    {
        if (!text.StartsWith("# Langblick")) throw new Exception(Sp.T("Das ist keine Sicherung von Langblick.", "This is not a Langblick backup.")); int n = 0;
        foreach (string l in text.Split('\n'))
        {
            var p = l.Trim().Split('|'); if (p.Length != 3 || Secrets.Contains(p[1])) continue; string t = Encoding.UTF8.GetString(Convert.FromBase64String(p[2]));
            if (p[0] == "i") Put(p[1], int.Parse(t, CultureInfo.InvariantCulture)); else if (p[0] == "m") using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(p[1], t.Split('\n'), RegistryValueKind.MultiString); else Put(p[1], t); n++;
        }
        return n;
    }
}

static class Log
{
    static readonly object gate = new object(); static readonly Dictionary<string, string> last = new Dictionary<string, string>();
    public static string File { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Langblick\Protokoll.txt"); } }
    public static void Add(string where, Exception e) { Add(where, e.GetType().Name + ": " + e.Message); }
    public static void Add(string where, string text)
    {
        lock (gate)
        {
            string o; if (last.TryGetValue(where, out o) && o == text) return; last[where] = text; // gleiche Fehler nur einmal
            try { var f = new FileInfo(File); if (!f.Directory.Exists) return; if (f.Exists && f.Length > 200000) f.Delete(); System.IO.File.AppendAllText(File, DateTime.Now.ToString("dd.MM. HH:mm:ss") + "  " + where + "  " + text + "\r\n"); } catch { }
        }
    }
    public static string Tail() { lock (gate) try { var l = System.IO.File.ReadAllLines(File); return string.Join("\r\n", l.Skip(Math.Max(0, l.Length - 15))); } catch { return Sp.T("(leer)", "(empty)"); } }
}

static class Web
{
    public static string Get(string url, params string[] headers) { return Send("GET", url, null, headers); }
    public static string Send(string method, string url, string form, params string[] headers)
    {
        var r = (HttpWebRequest)WebRequest.Create(url); r.Method = method; r.Timeout = 12000; r.ReadWriteTimeout = 12000; r.UserAgent = "Langblick/2.0"; r.AutomaticDecompression = DecompressionMethods.GZip;
        for (int i = 0; i + 1 < headers.Length; i += 2) if (headers[i] == "Accept") r.Accept = headers[i + 1]; else r.Headers[headers[i]] = headers[i + 1];
        if (form != null) { var b = Encoding.UTF8.GetBytes(form); r.ContentType = "application/x-www-form-urlencoded"; r.ContentLength = b.Length; using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length); }
        using (var a = r.GetResponse()) return Body(a);
    }
    static string Body(WebResponse a)
    {
        using (var s = a.GetResponseStream()) using (var m = new MemoryStream())
        {
            var b = new byte[16384]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 8000000) throw new IOException(Sp.T("Antwort zu gro\u00df", "Reply too large")); }
            return Encoding.UTF8.GetString(m.ToArray()).TrimStart('\uFEFF');
        }
    }
    public static int Code(Exception e) { var w = e as WebException; var h = w == null ? null : w.Response as HttpWebResponse; return h == null ? 0 : (int)h.StatusCode; }
    public static string ErrorText(Exception e) { var w = e as WebException; if (w == null || w.Response == null) return ""; try { return Body(w.Response); } catch { return ""; } }
    public static string Nice(Exception e) { int c = Code(e); return c == 401 || c == 403 ? Sp.T("Zugang abgelehnt", "Access denied") : c == 404 ? Sp.T("nicht gefunden", "not found") : c == 429 ? Sp.T("zu viele Anfragen, gleich wieder", "too many requests, trying again soon") : e is WebException ? Sp.T("nicht erreichbar", "can't be reached") : e.Message; }
    // Liest z. B. "Body.Data.0.Site" aus einer JSON-Antwort
    public static object Path(object o, string path)
    {
        foreach (string p in path.Split('.'))
        {
            var d = o as Dictionary<string, object>; var a = o as object[]; int i;
            if (d != null) { if (!d.TryGetValue(p, out o)) return null; } else if (a != null && int.TryParse(p, out i) && i >= 0 && i < a.Length) o = a[i]; else return null;
        }
        return o;
    }
}

// Ein grosser Hinweis ueber allem, z. B. neuer Follower, Timer oder Nachricht vom Handy.
static class Alert
{
    public static string Title = "", Text = ""; public static Color Col = Color.DodgerBlue; static DateTime until; static readonly object gate = new object();
    public static bool On { get { lock (gate) return DateTime.Now < until; } }
    // Die Mikro-Meldung erscheint nur auf den dafuer gewaehlten Displays
    static bool mikro; public static bool Mikro { get { lock (gate) return mikro && DateTime.Now < until; } } public static bool For(bool zwei) { return On && (!Mikro || Marks.Hier(zwei)); }
    public static void Show(string title, string text, Color c, int seconds) { Show(title, text, c, seconds, false); }
    public static void Show(string title, string text, Color c, int seconds, bool mic) { lock (gate) { mikro = mic; Title = title; Text = text; Col = c; until = DateTime.Now.AddSeconds(seconds); } }
    public static void Hide() { lock (gate) until = DateTime.MinValue; }
}

static class Social { public static readonly CultureInfo De = Sp.Kultur; }
// Musik aus Windows selbst: klappt mit Spotify, Browser und den meisten Playern, ohne Anmeldung.
static class Music
{
    public static string Title = "", Artist = "", Album = "", App = "", Status = Sp.T("wartet", "waiting"); public static bool Playing; public static volatile Bitmap Cover; public static TimeSpan Length; static TimeSpan pos; static DateTime at;
    public static TimeSpan Pos { get { var p = Playing ? pos + (DateTime.UtcNow - at) : pos; return Length > TimeSpan.Zero && p > Length ? Length : p < TimeSpan.Zero ? TimeSpan.Zero : p; } }
    public static void Test(string t, string a, double s, double l, Bitmap c) { Title = t; Artist = a; Playing = true; pos = TimeSpan.FromSeconds(s); at = DateTime.UtcNow; Length = TimeSpan.FromSeconds(l); Cover = c; }

    static MethodInfo asTask, asStream; static object Wait(object op, Type result)
    {
        var t = (System.Threading.Tasks.Task)asTask.MakeGenericMethod(result).Invoke(null, new[] { op }); if (!t.Wait(5000)) throw new TimeoutException(Sp.T("Windows antwortet nicht", "Windows isn't responding")); return t.GetType().GetProperty("Result").GetValue(t, null);
    }
    static object P(Type t, object o, string n) { return t.GetProperty(n).GetValue(o, null); }
    public static void Loop()
    {
        try
        {
            const string C = "Windows.Media.Control.GlobalSystemMediaTransportControlsSession", R = ", Windows.Media.Control, ContentType=WindowsRuntime";
            var ext = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
            asTask = ext.GetType("System.WindowsRuntimeSystemExtensions").GetMethods().First(delegate(MethodInfo m) { return m.Name == "AsTask" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1"; });
            asStream = ext.GetType("System.IO.WindowsRuntimeStreamExtensions").GetMethods().First(delegate(MethodInfo m) { return m.Name == "AsStreamForRead" && m.GetParameters().Length == 1; });
            Type tm = Type.GetType(C + "Manager" + R, true), ts = Type.GetType(C + R, true), tp = Type.GetType(C + "MediaProperties" + R, true), tl = Type.GetType(C + "TimelineProperties" + R, true), ti = Type.GetType(C + "PlaybackInfo" + R, true);
            Type tr = Type.GetType("Windows.Storage.Streams.IRandomAccessStreamReference, Windows.Storage.Streams, ContentType=WindowsRuntime", true), tc = Type.GetType("Windows.Storage.Streams.IRandomAccessStreamWithContentType, Windows.Storage.Streams, ContentType=WindowsRuntime", true);
            object mgr = Wait(tm.GetMethod("RequestAsync").Invoke(null, null), tm); Status = Sp.T("l\u00e4uft", "running"); string seen = null; int tries = 0;
            while (true)
            {
                try
                {
                    object s = tm.GetMethod("GetCurrentSession").Invoke(mgr, null);
                    if (s == null) { Playing = false; Title = ""; seen = null; }
                    else
                    {
                        var inf = ts.GetMethod("GetPlaybackInfo").Invoke(s, null); bool play = Convert.ToInt32(P(ti, inf, "PlaybackStatus")) == 4;
                        var line = ts.GetMethod("GetTimelineProperties").Invoke(s, null); var p = (TimeSpan)P(tl, line, "Position"); var up = ((DateTimeOffset)P(tl, line, "LastUpdatedTime")).UtcDateTime; Length = (TimeSpan)P(tl, line, "EndTime");
                        pos = p; at = (DateTime.UtcNow - up).TotalHours > 12 ? DateTime.UtcNow : up; Playing = play; App = Convert.ToString(P(ts, s, "SourceAppUserModelId"));
                        var pr = Wait(ts.GetMethod("TryGetMediaPropertiesAsync").Invoke(s, null), tp); string t = P(tp, pr, "Title") as string ?? "", a = P(tp, pr, "Artist") as string ?? ""; Album = P(tp, pr, "AlbumTitle") as string ?? "";
                        string id = t + "|" + a; if (id != seen) { tries = 0; seen = id; Cover = null; } Title = t; Artist = a;
                        if (Cover == null && tries++ < 4)
                        {
                            object th = P(tp, pr, "Thumbnail"); if (th != null) { object st = Wait(tr.GetMethod("OpenReadAsync").Invoke(th, null), tc); using (var x = (Stream)asStream.Invoke(null, new[] { st })) using (var ms = new MemoryStream()) { x.CopyTo(ms); ms.Position = 0; using (var im = Image.FromStream(ms)) Cover = new Bitmap(im, 400, 400 * im.Height / Math.Max(1, im.Width)); } }
                        }
                    }
                    Status = Sp.T("l\u00e4uft", "running");
                }
                catch (Exception e) { var i = e.InnerException ?? e; Status = i.Message; Log.Add("Musik", i); }
                Thread.Sleep(1000);
            }
        }
        catch (Exception e) { var i = e.InnerException ?? e; Status = Sp.T("geht auf diesem PC nicht", "doesn't work on this PC"); Log.Add("Musik", i); }
    }
}

class Event { public DateTime Start, End; public bool AllDay; public string Title, Place; }

// Kalender ueber die geheime iCal-Adresse (Google, GMX, Outlook, iCloud ...). Nur lesen.
static class Calendar2
{
    public static volatile List<Event> Next = new List<Event>(); public static volatile string Error = ""; public static volatile bool Refresh = true;
    public static bool Used { get { return Store.Secret("KalenderAdressen") != ""; } }
    static DateTime Date(string v, string par, out bool day)
    {
        day = v.Length == 8; if (day) return DateTime.ParseExact(v, "yyyyMMdd", CultureInfo.InvariantCulture);
        var t = DateTime.ParseExact(v.TrimEnd('Z').Substring(0, 15), "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture); if (v.EndsWith("Z")) return DateTime.SpecifyKind(t, DateTimeKind.Utc).ToLocalTime();
        var m = Regex.Match(par, "TZID=\"?([^;:\"]+)"); if (m.Success) try { string id = m.Groups[1].Value; if (Regex.IsMatch(id, "Europe/(Berlin|Vienna|Zurich|Paris|Rome|Amsterdam|Brussels|Madrid|Busingen)")) id = "W. Europe Standard Time"; else if (id == "Europe/London") id = "GMT Standard Time"; else if (id == "America/New_York") id = "Eastern Standard Time"; return TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(t, DateTimeKind.Unspecified), TimeZoneInfo.FindSystemTimeZoneById(id), TimeZoneInfo.Local); } catch { }
        return t;
    }
    static string Clean(string s) { return s.Replace("\\n", " ").Replace("\\N", " ").Replace("\\,", ",").Replace("\\;", ";").Replace("\\\\", "\\").Trim(); }
    public static List<Event> Parse(string ics, DateTime from, DateTime to)
    {
        var res = new List<Event>(); ics = Regex.Replace(ics, "\r?\n[ \t]", ""); var moved = new HashSet<string>(); var all = new List<Dictionary<string, string>>();
        foreach (Match b in Regex.Matches(ics, "BEGIN:VEVENT(.*?)END:VEVENT", RegexOptions.Singleline))
        {
            var d = new Dictionary<string, string>(); string body = Regex.Replace(b.Groups[1].Value, "BEGIN:VALARM.*?END:VALARM", "", RegexOptions.Singleline);
            foreach (string l in body.Split('\n')) { var m = Regex.Match(l.Trim('\r'), "^([A-Z-]+)((?:;[^:;=]+=(?:\"[^\"]*\"|[^:;]*))*):(.*)$"); if (!m.Success) continue; string k = m.Groups[1].Value; if (k == "EXDATE" && d.ContainsKey(k)) d[k] += "," + m.Groups[3].Value; else { d[k] = m.Groups[3].Value; d[k + "#"] = m.Groups[2].Value; } }
            if (!d.ContainsKey("DTSTART")) continue; all.Add(d); bool x; if (d.ContainsKey("RECURRENCE-ID") && d.ContainsKey("UID")) try { moved.Add(d["UID"] + Date(d["RECURRENCE-ID"], d["RECURRENCE-ID#"], out x).ToString("yyyyMMddHHmm")); } catch { }
        }
        foreach (var d in all) try
        {
            string v; if (d.TryGetValue("STATUS", out v) && v == "CANCELLED") continue; bool day, x; var s = Date(d["DTSTART"], d["DTSTART#"], out day); var e = d.ContainsKey("DTEND") ? Date(d["DTEND"], d["DTEND#"], out x) : day ? s.AddDays(1) : s; var len = e - s;
            string title = d.ContainsKey("SUMMARY") ? Clean(d["SUMMARY"]) : Sp.T("Termin", "Event"), place = d.ContainsKey("LOCATION") ? Clean(d["LOCATION"]) : "";
            var ex = new HashSet<DateTime>(); if (d.TryGetValue("EXDATE", out v)) foreach (string q in v.Split(',')) try { ex.Add(Date(q.Trim(), d["EXDATE#"], out x)); } catch { }
            Action<DateTime> add = delegate(DateTime t) { if (t + len > from && t < to && !ex.Contains(t)) res.Add(new Event { Start = t, End = t + len, AllDay = day, Title = title, Place = place }); };
            if (!d.TryGetValue("RRULE", out v)) { add(s); continue; }
            var r = v.Split(';').Select(delegate(string q) { return q.Split('='); }).Where(delegate(string[] q) { return q.Length == 2; }).ToDictionary(delegate(string[] q) { return q[0]; }, delegate(string[] q) { return q[1].Trim(); });
            string f = r.ContainsKey("FREQ") ? r["FREQ"] : ""; int iv = r.ContainsKey("INTERVAL") ? Math.Max(1, int.Parse(r["INTERVAL"])) : 1, cnt = r.ContainsKey("COUNT") ? int.Parse(r["COUNT"]) : int.MaxValue, n = 0; var until = r.ContainsKey("UNTIL") ? Date(r["UNTIL"], "", out x) : DateTime.MaxValue; if (until != DateTime.MaxValue && until.TimeOfDay == TimeSpan.Zero) until = until.AddDays(1).AddSeconds(-1);
            string uid = d.ContainsKey("UID") ? d["UID"] : ""; string[] wd = { "SU", "MO", "TU", "WE", "TH", "FR", "SA" }; var by = r.ContainsKey("BYDAY") ? r["BYDAY"].Split(',') : new string[0];
            Func<DateTime, bool> hit = delegate(DateTime t) { if (t < s) return true; if (t > until || ++n > cnt) return false; if (!moved.Contains(uid + t.ToString("yyyyMMddHHmm"))) add(t); return true; };
            var c = s; for (int i = 0; i < 20000 && c < to; i++)
            {
                bool go = true;
                if (f == "DAILY") { go = by.Length > 0 && !by.Contains(wd[(int)c.DayOfWeek]) || hit(c); c = c.AddDays(iv); }
                else if (f == "WEEKLY")
                {
                    if (by.Length == 0) { go = hit(c); c = c.AddDays(7 * iv); }
                    else { var mon = c.AddDays(-(((int)c.DayOfWeek + 6) % 7)); for (int k = 0; k < 7 && go; k++) { var t = mon.AddDays(k); if (by.Contains(wd[(int)t.DayOfWeek])) go = hit(t); } c = mon.AddDays(7 * iv); }
                }
                else if (f == "MONTHLY")
                {
                    var q = by.Length == 1 ? Regex.Match(by[0], "^(-?\\d)([A-Z]{2})$") : Match.Empty; var first = new DateTime(s.Year, s.Month, 1).Add(s.TimeOfDay).AddMonths(i * iv); c = first;
                    if (q.Success) { int k = int.Parse(q.Groups[1].Value), w = Array.IndexOf(wd, q.Groups[2].Value); DateTime t; if (k > 0) { t = first; while ((int)t.DayOfWeek != w) t = t.AddDays(1); t = t.AddDays(7 * (k - 1)); } else { t = first.AddMonths(1).AddDays(-1); while ((int)t.DayOfWeek != w) t = t.AddDays(-1); t = t.AddDays(7 * (k + 1)); } go = t.Month != first.Month || hit(t); }
                    else if (s.Day <= DateTime.DaysInMonth(first.Year, first.Month)) go = hit(first.AddDays(s.Day - 1));
                }
                else if (f == "YEARLY") { int y = s.Year + i * iv; c = new DateTime(y, 1, 1); if (!(s.Month == 2 && s.Day == 29 && !DateTime.IsLeapYear(y))) go = hit(new DateTime(y, s.Month, s.Day).Add(s.TimeOfDay)); }
                else { add(s); break; }
                if (!go) break;
            }
        }
        catch (Exception e) { Log.Add("Termin", e); }
        return res.OrderBy(delegate(Event q) { return q.Start; }).ThenBy(delegate(Event q) { return q.Title; }).ToList();
    }
    public static void Loop()
    {
        var w = Stopwatch.StartNew(); long next = 0; var raw = new List<string>();
        while (true)
        {
            if (Refresh || w.ElapsedMilliseconds >= next)
            {
                Refresh = false; string err = ""; var l = new List<Event>();
                foreach (string u in Store.Secret("KalenderAdressen").Split('\n')) { string a = u.Trim(); if (a == "") continue; try { l.AddRange(Parse(Web.Get(Regex.Replace(a, "^webcals?:", "https:")), DateTime.Now, DateTime.Today.AddDays(60))); } catch (Exception e) { err = Web.Nice(e); Log.Add("Kalender", e); } }
                if (err == "" || l.Count > 0) Next = l.OrderBy(delegate(Event q) { return q.Start; }).ToList(); Error = err; next = w.ElapsedMilliseconds + (err == "" ? 900000 : 180000);
            }
            Thread.Sleep(500);
        }
    }
    public static List<Event> Upcoming(int n) { var t = DateTime.Now; return Next.Where(delegate(Event q) { return q.End > t || q.Start >= t; }).Take(n).ToList(); }
}

static class News
{
    static readonly string[][] De = { new[] { "Tagesschau", "https://www.tagesschau.de/index~rss2.xml" }, new[] { "n-tv", "https://www.n-tv.de/rss" }, new[] { "Spiegel", "https://www.spiegel.de/schlagzeilen/index.rss" }, new[] { Sp.T("ORF (\u00d6sterreich)", "ORF (Austria, German)"), "https://rss.orf.at/news.xml" }, new[] { Sp.T("SRF (Schweiz)", "SRF (Switzerland, German)"), "https://www.srf.ch/news/bnf/rss/1646" }, new[] { Sp.T("heise (Technik)", "heise (tech, German)"), "https://www.heise.de/rss/heise-atom.xml" }, new[] { Sp.T("Golem (Technik)", "Golem (tech, German)"), "https://rss.golem.de/rss.php?feed=RSS2.0" }, new[] { Sp.T("kicker (Sport)", "kicker (sports, German)"), "https://newsfeed.kicker.de/news/aktuell" } };
    static readonly string[][] Eng = { new[] { Sp.T("Sky News (Englisch)", "Sky News (UK)"), "https://feeds.skynews.com/feeds/rss/home.xml" }, new[] { Sp.T("NPR (USA, Englisch)", "NPR (USA)"), "https://feeds.npr.org/1001/rss.xml" }, new[] { Sp.T("CBS News (USA, Englisch)", "CBS News (USA)"), "https://www.cbsnews.com/latest/rss/main" }, new[] { Sp.T("Engadget (Technik, Englisch)", "Engadget (tech)"), "https://www.engadget.com/rss.xml" }, new[] { Sp.T("ESPN (Sport, Englisch)", "ESPN (sports)"), "https://www.espn.com/espn/rss/news" } };
    public static readonly string[][] Quellen = Sp.Art != 0 ? Eng.Concat(De).ToArray() : De.Concat(Eng).ToArray(); public static string Default { get { return Quellen[0][1]; } }
    public static volatile List<string[]> Items = new List<string[]>(); public static volatile string Source = "", Error = ""; public static volatile bool Refresh = true;
    public static List<string[]> Parse(string xml, out string source)
    {
        var d = new XmlDocument(); d.XmlResolver = null; d.LoadXml(Regex.Replace(xml, "<!DOCTYPE[^>]*>", "")); var l = new List<string[]>(); source = "";
        foreach (XmlNode n in d.GetElementsByTagName("*"))
        {
            if (source == "" && n.LocalName == "title") source = n.InnerText.Trim(); if (n.LocalName != "item" && n.LocalName != "entry") continue; string t = "", w = "";
            foreach (XmlNode c in n.ChildNodes) { if (c.LocalName == "title") t = c.InnerText; if (c.LocalName == "pubDate" || c.LocalName == "updated" || c.LocalName == "date") w = c.InnerText; }
            t = WebUtility.HtmlDecode(WebUtility.HtmlDecode(Regex.Replace(t, "<[^>]+>", ""))).Trim(); w = Regex.Replace(Regex.Replace(w, "\\bEST$", "-0500"), "\\bEDT$", "-0400"); DateTime at; if (t != "" && l.Count < 20) l.Add(new[] { t, DateTime.TryParse(w, CultureInfo.InvariantCulture, DateTimeStyles.None, out at) ? (at.Date == DateTime.Today ? "" : at.ToString(Sp.T("dd.MM. ", "d MMM "))) + at.Uhr() + Uhrzeit.Wort : "" });
        }
        return l;
    }
    public static void Loop()
    {
        var w = Stopwatch.StartNew(); long next = 0;
        while (true)
        {
            if (Program.Wanted(14) && (Refresh || w.ElapsedMilliseconds >= next)) { Refresh = false; try { string s; var l = Parse(Web.Get(Store.S("NachrichtenAdresse", Default)), out s); Items = l; Source = s; Error = ""; next = w.ElapsedMilliseconds + 600000; } catch (Exception e) { Error = Web.Nice(e); Log.Add("Nachrichten", e); next = w.ElapsedMilliseconds + 120000; } }
            Thread.Sleep(500);
        }
    }
}

// Solaranlage: Shelly, OpenDTU, Fronius oder eine beliebige JSON-Adresse im Heimnetz.
static class Solar
{
    public static readonly string[] Kinds = { Sp.T("Aus", "Off"), "Shelly", "OpenDTU", "Fronius", Sp.T("Andere (JSON-Adresse)", "Other (JSON address)") };
    public static double Power, Day = -1, Grid = double.NaN; public static volatile bool Ok, Refresh = true; public static volatile string Error = ""; public static readonly Queue<double> Hist = new Queue<double>(); public static double Peak = 100;
    static string Host { get { string h = Store.S("SolarAdresse", "").Trim(); return h.StartsWith("http") ? h.TrimEnd('/') : "http://" + h; } }
    static double Unit(object o) { double v = Net.N(Web.Path(o, "v")); string u = Net.S(Web.Path(o, "u")); return u == "kW" || u == "kWh" && false ? v * 1000 : v; }
    public static void Poll(int kind, Func<string, string> get)
    {
        double p = 0, d = -1, g = double.NaN;
        if (kind == 1)
        {
            Dictionary<string, object> o; try { o = Net.Json(get("/rpc/Shelly.GetStatus")); } catch (WebException e) { if (Web.Code(e) == 0) throw; o = Net.Json(get("/status")); }
            foreach (var k in o)
            {
                if (k.Key.StartsWith("em:")) p += Net.N(Web.Path(k.Value, "total_act_power")); else if (Regex.IsMatch(k.Key, "^(switch|pm1|cover|em1):")) p += Net.N(Web.Path(k.Value, k.Key.StartsWith("em1") ? "act_power" : "apower"));
                else if (k.Key == "meters" && !o.ContainsKey("emeters") || k.Key == "emeters") foreach (object m in (object[])k.Value) p += Net.N(Web.Path(m, "power"));
            }
            p = Math.Abs(p); // je nach Einbau zaehlt der Shelly rueckwaerts
        }
        else if (kind == 2) { var o = Net.Json(get("/api/livedata/status")); p = Unit(Web.Path(o, "total.Power")); d = Net.N(Web.Path(o, "total.YieldDay.v")); if (Net.S(Web.Path(o, "total.YieldDay.u")) == "kWh") d *= 1000; }
        else if (kind == 3) { var o = Net.Json(get("/solar_api/v1/GetPowerFlowRealtimeData.fcgi")); var s = Web.Path(o, "Body.Data.Site"); if (s == null) throw new Exception(Sp.T("Antwort passt nicht zu Fronius", "The reply doesn't match Fronius")); p = Net.N(Web.Path(s, "P_PV")); var e = Web.Path(s, "E_Day"); if (e != null) d = Net.N(e); var q = Web.Path(s, "P_Grid"); if (q != null) g = Net.N(q); }
        else { var o = Net.Json(get("")); string a = Store.S("SolarFeld", "power"), b = Store.S("SolarTagFeld", ""); var v = Web.Path(o, a); if (v == null) throw new Exception(Sp.T("Feld \u201e", "Field \u201c") + a + Sp.T("\u201c nicht gefunden", "\u201d not found")); p = Net.N(v); if (b != "") d = Net.N(Web.Path(o, b)); }
        Power = p; Day = d; Grid = g; Ok = true; Error = ""; Peak = Math.Max(Peak, p); lock (Hist) Stats.Push(Hist, p);
    }
    public static void Loop()
    {
        long next = 0; var w = Stopwatch.StartNew();
        while (true)
        {
            int k = Store.I("SolarArt", 0);
            if (k > 0 && Store.S("SolarAdresse", "") != "" && (Refresh || w.ElapsedMilliseconds >= next)) { Refresh = false; try { Poll(k, delegate(string p) { return Web.Get(Host + p); }); next = w.ElapsedMilliseconds + 10000; } catch (Exception e) { Ok = false; Error = Web.Nice(e); Log.Add("Solar", e); next = w.ElapsedMilliseconds + 60000; } }
            else if (k == 0) Ok = false;
            Thread.Sleep(500);
        }
    }
}

class Count { public string Name; public DateTime At; public bool Yearly; }
static class Countdown
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static DateTime TimerEnd = DateTime.MinValue; public static string TimerName = "";
    public static List<Count> Load()
    {
        var l = new List<Count>(); foreach (string z in Store.S("Countdowns", "").Split('\n')) { var p = z.Split('\t'); DateTime t; if (p.Length == 3 && DateTime.TryParseExact(p[1], "yyyyMMddHHmm", Inv, DateTimeStyles.None, out t)) l.Add(new Count { Name = p[0], At = t, Yearly = p[2] == "1" }); } return l;
    }
    public static void Save(List<Count> l) { Store.SetS("Countdowns", string.Join("\n", l.Select(delegate(Count c) { return c.Name.Replace('\t', ' ').Replace('\n', ' ') + "\t" + c.At.ToString("yyyyMMddHHmm", Inv) + "\t" + (c.Yearly ? "1" : "0"); }))); }
    static DateTime NextOf(Count c, DateTime now) { if (!c.Yearly) return c.At; for (int y = now.Year; ; y++) { if (c.At.Month == 2 && c.At.Day == 29 && !DateTime.IsLeapYear(y)) continue; var t = new DateTime(y, c.At.Month, c.At.Day).Add(c.At.TimeOfDay); if (t.Date >= now.Date) return t; } }
    // Feierabend als Minuten seit Mitternacht; Montag bis Donnerstag und Freitag getrennt
    public static DateTime WorkEnd(DateTime now)
    {
        if (!Store.B("Feierabend", true)) return DateTime.MinValue; var d = now.DayOfWeek; if (d == DayOfWeek.Saturday || d == DayOfWeek.Sunday) return DateTime.MinValue; var t = now.Date.AddMinutes(Store.I(d == DayOfWeek.Friday ? "FeierabendFr" : "FeierabendMoDo", d == DayOfWeek.Friday ? 900 : 975)); return t > now ? t : DateTime.MinValue;
    }
    public static List<Count> Active(DateTime now)
    {
        var l = new List<Count>(); if (TimerEnd > now) l.Add(new Count { Name = TimerName == "" ? Sp.T("Timer", "Timer") : TimerName, At = TimerEnd }); var w = WorkEnd(now); if (w > now) l.Add(new Count { Name = Sp.T("Feierabend", "End of work"), At = w });
        var r = new List<Count>(); foreach (var c in Load()) { var t = NextOf(c, now); if (t.Date >= now.Date && (t > now || t.TimeOfDay == TimeSpan.Zero)) r.Add(new Count { Name = c.Name, At = t }); } l.AddRange(r.OrderBy(delegate(Count c) { return c.At; })); return l;
    }
    public static void Tick(DateTime now)
    {
        if (TimerEnd != DateTime.MinValue && now >= TimerEnd) { TimerEnd = DateTime.MinValue; Licht.Los(0, TimerName == "" ? Sp.T("Zeit ist um!", "Time's up!") : TimerName, Color.FromArgb(255, 150, 60)); Alert.Show(Sp.T("Zeit ist um!", "Time's up!"), TimerName == "" ? Sp.T("Dein Timer ist abgelaufen", "Your timer has finished") : TimerName, Color.FromArgb(255, 150, 60), 60); try { System.Media.SystemSounds.Exclamation.Play(); } catch { } }
    }
    public static string[] Parts(DateTime at, DateTime now)
    {
        if (at.Date == now.Date && at <= now) return new[] { Sp.T("Heute!", "Today!"), "" }; var d = at - now;
        if (at.TimeOfDay == TimeSpan.Zero || d.TotalDays >= 3) { int n = (int)(at.Date - now.Date).TotalDays; return new[] { n == 1 ? Sp.T("morgen", "tomorrow") : n.ToString(), n == 1 ? "" : Sp.T("Tage", "days") }; }
        if (d.TotalHours >= 24) return new[] { ((int)d.TotalHours).ToString(), Sp.T("Stunden", "hours") }; if (d.TotalHours >= 1) return new[] { (int)d.TotalHours + ":" + d.Minutes.ToString("00"), Sp.T("Std", "h") }; return new[] { d.Minutes + ":" + d.Seconds.ToString("00"), Sp.T("Min", "min") };
    }
}

// Spiele: erkennt ein Programm im Vollbild und liest FPS vom RivaTuner Statistics Server (MSI Afterburner), falls der laeuft.
static class Game
{
    [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Ri, B; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int p); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder b, int n);
    public static volatile bool Running; public static volatile string Name = ""; public static double Fps = -1; public static volatile string Note = "", Stand = ""; public static readonly Queue<double> Hist = new Queue<double>(); static int pid;
    static readonly string[] Not = { "explorer", "chrome", "msedge", "firefox", "opera", "brave", "vlc", "wmplayer", "powerpnt", "langblick", "applicationframehost", "lockapp", "searchhost", "shellexperiencehost", "netflix", "spotify", "obs64", "claude", "discord", "code", "devenv", "teams", "ms-teams", "slack", "whatsapp", "telegram", "signal", "thunderbird", "outlook", "olk", "winword", "excel", "onenote", "acrobat", "acrord32", "vivaldi", "steam", "steamwebhelper", "epicgameslauncher", "mpc-hc64", "potplayermini64", "plex", "photos", "windowsterminal", "notepad", "anycubicslicernext", "orca-slicer", "bambu-studio", "prusa-slicer", "ultimaker-cura", "photoshop", "blender", "mstsc", "anydesk", "teamviewer", "parsecd", "rustdesk", "kodi", "mpv", "mpvnet", "powerdvd", "potplayer", "mpc-be64", "soffice.bin", "simpress", "virtualboxvm", "vmware", "vmconnect", "vncviewer", "i_view64", "i_view32", "xnview", "xnviewmp", "taskmgr", "systemsettings", "startmenuexperiencehost", "textinputhost", "screenclippinghost", "snippingtool", "galaxyclient", "battle.net", "eadesktop", "ubisoftconnect" };
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h); [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int n);
    // Ein grossgezogenes Fenster mit normalem Rahmen ist kein Spiel, auch wenn es den ganzen Monitor fuellt. Programme auf Chromium-Basis (Claude, Discord) auch nicht
    public static bool Fenster(string klasse, bool gross, int stil) { return gross && (stil & 0x40000) != 0 || klasse.StartsWith("Chrome_WidgetWin") || klasse == "MozillaWindowClass" || klasse == "ApplicationFrameWindow" && gross; }
    // Eigene Wahl, je Zeile ein Programm: was kein Spiel ist, und was auch im normalen Fenster eins ist
    static string[] keins, eins; public static string Letztes = ""; public static bool LetztesVoll; static string[] Lies(string k) { return Store.S(k, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries); }
    static string[] Keins { get { return keins ?? (keins = Lies("KeinSpiel")); } } static string[] Eins { get { return eins ?? (eins = Lies("EinSpiel")); } }
    public static bool Fest(string n) { n = n.ToLowerInvariant(); return Not.Contains(n) || n.EndsWith(".scr"); } public static bool Kein(string n) { return Fest(n) || Keins.Contains(n.ToLowerInvariant()); } public static bool Immer(string n) { return Eins.Contains(n.ToLowerInvariant()); }
    // 0 ist kein Spiel, 1 doch ein Spiel, 2 ist ein Spiel, 3 doch kein Spiel: was der Knopf beim letzten Programm anbietet
    public static int Frage(string n) { n = n.ToLowerInvariant(); return Keins.Contains(n) ? 1 : Eins.Contains(n) ? 3 : LetztesVoll ? 0 : 2; }
    public static void Umschalten(string n) { if (n == "") return; int f = Frage(n); n = n.ToLowerInvariant(); var k = Keins.ToList(); var e = Eins.ToList(); if (f == 0) k.Add(n); else if (f == 1) k.Remove(n); else if (f == 2) e.Add(n); else e.Remove(n); keins = k.ToArray(); eins = e.ToArray(); Store.SetS("KeinSpiel", string.Join("\n", keins)); Store.SetS("EinSpiel", string.Join("\n", eins)); }
    public static double ReadFps(byte[] m, int want, long tick)
    {
        if (m.Length < 32 || BitConverter.ToUInt32(m, 0) != 0x52545353) return -1; int size = BitConverter.ToInt32(m, 8), off = BitConverter.ToInt32(m, 12), n = BitConverter.ToInt32(m, 16); if (size < 280 || off < 0 || n < 0 || n > 4096) return -1; double best = -1; uint newest = 0;
        for (int i = 0; i < n && off + (long)(i + 1) * size <= m.Length; i++)
        {
            int o = off + i * size, p = BitConverter.ToInt32(m, o); if (p == 0 || want != 0 && p != want) continue; uint t0 = BitConverter.ToUInt32(m, o + 268), t1 = BitConverter.ToUInt32(m, o + 272), fr = BitConverter.ToUInt32(m, o + 276);
            if (t1 <= t0 || t1 < newest || unchecked((uint)tick - t1) > 3000) continue; newest = t1; best = 1000.0 * fr / (t1 - t0);
        }
        return best;
    }
    // Antwort des eigenen Messdienstes: erste Zeile Zustand, danach je Programm Nummer und Bilder pro Sekunde
    public static double Own(string t, int pid)
    {
        if (!t.StartsWith("FPS1 ")) { Stand = "Messdienst ist zu alt"; Note = Sp.T("Messung neu einbauen", "Reinstall sensors"); return -1; }
        var z = t.Split('\n'); Stand = z[0].Substring(5); Note = "";
        foreach (string x in z.Skip(1)) { var w = x.Split(' '); double f; if (w.Length == 2 && w[0] == pid.ToString() && double.TryParse(w[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) return f; }
        return -1;
    }
    // "Palworld-Win64-Shipping" wird zu "Palworld"
    public static string Schoen(string n) { string t = Regex.Replace(n, "([-_. ]?(Win(64|32|GDK)|WinGDK|x64|x86|64bit|Shipping|DX1[12]|Vulkan|Client))+$", "", RegexOptions.IgnoreCase); return t == "" ? n : t; }
    // Rueckblick nach dem Spielen: zaehlt nur die Zeit im Vordergrund
    public static double Grad = -1; static int sPid; static string sName = ""; static double sSek, sFps, sMax; static int sZahl; static DateTime sZuletzt;
    public static void Zaehlen(bool voll, int p, double f)
    {
        var n = DateTime.Now; double d = Math.Max(0, Math.Min(5, (n - sZuletzt).TotalSeconds)); sZuletzt = n;
        if (voll) { if (p != sPid) { sPid = p; sName = Name; sSek = sFps = sMax = 0; sZahl = 0; d = 0; } sSek += d; Jahr.Spiel(sName, d); if (f >= 1) { sFps += f; sZahl++; } sMax = Math.Max(sMax, Grad); return; }
        if (sPid == 0) return; try { using (var q = Process.GetProcessById(sPid)) if (q.ProcessName == sName) return; } catch (ArgumentException) { } string t = Rueckblick(); sPid = 0;
        if (t != "" && Store.B("Rueckblick", true) && !Party.Full) Alert.Show(Schoen(sName) + ": " + Dauer(sSek), t, Color.FromArgb(120, 220, 130), 15);
    }
    public static string Dauer(double s) { int m = (int)Math.Round(s / 60); return m < 60 ? m + Sp.T(" Minuten", " minutes") : m / 60 + Sp.T(" Std", " h") + (m % 60 == 0 ? "" : " " + m % 60 + Sp.T(" Min", " min")); }
    static string Rueckblick()
    {
        if (sSek < 300) return ""; var l = new List<string>(); if (sZahl > 30) l.Add(Sp.T("im Schnitt ", "average ") + (sFps / sZahl).ToString("0") + " FPS"); if (sMax > 0) l.Add(Sp.T("Grafikkarte h\u00f6chstens ", "graphics card up to ") + Mass.Pc(sMax)); string t = string.Join(", ", l.ToArray()); return t == "" ? Sp.T("Gut gespielt!", "Well played!") : char.ToUpper(t[0]) + t.Substring(1);
    }
    public static void Loop()
    {
        while (true)
        {
            try
            {
                bool full = false; int p = 0; var h = GetForegroundWindow(); R r; if (h != IntPtr.Zero && GetWindowRect(h, out r))
                {
                    var cn = new StringBuilder(64); GetClassName(h, cn, 64); string c = cn.ToString(); GetWindowThreadProcessId(h, out p);
                    foreach (var s in System.Windows.Forms.Screen.AllScreens) { var b = s.Bounds; if (r.L <= b.Left && r.T <= b.Top && r.Ri >= b.Right && r.B >= b.Bottom) full = true; }
                    if (full && (c == "WorkerW" || c == "Progman" || c == "Shell_TrayWnd" || Fenster(c, IsZoomed(h), GetWindowLong(h, -16)))) full = false; if (p > 0 && c != "WorkerW" && c != "Progman" && c != "Shell_TrayWnd") using (var pr = Process.GetProcessById(p)) { string n = pr.ProcessName; if (!Fest(n)) { Letztes = n; LetztesVoll = full; } if (Kein(n)) full = false; else if (Immer(n)) full = true; if (full) Name = n; }
                }
                Running = full; if (full) pid = p; double f = -1;
                try { using (var mm = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read)) using (var v = mm.CreateViewStream(0, 0, MemoryMappedFileAccess.Read)) using (var ms = new MemoryStream()) { v.CopyTo(ms); f = ReadFps(ms.ToArray(), full ? p : 0, Environment.TickCount); } } catch (FileNotFoundException) { }
                if (f < 0 && full) try { f = Own(Net.Http("GET", "http://127.0.0.1:" + Messdienst.Port + "/fps"), p); } catch (System.Net.WebException) { Stand = "kein Messdienst"; Note = Messdienst.Installed ? Sp.T("Messung antwortet nicht", "Sensors not responding") : Sp.T("Messung fehlt noch", "Sensors not installed"); }
                Zaehlen(full, p, f); Fps = f; if (f >= 0) lock (Hist) Stats.Push(Hist, f);
            }
            catch (Exception e) { Running = false; Log.Add("Spiele", e); }
            Thread.Sleep(1000);
        }
    }
}

// Fernbedienung fuers Handy: kleine Webseite nur im eigenen WLAN, mit geheimem Code in der Adresse.
static class Phone
{
    public const int Port = 8123; public static int Battery = -1; public static bool Charging; public static DateTime Seen; public static volatile Bitmap Picture, Tall; public static volatile string Status = Sp.T("aus", "off"); public static volatile Action<string, string> Command; static volatile TcpListener lis; static int busy;
    public static string Code { get { string c = Store.Secret("HandyCode"); if (c == "") { var b = new byte[9]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); c = Convert.ToBase64String(b).Replace('+', 'a').Replace('/', 'b'); Store.SetSecret("HandyCode", c); } return c; } }
    public static string Ip
    {
        get { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Any(delegate(GatewayIPAddressInformation g) { return g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any); })) foreach (var u in n.GetIPProperties().UnicastAddresses) if (u.Address.AddressFamily == AddressFamily.InterNetwork) return u.Address.ToString(); return "127.0.0.1"; }
    }
    public static string Url { get { return "http://" + Ip + ":" + Port + "/" + Code + "/"; } }
    public static void Start()
    {
        Stop(); if (!Store.B("Handy", false)) return; var l = new TcpListener(IPAddress.Any, Port); try { l.Start(8); } catch (SocketException e) { Status = Sp.T("Anschluss belegt", "Port already in use"); Log.Add("Handy", e); return; } lis = l; Status = Sp.T("bereit", "ready");
        var th = new Thread(delegate() { while (lis == l) try { var c = l.AcceptTcpClient(); if (Interlocked.Increment(ref busy) > 8) { Interlocked.Decrement(ref busy); c.Close(); continue; } ThreadPool.QueueUserWorkItem(delegate { try { using (c) Serve(c); } catch (Exception) { } finally { Interlocked.Decrement(ref busy); } }); } catch (Exception) { if (lis == l) Thread.Sleep(300); } }); th.IsBackground = true; th.Start();
    }
    public static void Stop() { var l = lis; lis = null; Status = Sp.T("aus", "off"); if (l != null) try { l.Stop(); } catch { } }
    public static bool Local(IPAddress a) { if (IPAddress.IsLoopback(a)) return true; var b = a.GetAddressBytes(); return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 && b[1] == 254); }
    static string Line(Stream s) { var b = new StringBuilder(); int c; while ((c = s.ReadByte()) >= 0 && c != '\n') { if (b.Length > 6000) throw new IOException(); if (c != '\r') b.Append((char)c); } string t = b.ToString(); return t.Any(delegate(char q) { return q > 127; }) ? Encoding.UTF8.GetString(t.Select(delegate(char q) { return (byte)q; }).ToArray()) : t; }
    static void Serve(TcpClient c)
    {
        if (!Local(((IPEndPoint)c.Client.RemoteEndPoint).Address)) return; c.ReceiveTimeout = 8000; c.SendTimeout = 8000; var net = c.GetStream(); var s = new BufferedStream(net); var q = Line(s).Split(' '); if (q.Length < 2) return; int len = 0, lines = 0; string h;
        while ((h = Line(s)) != "") { if (++lines > 100) return; if (h.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) int.TryParse(h.Substring(15).Trim(), out len); }
        string path = q[1], qs = ""; int i = path.IndexOf('?'); if (i >= 0) { qs = path.Substring(i + 1); path = path.Substring(0, i); }
        string pre = "/" + Code + "/"; int code = 200; string type = "text/plain; charset=utf-8", text = "ok";
        if (!path.StartsWith(pre, StringComparison.Ordinal)) { Thread.Sleep(500); code = 404; text = Sp.T("Falsche Adresse. Bitte den QR-Code neu scannen.", "Wrong address. Please scan the QR code again."); }
        else
        {
            var a = new Dictionary<string, string>(); foreach (string p in qs.Split('&')) { int e = p.IndexOf('='); if (e > 0) a[p.Substring(0, e)] = Uri.UnescapeDataString(p.Substring(e + 1).Replace('+', ' ')); } Func<string, string> A = delegate(string k) { string v; return a.TryGetValue(k, out v) ? v : ""; }; string cmd = path.Substring(pre.Length); int num; Seen = DateTime.Now;
            if (cmd == "") { type = "text/html; charset=utf-8"; text = Page(); }
            else if (cmd == "akku") { if (int.TryParse(Regex.Match(A("wert"), "\\d+").Value, out num) && num <= 100) Battery = num; string l = A("laedt").ToLowerInvariant(); if (l != "") Charging = l == "1" || l == "ja" || l == "true" || l == "an" || l == "on"; }
            else if (cmd == "meldung") { string t = Cut(A("titel"), 60), m = Cut(A("text"), 160); if (t + m != "") Licht.Los(2, t == "" ? Sp.T("Nachricht", "Message") : t, Color.FromArgb(90, 170, 255)); if (t + m != "") Alert.Show(t == "" ? Sp.T("Nachricht", "Message") : t, m, Color.FromArgb(90, 170, 255), 15); }
            else if (cmd == "timer") { if (int.TryParse(A("min"), out num) && num >= 0 && num <= 1440) { Countdown.TimerName = Cut(A("name"), 40); Countdown.TimerEnd = num == 0 ? DateTime.MinValue : DateTime.Now.AddMinutes(num); } }
            else if (cmd == "bild" && q[0] == "POST")
            {
                if (len <= 0 || len > 12000000) { code = 413; text = Sp.T("Bild zu gro\u00df", "Picture too large"); }
                else { var b = new byte[len]; int o = 0, n; while (o < len && (n = s.Read(b, o, len - o)) > 0) o += n; try { using (var im = Image.FromStream(new MemoryStream(b))) { if ((long)im.Width * im.Height > 60000000) throw new Exception(); { bool gz = A("ganz") == "1"; Tall = Painter.Fit(im, gz, 462, 1920); Picture = Painter.Fit(im, gz, 1920, 462); } } Do("ansicht", "16"); } catch (Exception) { code = 400; text = Sp.T("Das ist kein Bild", "This is not a picture"); } }
            }
            else if (cmd == "mikro") { if (Mic.Found) Mic.Flip(); else { code = 503; text = Sp.T("Kein Mikrofon gefunden", "No microphone found"); } } else if (cmd == "muell") Muell.Finish(); else if (cmd == "drehen") Program.Turn(); else if (cmd == "streicheln") Tier.Pet(); else if (cmd == "fuettern") Tier.Feed();
            else if (cmd == "ansicht" || cmd == "hell") Do(cmd, A("wert")); else { code = 404; text = Sp.T("Unbekannter Befehl", "Unknown command"); }
        }
        var body = Encoding.UTF8.GetBytes(text); var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + code + (code == 200 ? " OK" : " Fehler") + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length + "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n");
        net.Write(head, 0, head.Length); if (q[0] != "HEAD") net.Write(body, 0, body.Length); net.Flush();
    }
    static void Do(string a, string b) { var c = Command; if (c != null) c(a, b); }
    static string Cut(string s, int n) { s = Regex.Replace(s, "\\s+", " ").Trim(); if (s.Length <= n) return s; while (s.Length >= n) s = Smiley.Shorter(s); return s + "\u2026"; }
    static string Page()
    {
        var b = new StringBuilder(); foreach (var gr in Program.Gruppen) { b.Append("</div><h3>" + WebUtility.HtmlEncode(gr.Name) + "</h3><div class=g>"); foreach (int v in gr.Views) if (v != 7) b.Append("<button onclick=\"go('ansicht?wert=" + v + "',this)\">" + WebUtility.HtmlEncode(Program.ViewNames[v]) + "</button>"); }
        return Sp.T("<!doctype html><html lang=de><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>Langblick</title><link rel=icon href='data:image/png;base64,", "<!doctype html><html lang=en><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>Langblick</title><link rel=icon href='data:image/png;base64,") + Symbol.Png + "'><meta name=theme-color content='#0d0f16'><style>*{box-sizing:border-box}body{margin:0;padding:18px 16px 40px;background:#0d0f16;color:#f0f0f4;font:17px system-ui,sans-serif;max-width:560px;margin:auto}h1{color:#ffb000;font-size:26px;margin:4px 0 14px;display:flex;align-items:center;gap:12px}h2{font-size:17px;color:#a8adbd;margin:26px 0 10px}h3{font-size:15px;font-weight:600;color:#8f95a8;margin:16px 0 8px}.g{display:grid;grid-template-columns:1fr 1fr;gap:9px}button,input{font:inherit;color:inherit;background:#232733;border:1px solid #3a4052;border-radius:12px;padding:14px 12px;width:100%;min-height:50px}button{text-align:left}button:active,.ok{background:#4854d2;border-color:#4854d2}input[type=range]{padding:0;accent-color:#ffb000}.r{display:flex;gap:9px;margin-top:9px}.r button{width:auto;white-space:nowrap}#m{position:fixed;left:16px;right:16px;bottom:16px;background:#4854d2;border-radius:12px;padding:14px;text-align:center;display:none}</style><h1><img src='data:image/png;base64," + Symbol.Png + Sp.T("' width=40 height=40 alt=''>Langblick</h1><h2>Ansicht</h2><div class=g>", "' width=40 height=40 alt=''>Langblick</h1><h2>View</h2><div class=g>") + b +
            Sp.T("</div><h2>Schnell</h2><div class=g><button onclick=\"go('mikro',this)\">Mikro an/aus</button><button onclick=\"go('drehen',this)\">Display drehen</button>", "</div><h2>Quick actions</h2><div class=g><button onclick=\"go('mikro',this)\">Mic on/off</button><button onclick=\"go('drehen',this)\">Rotate display</button>") + (Program.Showing(23) ? Sp.T("<button onclick=\"go('streicheln',this)\">Haustier streicheln</button><button onclick=\"go('fuettern',this)\">Leckerli geben</button>", "<button onclick=\"go('streicheln',this)\">Stroke pet</button><button onclick=\"go('fuettern',this)\">Give a treat</button>") : "") + (Muell.Due(DateTime.Now) == "" ? "" : Sp.T("<button onclick=\"go('muell',this)\">Tonne steht drau\u00dfen</button>", "<button onclick=\"go('muell',this)\">The bin is out</button>")) + Sp.T("</div><h2>Helligkeit</h2><input type=range min=5 max=100 step=5 value=", "</div><h2>Brightness</h2><input type=range min=5 max=100 step=5 value=") + Program.Bright + Sp.T(" aria-label=Helligkeit onchange=\"go('hell?wert='+value)\"><h2>Nachricht aufs Display</h2><input id=t placeholder='Essen ist fertig!' maxlength=160><div class=r><button onclick=\"go('meldung?text='+encodeURIComponent(t.value),this)\">Anzeigen</button></div><h2>Foto aufs Display</h2><input type=file accept='image/*' id=f onchange=pic()><h2>Timer</h2><div class=r><button onclick=\"tm(5,this)\">5 Min</button><button onclick=\"tm(10,this)\">10 Min</button><button onclick=\"tm(15,this)\">15 Min</button><button onclick=\"tm(0,this)\">Aus</button></div><div class=r><input id=n type=number inputmode=numeric min=1 max=1440 placeholder=Minuten aria-label=Minuten><button onclick=\"tm(n.value,this)\">Start</button></div><div id=m role=status></div><script>const $=i=>document.getElementById(i);function say(x){$('m').textContent=x;$('m').style.display='block';clearTimeout(say.t);say.t=setTimeout(()=>$('m').style.display='none',1800)}function go(u,b,o){return fetch(u,o).then(r=>r.ok?say('Erledigt'):r.text().then(say)).catch(()=>say('PC nicht erreichbar'))}function tm(x,b){if(x==='')return say('Bitte Minuten eintragen');go('timer?min='+x,b)}function pic(){const f=$('f').files[0];if(!f)return;createImageBitmap(f).then(i=>{const k=Math.min(1,2400/Math.max(i.width,i.height)),c=document.createElement('canvas');c.width=i.width*k;c.height=i.height*k;c.getContext('2d').drawImage(i,0,0,c.width,c.height);c.toBlob(b=>go('bild',0,{method:'POST',body:b}),'image/jpeg',.9)}).catch(()=>say('Das Bild geht nicht'))}</script></html>", " aria-label=Brightness onchange=\"go('hell?wert='+value)\"><h2>Message to the display</h2><input id=t placeholder='Dinner is ready!' maxlength=160><div class=r><button onclick=\"go('meldung?text='+encodeURIComponent(t.value),this)\">Show</button></div><h2>Photo to the display</h2><input type=file accept='image/*' id=f onchange=pic()><h2>Timer</h2><div class=r><button onclick=\"tm(5,this)\">5 min</button><button onclick=\"tm(10,this)\">10 min</button><button onclick=\"tm(15,this)\">15 min</button><button onclick=\"tm(0,this)\">Off</button></div><div class=r><input id=n type=number inputmode=numeric min=1 max=1440 placeholder=Minutes aria-label=Minutes><button onclick=\"tm(n.value,this)\">Start</button></div><div id=m role=status></div><script>const $=i=>document.getElementById(i);function say(x){$('m').textContent=x;$('m').style.display='block';clearTimeout(say.t);say.t=setTimeout(()=>$('m').style.display='none',1800)}function go(u,b,o){return fetch(u,o).then(r=>r.ok?say('Done'):r.text().then(say)).catch(()=>say('PC can\\'t be reached'))}function tm(x,b){if(x==='')return say('Please enter minutes');go('timer?min='+x,b)}function pic(){const f=$('f').files[0];if(!f)return;createImageBitmap(f).then(i=>{const k=Math.min(1,2400/Math.max(i.width,i.height)),c=document.createElement('canvas');c.width=i.width*k;c.height=i.height*k;c.getContext('2d').drawImage(i,0,0,c.width,c.height);c.toBlob(b=>go('bild',0,{method:'POST',body:b}),'image/jpeg',.9)}).catch(()=>say('This picture does not work'))}</script></html>");
    }
}

// Kleiner QR-Code (Byte-Modus, Fehlerstufe L, Version 1 bis 5), damit das Handy die Adresse nur scannen muss.
static class Qr
{
    static readonly int[] Data = { 19, 34, 55, 80, 108 }, Ecc = { 7, 10, 15, 20, 26 };
    public static bool[,] Make(string text)
    {
        var d = Encoding.UTF8.GetBytes(text); int v = 0; while (v < 5 && d.Length + 2 > Data[v]) v++; if (v == 5) throw new Exception("Adresse zu lang"); int cap = Data[v], ec = Ecc[v], n = 21 + 4 * v; var bits = new List<bool>();
        Action<int, int> put = delegate(int x, int c) { for (int i = c - 1; i >= 0; i--) bits.Add((x >> i & 1) == 1); }; put(4, 4); put(d.Length, 8); foreach (byte b in d) put(b, 8); for (int i = 0; i < 4 && bits.Count < cap * 8; i++) bits.Add(false); while (bits.Count % 8 != 0) bits.Add(false);
        var cw = new List<byte>(); for (int i = 0; i < bits.Count; i += 8) { int x = 0; for (int k = 0; k < 8; k++) x = x << 1 | (bits[i + k] ? 1 : 0); cw.Add((byte)x); } for (int i = 0; cw.Count < cap; i++) cw.Add((byte)(i % 2 == 0 ? 0xEC : 0x11));
        var exp = new int[512]; var log = new int[256]; for (int i = 0, x = 1; i < 255; i++) { exp[i] = exp[i + 255] = x; log[x] = i; x <<= 1; if (x > 255) x ^= 0x11D; }
        var gen = new[] { 1 }; for (int i = 0; i < ec; i++) { var g = new int[gen.Length + 1]; for (int k = 0; k < gen.Length; k++) { g[k] ^= gen[k]; if (gen[k] != 0) g[k + 1] ^= exp[log[gen[k]] + i]; } gen = g; }
        var rem = new int[cap + ec]; for (int i = 0; i < cap; i++) rem[i] = cw[i]; for (int i = 0; i < cap; i++) { int f = rem[i]; if (f == 0) continue; for (int k = 1; k < gen.Length; k++) if (gen[k] != 0) rem[i + k] ^= exp[log[gen[k]] + log[f]]; } for (int i = 0; i < ec; i++) cw.Add((byte)rem[cap + i]);
        var m = new bool[n, n]; var fix = new bool[n, n]; Action<int, int, bool> set = delegate(int x, int y, bool b) { m[x, y] = b; fix[x, y] = true; };
        for (int i = 0; i < n; i++) { set(i, 6, i % 2 == 0); set(6, i, i % 2 == 0); }
        foreach (var c in new[] { new[] { 3, 3 }, new[] { n - 4, 3 }, new[] { 3, n - 4 } }) for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { int q = Math.Max(Math.Abs(x), Math.Abs(y)), a = c[0] + x, b = c[1] + y; if (a >= 0 && b >= 0 && a < n && b < n) set(a, b, q != 2 && q != 4); }
        if (v > 0) { int c = n - 7; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) set(c + x, c + y, Math.Max(Math.Abs(x), Math.Abs(y)) != 1); }
        int fmt = 0x77C4; Func<int, bool> fb = delegate(int i) { return (fmt >> i & 1) == 1; }; // Stufe L, Maske 0
        for (int i = 0; i <= 5; i++) set(8, i, fb(i)); set(8, 7, fb(6)); set(8, 8, fb(7)); set(7, 8, fb(8)); for (int i = 9; i < 15; i++) set(14 - i, 8, fb(i)); for (int i = 0; i < 8; i++) set(n - 1 - i, 8, fb(i)); for (int i = 8; i < 15; i++) set(8, n - 15 + i, fb(i)); set(8, n - 8, true);
        int bit = 0; for (int r = n - 1; r >= 1; r -= 2) { if (r == 6) r = 5; for (int z = 0; z < n; z++) for (int j = 0; j < 2; j++) { int x = r - j, y = ((r + 1) & 2) == 0 ? n - 1 - z : z; if (fix[x, y]) continue; bool b = bit < cw.Count * 8 && (cw[bit >> 3] >> (7 - (bit & 7)) & 1) == 1; bit++; m[x, y] = b ^ (x + y) % 2 == 0; } }
        return m;
    }
    public static Bitmap Draw(string text, int px)
    {
        var m = Make(text); int n = m.GetLength(0), k = Math.Max(1, px / (n + 8)), o = (px - n * k) / 2; var b = new Bitmap(px, px, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(b)) { g.Clear(Color.White); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (m[x, y]) g.FillRectangle(Brushes.Black, o + x * k, o + y * k, k, k); } return b;
    }
}
