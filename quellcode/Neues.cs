// Nach einem Update: ein Fenster mit den Neuerungen, und der Weg zurueck zur vorigen Version.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

// Beim Aktualisieren wird das bisherige Programm aufgehoben. Klappt etwas nicht, geht es mit einem Klick zurueck. Einstellungen bleiben, wie sie sind.
static class Zurueck
{
    public static string Ordner = Path.Combine(Setup.Data, "Vorige"); static string Datei { get { return Path.Combine(Ordner, "Langblick.exe"); } }
    public static string Version { get { return Store.S("VorigeVersion", ""); } }
    public static bool Da { get { string v = Version; Version q; return v != "" && v != Setup.Version && System.Version.TryParse(v, out q) && File.Exists(Datei); } }
    public static bool Aelter(string a, string b) { Version x, y; return System.Version.TryParse(a, out x) && System.Version.TryParse(b, out y) && x < y; }
    // Laeuft im Setup, bevor die neue Datei die alte ersetzt
    public static void Merken(string exe, string version)
    {
        if (string.IsNullOrEmpty(version) || version == Setup.Version || !File.Exists(exe)) return;
        try { Directory.CreateDirectory(Ordner); string t = Datei + ".tmp"; File.Copy(exe, t, true); File.Delete(Datei); File.Move(t, Datei); Store.SetS("VorigeVersion", version); if (Aelter(version, Setup.Version)) { Store.SetS("NeuAb", version); if (!Aelter(Setup.Version, Store.S("UpdateNicht", ""))) Store.SetS("UpdateNicht", ""); } } catch (Exception e) { Log.Add("Vorige Version", e); }
    }
    // Wer zurueckgegangen ist, wird an genau diese Version nicht mehr erinnert. Der Knopf fuer das Update bleibt
    public static bool Ruhig(string v) { return v != "" && Store.S("UpdateNicht", "") == v; }
    public static string Knopf { get { return (Aelter(Version, Setup.Version) ? Sp.T("Zur\u00fcck zu Version ", "Back to version ") : Sp.T("Wieder zu Version ", "Return to version ")) + Version; } }
    public static void Fragen()
    {
        if (!Da) return; if (MessageBox.Show(Sp.T("Zu Version ", "Switch to version ") + Version + Sp.T(" wechseln? Deine Einstellungen, Bilder und Anmeldungen bleiben. Du kannst sp\u00e4ter jederzeit wieder wechseln.", "? Your settings, pictures and logins stay. You can switch back at any time."), "Langblick", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) Los();
    }
    static void Los()
    {
        // Gestartet wird eine Kopie, damit das Setup die aufgehobene Datei gegen die jetzige tauschen kann
        try { string dir = Path.Combine(Path.GetTempPath(), "Langblick-Wechsel-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string p = Path.Combine(dir, "neu.exe"); File.Copy(Datei, p); if (Aelter(Version, Setup.Version)) Store.SetS("UpdateNicht", Setup.Version); Store.SetI("StartZahl", 0); var s = new ProcessStartInfo(p, "--installieren --update"); s.UseShellExecute = false; s.WorkingDirectory = dir; Process.Start(s); }
        catch (Exception e) { Log.Add("Vorige Version", e); MessageBox.Show(Sp.T("Das hat leider nicht geklappt.", "Sorry, that didn't work.") + "\r\n" + e.Message, "Langblick"); }
    }
    static void Putzen() { try { foreach (string d in Directory.GetDirectories(Path.GetTempPath(), "Langblick-Wechsel-*")) try { File.Delete(Path.Combine(d, "neu.exe")); File.Delete(Path.Combine(d, "neu.cmd")); Directory.Delete(d); } catch (Exception) { } } catch (Exception) { } }
    // Stuerzt das Programm mehrmals gleich nach dem Start ab, bietet es den Rueckweg von selbst an
    public static bool Oft(int starts) { return starts >= 4; }
    public static void Wache()
    {
        Putzen(); int n = Store.I("StartZahl", 0) + 1; Store.SetI("StartZahl", n); if (Oft(n) && Da && Aelter(Version, Setup.Version)) { Store.SetI("StartZahl", 0); if (MessageBox.Show(Sp.T("Langblick wurde mehrmals gleich nach dem Start beendet. M\u00f6chtest du zur vorigen Version zur\u00fcck?", "Langblick was closed several times right after starting. Would you like to go back to the previous version?") + " (" + Version + ")", "Langblick", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { Los(); return; } }
        var t = new System.Windows.Forms.Timer(); t.Interval = 60000; t.Tick += delegate { t.Dispose(); Gut(); }; t.Start();
    }
    public static void Gut() { Store.SetI("StartZahl", 0); }
}

// Updates von allein, nur wenn es eingeschaltet ist und gerade niemanden stoert
static class Selbst
{
    // 0 auf Knopfdruck, 1 gleich, 2 wenn niemand am PC ist
    public static readonly string[] Wahl = { Sp.T("Updates auf Knopfdruck", "Updates at the push of a button"), Sp.T("Updates gleich installieren", "Install updates right away"), Sp.T("Updates sp\u00e4ter, wenn ich weg bin", "Updates later, when I'm away") };
    public static int Wann { get { return Math.Max(0, Math.Min(2, Store.I("UpdateWann", Store.B("UpdateAuto", false) ? 2 : 0))); } set { Store.SetI("UpdateWann", value); if (value > 0) Store.SetS("AutoVersuch", ""); Erklaeren(); } }
    static DateTime geprueft = DateTime.MinValue; static bool gemeldet;
    public static bool Darf(int wann, string bereit, bool ruhig, string versucht, bool beschaeftigt, int leerlauf, DateTime n) { return wann > 0 && bereit != "" && !ruhig && versucht != bereit && !beschaeftigt && (wann == 1 || leerlauf >= 300) && !(n.Month == 12 && n.Day == 31 && n.Hour >= 17) && !(n.Month == 1 && n.Day == 1 && n.Hour < 6); }
    // Leer heisst: es darf losgehen. Sonst steht hier, was gerade im Weg ist
    static string Hindernis { get { return Game.Running ? Sp.T("Spiel l\u00e4uft: ", "game running: ") + Game.Name : Printer.Printing ? Sp.T("Druck l\u00e4uft", "print running") : Alert.On ? Sp.T("Meldung auf dem Display", "message on the display") : Countdown.TimerEnd > DateTime.Now ? Sp.T("Timer l\u00e4uft", "timer running") : Program.Offen ? Sp.T("ein Fenster von Langblick fragt gerade etwas", "a Langblick window is asking something") : ""; } }
    static int vorher; static volatile string stand = ""; public static string Stand { get { return Wann == 0 ? "" : stand; } }
    public static void Tick(NotifyIcon icon)
    {
        var n = DateTime.Now; if ((n - geprueft).TotalSeconds < 20 && n >= geprueft) return; geprueft = n; int leer = Program.Leerlauf;
        // Erst wenn wieder jemand am PC ist, kommt die kurze Meldung
        if (Store.B("StillNeu", false) && leer < 20) { Store.SetB("StillNeu", false); gemeldet = true; icon.ShowBalloonTip(10000, Sp.T("Aktualisiert auf Version ", "Updated to version ") + Setup.Version, Sp.T("Klick hier, dann siehst du, was neu ist.", "Click here to see what is new."), ToolTipIcon.Info); return; }
        string v = Update.Ready; int wann = Wann; if (wann > 0 && v != "" && Store.S("AutoVersuch", "") != v)
        {
            // Ins Protokoll, damit man spaeter sieht, warum nichts passiert ist
            string h = Hindernis; if (leer < vorher && vorher >= 60) Log.Add("Auto-Update", "Pause zu Ende nach " + vorher + " s"); if (wann == 1 || leer >= 300) Log.Add("Auto-Update", h == "" ? "bereit" : "wartet: " + h); stand = h == "" ? "" : Sp.T("Update wartet, ", "Update is waiting, ") + h;
        }
        vorher = leer; if (!Darf(wann, v, Zurueck.Ruhig(v), Store.S("AutoVersuch", ""), Hindernis != "", leer, n)) return;
        Store.SetS("AutoVersuch", v); Store.SetB("FensterWieder", Program.EinstellungenOffen); Log.Add("Update", Sp.T("Automatisch auf Version ", "Automatically to version ") + v); Update.Still();
    }
    public static bool Geklickt() { bool g = gemeldet; gemeldet = false; return g; }
    static void Erklaeren()
    {
        int w = Wann; if (w == 0) return; string a = w == 1 ? Sp.T("Neue Versionen werden jetzt gleich installiert, sobald sie da sind. Nur wenn ein Spiel, ein Timer oder ein Druck l\u00e4uft, wartet Langblick, bis das fertig ist.", "New versions are now installed as soon as they arrive. Langblick only waits while a game, a timer or a print is running.") : Sp.T("Neue Versionen werden jetzt installiert, wenn du f\u00fcnf Minuten nicht am PC bist und weder ein Spiel noch ein Timer noch ein Druck l\u00e4uft.", "New versions are now installed when you have been away from the PC for five minutes and no game, timer or print is running.");
        MessageBox.Show(a + "\r\n\r\n" + Sp.T("Die Displays sind dabei kurz dunkel. Gef\u00e4llt dir eine Version nicht, kommst du mit einem Klick zur vorigen zur\u00fcck.", "The displays go dark for a moment. If you don't like a version, one click takes you back to the previous one."), "Langblick", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

static class Neues
{
    static readonly bool Oeffentlich = true; public class Punkt { public string Ab, Titel, Text, Knopf; public Action Tun; }
    static Punkt P(string ab, string titel, string text, Action tun) { return new Punkt { Ab = Oeffentlich ? "1.1" : ab, Titel = titel, Text = text, Knopf = Sp.T("Zeig mir", "Show me"), Tun = tun }; }
    // Das Wichtigste zuerst
    public static List<Punkt> Alle()
    {
        return new List<Punkt> {
            P("3.40", Sp.T("Ein Zuhause f\u00fcr dein Haustier", "A home for your pet"), Sp.T("Streicheln und f\u00fcttern bringt Herzen. Damit holst du K\u00f6rbchen, Ball, Teich und mehr.", "Stroking and feeding earns hearts. Use them for a basket, a ball, a pond and more."), Program.Zuhause),
            P("3.40", Sp.T("Echte Sonne beim Wetter", "A real sun in the weather"), Sp.T("Sonne, Mond und Wolken sind neu gezeichnet und passen zur Uhrzeit.", "Sun, moon and clouds are redrawn and match the time of day."), delegate { Program.Choose(4); }),
            P("3.33", Sp.T("Aufger\u00e4umtes Fenster, hell oder dunkel", "Tidier window, light or dark"), Sp.T("Umschalten kannst du unter \u201eSystem\u201c, auch passend zu Windows.", "Switch it under \u201cSystem\u201d, or let it follow Windows."), delegate { Program.Seite(4, 0); }),
            P("3.30", Sp.T("Neun gro\u00dfe Uhren", "Nine big clocks"), Sp.T("Mit Zeigern oder digital, mit 12 oder 24 Stunden.", "Analogue or digital, 12 or 24 hours."), delegate { Program.Choose(1); Program.Seite(0, 1); }),
            P("3.35", Sp.T("Sonne und Mond", "Sun and moon"), Sp.T("Aufgang, Untergang, Mondphase und Sternschnuppen f\u00fcr deinen Ort.", "Sunrise, sunset, moon phase and shooting stars for your location."), delegate { Program.Choose(27); }),
            P("3.35", Sp.T("Dein Haustier wandert", "Your pet wanders"), Sp.T("Mit zwei Displays l\u00e4uft es von einem zum anderen.", "With two displays it walks from one to the other."), delegate { Program.Seite(1, 1); }),
            P("3.35", Sp.T("Dein Jahr in Zahlen", "Your year in numbers"), Sp.T("Was du am PC erlebt hast. Alles bleibt auf deinem PC.", "What you did on your PC. Everything stays on your PC."), delegate { Program.Choose(28); }),
            P("3.38", Sp.T("Lichtsignal f\u00fcr Schwerh\u00f6rige", "Light signal for the hard of hearing"), Sp.T("Das Display leuchtet langsam auf und ab, wenn etwas wichtig ist. Es ist am Anfang aus.", "The display slowly glows when something matters. It is off at first."), delegate { Program.Seite(4, 1); }),
            P("3.39", Sp.T("Regenwarnung nach deinem Geschmack", "Rain warnings your way"), Sp.T("Du bestimmst, ab wie viel Regen und wie lange vorher.", "You decide how much rain counts and how early to be warned."), delegate { Program.Seite(2, 0); }),
            P("3.41", Sp.T("Melodie beim Start", "Startup melody"), Sp.T("Laut, leise oder ganz aus, das bestimmst du unter \u201eSystem\u201c.", "Loud, quiet or off, you decide under \u201cSystem\u201d."), delegate { Program.Seite(4, 0); }),
            P("3.44", Sp.T("Farben f\u00fcr die gro\u00dfen Uhren", "Colours for the big clocks"), Sp.T("Jede Uhr merkt sich ihre eigene Farbe. Du findest sie unter \u201eAussehen\u201c.", "Each clock remembers its own colour. You find it under \u201cLook\u201d."), delegate { Program.Choose(1); Program.Seite(0, 1); }),
            P("3.42", Sp.T("Musik nur kurz zeigen", "Show music only briefly"), Sp.T("Jedes Lied erscheint kurz, dann kommt deine Ansicht zur\u00fcck. W\u00e4hl es bei \u201eWenn Musik l\u00e4uft\u201c.", "Each song appears briefly, then your view returns. Choose it under \u201cWhen music plays\u201d."), delegate { Program.Seite(1, 1); }),
            P("3.42", Sp.T("Updates von allein", "Automatic updates"), Sp.T("Neues installiert sich gleich oder wenn du weg bist, du entscheidest. Am Anfang ist es aus.", "New versions install right away or while you are away, you decide. It is off at first."), delegate { Program.Seite(4, 0); }),
            P("3.41", Sp.T("Zur\u00fcck zur vorigen Version", "Back to the previous version"), Sp.T("Gef\u00e4llt dir ein Update nicht, gehst du unter \u201eSystem\u201c mit einem Klick zur\u00fcck.", "If you don't like an update, go back with one click under \u201cSystem\u201d."), delegate { Program.Seite(4, 0); })
        };
    }
    public static List<Punkt> Seit(string alt) { return Alle().Where(delegate(Punkt p) { return alt == "" || Zurueck.Aelter(alt, p.Ab); }).ToList(); }
}

static partial class Program
{
    static Form neuFenster; public static bool EinstellungenOffen { get { return win != null; } } public static bool Offen { get { return guide != null || Application.OpenForms.Cast<Form>().Any(delegate(Form q) { return q.Visible && q != win && q != neuFenster && q.FormBorderStyle != FormBorderStyle.None; }); } }
    // Oeffnet die Einstellungen gleich auf der passenden Seite
    public static void Seite(int a, int t) { lastArea = a; lastTab[a] = t; OpenSettings(); if (goTo != null) goTo(a, t); }
    static Form BuildNeues(string alt)
    {
        var l = Neues.Seit(alt); if (l.Count == 0) l = Neues.Alle(); int weg = (5 - Math.Min(5, l.Count)) * 92; var f = Dark(Sp.T("Was ist neu?", "What's new?"), 760, 612 - weg); Lab(f, Sp.T("Was ist neu?", "What's new?"), 28, 20, 500, 42, 30, true, CWhite); Lab(f, "Version " + Setup.Version, 540, 30, 192, 28, 18, false, CDim).TextAlign = ContentAlignment.MiddleRight;
        int seite = 0, je = 5, viele = (l.Count + je - 1) / je; var kasten = new Panel(); kasten.SetBounds(28, 76, 704, 456 - weg); kasten.BackColor = Color.Transparent; f.Controls.Add(kasten); var fuss = Lab(f, "", 30, 560 - weg, 200, 28, 16, false, CDim); Button vor = null, zur = null; Action malen = null;
        malen = delegate
        {
            foreach (var c in kasten.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
            foreach (var p in l.Skip(seite * je).Take(je)) { var q = p; var c = new Panel(); c.SetBounds(0, y, 704, 82); c.BackColor = Stil.Karte; using (var rp = Stil.Rund(new RectangleF(0, 0, 704, 82), 20)) c.Region = new Region(rp); Lab(c, p.Titel, 18, 10, 530, 26, 18, true, CWhite); Lab(c, p.Text, 18, 36, 530, 42, 15, false, CDim); Big(c, p.Knopf, 566, 22, 120, 38, 16, delegate { q.Tun(); }).AccessibleName = p.Knopf + ": " + p.Titel; kasten.Controls.Add(c); y += 92; }
            fuss.Text = viele > 1 ? Sp.T("Seite ", "Page ") + (seite + 1) + Sp.T(" von ", " of ") + viele : ""; zur.Visible = seite > 0; vor.Text = seite < viele - 1 ? Sp.T("Weiter", "Next") : Sp.T("Alles klar", "Got it");
        };
        zur = Big(f, Sp.T("Zur\u00fcck", "Back"), 400, 550 - weg, 150, 44, 17, delegate { seite--; malen(); }); vor = Big(f, "", 566, 550 - weg, 166, 44, 17, delegate { if (seite < viele - 1) { seite++; malen(); } else f.Close(); }); vor.BackColor = CAcc; malen(); return f;
    }
    public static void ZeigNeues(string alt) { if (neuFenster != null) { neuFenster.Activate(); return; } neuFenster = BuildNeues(alt); neuFenster.FormClosed += delegate { neuFenster.Dispose(); neuFenster = null; }; neuFenster.Show(); neuFenster.Activate(); }
}
