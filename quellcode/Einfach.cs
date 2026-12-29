// Einfacher Modus mit grosser Schrift, fertige Pakete, Einrichtungshilfe und die Seite fuer das Haustier.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

static partial class Look
{
    static readonly Color Gelb = Color.FromArgb(255, 214, 60);
    public static bool Simple { get { return Store.B("Einfach", false); } }
    public static string Part(DateTime n) { int h = n.Hour; return h < 5 ? Sp.T("nacht", "night") : h < 9 ? Sp.T("morgen", "morning") : h < 11 ? Sp.T("vormittag", "morning") : h < 14 ? Sp.T("mittag", "noon") : h < 18 ? Sp.T("nachmittag", "afternoon") : h < 22 ? Sp.T("abend", "evening") : Sp.T("nacht", "night"); }
    public static string Nass(Weather.Day d, bool today) { return Tier.Snow(d.Code) && d.Rain >= 30 ? Sp.T("Schnee", "Snow") : d.Rain < 30 ? (today ? Sp.T("bleibt trocken", "stays dry") : Sp.T("trocken", "dry")) : d.Rain < 60 ? Sp.T("vielleicht Regen", "maybe rain") : today ? Sp.T("Schirm mitnehmen", "take an umbrella") : Sp.T("Regen", "Rain"); }
    static string Deg(double t) { return Math.Round(t).ToString("0").Replace("-0", "0") + "\u00b0"; }
    public static Bitmap Einfach(DateTime n)
    {
        Graphics g; string z = n.ToString("HH:mm"), d = n.ToString("dddd", De) + (Sp.En ? " " : "") + Part(n), m = n.ToString(Sp.T("d. MMMM", "d MMMM"), De); var w = Weather.Now; string r = w != null && w.Days.Count > 0 ? Nass(w.Days[0], true) : ""; if (Lage.Hoch)
        {
            var b = Blank(out g); using (g) { C(g, n.ToString("HH"), Fit(g, "00", 380, true, 440), White, 231, 60); C(g, n.ToString("mm"), Fit(g, "00", 380, true, 440), White, 231, 430); C(g, n.ToString("dddd", De), Fit(g, n.ToString("dddd", De), 96, true, 436), Gelb, 231, 850); C(g, Part(n), Fit(g, Part(n), 88, true, 436), Gelb, 231, 960); C(g, m, Fit(g, m, 84, true, 436), White, 231, 1090); if (w != null) { Pages.Sign(g, w.Code, 111, 1240, 240); C(g, Deg(w.Temp), F(170, true), White, 240, 1480); C(g, r, Fit(g, r, 62, true, 436), Gelb, 231, 1690); } Under(g); } return b;
        }
        var q = New(out g); using (g) { var f = Fit(g, "00:00", 390, true, 960); T(g, z, f, White, 30, (H - f.GetHeight(g)) / 2); float x = 1050, c = 1890 - x; T(g, d, Fit(g, d, 128, true, c), Gelb, x, 22); T(g, m, Fit(g, m, 116, true, c), White, x, 162); if (w != null) { Pages.Sign(g, w.Code, x - 6, 300, 130); string t = Deg(w.Temp); T(g, t, F(116, true), White, x + 146, 296); float o = x + 176 + W(g, t, F(116, true)); T(g, r, Fit(g, r, 80, true, 1890 - o), Gelb, o, 322); } Foot(g); } return q;
    }
    public static Bitmap WetterEinfach(DateTime n)
    {
        var w = Weather.Now; Graphics g; bool up = Lage.Hoch; var b = up ? Blank(out g) : New(out g); using (g) for (int i = 0; i < 2 && i < w.Days.Count; i++)
        {
            var d = w.Days[i]; string a = i == 0 ? Sp.T("Heute", "Today") : Sp.T("Morgen", "Tomorrow"), hi = Deg(d.Max), lo = Sp.T("nachts ", "at night ") + Deg(d.Min), r = Nass(d, i == 0);
            if (up) { float y = i * 920; C(g, a, F(104, true), Gelb, 231, y + 30); Pages.Sign(g, d.Code, 101, y + 170, 260); C(g, hi, F(210, true), White, 246, y + 440); C(g, r, Fit(g, r, 64, true, 436), White, 231, y + 690); C(g, lo, F(54, false), Dim, 231, y + 780); if (i == 1) Under(g); }
            else { float x = 40 + i * 960; T(g, a, F(96, true), Gelb, x, 16); Pages.Sign(g, d.Code, x - 6, 136, 210); T(g, hi, F(220, true), White, x + 236, 108); T(g, lo, F(50, false), Dim, x + 250 + W(g, hi, F(220, true)), 268); T(g, r, Fit(g, r, 78, true, 880), White, x, 352); if (i == 1) { using (var p = new Pen(Color.FromArgb(70, 74, 86), 4)) g.DrawLine(p, 960, 30, 960, 432); Foot(g); } }
        }
        return b;
    }
    public static Bitmap KalenderEinfach(DateTime n)
    {
        var l = Calendar2.Upcoming(up2 ? 4 : 2); Graphics g; bool up = up2; var b = up ? Blank(out g) : New(out g); using (g)
        {
            if (l.Count == 0) { if (up) Center(g, Lines(g, Sp.T("Keine Termine", "No events"), F(90, true), 430, 4), F(90, true), White, 800, 110); else T(g, Sp.T("Keine Termine", "No events"), F(170, true), White, 40, 120); }
            for (int i = 0; i < l.Count; i++) { string a = When(l[i], n); if (up) { float y = 40 + i * 460; T(g, a, Fit(g, a, 58, true, 420), Gelb, 22, y); var z = Lines(g, l[i].Title, F(70, true), 420, 4); for (int k = 0; k < z.Count; k++) T(g, z[k], F(70, true), White, 22, y + 80 + k * 80); } else { float y = 20 + i * 222; T(g, a, F(62, true), Gelb, 40, y); T(g, Cut(g, l[i].Title, F(108, true), 1840), F(108, true), White, 36, y + 68); } } if (up) Under(g); else Foot(g);
        }
        return b;
    }
    static bool up2 { get { return Lage.Hoch; } }
}

static partial class Program
{
    class Paket { public string Name, Text; public int View, Theme, Cycle; public int[] Set, Slots; public bool Simple, Game; }
    static readonly Paket[] Pakete =
    {
        new Paket { Name = Sp.T("Einfach", "Simple"), Text = Sp.T("Uhrzeit, Tag und Wetter in riesiger Schrift. Wenige, gro\u00dfe Kn\u00f6pfe.", "Time, day and weather in huge letters. A few large buttons."), View = 24, Theme = 0, Simple = true },
        new Paket { Name = Sp.T("Schule", "School"), Text = Sp.T("Uhr, n\u00e4chster Termin, Wetter und Musik. Dazwischen schaut dein Haustier vorbei.", "Clock, next event, weather and music. Your pet drops by in between."), View = 9, Theme = 8, Cycle = 120, Set = new[] { 9, 23 }, Slots = new[] { 1, 13, 6, 12, 2 } },
        new Paket { Name = "Gaming", Text = Sp.T("PC-Werte im kantigen Neon-Design. Startet ein Spiel, kommen FPS und Temperaturen.", "PC values in an angular neon design. When a game starts, FPS and temperatures appear."), View = 6, Theme = 10, Game = true },
        new Paket { Name = Sp.T("B\u00fcro", "Office"), Text = Sp.T("Uhr, Termine, Wetter und Mikro auf einen Blick, dazu die Nachrichten.", "Clock, events, weather and mic at a glance, plus the news."), View = 9, Theme = 1, Cycle = 180, Set = new[] { 9, 14 }, Slots = new[] { 1, 13, 6, 21, 12 } }
    };
    static void Use(Paket p, bool pet)
    {
        Store.SetB("Einfach", p.Simple); Tech.Theme = p.Theme; Set("Farbe", p.Theme); gameAuto = p.Game; Store.SetB("SpieleAutomatisch", p.Game); if (p.Slots != null) for (int i = 0; i < 5; i++) Store.SetI("Feld" + i, p.Slots[i]);
        var l = new List<int>(p.Set ?? new[] { p.View }); if (pet && !l.Contains(23)) l.Add(23); if (!pet) l.Remove(23); int bits = 0; foreach (int v in l) bits |= 1 << v; cycle = l.Count > 1 ? Math.Max(120, p.Cycle) : 0; if (l.Count > 1) { cycleSet = bits; Set("AutoAnsichten", bits); } Set("AutoWechsel", cycle); mode = p.View; Set("Ansicht", p.View); doneUntil = DateTime.MinValue; Marks.Kick = true; rev++;
    }
    static bool Fresh { get { if (Store.B("Eingerichtet", false)) return false; bool used = Store.I("Ansicht", -1) >= 0 || Store.S("Ort", "") != ""; if (used) Store.SetB("Eingerichtet", true); return !used; } }

    static readonly Color CBg = Color.FromArgb(30, 31, 36), CCard = Color.FromArgb(48, 50, 58), CAcc = Color.FromArgb(72, 84, 210), CWhite = Color.FromArgb(240, 240, 244), CDim = Color.FromArgb(178, 182, 196), CGold = Color.FromArgb(255, 176, 0);
    static Button Big(Control p, string t, int x, int y, int w, int h, int px, Action a) { var b = new Button(); b.Text = t; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(90, 93, 105); b.BackColor = CCard; b.ForeColor = CWhite; b.Font = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); b.SetBounds(x, y, w, h); if (a != null) b.Click += delegate { a(); }; p.Controls.Add(b); return b; }
    static Label Lab(Control p, string t, int x, int y, int w, int h, int px, bool bold, Color c) { var l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); l.ForeColor = c; l.BackColor = Color.Transparent; l.Font = new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); p.Controls.Add(l); return l; }
    static Form Dark(string t, int w, int h) { var f = new Form(); f.Text = t; f.FormBorderStyle = FormBorderStyle.FixedSingle; f.MaximizeBox = false; f.StartPosition = FormStartPosition.CenterScreen; f.AutoScaleMode = AutoScaleMode.None; f.ClientSize = new Size(w, h); f.BackColor = CBg; f.ForeColor = CWhite; f.Font = new Font("Segoe UI", 16, GraphicsUnit.Pixel); try { f.Icon = Symbol.Get(); } catch { } return f; }

    static Form guide;
    static void Guide() { if (guide != null) { guide.Activate(); return; } guide = BuildGuide(); guide.FormClosed += delegate { guide.Dispose(); guide = null; }; guide.Show(); guide.Activate(); }
    static int guideStep; static Action guideShow;
    static Form BuildGuide()
    {
        var f = Dark(Sp.T("Langblick einrichten", "Set up Langblick"), 780, 560); int pick = Look.Simple ? 0 : -1; bool pet = true, done = false, oh = Lage.Wunsch, of = flip; int ok0 = Tier.Kind; string on0 = Tier.Name; guideStep = 0; var st = new Panel[4]; for (int i = 0; i < 4; i++) { st[i] = new Panel(); st[i].SetBounds(0, 0, 780, 480); f.Controls.Add(st[i]); }
        string[] heads = { Sp.T("Wof\u00fcr nutzt du das Display?", "What do you use the display for?"), Sp.T("Welches Wetter soll es zeigen?", "Which weather should it show?"), Sp.T("Wie steht das Display?", "How is the display placed?"), Sp.T("Such dir ein Haustier aus", "Choose a pet") }, subs = { Sp.T("Du kannst sp\u00e4ter alles \u00e4ndern. Deine Bilder und Verbindungen bleiben erhalten.", "You can change everything later. Your pictures and connections are kept."), Sp.T("Ort oder Postleitzahl reicht, nur f\u00fcrs Wetter. Gespeichert wird der Ort auf deinem PC, gefragt werden nur Ortssuche und Wetterdienst. Wir bekommen ihn nicht.", "Town or postcode is enough, only for the weather. The location is stored on your PC, only the place search and the weather service are asked. We don't receive it."), Sp.T("Schau aufs Display und dreh das Bild, bis es richtig herum steht.", "Look at the display and rotate the picture until it is the right way up."), Sp.T("Es wohnt im Display, schl\u00e4ft nachts und tanzt zur Musik.", "It lives in the display, sleeps at night and dances to music.") }; for (int i = 0; i < 4; i++) { Lab(st[i], heads[i], 36, 28, 710, 46, 32, true, CGold); Lab(st[i], subs[i], 38, 76, 710, 46, 16, false, CDim); }
        var foot = Lab(f, "", 38, 508, 200, 28, 16, false, CDim); Button back = null, next = null; Action show = null;
        // 1. Paket
        var cards = new List<Button>(); for (int i = 0; i < Pakete.Length; i++) { int k = i; var c = Big(st[0], Pakete[i].Name + "\r\n", 38 + i % 2 * 358, 126 + i / 2 * 172, 344, 158, 16, null); c.TextAlign = ContentAlignment.TopLeft; c.Padding = new Padding(14, 10, 10, 8); c.Text = ""; c.AccessibleName = Pakete[i].Name + ". " + Pakete[i].Text; c.Paint += delegate(object o, PaintEventArgs e) { using (var a = new Font("Segoe UI", 28, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new Font("Segoe UI", 17, GraphicsUnit.Pixel)) using (var w = new SolidBrush(CWhite)) { e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit; e.Graphics.DrawString(Pakete[k].Name, a, w, 16, 14); e.Graphics.DrawString(Pakete[k].Text, b, w, new RectangleF(18, 60, 308, 92)); } }; cards.Add(c); c.Click += delegate { pick = k; if (Pakete[k].Simple) pet = false; else pet = true; show(); }; }
        // 2. Ort
        var ort = Lab(st[1], "", 38, 150, 700, 50, 30, true, CWhite); Big(st[1], Sp.T("Ort suchen \u2026", "Search location \u2026"), 38, 216, 260, 58, 20, delegate { PickCity(); show(); }); Lab(st[1], Sp.T("Ohne Ort l\u00e4uft alles andere trotzdem, nur das Wetter fehlt dann.", "Everything else works without a location, only the weather is missing."), 38, 292, 700, 30, 16, false, CDim);
        // 3. Lage
        var lage = Lab(st[2], "", 38, 150, 400, 50, 30, true, CWhite); Big(st[2], Sp.T("Weiterdrehen", "Rotate again"), 38, 216, 260, 58, 20, delegate { Turn(); show(); }); var pic = new PictureBox(); pic.SetBounds(470, 130, 250, 250); st[2].Controls.Add(pic); pic.Paint += delegate(object o, PaintEventArgs e) { var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; bool up = Lage.Wunsch; var r = up ? new RectangleF(98, 8, 56, 232) : new RectangleF(8, 92, 234, 56); Painter.Round(g, Color.Black, r, 14); using (var p = new Pen(CDim, 3)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); using (var a = new Font("Segoe UI", 30, FontStyle.Bold, GraphicsUnit.Pixel)) using (var w = new SolidBrush(CGold)) { if (up) { g.DrawString("12", a, w, 104, 74); g.DrawString("45", a, w, 104, 112); } else g.DrawString("12:45", a, w, 82, 100); } };
        // 4. Tier
        var pets = new List<Button>(); for (int i = 0; i <= Tier.Kinds.Length; i++) { int k = i; var b = Big(st[3], k < Tier.Kinds.Length ? Tier.Kinds[k] : Sp.T("Lieber keins", "No pet"), 38 + i * 119, 126, 109, 178, 15, delegate { pet = k < Tier.Kinds.Length; if (pet) Tier.Kind = k; Marks.Kick = true; show(); }); b.TextAlign = ContentAlignment.BottomCenter; b.ImageAlign = ContentAlignment.TopCenter; if (k < Tier.Kinds.Length) b.Image = Tier.Portrait(k, 100); pets.Add(b); }
        Lab(st[3], Sp.T("Wie soll es hei\u00dfen? (kann leer bleiben)", "What should it be called? (can be left empty)"), 38, 330, 400, 28, 17, false, CWhite); var nm = new TextBox(); nm.MaxLength = 14; nm.Text = Tier.Name; nm.Font = new Font("Segoe UI", 20, GraphicsUnit.Pixel); nm.SetBounds(38, 362, 300, 36); nm.BackColor = CCard; nm.ForeColor = CWhite; nm.BorderStyle = BorderStyle.FixedSingle; st[3].Controls.Add(nm);
        back = Big(f, Sp.T("Zur\u00fcck", "Back"), 380, 496, 160, 48, 18, delegate { guideStep--; show(); }); next = Big(f, Sp.T("Weiter", "Next"), 556, 496, 188, 48, 18, delegate { if (guideStep < 3) { guideStep++; show(); return; } Tier.Name = nm.Text.Trim(); Use(Pakete[Math.Max(0, pick)], pet); Store.SetB("Eingerichtet", true); done = true; f.Close(); MessageBox.Show(Sp.T("Fertig! Klick auf das Auge neben der Uhr, wenn du etwas \u00e4ndern m\u00f6chtest. Dort findest du auch die Anleitung.", "Done! Click the eye next to the clock if you want to change something. You can find the guide there too."), "Langblick"); }); next.BackColor = CAcc; var lang = Big(f, Sp.En ? "Deutsch" : "English", 380, 496, 160, 48, 18, delegate { done = true; Store.SetB("HilfeOffen", true); SetLanguage(!Sp.En); });
        show = delegate { for (int i = 0; i < 4; i++) st[i].Visible = i == guideStep; foot.Text = Sp.T("Schritt ", "Step ") + (guideStep + 1) + Sp.T(" von 4", " of 4"); back.Visible = guideStep > 0; lang.Visible = guideStep == 0; next.Text = guideStep == 3 ? Sp.T("Fertig", "Done") : guideStep == 1 && Weather.Lat == "" ? Sp.T("\u00dcberspringen", "Skip") : Sp.T("Weiter", "Next"); next.Enabled = pick >= 0; for (int i = 0; i < cards.Count; i++) cards[i].BackColor = i == pick ? CAcc : CCard; ort.Text = Weather.Lat == "" ? Sp.T("Noch kein Ort eingestellt", "No location set yet") : Weather.City; lage.Text = Lage.Wunsch ? Sp.T("Hochkant", "Upright") : Sp.T("Quer", "Landscape"); pic.Invalidate(); for (int i = 0; i < pets.Count; i++) pets[i].BackColor = (i < Tier.Kinds.Length ? pet && Tier.Kind == i : !pet) ? CAcc : CCard; }; guideShow = show; show();
        f.FormClosing += delegate { if (done) return; if (Lage.Wunsch != oh || flip != of) { Lage.Wunsch = oh; flip = of; Set("Hochkant", oh ? 1 : 0); Set("Gedreht", of ? 1 : 0); rev++; } if (Tier.Kind != ok0) Tier.Kind = ok0; Store.SetB("Eingerichtet", true); }; return f;
    }

    // Das grosse, einfache Fenster
    static Form BuildSimple()
    {
        var f = Dark("Langblick", 760, 620); Lab(f, Sp.T("Was soll das Display zeigen?", "What should the display show?"), 30, 22, 700, 44, 30, true, CGold); int[] v = { 24, 4, 2, 23, 14, 12 }; string[] t = { Sp.T("Uhr und Tag", "Clock and day"), Sp.T("Wetter", "Weather"), Sp.T("Eigene Bilder", "Own pictures"), Sp.T("Haustier", "Pet"), Sp.T("Nachrichten", "News"), Sp.T("Termine", "Events") }; var l = new List<Button>(); Action show = null; for (int i = 0; i < 6; i++) { int k = i; l.Add(Big(f, t[i], 30 + i % 3 * 236, 80 + i / 3 * 106, 224, 94, 24, delegate { cycle = 0; Set("AutoWechsel", 0); Choose(v[k]); show(); })); }
        Lab(f, Sp.T("Helligkeit", "Brightness"), 30, 312, 300, 40, 26, true, CGold); var hl = Lab(f, "", 270, 364, 220, 60, 34, true, CWhite); hl.TextAlign = ContentAlignment.MiddleCenter; Action<int> lum = delegate(int d) { bright = Math.Max(10, Math.Min(100, (bright + d) / 10 * 10)); Set("Helligkeit", bright); show(); }; Big(f, Sp.T("Dunkler", "Darker"), 30, 360, 224, 70, 24, delegate { lum(-10); }); Big(f, Sp.T("Heller", "Brighter"), 502, 360, 224, 70, 24, delegate { lum(10); });
        Big(f, Sp.T("Ort \u00e4ndern", "Change location"), 30, 462, 224, 60, 20, delegate { PickCity(); }); Big(f, Sp.T("Bild drehen", "Rotate picture"), 266, 462, 224, 60, 20, delegate { Turn(); }); Big(f, Sp.T("Hilfe beim Einrichten", "Help with setup"), 502, 462, 224, 60, 18, delegate { f.Close(); Guide(); });
        var all = Big(f, Sp.T("Alle Einstellungen zeigen", "Show all settings"), 30, 548, 260, 48, 18, delegate { f.Close(); ShowAll(); }); all.BackColor = CBg; Big(f, Sp.T("Anleitung", "Guide"), 302, 548, 188, 48, 18, delegate { Anleitung.Open(); }).BackColor = CBg; var vl = Lab(f, "Version " + Setup.Version, 560, 560, 166, 28, 15, false, CDim); vl.TextAlign = ContentAlignment.MiddleRight; var ub = Big(f, Sp.T("Update installieren", "Install update"), 502, 548, 224, 48, 18, delegate { Update.Go(); }); ub.BackColor = CGold; ub.ForeColor = Color.Black; ub.Visible = false; var ut = new System.Windows.Forms.Timer(); ut.Interval = 1000; ut.Tick += delegate { ub.Visible = Update.Ready != ""; vl.Visible = !ub.Visible; }; ut.Start(); f.Disposed += delegate { ut.Dispose(); };
        show = delegate { for (int i = 0; i < 6; i++) l[i].BackColor = mode == v[i] ? CAcc : CCard; hl.Text = bright + " %"; }; show(); return f;
    }
    static void ShowAll() { fullOnce = true; OpenSettings(); }
    static bool fullOnce;

    static void PageTier(Ui u, Panel p)
    {
        u.Title(Sp.T("Dein Haustier", "Your pet"), 0); var l = new List<Button>(); Action paint = delegate { for (int i = 0; i < l.Count; i++) l[i].BackColor = Tier.Kind == i ? CAcc : CCard; };
        for (int i = 0; i < Tier.Kinds.Length; i++) { int k = i; var b = Big(p, Tier.Kinds[i], i * 126, 40, 118, 150, 15, delegate { Tier.Kind = k; paint(); if (mode != 23) Choose(23); }); b.TextAlign = ContentAlignment.BottomCenter; b.ImageAlign = ContentAlignment.TopCenter; b.Image = Tier.Portrait(i, 100); l.Add(b); } paint();
        u.Text("Name:", 0, 212, 60, 24, false); var t = u.Box(64, 208, 200, Tier.Name, delegate(string s) { Tier.Name = s; return s; }); t.MaxLength = 14; u.Btn(Sp.T("Streicheln", "Stroke"), 290, 205, 160, delegate { if (mode != 23) Choose(23); Tier.Pet(); }); u.Btn(Sp.T("Leckerli geben", "Give a treat"), 464, 205, 160, delegate { if (mode != 23) Choose(23); Tier.Feed(); });
        u.Text(Sp.T("Es schl\u00e4ft von 22 bis 7 Uhr, tanzt zur Musik, schwitzt, wenn der PC hei\u00df wird, und nimmt bei Regen den Schirm. Streicheln und f\u00fcttern geht auch \u00fcber die Handyseite.", "It sleeps from 10 pm to 7 am, dances to music, sweats when the PC gets hot and takes an umbrella when it rains. You can also stroke and feed it from the phone page."), 0, 254, 630, 48, true);
        u.Title(Sp.T("Einfacher Modus", "Simple mode"), 318); u.Chk(Sp.T("Gro\u00dfe Schrift und ein einfaches Fenster mit wenigen Kn\u00f6pfen", "Large letters and a simple window with few buttons"), 0, 354, 560, "Einfach", false, delegate { rev++; }); u.Text(Sp.T("Gilt f\u00fcr Uhr, Wetter und Termine. Das einfache Fenster kommt beim n\u00e4chsten \u00d6ffnen.", "For clock, weather and events. The simple window appears next time."), 0, 386, 630, 24, true);
    }
}
