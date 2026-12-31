// Updates: fragt die Projektseite bei GitHub nach der neuesten Version. Geladen und gestartet wird nur nach einem Klick,
// und nur, wenn die Pruefsumme der Datei mit der Angabe von GitHub uebereinstimmt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

static class Update
{
    public const string Repo = "Langblick/langblick"; public static string Api = "https://api.github.com/repos/" + Repo + "/releases?per_page=10"; public static string Page { get { return "https://github.com/" + Repo; } }
    public class Found { public Version Version; public string Url, Sha; } static volatile Found found; static volatile string error = "", busy = ""; static string told = ""; static NotifyIcon tray; static Button knob; static Color plain, bright; static SynchronizationContext ui; static readonly object gate = new object();
    // Nur eine Setup-Datei mit Pruefsumme von GitHub selbst wird angenommen
    // Auch Testversionen zaehlen, deshalb die ganze Liste. Genommen wird die hoechste Nummer
    public static Found Parse(string json, Version mine)
    {
        var all = Net.V(Net.Json("{\"l\":" + json + "}"), "l") as object[]; Found best = null; if (all == null) return null;
        foreach (object x in all) { var f = Eine(x as Dictionary<string, object>, best == null ? mine : best.Version); if (f != null) best = f; } return best;
    }
    static Found Eine(Dictionary<string, object> r, Version mine)
    {
        Version v; if (r == null || Net.S(Net.V(r, "draft")).Equals("true", StringComparison.OrdinalIgnoreCase) || !Version.TryParse(Net.S(Net.V(r, "tag_name")).TrimStart('v', 'V'), out v) || v <= mine) return null; var l = Net.V(r, "assets") as object[]; if (l == null) return null;
        foreach (object o in l) { var a = o as Dictionary<string, object>; string u = Net.S(Net.V(a, "browser_download_url")), d = Net.S(Net.V(a, "digest")); if (Net.S(Net.V(a, "name")) != "Langblick-Setup.exe" || !d.StartsWith("sha256:") || d.Length != 71 || !Trusted(u)) continue; return new Found { Version = v, Url = u, Sha = d.Substring(7).ToLowerInvariant() }; } return null;
    }
    static bool Trusted(string u) { return u.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.OrdinalIgnoreCase); }
    public static bool Good(byte[] data, string sha) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant() == sha; }
    static void Look() { lock (gate) try { found = Parse(Web.Get(Api, "Accept", "application/vnd.github+json"), new Version(Setup.Version)); error = ""; } catch (WebException e) { var h = e.Response as HttpWebResponse; error = h != null && h.StatusCode == HttpStatusCode.NotFound ? "" : Sp.T("Die Projektseite ist gerade nicht erreichbar.", "The project page can't be reached right now."); } catch (Exception e) { error = Sp.T("Unerwartete Antwort der Projektseite.", "Unexpected reply from the project page."); Log.Add("Update", e); } }
    static void Post(Action a) { var c = ui; if (c != null) c.Post(delegate { a(); }, null); }
    static void Paint() { Symbol.Punkt(tray, found == null || Zurueck.Ruhig(found.Version.ToString()) ? "" : found.Version.ToString()); if (knob == null || knob.IsDisposed) return; var f = found; knob.Text = busy != "" ? busy : f == null ? Sp.T("Update suchen", "Check for updates") : Sp.T("Update auf ", "Update to ") + f.Version; knob.Enabled = busy == ""; knob.BackColor = f == null ? plain : bright; knob.ForeColor = f == null ? Stil.Text : Color.Black; }
    static void Tell() { Paint(); var f = found; if (f == null || told == f.Version.ToString() || tray == null || Zurueck.Ruhig(f.Version.ToString())) return; told = f.Version.ToString(); Big(told); tray.ShowBalloonTip(15000, "Langblick " + f.Version + Sp.T(" ist da", " is here"), Sp.T("Hier klicken, dann wird das Update installiert.", "Click here to install the update."), ToolTipIcon.Info); }
    public static void Watch(NotifyIcon icon)
    {
        tray = icon; ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext(); icon.BalloonTipClicked += delegate { var f = found; if (f != null && told == f.Version.ToString()) Start(false); };
        var t = new Thread(delegate() { Thread.Sleep(60000); while (true) { if (Store.B("UpdateSuche", true)) { Look(); Post(Tell); } Thread.Sleep(TimeSpan.FromHours(12)); } }); t.IsBackground = true; t.Start();
    }
    public static void Button(Control nav, Color card, Color white, Color gold)
    {
        plain = card; bright = gold; knob = new Knopf(); knob.FlatStyle = FlatStyle.Flat; knob.FlatAppearance.BorderSize = 0; knob.SetBounds(12, 626, 188, 36); nav.Controls.Add(knob); Paint();
        knob.Click += delegate { if (found != null) { Start(false); return; } busy = Sp.T("Suche \u2026", "Searching \u2026"); Paint(); Work(delegate { Look(); Post(delegate { busy = ""; Tell(); if (found == null) MessageBox.Show(error != "" ? error : Sp.T("Du hast die neueste Version (", "You have the latest version (") + Setup.Version + ").", "Update"); }); }); };
    }
    static void Work(Action a) { var t = new Thread(delegate() { a(); }); t.IsBackground = true; t.Start(); }
    // Meldung gross auf dem Display, damit man sie auch im Vollbild sieht
    static void Big(string v) { if (Store.B("UpdateMeldung", true)) Alert.Show(Sp.T("Update ist da!", "Update available!"), "Version " + v + Sp.T(". Klick auf das Auge neben der Uhr.", ". Click the eye next to the clock."), Color.FromArgb(255, 200, 60), 15); }
    public static string Ready { get { var f = found; return f == null ? "" : f.Version.ToString(); } } public static void Go() { Start(false); } public static void Still() { Start(true); }
    static void Start(bool still)
    {
        var f = found; if (f == null || busy != "") return; busy = Sp.T("L\u00e4dt \u2026", "Loading \u2026"); Paint();
        Work(delegate
        {
            string err = null; try { byte[] d; using (var c = new WebClient()) { c.Headers["User-Agent"] = "Langblick"; d = c.DownloadData(f.Url); } if (!Good(d, f.Sha)) throw new Exception(Sp.T("Die Datei ist besch\u00e4digt angekommen und wurde verworfen.", "The file arrived damaged and was discarded.")); string dir = Path.Combine(Path.GetTempPath(), "Langblick-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string p = Path.Combine(dir, "Langblick-Setup.exe"); File.WriteAllBytes(p, d); var s = new ProcessStartInfo(p, still ? "--update --still" : "--update"); s.UseShellExecute = true; s.WorkingDirectory = dir; Process.Start(s); } catch (Exception e) { Log.Add("Update", e); err = e.Message; }
            Post(delegate { busy = ""; Paint(); if (err != null && !still) MessageBox.Show(Sp.T("Das Update hat nicht geklappt: ", "The update didn't work: ") + err, "Update"); });
        });
    }
}
