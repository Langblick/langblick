// Weitere 3D-Drucker im eigenen Netzwerk: Bambu Lab, Klipper (Moonraker), OctoPrint und PrusaLink. Es wird nur gelesen.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static partial class Printer
{
    public static readonly string[] Makes = { Sp.T("Anycubic Kobra 3 (LAN-Modus)", "Anycubic Kobra 3 (LAN mode)"), "Bambu Lab", "Klipper / Moonraker", "OctoPrint", "Prusa (PrusaLink)" };
    static readonly string[] Heads = { "KOBRA 3", "BAMBU LAB", Sp.T("3D-DRUCKER", "3D PRINTER"), Sp.T("3D-DRUCKER", "3D PRINTER"), "PRUSA" };
    public static volatile int Make; public static volatile string Code = "", Serial = "", Label = ""; public static int BambuPort = 8883;
    public static string Title { get { return Label != "" ? Label.ToUpper() : Heads[Host == "" ? 0 : Make]; } }
    public static void LoadMake() { Make = Math.Max(0, Math.Min(Makes.Length - 1, Store.I("DruckerArt", 0))); Code = Store.Secret("DruckerCode"); Serial = Store.S("DruckerSerie", ""); Label = Store.S("DruckerName", ""); }
    static bool Nap(int ms) { for (int i = 0; i < ms / 100 && !Restart; i++) Thread.Sleep(100); return !Restart; }

    static Dictionary<string, object> Ask(string path)
    {
        string host = Host; if (Make == 2 && !Regex.IsMatch(host, ":\\d+$")) host += ":7125";
        var r = (HttpWebRequest)WebRequest.Create("http://" + host + path); r.Timeout = 8000; r.ReadWriteTimeout = 8000; r.Proxy = null; r.UserAgent = "Langblick"; r.AllowAutoRedirect = false; r.KeepAlive = false; if (Code != "") r.Headers["X-Api-Key"] = Code;
        if (Make == 4 && Code != "") { var c = new CredentialCache(); c.Add(new Uri("http://" + host + "/"), "Digest", new NetworkCredential("maker", Code)); r.Credentials = c; }
        try { using (var a = (HttpWebResponse)r.GetResponse()) using (var t = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return Net.Json(t.ReadToEnd()); }
        catch (WebException e) { var h = e.Response as HttpWebResponse; int s = h == null ? 0 : (int)h.StatusCode; if (h != null) h.Close(); if (s == 401 || s == 403) throw new Exception(Make == 4 ? Sp.T("Der Drucker lehnt das Passwort ab.", "The printer rejects the password.") : Code == "" ? Sp.T("Der Drucker verlangt einen API-Schl\u00fcssel.", "The printer requires an API key.") : Sp.T("Der Drucker lehnt den API-Schl\u00fcssel ab.", "The printer rejects the API key.")); if (s == 409 && Make == 3) return null; throw; }
    }
    static string Clean(string f) { f = f.Substring(f.LastIndexOf('/') + 1); return Regex.Replace(f, "(\\.(gcode|bgcode|gco|g))?(\\.3mf)?$", "", RegexOptions.IgnoreCase); }
    static double Clamp(double v) { return Math.Max(0, Math.Min(100, v)); }
    static void Done(string st) { State = st; Cloud = false; Grams = 0; Online = true; Status = Sp.T("Drucker verbunden", "Printer connected"); }

    static void RunOther()
    {
        if (Make == 1) { Bambu(); return; } string known = ""; double plan = 0; while (!Restart) { if (Make == 2) Klipper(ref known, ref plan); else if (Make == 3) Octo(); else Prusa(); if (!Nap(Printing ? 3000 : 6000)) return; }
    }
    static void Klipper(ref string known, ref double plan)
    {
        var s = Net.D(Net.D(Ask("/printer/objects/query?print_stats&virtual_sdcard&display_status&extruder&heater_bed"), "result"), "status"); if (s == null) throw new Exception(Sp.T("Der Drucker antwortet anders als erwartet.", "The printer's reply was not as expected."));
        var p = Net.D(s, "print_stats"); var e = Net.D(s, "extruder"); var b = Net.D(s, "heater_bed"); string st = Net.S(Net.V(p, "state")), f = Net.S(Net.V(p, "filename")); Nozzle = Net.N(Net.V(e, "temperature")); NozzleT = Net.N(Net.V(e, "target")); Bed = Net.N(Net.V(b, "temperature")); BedT = Net.N(Net.V(b, "target"));
        double q = Net.N(Net.V(Net.D(s, "display_status"), "progress")); if (q <= 0) q = Net.N(Net.V(Net.D(s, "virtual_sdcard"), "progress")); double run = Net.N(Net.V(p, "print_duration")); if (f != known) { known = f; plan = 0; if (f != "") try { plan = Net.N(Net.V(Net.D(Ask("/server/files/metadata?filename=" + Uri.EscapeDataString(f)), "result"), "estimated_time")); } catch (WebException) { } }
        Job = Clean(f); Progress = Clamp(q * 100); Elapsed = run; Remain = plan > run ? plan - run : q > 0.02 ? run / q - run : 0; var i = Net.D(p, "info"); Layer = Net.N(Net.V(i, "current_layer")); Layers = Net.N(Net.V(i, "total_layer"));
        Done(st == "printing" || st == "paused" || st == "complete" ? st : st == "error" ? "error" : "free");
    }
    static void Octo()
    {
        var j = Ask("/api/job"); var p = Net.D(j, "progress"); string st = Net.S(Net.V(j, "state")); Job = Clean(Net.S(Net.V(Net.D(Net.D(j, "job"), "file"), "name"))); Progress = Clamp(Net.N(Net.V(p, "completion"))); Elapsed = Net.N(Net.V(p, "printTime")); Remain = Net.N(Net.V(p, "printTimeLeft")); Layer = Layers = 0;
        var t = Net.D(Ask("/api/printer?exclude=sd"), "temperature"); var n = Net.D(t, "tool0"); var b = Net.D(t, "bed"); Nozzle = Net.N(Net.V(n, "actual")); NozzleT = Net.N(Net.V(n, "target")); Bed = Net.N(Net.V(b, "actual")); BedT = Net.N(Net.V(b, "target"));
        Done(st.StartsWith("Printing") || st.StartsWith("Resuming") ? "printing" : st.StartsWith("Paus") ? "paused" : st.StartsWith("Operational") ? (Progress >= 100 ? "finished" : "free") : st.StartsWith("Error") ? "error" : "offline");
    }
    static void Prusa()
    {
        var a = Ask("/api/v1/status"); var p = Net.D(a, "printer"); var j = Net.D(a, "job"); if (p == null) throw new Exception(Sp.T("Der Drucker antwortet anders als erwartet.", "The printer's reply was not as expected.")); string st = Net.S(Net.V(p, "state")).ToUpperInvariant(); Nozzle = Net.N(Net.V(p, "temp_nozzle")); NozzleT = Net.N(Net.V(p, "target_nozzle")); Bed = Net.N(Net.V(p, "temp_bed")); BedT = Net.N(Net.V(p, "target_bed"));
        Layer = Layers = 0; if (j != null) { Progress = Clamp(Net.N(Net.V(j, "progress"))); Remain = Net.N(Net.V(j, "time_remaining")); Elapsed = Net.N(Net.V(j, "time_printing")); try { var f = Net.D(Ask("/api/v1/job"), "file"); string n = Net.S(Net.V(f, "display_name")); if (n == "") n = Net.S(Net.V(f, "name")); if (n != "") Job = Clean(n); } catch (WebException) { } }
        Done(st == "PRINTING" ? "printing" : st == "PAUSED" || st == "ATTENTION" ? "paused" : st == "FINISHED" ? "finished" : st == "ERROR" ? "error" : st == "BUSY" ? "busy" : "free");
    }
    static void Bambu()
    {
        if (Code == "") throw new Exception(Sp.T("Es fehlt der Zugangscode vom Drucker.", "The printer's access code is missing."));
        using (var tcp = new TcpClient())
        {
            tcp.Connect(Host, BambuPort); tcp.ReceiveTimeout = 90000; tcp.SendTimeout = 10000; string sn = Serial;
            // Eigenes Zertifikat des Druckers; darin steht auch die Seriennummer
            using (var s = new SslStream(tcp.GetStream(), false, delegate(object o, X509Certificate c, X509Chain ch, SslPolicyErrors er) { if (sn == "" && c != null) { var m = Regex.Match(c.Subject, "CN=([^,]+)"); if (m.Success) sn = m.Groups[1].Value.Trim(); } return true; }))
            {
                s.AuthenticateAsClient(Host, null, SslProtocols.Tls12, false); if (sn == "") throw new Exception(Sp.T("Bitte trag auch die Seriennummer vom Drucker ein.", "Please also enter the printer's serial number."));
                var b = new MemoryStream(); Str(b, "MQTT"); b.WriteByte(4); b.WriteByte(0xC2); b.WriteByte(0); b.WriteByte(60); Str(b, "langblick-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Str(b, "bblp"); Str(b, Code); Packet(s, 0x10, b.ToArray());
                int type; var a = Next(s, out type); if (type >> 4 != 2 || a.Length < 2 || a[1] != 0) throw new Exception(Sp.T("Der Drucker lehnt den Zugangscode ab.", "The printer rejects the access code."));
                b = new MemoryStream(); b.WriteByte(0); b.WriteByte(1); Str(b, "device/" + sn + "/report"); b.WriteByte(0); Packet(s, 0x82, b.ToArray()); live = s;
                var full = new MemoryStream(); Str(full, "device/" + sn + "/request"); var j = Encoding.UTF8.GetBytes("{\"pushing\":{\"sequence_id\":\"0\",\"command\":\"pushall\"}}"); full.Write(j, 0, j.Length); Packet(s, 0x30, full.ToArray());
                string gs = ""; using (new System.Threading.Timer(delegate { try { Packet(s, 0xC0, new byte[0]); } catch { } }, null, 20000, 20000)) while (!Restart)
                {
                    a = Next(s, out type); if (type >> 4 != 3 || a.Length < 2) continue; int tl = a[0] << 8 | a[1], off = 2 + tl + ((type & 6) != 0 ? 2 : 0); if (off > a.Length) continue; Dictionary<string, object> p; try { p = Net.D(Net.Json(Encoding.UTF8.GetString(a, off, a.Length - off)), "print"); } catch (ArgumentException) { continue; } if (p == null) continue;
                    // Manche Geraete schicken nur, was sich geaendert hat
                    if (p.ContainsKey("nozzle_temper")) Nozzle = Net.N(p["nozzle_temper"]); if (p.ContainsKey("nozzle_target_temper")) NozzleT = Net.N(p["nozzle_target_temper"]); if (p.ContainsKey("bed_temper")) Bed = Net.N(p["bed_temper"]); if (p.ContainsKey("bed_target_temper")) BedT = Net.N(p["bed_target_temper"]);
                    if (p.ContainsKey("mc_percent")) Progress = Clamp(Net.N(p["mc_percent"])); if (p.ContainsKey("mc_remaining_time")) Remain = Net.N(p["mc_remaining_time"]) * 60; if (p.ContainsKey("layer_num")) Layer = Net.N(p["layer_num"]); if (p.ContainsKey("total_layer_num")) Layers = Net.N(p["total_layer_num"]); if (Net.S(Net.V(p, "subtask_name")) != "") Job = Clean(Net.S(p["subtask_name"])); if (p.ContainsKey("gcode_state")) gs = Net.S(p["gcode_state"]).ToUpperInvariant(); if (gs == "") continue;
                    Elapsed = Progress > 1 ? Remain * Progress / Math.Max(1, 100 - Progress) : 0; Done(gs == "RUNNING" ? "printing" : gs == "PAUSE" ? "paused" : gs == "PREPARE" || gs == "SLICING" ? "preheating" : gs == "FINISH" ? "finished" : gs == "FAILED" ? "error" : "free");
                }
            }
        }
    }
    static string Trouble() { return Make == 0 ? Sp.T("Drucker nicht erreichbar. Ist er an und im LAN-Modus?", "Printer can't be reached. Is it on and in LAN mode?") : Sp.T("Drucker nicht erreichbar. Ist er an und stimmt die Adresse?", "Printer can't be reached. Is it on and is the address correct?"); }
}

static partial class Program
{
    static void PickPrinter()
    {
        using (var f = Box(Sp.T("3D-Drucker im eigenen Netzwerk", "3D printer in your own network"), 420))
        {
            Func<string, int, int, Label> lb = delegate(string s, int y, int h) { var l = new Label(); l.Text = s; l.SetBounds(16, y, 450, h); f.Controls.Add(l); return l; }; Func<int, int, string, TextBox> tx = delegate(int y, int w, string v) { var q = new TextBox(); q.Text = v; q.SetBounds(16, y, w, 28); f.Controls.Add(q); return q; };
            lb(Sp.T("Welchen Drucker hast du?", "Which printer do you have?"), 12, 22); var kind = new ComboBox(); kind.DropDownStyle = ComboBoxStyle.DropDownList; kind.Items.AddRange(Printer.Makes); kind.SetBounds(16, 36, 448, 28); f.Controls.Add(kind); var help = lb("", 72, 86);
            lb(Sp.T("IP-Adresse vom Drucker:", "IP address of the printer:"), 162, 22); var ip = tx(186, 330, Printer.Host); var go = new Button(); go.Text = Sp.T("Suchen", "Search"); go.SetBounds(356, 184, 108, 30); f.Controls.Add(go); var cl = lb("", 222, 22); var code = tx(246, 214, Printer.Code); code.UseSystemPasswordChar = true; var sl = lb("", 222, 22); sl.SetBounds(250, 222, 214, 22); var sn = tx(246, 214, Printer.Serial); sn.SetBounds(250, 246, 214, 28); sl.BringToFront(); lb(Sp.T("Name auf dem Display (kann leer bleiben):", "Name on the display (can be left empty):"), 284, 22); var nm = tx(308, 214, Printer.Label); nm.MaxLength = 12;
            var info = lb("", 342, 40); var ok = new Button(); ok.Text = Sp.T("Verbinden", "Connect"); ok.SetBounds(324, 380, 140, 32); f.Controls.Add(ok); f.AcceptButton = ok;
            string[] helps = { Sp.T("Der Kobra 3 muss im selben WLAN h\u00e4ngen und im LAN-Modus laufen. Den schaltest du am Drucker in den Einstellungen ein. Klick dann auf Suchen.", "The Kobra 3 must be in the same Wi-Fi and run in LAN mode. You turn that on in the printer's settings. Then click Search."), Sp.T("IP-Adresse und Zugangscode (\u201eAccess Code\u201c) stehen am Drucker in den WLAN- oder LAN-Einstellungen. Die Seriennummer brauchst du nur, wenn es ohne nicht klappt.", "You find the IP address and access code in the printer's Wi-Fi or LAN settings. You only need the serial number if it doesn't work without it."), Sp.T("F\u00fcr Drucker mit Klipper, zum Beispiel viele von Creality, Elegoo, Sovol, Qidi oder Voron. Moonraker muss erreichbar sein, meistens \u00fcber Port 7125. Den trage ich selbst ein.", "For printers with Klipper, for example many from Creality, Elegoo, Sovol, Qidi or Voron. Moonraker must be reachable, usually on port 7125. That is filled in for you."), Sp.T("Trag die Adresse von OctoPrint ein, zum Beispiel 192.168.0.50 oder octopi.local. Den API-Schl\u00fcssel erstellst du in OctoPrint unter Einstellungen, Anwendungsschl\u00fcssel.", "Enter the address of OctoPrint, for example 192.168.0.50 or octopi.local. You create the API key in OctoPrint under Settings, Application Keys."), Sp.T("F\u00fcr MK4, MINI, XL, CORE One und andere mit PrusaLink. Adresse und Passwort zeigt der Drucker im Men\u00fc unter Einstellungen, Netzwerk, PrusaLink.", "For MK4, MINI, XL, CORE One and others with PrusaLink. The printer shows address and password in the menu under Settings, Network, PrusaLink.") };
            string[] codes = { "", Sp.T("Zugangscode:", "Access code:"), Sp.T("API-Schl\u00fcssel (nur falls n\u00f6tig):", "API key (only if needed):"), Sp.T("API-Schl\u00fcssel:", "API key:"), Sp.T("Passwort:", "Password:") }; EventHandler show = delegate { int k = kind.SelectedIndex; help.Text = helps[k]; cl.Text = codes[k]; cl.Width = k == 1 ? 214 : 300; code.Visible = k > 0; sl.Text = Sp.T("Seriennummer (falls n\u00f6tig):", "Serial number (if needed):"); sl.Visible = sn.Visible = k == 1; go.Visible = k == 0; info.Text = ""; }; kind.SelectedIndexChanged += show; kind.SelectedIndex = Printer.Make; show(null, null);
            go.Click += delegate { f.Cursor = Cursors.WaitCursor; info.Text = Sp.T("Suche l\u00e4uft \u2026", "Searching \u2026"); f.Update(); string h = null; try { h = Printer.Find(); } catch { } f.Cursor = Cursors.Default; if (h != null) { ip.Text = h; info.Text = Sp.T("Gefunden! Jetzt auf Verbinden klicken.", "Found! Now click Connect."); } else info.Text = Sp.T("Nichts gefunden. Ist der Drucker an?", "Nothing found. Is the printer on?"); };
            ok.Click += delegate
            {
                int k = kind.SelectedIndex; string h = Regex.Replace(ip.Text.Trim(), "^https?://|/.*$", "", RegexOptions.IgnoreCase), c = code.Text.Trim(); IPAddress a; if (h != "" && (k < 2 ? !IPAddress.TryParse(h, out a) : !Regex.IsMatch(h, "^[A-Za-z0-9.-]+(:\\d{1,5})?$"))) { info.Text = Sp.T("Das ist keine g\u00fcltige Adresse (Beispiel: 192.168.0.50).", "This is not a valid address (example: 192.168.0.50)."); return; } if (h != "" && c == "" && (k == 1 || k == 3 || k == 4)) { info.Text = Sp.T("Hier fehlt noch: ", "Still missing: ") + codes[k].TrimEnd(':') + "."; return; }
                Store.SetI("DruckerArt", k); Store.SetSecret("DruckerCode", k == 0 ? "" : c); Store.SetS("DruckerSerie", k == 1 ? sn.Text.Trim().ToUpperInvariant() : ""); Store.SetS("DruckerName", nm.Text.Trim()); Printer.LoadMake();
                SetS("Drucker", h); if (h != "") { CloudApi.Token = ""; SetS("Cloud", ""); } Printer.Reconnect(h); if (h != "") { mode = 5; Set("Ansicht", 5); rev++; } f.Close();
            };
            f.ShowDialog();
        }
    }
}
