// E-Mails: zaehlt ungelesene Nachrichten im Postfach (IMAP, immer verschluesselt) oder im klassischen Outlook.
// Es wird nur gelesen: Das Postfach wird schreibgeschuetzt geoeffnet, nichts wird als gelesen markiert, verschoben oder geloescht.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class Mail { public string Von = "", Betreff = "", Konto = "", Id = ""; public DateTime Am; }
class Postfach { public string Server = "", Name = "", Wort = ""; public int Port = 993; }
class Abgelehnt : Exception { public Abgelehnt(string t) : base(t) { } }

// Ein kurzer Besuch beim Postfach: anmelden, ungelesene zaehlen, Absender und Betreff der neuesten holen, abmelden
class Imap : IDisposable
{
    // Im Test wird die Leitung ausgetauscht. Sonst immer TLS, ein falsches Zertifikat bricht die Verbindung ab.
    public static Func<Postfach, Stream> Leitung = delegate(Postfach p)
    {
        var c = new TcpClient(); try
        {
            var w = c.BeginConnect(p.Server, p.Port, null, null); if (!w.AsyncWaitHandle.WaitOne(12000)) throw new IOException(Sp.T("Der Server antwortet nicht.", "The server doesn't answer.")); c.EndConnect(w); c.ReceiveTimeout = c.SendTimeout = 15000;
            var s = new SslStream(c.GetStream(), false); s.AuthenticateAsClient(p.Server, null, (SslProtocols)3072, false); return s;
        }
        catch { c.Close(); throw; }
    };
    readonly Stream s; readonly byte[] buf = new byte[8192]; int pos, len, nr; long total;
    Imap(Stream s) { this.s = s; } public void Dispose() { s.Dispose(); }
    int Byte() { if (pos >= len) { len = s.Read(buf, 0, buf.Length); pos = 0; if (len <= 0) throw new IOException(Sp.T("Die Verbindung wurde getrennt.", "The connection was closed.")); total += len; if (total > 6000000) throw new IOException(Sp.T("Antwort zu gro\u00df", "Reply too large")); } return buf[pos++]; }
    // Eine Antwortzeile; Textbloecke mit Laengenangabe {n} werden direkt eingesetzt
    string Zeile()
    {
        var b = new StringBuilder(); while (true)
        {
            var l = new StringBuilder(); int c; while ((c = Byte()) != 10) if (c != 13) l.Append((char)c); string t = l.ToString(); b.Append(t); var m = Regex.Match(t, "\\{(\\d+)\\}$"); if (!m.Success) return b.ToString();
            int n = int.Parse(m.Groups[1].Value); if (n > 2000000) throw new IOException(Sp.T("Antwort zu gro\u00df", "Reply too large")); b.Append('\n'); for (int i = 0; i < n; i++) b.Append((char)Byte());
        }
    }
    void Senden(string t) { var b = Encoding.ASCII.GetBytes(t + "\r\n"); s.Write(b, 0, b.Length); s.Flush(); }
    List<string> Frage(string t, string geheim)
    {
        string k = "T" + (++nr); Senden(k + " " + t); var l = new List<string>(); while (true)
        {
            string z = Zeile(); if (z.StartsWith("+") && geheim != null) { Senden(geheim); geheim = null; continue; } if (!z.StartsWith(k + " ")) { l.Add(z); continue; }
            string r = z.Substring(k.Length + 1); if (r.StartsWith("OK", StringComparison.OrdinalIgnoreCase)) return l; throw new Abgelehnt(Regex.Replace(r, "^(NO|BAD)\\s*(\\[[^\\]]*\\])?\\s*", "", RegexOptions.IgnoreCase));
        }
    }
    static string Q(string t) { return "\"" + t.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
    public static List<Mail> Holen(Postfach p, int wieviele, out List<string> alle)
    {
        if ((p.Name + p.Wort).Any(delegate(char c) { return c < 32; })) throw new Abgelehnt(Sp.T("Unerlaubte Zeichen im Passwort", "Invalid characters in the password"));
        using (var i = new Imap(Leitung(p)))
        {
            string g = i.Zeile(); if (!g.StartsWith("* OK", StringComparison.OrdinalIgnoreCase)) throw new IOException(Sp.T("Das ist kein IMAP-Server.", "This is not an IMAP server."));
            try { if ((p.Name + p.Wort).All(delegate(char c) { return c < 127; })) i.Frage("LOGIN " + Q(p.Name) + " " + Q(p.Wort), null); else i.Frage("AUTHENTICATE PLAIN", Convert.ToBase64String(Encoding.UTF8.GetBytes("\0" + p.Name + "\0" + p.Wort))); }
            catch (Abgelehnt e) { throw new Abgelehnt(Sp.T("Anmeldung abgelehnt. ", "Login refused. ") + e.Message); }
            var r = new List<Mail>(); alle = new List<string>();
            try
            {
                i.Frage("EXAMINE INBOX", null); foreach (string z in i.Frage("UID SEARCH UNSEEN UNDELETED", null)) if (z.StartsWith("* SEARCH", StringComparison.OrdinalIgnoreCase)) alle.AddRange(z.Substring(8).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(delegate(string x) { return x.All(char.IsDigit); }));
                alle = alle.OrderByDescending(delegate(string x) { return long.Parse(x); }).ToList(); if (alle.Count > 0) foreach (string z in i.Frage("UID FETCH " + string.Join(",", alle.Take(wieviele).ToArray()) + " (UID INTERNALDATE BODY.PEEK[HEADER.FIELDS (FROM SUBJECT)])", null)) { var m = Lesen(z); if (m != null) { m.Konto = p.Name; r.Add(m); } }
            }
            catch (Abgelehnt e) { throw new IOException(e.Message); }
            try { i.Senden("T99 LOGOUT"); } catch (IOException) { } return r.OrderByDescending(delegate(Mail m) { return m.Am; }).ToList();
        }
    }
    public static Mail Lesen(string z)
    {
        var u = Regex.Match(z, "\\bUID (\\d+)", RegexOptions.IgnoreCase); if (!u.Success || z.IndexOf("FETCH", StringComparison.OrdinalIgnoreCase) < 0) return null; var m = new Mail { Id = u.Groups[1].Value }; var d = Regex.Match(z, "INTERNALDATE \"\\s*([^\"]+)\"", RegexOptions.IgnoreCase); DateTimeOffset at;
        if (d.Success && DateTimeOffset.TryParseExact(Regex.Replace(d.Groups[1].Value.Trim(), "([+-]\\d\\d)(\\d\\d)$", "$1:$2"), new[] { "d-MMM-yyyy HH:mm:ss zzz", "dd-MMM-yyyy HH:mm:ss zzz" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out at)) m.Am = at.LocalDateTime;
        string kopf = Regex.Replace(z.Replace("\r", ""), "\n[ \t]+", " "); m.Betreff = Klar(Feld(kopf, "Subject")); m.Von = Absender(Feld(kopf, "From")); if (m.Betreff == "") m.Betreff = Sp.T("(ohne Betreff)", "(no subject)"); return m;
    }
    static string Feld(string k, string n) { var m = Regex.Match(k, "\n" + n + ":[ \t]*([^\n]*)", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value.Trim() : ""; }
    public static string Absender(string t) { var m = Regex.Match(t, "^\\s*(.*?)\\s*<([^>]*)>\\s*"); string n = m.Success ? Klar(m.Groups[1].Value.Trim().Trim('"').Replace("\\\"", "\"").Replace("\\\\", "\\")) : Klar(t); if (n == "" && m.Success) n = m.Groups[2].Value; return n == "" ? Sp.T("Unbekannt", "Unknown") : n; }
    // Umlaute in Kopfzeilen: =?utf-8?Q?...?= und =?iso-8859-1?B?...?=; ein Zeichen kann auf zwei Teile verteilt sein
    public static string Klar(string t)
    {
        var o = new StringBuilder(); var bytes = new List<byte>(); string satz = null; int ende = 0; Action raus = delegate { if (satz != null) { o.Append(Text(bytes.ToArray(), satz)); bytes.Clear(); satz = null; } };
        foreach (Match m in Regex.Matches(t, "=\\?([^?\\s]+)\\?([bBqQ])\\?([^?]*)\\?="))
        {
            string zw = t.Substring(ende, m.Index - ende), cs = m.Groups[1].Value.Split('*')[0].ToLowerInvariant(); if (satz == null || zw.Trim() != "") { raus(); o.Append(Roh(zw)); } else if (satz != cs) raus(); satz = cs; ende = m.Index + m.Length; string x = m.Groups[3].Value;
            if (m.Groups[2].Value.ToUpperInvariant() == "B") { x = Regex.Replace(x, "[^A-Za-z0-9+/]", ""); while (x.Length % 4 == 1) x = x.Substring(0, x.Length - 1); try { bytes.AddRange(Convert.FromBase64String(x + new string('=', (4 - x.Length % 4) % 4))); } catch (FormatException) { } }
            else for (int i = 0; i < x.Length; i++) { byte b; if (x[i] == '_') bytes.Add(32); else if (x[i] == '=' && i + 2 < x.Length + 0 && byte.TryParse(x.Substring(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b)) { bytes.Add(b); i += 2; } else bytes.Add((byte)x[i]); }
        }
        raus(); o.Append(Roh(t.Substring(ende))); return Regex.Replace(Regex.Replace(o.ToString(), "[\\p{Cc}\\p{Cf}]", " "), "\\s+", " ").Trim();
    }
    static string Text(byte[] b, string satz) { try { return Encoding.GetEncoding(satz).GetString(b); } catch (ArgumentException) { return Encoding.UTF8.GetString(b); } }
    static string Roh(string t) { if (t.All(delegate(char c) { return c < 128; })) return t; var b = t.Select(delegate(char c) { return (byte)c; }).ToArray(); try { return new UTF8Encoding(false, true).GetString(b); } catch (ArgumentException) { return Encoding.GetEncoding(1252).GetString(b); } }
}

static class Post
{
    public static volatile List<Mail> Neue = new List<Mail>(); public static volatile int Zahl; public static volatile string Fehler = ""; public static volatile bool Geladen, Refresh = true;
    public static bool Outlook { get { return Store.B("PostOutlook", false); } } public static bool An { get { return Outlook || Store.S("Postfaecher", "") != ""; } } public static bool NurZahl { get { return Store.B("PostNurZahl", false); } }
    public static List<Postfach> Konten()
    {
        var l = new List<Postfach>(); foreach (string z in Store.Secret("Postfaecher").Split('\n')) { var t = z.Split('\t'); int p; if (t.Length == 4 && int.TryParse(t[1], out p)) l.Add(new Postfach { Server = t[0], Port = p, Name = t[2], Wort = t[3] }); } return l;
    }
    public static void Sichern(List<Postfach> l) { Store.SetSecret("Postfaecher", string.Join("\n", l.Select(delegate(Postfach p) { return p.Server + "\t" + p.Port + "\t" + p.Name + "\t" + p.Wort; }).ToArray())); lock (zu) zu.Clear(); Refresh = true; }
    // Abgelehnte Anmeldungen werden nicht wiederholt, sonst sperrt der Anbieter das Postfach
    static readonly Dictionary<string, string> zu = new Dictionary<string, string>(); static readonly Dictionary<string, HashSet<string>> bekannt = new Dictionary<string, HashSet<string>>();
    static readonly Dictionary<string, KeyValuePair<int, List<Mail>>> letzte = new Dictionary<string, KeyValuePair<int, List<Mail>>>();

    public static void Runde()
    {
        var konten = Konten(); var fehler = new List<string>(); var frisch = new List<Mail>(); var da = new HashSet<string>();
        foreach (var p in konten)
        {
            string k = p.Server + " " + p.Name, warum; da.Add(k); lock (zu) if (zu.TryGetValue(k, out warum)) { fehler.Add(warum); letzte.Remove(k); continue; }
            try { List<string> alle; var l = Imap.Holen(p, 6, out alle); Merken(k, alle.Count, l, alle, frisch); }
            catch (Abgelehnt e) { lock (zu) zu[k] = p.Name + ": " + e.Message; fehler.Add(p.Name + ": " + e.Message); letzte.Remove(k); Log.Add("E-Mail", "Anmeldung abgelehnt"); }
            catch (Exception e) { fehler.Add(p.Name + ": " + Nett(e)); Log.Add("E-Mail", e.GetType().Name); }
        }
        if (Outlook) { da.Add("Outlook"); try { int n; List<string> alle; var l = Klassisch(6, out n, out alle); Merken("Outlook", n, l, alle, frisch); } catch (Exception e) { letzte.Remove("Outlook"); fehler.Add("Outlook: " + (e is COMException || e is TargetInvocationException ? Sp.T("Das klassische Outlook l\u00e4uft gerade nicht.", "Classic Outlook isn't running.") : e.Message)); } }
        foreach (string k in letzte.Keys.ToArray()) if (!da.Contains(k)) { letzte.Remove(k); bekannt.Remove(k); }
        Neue = letzte.Values.SelectMany(delegate(KeyValuePair<int, List<Mail>> v) { return v.Value; }).OrderByDescending(delegate(Mail m) { return m.Am; }).Take(6).ToList(); Zahl = letzte.Values.Sum(delegate(KeyValuePair<int, List<Mail>> v) { return v.Key; }); Fehler = string.Join("  ", fehler.ToArray()); Geladen = true;
        Jahr.Plus("post", frisch.Count); if (frisch.Count > 0) Licht.Los(2, frisch.Count == 1 ? Sp.T("Neue E-Mail", "New email") : frisch.Count + Sp.T(" neue E-Mails", " new emails"), Color.FromArgb(90, 170, 255)); if (frisch.Count > 0 && Store.B("PostMelden", true) && !Alert.On && !Party.Full) { var m = frisch.OrderByDescending(delegate(Mail x) { return x.Am; }).First(); string t = frisch.Count == 1 ? Sp.T("Neue E-Mail", "New email") : frisch.Count + Sp.T(" neue E-Mails", " new emails"); Tier.Melden(0, t, NurZahl ? "" : m.Von + ": " + m.Betreff, Color.FromArgb(90, 170, 255), 8); }
    }
    static void Merken(string k, int n, List<Mail> l, List<string> alle, List<Mail> frisch)
    {
        HashSet<string> alt; if (bekannt.TryGetValue(k, out alt)) frisch.AddRange(l.Where(delegate(Mail m) { return !alt.Contains(m.Id) && m.Am > DateTime.Now.AddHours(-1); })); else alt = bekannt[k] = new HashSet<string>(); foreach (string x in alle) alt.Add(x); letzte[k] = new KeyValuePair<int, List<Mail>>(n, l);
    }
    public static string Nett(Exception e)
    {
        if (e is AuthenticationException) return Sp.T("Die Verbindung ist nicht sicher, deshalb abgebrochen.", "The connection isn't secure, so it was stopped."); if (e is SocketException || e.InnerException is SocketException) return Sp.T("Server nicht erreichbar. Stimmt die Adresse?", "Server not reachable. Is the address right?"); return e.Message;
    }
    public static void Loop() { DateTime next = DateTime.MinValue; while (true) { if (!An) { Zahl = 0; Neue = new List<Mail>(); Fehler = ""; Geladen = false; next = DateTime.MinValue; } else if (Refresh || DateTime.Now >= next) { Refresh = false; try { Runde(); } catch (Exception e) { Log.Add("E-Mail", e.GetType().Name); } next = DateTime.Now.AddMinutes(2); } Thread.Sleep(500); } }

    // Klassisches Outlook: nur mitlesen, wenn es schon laeuft. Das neue Outlook bietet diesen Weg nicht an.
    static object Hol(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, BindingFlags.GetProperty | BindingFlags.InvokeMethod, null, o, a, CultureInfo.InvariantCulture); }
    static List<Mail> Klassisch(int wieviele, out int zahl, out List<string> alle)
    {
        var los = new List<object>(); Func<object, object> m = delegate(object o) { if (o != null) los.Add(o); return o; }; alle = new List<string>(); var r = new List<Mail>();
        try
        {
            var app = m(Marshal.GetActiveObject("Outlook.Application")); var ses = m(Hol(app, "Session")); var ein = m(Hol(ses, "GetDefaultFolder", 6)); var it = m(Hol(ein, "Items")); var neu = m(Hol(it, "Restrict", "[UnRead] = True")); zahl = Convert.ToInt32(Hol(neu, "Count")); Hol(neu, "Sort", "[ReceivedTime]", true);
            for (int i = 1; i <= Math.Min(zahl, wieviele); i++) { var e = m(Hol(neu, "Item", i)); var x = new Mail { Konto = "Outlook" }; try { x.Id = Hol(e, "EntryID") as string ?? ""; x.Betreff = Hol(e, "Subject") as string ?? ""; x.Von = Hol(e, "SenderName") as string ?? ""; x.Am = Convert.ToDateTime(Hol(e, "ReceivedTime")); } catch (Exception) { if (x.Id == "") continue; } if (x.Betreff == "") x.Betreff = Sp.T("(ohne Betreff)", "(no subject)"); if (x.Von == "") x.Von = "Outlook"; alle.Add(x.Id); r.Add(x); }
            return r;
        }
        finally { foreach (object o in los) try { Marshal.ReleaseComObject(o); } catch (Exception) { } }
    }
    public static string Zustand { get { if (!An) return Sp.T("Noch kein Postfach eingerichtet", "No mailbox set up yet"); if (!Geladen) return Sp.T("Wird abgerufen \u2026", "Checking \u2026"); if (Fehler != "") return Fehler; return Zahl == 0 ? Sp.T("Klappt. Alles gelesen.", "Works. Everything is read.") : Sp.T("Klappt. Ungelesen: ", "Works. Unread: ") + Zahl; } }
}

static partial class Look
{
    static readonly Color Brief = Color.FromArgb(90, 170, 255);
    static void Umschlag(Graphics g, float x, float y, float w, Color c) { float h = w * 0.68f, d = Math.Max(3, w / 18); using (var p = new Pen(c, d)) { p.LineJoin = System.Drawing.Drawing2D.LineJoin.Round; g.DrawRectangle(p, x, y, w, h); g.DrawLines(p, new[] { new PointF(x, y + d / 2), new PointF(x + w / 2, y + h * 0.58f), new PointF(x + w, y + d / 2) }); } }
    static string Wann(DateTime a, DateTime n) { return a == DateTime.MinValue ? "" : a.Date == n.Date ? a.Uhr() : a.Date == n.Date.AddDays(-1) ? Sp.T("gestern", "yesterday") : a.ToString(Sp.T("dd.MM.", "d MMM")); }
    public static Bitmap Mails(DateTime now)
    {
        if (!Post.An) return Painter.Note(Sp.T("Noch kein Postfach eingerichtet", "No mailbox set up yet"), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eInhalte\u201c", "Click the eye next to the clock, then \u201cContent\u201d on the left")); if (!Post.Geladen) return Painter.Note(Sp.T("E-Mails werden abgerufen \u2026", "Checking emails \u2026"), "");
        var l = Post.Neue; int n = Post.Zahl; bool nur = Post.NurZahl; string was = n == 1 ? Sp.T("ungelesene Mail", "unread email") : Sp.T("ungelesene Mails", "unread emails"), z = n > 999 ? "999+" : n.ToString(); bool leer = n == 0; Graphics g;
        if (Lage.Hoch)
        {
            var h = Blank(out g); using (g)
            {
                C(g, now.Uhr(), Fit(g, now.Uhr(), 96, true, 420), White, 231, 30); Umschlag(g, 156, 190, 150, Brief); C(g, z, Fit(g, z, 190, true, 420), White, 231, 310); C(g, was, Fit(g, was, 44, true, 420), Dim, 231, 540); if (leer) C(g, Sp.T("Alles gelesen", "All read"), Fit(g, Sp.T("Alles gelesen", "All read"), 60, true, 420), Color.FromArgb(129, 220, 132), 231, 660);
                if (!nur) { int k = Math.Min(4, l.Count); float r = (HH - 640 - 16) / 4f; for (int i = 0; i < k; i++) { float y = 640 + i * r; Tech.Frame(g, 20, y, 422, r - 14, 18, i == 0 ? Main : Color.FromArgb(120, 128, 150), true); string w = Wann(l[i].Am, now); T(g, w, F(30, false), Dim, 424 - W(g, w, F(30, false)), y + 18); T(g, Cut(g, l[i].Von, F(36, true), 370 - W(g, w, F(30, false))), F(36, true), Second, 40, y + 14); var q = Lines(g, l[i].Betreff, F(36, false), 384, Math.Max(1, (int)((r - 90) / 44))); for (int j = 0; j < q.Count; j++) T(g, q[j], F(36, false), White, 40, y + 66 + j * 44); } }
                if (Post.Fehler != "") C(g, Sp.T("Ein Postfach antwortet nicht", "A mailbox isn't answering"), F(28, false), Color.FromArgb(255, 159, 10), 231, 602); Under(g);
            }
            return h;
        }
        var b = New(out g); using (g)
        {
            bool gross = nur || leer; float pw = gross ? 1880 : 470; Tech.Frame(g, 20, 20, pw, H - 40, 34, Main, true);
            if (gross) { Umschlag(g, 110, 130, 250, Brief); var f = F(230, true); T(g, z, f, White, 420, 70); string t = leer ? Sp.T("Alles gelesen", "All read") : was; T(g, t, F(84, true), leer ? Color.FromArgb(129, 220, 132) : Second, 470 + W(g, z, f), 176); string u = now.Uhr(); T(g, u, F(60, true), Dim, 1860 - W(g, u, F(60, true)), 44); }
            else
            {
                Umschlag(g, 56, 56, 92, Brief); string u = now.Uhr(); T(g, u, F(52, true), Dim, 460 - W(g, u, F(52, true)), 48); C(g, z, Fit(g, z, 190, true, 420), White, 255, 112); C(g, was, Fit(g, was, 40, true, 420), Dim, 255, 350);
                int k = Math.Min(3, l.Count); float r = (H - 40 + 14) / 3f; for (int i = 0; i < k; i++) { float y = 20 + i * r; Tech.Frame(g, 510, y, 1390, r - 14, 18, i == 0 ? Main : Color.FromArgb(120, 128, 150), true); string w = Wann(l[i].Am, now); T(g, w, F(34, false), Dim, 1870 - W(g, w, F(34, false)), y + 14); T(g, Cut(g, l[i].Von, F(36, true), 1100), F(36, true), Second, 540, y + 12); T(g, Cut(g, l[i].Betreff, F(46, false), 1320), F(46, false), White, 540, y + 58); }
            }
            if (Post.Fehler != "") T(g, Sp.T("Ein Postfach antwortet nicht", "A mailbox isn't answering"), F(26, false), Color.FromArgb(255, 159, 10), 56, H - 66); else if (!Marks.Any) Foot(g);
        }
        return b;
    }
}

static partial class Program
{
    // Name, Server, Endungen, Hinweis
    static readonly string[][] Anbieter =
    {
        new[] { "GMX", "imap.gmx.net", "gmx.de gmx.net gmx.at gmx.ch gmx.eu", Sp.T("Erst bei GMX im Browser einschalten: Einstellungen \u2192 POP3/IMAP Abruf \u2192 Zugriff erlauben. Mit Zwei-Faktor-Anmeldung brauchst du ein \u201eanwendungsspezifisches Passwort\u201c von GMX.", "First switch it on at GMX in the browser: settings \u2192 POP3/IMAP \u2192 allow access. With two-factor login you need an app-specific password from GMX.") },
        new[] { "WEB.DE", "imap.web.de", "web.de", Sp.T("Erst bei WEB.DE im Browser einschalten: Einstellungen \u2192 POP3/IMAP Abruf \u2192 Zugriff erlauben. Mit Zwei-Faktor-Anmeldung brauchst du ein \u201eanwendungsspezifisches Passwort\u201c.", "First switch it on at WEB.DE in the browser: settings \u2192 POP3/IMAP \u2192 allow access. With two-factor login you need an app-specific password.") },
        new[] { "1&1", "imap.1und1.de", "online.de onlinehome.de", Sp.T("Das normale E-Mail-Passwort. Klappt es nicht, w\u00e4hl oben \u201eIONOS\u201c, manche Postf\u00e4cher liegen dort.", "Your normal email password. If it doesn't work, choose \u201cIONOS\u201d above, some mailboxes are there.") },
        new[] { "IONOS", "imap.ionos.de", "", Sp.T("Das normale E-Mail-Passwort. Klappt es nicht, w\u00e4hl oben \u201e1&1\u201c.", "Your normal email password. If it doesn't work, choose \u201c1&1\u201d above.") },
        new[] { "T-Online", "secureimap.t-online.de", "t-online.de magenta.de", Sp.T("Du brauchst das \u201ePasswort f\u00fcr E-Mail-Programme\u201c. Das legst du bei der Telekom im Kundencenter fest.", "You need the \u201cpassword for email programs\u201d, which you set in the Telekom customer centre.") },
        new[] { "freenet", "mx.freenet.de", "freenet.de", Sp.T("Der Abruf muss bei freenet im Browser eingeschaltet sein.", "Access must be switched on at freenet in the browser.") },
        new[] { "Gmail", "imap.gmail.com", "gmail.com googlemail.com", Sp.T("Du brauchst ein \u201eApp-Passwort\u201c aus deinem Google-Konto, das normale Passwort geht nicht. Daf\u00fcr muss die Anmeldung in zwei Schritten an sein.", "You need an app password from your Google account, the normal password doesn't work. Two-step verification must be on for that.") },
        new[] { "iCloud", "imap.mail.me.com", "icloud.com me.com mac.com", Sp.T("Du brauchst ein \u201eapp-spezifisches Passwort\u201c von Apple.", "You need an app-specific password from Apple.") },
        new[] { "Yahoo", "imap.mail.yahoo.com", "yahoo.com yahoo.de yahoo.co.uk", Sp.T("Du brauchst ein \u201eApp-Passwort\u201c aus deinem Yahoo-Konto.", "You need an app password from your Yahoo account.") },
        new[] { "Outlook.com, Hotmail", "", "outlook.com outlook.de hotmail.com hotmail.de live.com live.de msn.com", Sp.T("Das geht leider nicht direkt: Microsoft erlaubt hier keine Anmeldung mit Passwort. Nimm stattdessen das klassische Outlook am PC und setz dort den Haken.", "Sadly this doesn't work directly: Microsoft doesn't allow a login with a password here. Use classic Outlook on the PC instead and tick its box.") },
        new[] { Sp.T("Anderer Anbieter", "Other provider"), "", "", Sp.T("Den Namen vom Posteingangsserver (IMAP) findest du in der Hilfe deines Anbieters.", "You'll find the name of the incoming mail server (IMAP) in your provider's help.") }
    };
    static Form MailFenster(Action fertig)
    {
        var f = Dark(Sp.T("Postfach hinzuf\u00fcgen", "Add mailbox"), 560, 452); int z = Anbieter.Length - 1; Lab(f, Sp.T("E-Mail-Adresse:", "Email address:"), 24, 20, 500, 24, 16, false, CWhite); Func<int, bool, TextBox> feld = delegate(int y, bool geheim) { var t = new TextBox(); t.SetBounds(24, y, 512, 30); t.BackColor = CCard; t.ForeColor = CWhite; t.BorderStyle = BorderStyle.FixedSingle; f.Controls.Add(t); if (geheim) Auge(t); return t; };
        var adr = feld(46, false); Lab(f, Sp.T("Anbieter:", "Provider:"), 24, 86, 200, 24, 16, false, CWhite); var wer = new Liste(); wer.DropDownStyle = ComboBoxStyle.DropDownList; wer.FlatStyle = FlatStyle.Flat; wer.BackColor = CCard; wer.ForeColor = CWhite; wer.SetBounds(24, 112, 230, 30); wer.Items.AddRange(Anbieter.Select(delegate(string[] a) { return a[0]; }).ToArray()); f.Controls.Add(wer);
        var srv = feld(112, false); srv.SetBounds(270, 112, 266, 30); Lab(f, Sp.T("Passwort (bleibt verschl\u00fcsselt auf diesem PC):", "Password (stays encrypted on this PC):"), 24, 156, 512, 24, 16, false, CWhite); var pw = feld(182, true); var hin = Lab(f, "", 24, 240, 512, 84, 15, false, CDim); var info = Lab(f, "", 24, 328, 512, 60, 15, true, CGold);
        var go = Big(f, Sp.T("Pr\u00fcfen und speichern", "Check and save"), 24, 392, 250, 42, 16, null); Big(f, Sp.T("Abbrechen", "Cancel"), 396, 392, 140, 42, 16, delegate { f.Close(); });
        wer.SelectedIndexChanged += delegate { int i = wer.SelectedIndex; if (i < 0) return; hin.Text = Anbieter[i][3]; srv.ReadOnly = i != z; srv.Text = i == z ? "" : Anbieter[i][1]; go.Enabled = i == z || Anbieter[i][1] != ""; };
        adr.TextChanged += delegate { int a = adr.Text.LastIndexOf('@'); if (a < 0) return; string d = adr.Text.Substring(a + 1).Trim().ToLowerInvariant(); int i = Array.FindIndex(Anbieter, delegate(string[] q) { return d != "" && q[2].Split(' ').Contains(d); }); if (i >= 0) wer.SelectedIndex = i; }; wer.SelectedIndex = 0;
        go.Click += delegate
        {
            var p = new Postfach { Name = adr.Text.Trim(), Server = srv.Text.Trim(), Wort = pw.Text }; if (p.Name.IndexOf('@') < 1 || p.Wort == "" || !Regex.IsMatch(p.Server, "^[A-Za-z0-9.-]+$")) { info.Text = Sp.T("Bitte Adresse, Passwort und Server ausf\u00fcllen.", "Please fill in address, password and server."); return; }
            go.Enabled = false; info.Text = Sp.T("Wird gepr\u00fcft \u2026", "Checking \u2026"); var th = new Thread(delegate()
            {
                string er = null; int n = 0; try { List<string> alle; Imap.Holen(p, 1, out alle); n = alle.Count; } catch (Exception e) { er = Post.Nett(e); }
                try { f.BeginInvoke((Action)delegate { if (f.IsDisposed) return; if (er != null) { go.Enabled = true; info.Text = er; return; } var l = Post.Konten().Where(delegate(Postfach q) { return q.Name != p.Name || q.Server != p.Server; }).ToList(); l.Add(p); Post.Sichern(l); fertig(); MessageBox.Show(f, Sp.T("Klappt! Ungelesene Mails: ", "Works! Unread emails: ") + n, "Langblick"); f.Close(); }); } catch (InvalidOperationException) { }
            }); th.IsBackground = true; th.Start();
        };
        return f;
    }
    static void PagePost(Ui u)
    {
        u.Title(Sp.T("E-Mails", "Emails"), 0); u.Live(delegate { return Post.Zustand; }, 0, 36, 630, 44); Label k = null; Action zeig = delegate { var l = Post.Konten(); k.Text = l.Count == 0 ? "" : Sp.T("Postf\u00e4cher: ", "Mailboxes: ") + string.Join(", ", l.Select(delegate(Postfach p) { return p.Name; }).ToArray()); };
        u.Btn(Sp.T("Postfach hinzuf\u00fcgen \u2026", "Add mailbox \u2026"), 0, 84, 220, delegate { using (var f = MailFenster(delegate { })) f.ShowDialog(); zeig(); }); Button weg = null; weg = u.Btn(Sp.T("Postfach entfernen \u2026", "Remove mailbox \u2026"), 234, 84, 220, delegate { var m = new ContextMenuStrip(); foreach (var p in Post.Konten()) { var q = p; m.Items.Add(p.Name, null, delegate { Post.Sichern(Post.Konten().Where(delegate(Postfach x) { return x.Name != q.Name || x.Server != q.Server; }).ToList()); zeig(); }); } if (m.Items.Count > 0) m.Show(weg, 0, weg.Height); });
        u.Btn(Sp.T("Ansicht zeigen", "Show view"), 468, 84, 160, delegate { Choose(25); }); k = u.Text("", 0, 126, 630, 24, true); zeig();
        u.Chk(Sp.T("Klassisches Outlook auf diesem PC mitlesen (ohne Passwort)", "Read along in classic Outlook on this PC (no password)"), 0, 156, 620, "PostOutlook", false, delegate { Post.Refresh = true; }); u.Chk(Sp.T("Neue E-Mail kurz gro\u00df anzeigen", "Briefly show a new email in large"), 0, 188, 620, "PostMelden", true, null); u.Chk(Sp.T("Nur die Anzahl zeigen, ohne Absender und Betreff", "Show only the number, without sender and subject"), 0, 220, 620, "PostNurZahl", false, delegate { Marks.Kick = true; });
        u.Text(Sp.T("Langblick liest nur mit. Es markiert nichts als gelesen und l\u00f6scht oder verschickt nichts. Abgerufen wird alle zwei Minuten, die Verbindung ist immer verschl\u00fcsselt. F\u00fcr die eigene Ansicht gibt es das Feld \u201eE-Mails\u201c.", "Langblick only reads. It doesn't mark anything as read and doesn't delete or send anything. It checks every two minutes, and the connection is always encrypted. The custom view has a field called \u201cEmails\u201d."), 0, 262, 630, 70, true);
    }
}
