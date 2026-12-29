// Langblick - Verbindung der neuen Ansichten mit dem Hauptprogramm und die neuen Einstellungsseiten.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static partial class Program
{
    public static readonly int[] Order2 = { 6, 9, 0, 3, 1, 2, 4, 5, 11, 12, 14, 15, 16, 17, 22, 18, 19, 23, 24 };
    public static readonly string[] ViewNames = { Sp.T("Werte", "Values"), Sp.T("Gro\u00dfe Uhr", "Big clock"), Sp.T("Bilder und Videos", "Pictures and videos"), Sp.T("Werte mit Bild", "Values with picture"), Sp.T("Wetter", "Weather"), Sp.T("3D-Drucker", "3D printer"), Sp.T("Kantiges Design", "Angular design"), Sp.T("4. Bildschirm", "4th screen"), "", Sp.T("Eigene Ansicht", "Custom view"), Sp.T("Abo-Zahlen", "Subscribers"), Sp.T("Musik", "Music"), Sp.T("Kalender", "Calendar"), "Countdown", Sp.T("Nachrichten", "News"), Sp.T("Solaranlage", "Solar power"), Sp.T("Handy", "Phone"), Sp.T("Spiele", "Games"), Sp.T("Matrix-Regen", "Matrix rain"), Sp.T("Sternenflug", "Starfield"), "", "", Sp.T("Was bremst?", "What's slow?"), Sp.T("Haustier", "Pet"), Sp.T("Einfach", "Simple") };
    static readonly int[] Order = Order2; static volatile bool gameAuto;
    public static int Bright { get { return bright; } }
    public static bool Wanted(int v) { return mode == v || cycle > 0 && (cycleSet & 1 << v) != 0 || WantedZ(v); }
    static volatile int shownView = -1; public static bool Showing(int v) { return shownView == v || zAlone && zShown == v; }
    static bool Ready(int v, int set, string[] own)
    {
        if ((set & 1 << v) == 0) return false;
        switch (v)
        {
            case 2: case 3: return own.Length > 0; case 4: return Weather.Now != null; case 5: return Printer.Online && Printer.State != "offline"; case 11: return Music.Playing && Music.Title != "";
            case 12: return Calendar2.Upcoming(1).Count > 0; case 13: return Countdown.Active(DateTime.Now).Count > 0; case 14: return News.Items.Count > 0; case 15: return Solar.Ok; case 16: return Phone.Picture != null || Phone.Battery >= 0; case 17: return Game.Running; default: return true;
        }
    }
    static Bitmap NewView(int m, Stats s)
    {
        var n = DateTime.Now; switch (m)
        {
            case 9: return Look.Own(s, n); case 11: return Look.Musik(n); case 12: return Look.Kalender(n); case 14: return Look.Nachrichten(n); case 15: return Look.Sonne(n);
            case 16: return Look.Handy(s, n); case 17: return Look.Gaming(s, n); case 18: return Look.Regen(); case 19: return Look.Sterne(); case 22: return Look.Bremst(s, n); case 23: return Tier.Frame(n); case 24: return Look.Einfach(n); default: return Look.Hinweis();
        }
    }
    static void StartServices()
    {
        gameAuto = Store.B("SpieleAutomatisch", false); Film.Enabled = Store.B("MusikVideo", true);
        Phone.Command = delegate(string a, string b) { int v; if (!int.TryParse(b, out v)) return; if (a == "hell") { bright = Math.Max(5, Math.Min(100, v)); Set("Helligkeit", bright); } else if (Order2.Contains(v)) { doneUntil = DateTime.MinValue; mode = v; Set("Ansicht", v); rev++; } };
        foreach (ThreadStart l in new ThreadStart[] { Music.Loop, Calendar2.Loop, News.Loop, Solar.Loop, Game.Loop, Film.Loop, Mic.Loop, Guard.Loop, Muell.Loop, Maono.Loop, Party.Loop, Schauer.Loop, Bremse.Loop })
        {
            ThreadStart run = l; var t = new Thread(delegate() { while (true) { try { run(); return; } catch (Exception e) { Log.Add("Dienst " + run.Method.DeclaringType.Name, e); Thread.Sleep(30000); } } }); t.IsBackground = true; t.Start();
        }
        try { Phone.Start(); } catch (Exception e) { Log.Add("Handy", e); }
    }

    // ---- Bausteine fuer die Einstellungsseiten
    class Ui
    {
        public static readonly Color Card = Color.FromArgb(48, 50, 58), White = Color.FromArgb(240, 240, 244), Gray = Color.FromArgb(165, 168, 180), Gold = Color.FromArgb(255, 176, 0);
        readonly Panel p; readonly List<Action> refresh; readonly Font head; bool busy; public Ui(Panel p, List<Action> r, Font h) { this.p = p; refresh = r; head = h; }
        public Label Text(string t, int x, int y, int w, int h, bool dim) { var l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); if (dim) l.ForeColor = Gray; p.Controls.Add(l); return l; }
        public void Refresh(Action a) { refresh.Add(a); }
        public void Title(string t, int y) { var l = Text(t, 0, y, 630, 30, false); l.Font = head; l.ForeColor = Gold; }
        public void Live(Func<string> f, int x, int y, int w, int h) { var l = Text(f(), x, y, w, h, true); refresh.Add(delegate { string t = f(); if (l.Text != t) l.Text = t; }); }
        public Button Btn(string t, int x, int y, int w, Action a) { var b = new Button(); b.Text = t; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(90, 93, 105); b.BackColor = Card; b.ForeColor = White; b.SetBounds(x, y, w, 34); b.Click += delegate { a(); foreach (var q in refresh) q(); }; p.Controls.Add(b); return b; }
        public CheckBox Chk(string t, int x, int y, int w, string key, bool def, Action done) { var c = new CheckBox(); c.Text = t; c.SetBounds(x + 2, y, w, 28); c.Checked = Store.B(key, def); c.CheckedChanged += delegate { Store.SetB(key, c.Checked); if (done != null) done(); }; p.Controls.Add(c); refresh.Add(delegate { bool v = Store.B(key, def); if (c.Checked != v) c.Checked = v; }); return c; }
        public ComboBox Cmb(int x, int y, int w, string[] items, int sel, Action<int> set) { var c = new ComboBox(); c.DropDownStyle = ComboBoxStyle.DropDownList; c.FlatStyle = FlatStyle.Flat; c.BackColor = Card; c.ForeColor = White; c.Items.AddRange(items); c.SetBounds(x, y, w, 28); c.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel)); c.SelectedIndexChanged += delegate { if (!busy) set(c.SelectedIndex); }; p.Controls.Add(c); return c; }
        // Speichert beim Verlassen des Feldes; "ok" liefert den bereinigten Text oder null
        public TextBox Box(int x, int y, int w, string val, Func<string, string> ok) { var t = new TextBox(); t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Card; t.ForeColor = White; t.Text = val; t.SetBounds(x, y, w, 28); Action save = delegate { string r = ok(t.Text.Trim()); if (r != null) val = r; t.Text = val; }; t.Leave += delegate { save(); }; t.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; save(); } }; p.Controls.Add(t); return t; }
        public TextBox Area(int x, int y, int w, int h, string val) { var t = new TextBox(); t.Multiline = true; t.AcceptsReturn = true; t.ScrollBars = ScrollBars.Vertical; t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Card; t.ForeColor = White; t.SetBounds(x, y, w, h); t.Text = val; p.Controls.Add(t); return t; }
        public void Time(int x, int y, string key, int def) { var d = new DateTimePicker(); d.Format = DateTimePickerFormat.Custom; d.CustomFormat = "HH:mm"; d.ShowUpDown = true; d.SetBounds(x, y, 84, 28); d.Value = DateTime.Today.AddMinutes(Store.I(key, def)); d.ValueChanged += delegate { Store.SetI(key, d.Value.Hour * 60 + d.Value.Minute); }; p.Controls.Add(d); }
    }
    static string Whole(string t, string key) { int n; t = Regex.Replace(t, "[.\\s]", ""); if (t == "") t = "0"; if (!int.TryParse(t, out n) || n < 0) return null; Store.SetI(key, n); return n.ToString("N0", Social.De); }
    static string Cents(string t, string key, double f) { double v; if (!double.TryParse(t.Replace('.', ','), NumberStyles.Float, Sp.Deutsch, out v) || v < 0 || v > 10000) return null; Store.SetI(key, (int)Math.Round(v * f)); return v.ToString("0.00", Social.De); }
    static void OpenUrl(string u, Label info) { try { Process.Start(u); } catch (Exception e) { info.Text = e.Message; } }

    static void NewPages(Panel[] pg, List<Action> refresh, Font head)
    {
        new Ui(pg[13], refresh, head).Chk(Sp.T("Bei Musik das Video zeigen", "Show the video while music is playing"), 320, 39, 310, "MusikVideo", true, delegate { Film.Enabled = Store.B("MusikVideo", true); });
        var rg = new Ui(pg[2], refresh, head); rg.Chk(Sp.T("Bescheid sagen, bevor es regnet", "Tell me before it rains"), 0, 62, 270, "RegenWarnung", true, null); rg.Live(delegate { return Schauer.State; }, 290, 66, 340, 24);
        PageMikro(new Ui(pg[10], refresh, head)); PageMuell(new Ui(pg[11], refresh, head), pg[11]); PageFeste(new Ui(pg[12], refresh, head)); PageTier(new Ui(pg[6], refresh, head), pg[6]);
        // Eigene Ansicht
        var u = new Ui(pg[5], refresh, head); u.Title(Sp.T("Eigene Ansicht zusammenstellen", "Build your custom view"), 0); u.Text(Sp.T("W\u00e4hl f\u00fcr jedes Feld, was dort stehen soll. Von links nach rechts:", "Choose what each field should show. From left to right:"), 0, 36, 630, 24, true); var sl = Look.Slots();
        for (int i = 0; i < 5; i++) { int k = i; u.Text(Sp.T("Feld ", "Field ") + (i + 1) + ":", 0, 76 + i * 42, 60, 24, false); u.Cmb(66, 72 + i * 42, 240, Look.Pick.Select(delegate(int q) { return Look.TileNames[q]; }).ToArray(), Array.IndexOf(Look.Pick, sl[i]), delegate(int v) { Store.SetI("Feld" + k, Look.Pick[v]); }); }
        u.Btn(Sp.T("Auf dem Display zeigen", "Show on display"), 0, 292, 240, delegate { Choose(9); });
        u.Title(Sp.T("Spiele", "Games"), 344); u.Chk(Sp.T("Bei einem Spiel im Vollbild automatisch zur Spiele-Ansicht wechseln", "Switch to the games view automatically for full-screen games"), 0, 380, 620, "SpieleAutomatisch", false, delegate { gameAuto = Store.B("SpieleAutomatisch", false); });

        // Termine und News
        u = new Ui(pg[7], refresh, head); u.Title(Sp.T("Kalender", "Calendar"), 0); u.Live(delegate { if (!Calendar2.Used) return Sp.T("nicht verbunden", "not connected"); if (Calendar2.Error != "") return Calendar2.Error; var e = Calendar2.Upcoming(1); return e.Count == 0 ? Sp.T("verbunden, keine Termine", "connected, no events") : Sp.T("N\u00e4chster: ", "Next: ") + e[0].Title + ", " + e[0].Start.ToString(Sp.T("dd.MM. HH:mm", "d MMM HH:mm")); }, 0, 42, 420, 24); u.Btn(Sp.T("Verbinden \u2026", "Connect \u2026"), 440, 36, 180, SetupCalendar);
        u.Title("Timer", 88); int tx = 0; foreach (int q in new[] { 5, 10, 15, 30, 60 }) { int min = q; u.Btn(min + Sp.T(" Min", " min"), tx, 126, 90, delegate { Countdown.TimerName = ""; Countdown.TimerEnd = DateTime.Now.AddMinutes(min); Marks.Kick = true; }); tx += 100; } u.Btn(Sp.T("Aus", "Off"), tx, 126, 90, delegate { Countdown.TimerEnd = DateTime.MinValue; Marks.Kick = true; });
        u.Text(Sp.T("Die Restzeit steht als kleines Schild auf jeder Ansicht. Am Handy geht der Timer auch.", "The time left is shown on every view. The timer also works by phone."), 0, 172, 630, 24, true);
        u.Title(Sp.T("Nachrichten", "News"), 222); string[] nn = { "Tagesschau", "n-tv", "Spiegel", Sp.T("heise (Technik)", "heise (tech)"), Sp.T("Golem (Technik)", "Golem (tech)"), Sp.T("kicker (Sport)", "kicker (sports)"), Sp.T("Eigene Adresse", "Own address") }, nu = { News.Default, "https://www.n-tv.de/rss", "https://www.spiegel.de/schlagzeilen/index.rss", "https://www.heise.de/rss/heise-atom.xml", "https://rss.golem.de/rss.php?feed=RSS2.0", "https://newsfeed.kicker.de/news/aktuell", "" }; string now = Store.S("NachrichtenAdresse", News.Default); int at = Array.IndexOf(nu, now); if (at < 0) at = 6;
        TextBox own = null; u.Cmb(0, 262, 200, nn, at, delegate(int v) { own.Visible = v == 6; if (v < 6) { Store.SetS("NachrichtenAdresse", nu[v]); News.Items = new List<string[]>(); News.Refresh = true; } }); own = u.Box(214, 262, 406, at == 6 ? now : "https://", delegate(string t) { if (!Regex.IsMatch(t, "^https?://[^\\s]+\\.[^\\s]+")) return null; Store.SetS("NachrichtenAdresse", t); News.Items = new List<string[]>(); News.Refresh = true; return t; }); own.Visible = at == 6; u.Live(delegate { return News.Error != "" ? Sp.T("Nachrichten: ", "News: ") + News.Error : ""; }, 0, 300, 620, 24);

        // Solar und Kosten
        u = new Ui(pg[8], refresh, head); u.Title(Sp.T("Solaranlage", "Solar power"), 0); u.Text(Sp.T("Art:", "Type:"), 0, 46, 70, 24, false); u.Cmb(76, 42, 220, Solar.Kinds, Store.I("SolarArt", 0), delegate(int v) { Store.SetI("SolarArt", v); Solar.Error = ""; Solar.Refresh = true; }); u.Text(Sp.T("Adresse:", "Address:"), 0, 88, 70, 24, false); u.Box(76, 84, 380, Store.S("SolarAdresse", ""), delegate(string t) { Store.SetS("SolarAdresse", t); Solar.Refresh = true; return t; });
        u.Text(Sp.T("Die IP-Adresse vom Messger\u00e4t oder Wechselrichter, zum Beispiel 192.168.0.50. Bei \u201eAndere\u201c die ganze Adresse und unten der Name vom Feld.", "The IP address of the meter or inverter, for example 192.168.0.50. For \u201cOther\u201d, enter the full address and the name of the field below."), 0, 118, 630, 44, true); u.Text(Sp.T("Feld Leistung:", "Power field:"), 0, 172, 106, 24, false); u.Box(110, 168, 170, Store.S("SolarFeld", "power"), delegate(string t) { if (t == "") return null; Store.SetS("SolarFeld", t); Solar.Refresh = true; return t; }); u.Text(Sp.T("Feld heute (Wh):", "Today (Wh):"), 300, 172, 120, 24, false); u.Box(424, 168, 170, Store.S("SolarTagFeld", ""), delegate(string t) { Store.SetS("SolarTagFeld", t); Solar.Refresh = true; return t; });
        u.Live(delegate { string q; return Store.I("SolarArt", 0) == 0 ? Sp.T("ausgeschaltet", "turned off") : Solar.Ok ? Sp.T("L\u00e4uft, gerade ", "Running, currently ") + Look.Watt(Solar.Power, out q) + " " + q : Solar.Error == "" ? Sp.T("wird abgefragt \u2026", "checking \u2026") : Sp.T("Klappt nicht: ", "Doesn't work: ") + Solar.Error; }, 0, 206, 620, 24);
        u.Title(Sp.T("Druckkosten", "Print costs"), 248); u.Text(Sp.T("Strom, Cent pro kWh:", "Power, cents per kWh:"), 0, 294, 190, 24, false); u.Box(200, 290, 90, (Store.I("StromCent100", 3500) / 100.0).ToString("0.00", Social.De), delegate(string t) { return Cents(t, "StromCent100", 100); }); u.Text(Sp.T("Drucker im Schnitt, Watt:", "Printer average, watts:"), 320, 294, 180, 24, false); u.Box(506, 290, 80, Store.I("DruckerWatt", 120).ToString(), delegate(string t) { return Whole(t, "DruckerWatt"); }); u.Text(Sp.T("Filament, Euro pro kg:", "Filament, euros per kg:"), 0, 334, 190, 24, false); u.Box(200, 330, 90, (Store.I("SpuleCent", 1800) / 100.0).ToString("0.00", Social.De), delegate(string t) { return Cents(t, "SpuleCent", 100); });
        u.Text(Sp.T("Die Kosten siehst du im Feld \u201eDruckkosten\u201c der eigenen Ansicht. Sie sind gesch\u00e4tzt.", "You can see the costs in the \u201cPrint costs\u201d field of the custom view. They are estimates."), 0, 372, 630, 24, true);

        // Handy
        u = new Ui(pg[9], refresh, head); u.Title(Sp.T("Handy als Fernbedienung", "Phone as remote control"), 0); var qr = new PictureBox(); qr.SetBounds(410, 44, 220, 220); pg[9].Controls.Add(qr); string shown = null;
        u.Chk(Sp.T("Fernbedienung einschalten", "Turn on remote control"), 0, 40, 390, "Handy", false, delegate { Phone.Start(); shown = null; }); u.Text(Sp.T("QR-Code mit der Handy-Kamera scannen. Das Handy muss im selben WLAN sein. Fragt Windows wegen der Firewall, erlaube nur private Netzwerke.\r\n\r\nDamit kannst du Ansichten umschalten, Fotos und Nachrichten schicken und Timer stellen. Leg dir die Seite am besten auf den Startbildschirm.", "Scan the QR code with your phone camera. The phone must be in the same Wi-Fi. If Windows asks about the firewall, allow private networks only.\r\n\r\nYou can switch views, send photos and messages and set timers. Best add the page to your home screen."), 0, 76, 395, 150, true);
        u.Live(delegate { return "Status: " + Phone.Status + (Phone.Battery >= 0 ? Sp.T(", Handy-Akku ", ", phone battery ") + Phone.Battery + " %" : ""); }, 0, 232, 395, 24);
        Action paint = delegate { string w = Phone.Status == Sp.T("bereit", "ready") ? Phone.Url : ""; if (w == shown) return; shown = w; var old = qr.Image; try { qr.Image = w == "" ? null : Qr.Draw(w, 220); } catch (Exception e) { Log.Add("QR", e); } if (old != null) old.Dispose(); }; paint(); refresh.Add(paint);
        u.Btn(Sp.T("Adresse kopieren", "Copy address"), 0, 268, 180, delegate { if (Phone.Status == Sp.T("bereit", "ready")) try { Clipboard.SetText(Phone.Url); } catch { } }); u.Btn(Sp.T("Neuer Code", "New code"), 194, 268, 180, delegate { if (MessageBox.Show(Sp.T("Danach m\u00fcssen alle Handys den QR-Code neu scannen. Weiter?", "After this, every phone has to scan the QR code again. Continue?"), "Langblick", MessageBoxButtons.YesNo) == DialogResult.Yes) { Store.SetSecret("HandyCode", ""); shown = null; } }); u.Btn(Sp.T("Handy-Foto entfernen", "Remove phone photo"), 410, 268, 220, delegate { Phone.Picture = null; Phone.Tall = null; });
        u.Title(Sp.T("Akku und Benachrichtigungen", "Battery and notifications"), 318); u.Text(Sp.T("Dein Handy kann Akkustand und Nachrichten selbst ans Display schicken.", "Your phone can send its battery level and messages to the display by itself."), 0, 354, 630, 24, true); u.Btn(Sp.T("So geht es \u2026", "How it works \u2026"), 0, 384, 180, SetupPhone);
    }

    // ---- Einrichten-Fenster
    class Dlg : IDisposable
    {
        public readonly Form F; public readonly Label Info; public Dlg(string t, int h) { F = Program.Box(t, h); Info = new Label(); Info.SetBounds(16, h - 92, 446, 44); Info.ForeColor = Color.FromArgb(170, 60, 0); F.Controls.Add(Info); }
        public Label T(string t, int y, int h) { var l = new Label(); l.Text = t; l.SetBounds(16, y, 446, h); F.Controls.Add(l); return l; }
        public Button B(string t, int x, int y, int w, Action a) { var b = new Button(); b.Text = t; b.SetBounds(x, y, w, 32); b.Click += delegate { a(); }; F.Controls.Add(b); return b; }
        public TextBox E(int y, string v, bool secret) { var t = new TextBox(); t.Text = v; t.UseSystemPasswordChar = secret; t.SetBounds(16, y, 446, 28); F.Controls.Add(t); return t; }
        // Fuehrt etwas im Hintergrund aus, damit das Fenster nicht einfriert
        public void Run(string wait, Func<string> work, Action<string> done) { Info.Text = wait; F.Enabled = false; var t = new Thread(delegate() { string r, err = null; try { r = work(); } catch (Exception e) { r = null; err = Web.Nice(e); Log.Add(F.Text, e); } try { F.BeginInvoke((MethodInvoker)delegate { F.Enabled = true; if (err != null) Info.Text = Sp.T("Hat nicht geklappt: ", "Didn't work: ") + err; else done(r); }); } catch (InvalidOperationException) { } }); t.IsBackground = true; t.Start(); }
        public void Dispose() { F.Dispose(); }
    }
    static void SetupCalendar()
    {
        using (var d = new Dlg(Sp.T("Kalender verbinden", "Connect calendar"), 510))
        {
            d.T(Sp.T("Trag die geheime iCal-Adresse deines Kalenders ein, eine pro Zeile. Das Programm liest nur mit.\r\n\r\nGoogle (am PC): Kalender-Einstellungen, links den Kalender anklicken, ganz unten \u201ePrivatadresse im iCal-Format\u201c.\r\nGMX und andere: Kalender freigeben oder exportieren und den iCal- oder ICS-Link kopieren.", "Enter the secret iCal address of your calendar, one per line. The program only reads.\r\n\r\nGoogle (on a PC): calendar settings, click the calendar on the left, \u201cSecret address in iCal format\u201d at the very bottom.\r\nOthers: share or export the calendar and copy the iCal or ICS link."), 12, 150); d.B(Sp.T("Google-Kalender \u00f6ffnen", "Open Google Calendar"), 16, 166, 260, delegate { OpenUrl("https://calendar.google.com/calendar/r/settings", d.Info); }); var t = d.E(212, Store.Secret("KalenderAdressen").Replace("\n", "\r\n"), false); t.Multiline = true; t.ScrollBars = ScrollBars.Vertical; t.WordWrap = false; t.Height = 130; d.T(Sp.T("Wer diese Adresse hat, kann deinen Kalender lesen. Gib sie nicht weiter. Sie bleibt verschl\u00fcsselt auf diesem PC.", "Anyone with this address can read your calendar. Don't pass it on. It stays encrypted on this PC."), 352, 44).ForeColor = Color.Gray;
            d.B(Sp.T("Speichern", "Save"), 322, 466, 140, delegate { var l = t.Text.Split('\n').Select(delegate(string x) { return x.Trim(); }).Where(delegate(string x) { return x != ""; }).ToList(); if (l.Any(delegate(string x) { return !Regex.IsMatch(x, "^(https?|webcals?)://"); })) { d.Info.Text = Sp.T("Jede Adresse muss mit https:// oder webcal:// anfangen.", "Every address must start with https:// or webcal://."); return; } d.Run(Sp.T("Pr\u00fcfe \u2026", "Checking \u2026"), delegate { int n = 0; foreach (string x in l) { string c = Web.Get(Regex.Replace(x, "^webcals?:", "https:")); if (!c.Contains("BEGIN:VCALENDAR")) throw new Exception(Sp.T("Das ist keine iCal-Adresse.", "This is not an iCal address.")); n++; } Store.SetSecret("KalenderAdressen", string.Join("\n", l)); if (l.Count == 0) Calendar2.Next = new List<Event>(); Calendar2.Refresh = true; return ""; }, delegate { d.F.Close(); }); }); d.F.ShowDialog();
        }
    }
    static void SetupPhone()
    {
        using (var d = new Dlg(Sp.T("Akku und Benachrichtigungen vom Handy", "Battery and notifications from your phone"), 640))
        {
            string u = Phone.Status == Sp.T("bereit", "ready") ? Phone.Url : Sp.T("(erst die Fernbedienung einschalten)", "(turn on the remote control first)"); d.T(Sp.T("Auf Android geht das mit der App MacroDroid aus dem Play Store (kostenlos, auf Deutsch).\r\n\r\nAkku: Neues Makro\r\n\u2022 Ausl\u00f6ser: Akkustand, bei jeder \u00c4nderung\r\n\u2022 Aktion: HTTP-Anfrage (GET) an diese Adresse:", "On Android this works with the app MacroDroid from the Play Store (free).\r\n\r\nBattery: new macro\r\n\u2022 Trigger: battery level, on every change\r\n\u2022 Action: HTTP request (GET) to this address:"), 12, 130); d.E(144, u + "akku?wert={battery}", false).ReadOnly = true;
            d.T(Sp.T("Benachrichtigungen: Noch ein Makro\r\n\u2022 Ausl\u00f6ser: Benachrichtigung empfangen, dann die Apps ausw\u00e4hlen, die aufs Display d\u00fcrfen (nicht deine Bank-App)\r\n\u2022 Aktion: HTTP-Anfrage (GET) an diese Adresse:", "Notifications: another macro\r\n\u2022 Trigger: notification received, then choose the apps allowed on the display (not your banking app)\r\n\u2022 Action: HTTP request (GET) to this address:"), 186, 108); d.E(298, u + "meldung?titel={not_title}&text={notification}", false).ReadOnly = true;
            d.T(Sp.T("Die W\u00f6rter in geschweiften Klammern f\u00fcllt MacroDroid selbst aus. Klappt das nicht, setz sie dort \u00fcber den Knopf mit den drei Punkten ein. Setz auch den Haken bei \u201eParameter URL-codieren\u201c, falls es ihn gibt.\r\n\r\nDie Adresse enth\u00e4lt deinen geheimen Code. Sie funktioniert nur in deinem WLAN.", "MacroDroid fills in the words in curly brackets itself. If that doesn't work, insert them there using the button with the three dots. Also tick \u201cURL encode parameters\u201d if there is such an option.\r\n\r\nThe address contains your secret code. It only works in your Wi-Fi."), 340, 200).ForeColor = Color.Gray; d.B(Sp.T("Schlie\u00dfen", "Close"), 342, 596, 120, delegate { d.F.Close(); }); d.F.ShowDialog();
        }
    }
    // Verknuepfung mit dem Auge-Symbol anlegen
    public static bool Link(Environment.SpecialFolder where, string exe)
    {
        try
        {
            string dir = Path.GetDirectoryName(exe), ico = Path.Combine(dir, "Langblick.ico"), to = Environment.GetFolderPath(where); if (!File.Exists(ico)) File.WriteAllBytes(ico, Symbol.Bytes());
            var t = Type.GetTypeFromProgID("WScript.Shell", true); object sh = Activator.CreateInstance(t); var call = System.Reflection.BindingFlags.InvokeMethod; var put = System.Reflection.BindingFlags.SetProperty;
            object l = t.InvokeMember("CreateShortcut", call, null, sh, new object[] { Path.Combine(to, "Langblick.lnk") }); var lt = l.GetType();
            lt.InvokeMember("TargetPath", put, null, l, new object[] { exe }); lt.InvokeMember("Arguments", put, null, l, new object[] { "--fenster" }); lt.InvokeMember("IconLocation", put, null, l, new object[] { ico + ",0" }); lt.InvokeMember("Save", call, null, l, null);
            return true;
        }
        catch (Exception e) { Log.Add("Verkn\u00fcpfung", e); return false; }
    }
    static void Backup()
    {
        using (var f = new SaveFileDialog()) { f.Filter = Sp.T("Sicherung|*.langblick", "Backup|*.langblick"); f.FileName = Sp.T("Langblick-Sicherung.langblick", "Langblick-Backup.langblick"); if (f.ShowDialog() != DialogResult.OK) return; try { File.WriteAllText(f.FileName, Store.Export(), Encoding.UTF8); MessageBox.Show(Sp.T("Gesichert. Anmeldungen und Schl\u00fcssel sind aus Sicherheitsgr\u00fcnden nicht dabei.", "Saved. For security, logins and keys are not included."), "Langblick"); } catch (Exception e) { MessageBox.Show(e.Message, "Langblick"); } }
    }
    static void Restore()
    {
        using (var f = new OpenFileDialog()) { f.Filter = Sp.T("Sicherung|*.langblick", "Backup|*.langblick"); if (f.ShowDialog() != DialogResult.OK) return; try { int n = Store.Import(File.ReadAllText(f.FileName, Encoding.UTF8)); MessageBox.Show(n + Sp.T(" Einstellungen geladen. Das Programm startet jetzt neu.", " settings loaded. The program will now restart."), "Langblick"); Restart = true; Application.Exit(); } catch (Exception e) { MessageBox.Show(Sp.T("Das ging nicht: ", "That didn't work: ") + e.Message, "Langblick"); } }
    }
    static bool Restart;
    // Neustart, damit wirklich jeder Text wechselt
    static void SetLanguage(bool en) { if (en == Sp.En) return; Store.SetI("Sprache", en ? 1 : 0); Restart = true; Application.Exit(); }
}
