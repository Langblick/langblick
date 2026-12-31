// Guten-Morgen-Runde: beim ersten Benutzen am Tag kurz das Wichtigste zeigen. Dazu das Fenster "Fehler melden".
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static partial class Program
{
    static volatile int runde = -1; static int rundeAn;
    [StructLayout(LayoutKind.Sequential)] struct Eingabe { public int Size; public uint Zeit; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Eingabe e);
    // Sitzt gerade jemand am PC? Sonst liefe die Runde ungesehen durch, wenn der PC nachts anbleibt
    static bool Wach() { var e = new Eingabe { Size = 8 }; return GetLastInputInfo(ref e) && unchecked((uint)Environment.TickCount - e.Zeit) < 60000; }
    static void MorgenLoop()
    {
        Thread.Sleep(30000); while (true)
        {
            try { var n = DateTime.Now; int d = Muell.Num(n); if (n.Hour >= 4 && n.Hour < 12 && Store.B("MorgenRunde", true) && Store.I("MorgenTag", 0) != d && !Game.Running && !Party.Full && !Alert.On && Wach()) { Store.SetI("MorgenTag", d); Runde(); } } catch (Exception e) { runde = -1; Log.Add("Guten Morgen", e); } Thread.Sleep(5000);
        }
    }
    // Welche Ansichten lohnen sich heute? Leere werden ausgelassen
    public static List<int> RundeListe(DateTime n) { var l = new List<int>(); if (Weather.Now != null) l.Add(4); if (Calendar2.Upcoming(1).Any(delegate(Event q) { return q.Start.Date <= n.Date; })) l.Add(12); if (Post.An && Post.Geladen && Post.Zahl > 0) l.Add(25); return l; }
    static string RundeText(DateTime n)
    {
        string m = Muell.Due(n); int i = m.IndexOf(": "); if (i > 0) return m.Substring(i + 2) + (m.StartsWith(Sp.T("HEUTE", "TODAY")) ? Sp.T(" wird heute abgeholt.", " is collected today.") : Sp.T(" wird morgen abgeholt.", " is collected tomorrow.")); return Sp.T("Heute ist ", "Today is ") + n.ToString(Sp.T("dddd, 'der' d. MMMM.", "dddd, d MMMM."), Sp.Kultur);
    }
    public static void Runde()
    {
        if (Interlocked.Exchange(ref rundeAn, 1) == 1) return; int wahl = mode;
        try { var n = DateTime.Now; Tier.Melden(2, n.Hour < 11 ? Sp.T("Guten Morgen!", "Good morning!") : Sp.T("Hallo!", "Hello!"), RundeText(n), Color.FromArgb(255, 200, 70), 8); for (int k = 0; k < 16 && mode == wahl; k++) Thread.Sleep(500); foreach (int v in RundeListe(n)) { if (mode != wahl || Game.Running) break; runde = v; for (int k = 0; k < 14 && mode == wahl; k++) Thread.Sleep(500); } }
        finally { runde = -1; rundeAn = 0; }
    }
    static void PageRunde(Ui u, Ui s)
    {
        u.Title(Sp.T("Guten-Morgen-Runde", "Good morning round"), 122); u.Chk(Sp.T("Morgens kurz Wetter, Termine und E-Mails zeigen", "Briefly show weather, events and emails in the morning"), 0, 158, 480, "MorgenRunde", true, null); u.Btn(Sp.T("Ausprobieren", "Try it out"), 490, 154, 140, delegate { var t = new Thread(Runde); t.IsBackground = true; t.Start(); });
        s.Chk(Sp.T("Nach dem Spielen kurz zeigen, wie lange und wie fl\u00fcssig es lief", "After playing, briefly show how long and how smoothly it ran"), 0, 410, 620, "Rueckblick", true, null);
    }

    // ---- Passwortfelder: Auge zum Anschauen und Warnung bei Feststelltaste
    // Windows zeigt sonst zusaetzlich eine eigene Sprechblase, die unsere Warnung verdeckt
    class OhneBlase : NativeWindow { protected override void WndProc(ref Message m) { if (m.Msg == 0x1503) { m.Result = IntPtr.Zero; return; } base.WndProc(ref m); } }
    static Func<bool> Feststell = delegate { return Control.IsKeyLocked(Keys.CapsLock); };
    static void Auge(TextBox t)
    {
        t.UseSystemPasswordChar = true; t.Width -= 46; var blase = new OhneBlase(); Action fassen = delegate { blase.ReleaseHandle(); blase.AssignHandle(t.Handle); }; if (t.IsHandleCreated) fassen(); t.HandleCreated += delegate { fassen(); }; t.HandleDestroyed += delegate { blase.ReleaseHandle(); };
        var b = new Button(); b.SetBounds(t.Right + 6, t.Top, 40, t.Height); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Stil.Rand; b.BackColor = CCard; b.TabStop = false; b.AccessibleName = Sp.T("Passwort anzeigen", "Show password"); var tip = new ToolTip(); tip.SetToolTip(b, b.AccessibleName);
        b.Paint += delegate(object o, PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; float x = b.Width / 2f, y = b.Height / 2f; bool zu = t.UseSystemPasswordChar; using (var p = new Pen(zu ? Stil.Leise : CGold, 2)) using (var f = new SolidBrush(p.Color)) { g.DrawBezier(p, x - 12, y, x - 5, y - 10, x + 5, y - 10, x + 12, y); g.DrawBezier(p, x - 12, y, x - 5, y + 10, x + 5, y + 10, x + 12, y); g.FillEllipse(f, x - 3.5f, y - 3.5f, 7, 7); if (zu) g.DrawLine(p, x - 10, y + 9, x + 10, y - 9); }
        };
        b.Click += delegate { int s = t.SelectionStart; t.UseSystemPasswordChar = !t.UseSystemPasswordChar; b.AccessibleName = t.UseSystemPasswordChar ? Sp.T("Passwort anzeigen", "Show password") : Sp.T("Passwort verbergen", "Hide password"); tip.SetToolTip(b, b.AccessibleName); t.Focus(); t.SelectionStart = s; t.SelectionLength = 0; b.Invalidate(); };
        var w = new Label(); w.Text = Sp.T("Achtung, Gro\u00dfschreibung ist an!", "Careful, Caps Lock is on!"); w.TextAlign = ContentAlignment.MiddleCenter; w.Font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel); w.BackColor = Color.FromArgb(255, 159, 10); w.ForeColor = Color.Black; w.SetBounds(t.Left, t.Bottom + 1, 254, 22); w.Visible = false;
        t.VisibleChanged += delegate { b.Visible = t.Visible; }; t.LocationChanged += delegate { b.Location = new Point(t.Right + 6, t.Top); w.Location = new Point(t.Left, t.Bottom + 1); }; var c = t.Parent; c.Controls.Add(b); c.Controls.Add(w); var tm = new System.Windows.Forms.Timer(); tm.Interval = 150; tm.Tick += delegate { bool an = t.Focused && Feststell(); if (w.Visible != an) { w.Visible = an; if (an) w.BringToFront(); } }; tm.Start(); t.Disposed += delegate { tm.Dispose(); tip.Dispose(); };
    }

    // ---- Fehler melden
    const string Meldeseite = "https://github.com/Langblick/langblick/issues/new";
    // Nimmt alles heraus, was auf die Person zeigen koennte: Namen, Ordner, Ort, Adressen, Geraetenummern und lange Schluessel
    public static string Sauber(string t, string nutzer, string pc, params string[] weg)
    {
        t = Regex.Replace(t, @"[A-Za-z]:\\Users\\([^\\""\r\n]+(?=\\)|[^\\\s""]+)", @"C:\Users\***", RegexOptions.IgnoreCase); t = Regex.Replace(t, @"[\w.+-]+@[\w-]+(\.[\w-]+)+", "***@***"); t = Regex.Replace(t, @"(\w+://)[^\s,;""]+", "$1***"); t = Regex.Replace(t, @"\b\d{1,3}(\.\d{1,3}){3}\b", "***"); t = Regex.Replace(t, @"(vid_[0-9a-f]{4}&pid_[0-9a-f]{4}[^#\s]*)#[^#\s]+#\S*", "$1", RegexOptions.IgnoreCase);
        foreach (string w in new[] { nutzer, pc }.Concat(weg)) if (w != null && w.Trim().Length > 2) t = Regex.Replace(t, @"(?<!\w)" + Regex.Escape(w.Trim()) + @"(?!\w)", "***", RegexOptions.IgnoreCase); return Regex.Replace(t, @"\b(?=[A-Za-z0-9_-]*\d)[A-Za-z0-9_-]{24,}\b", "***");
    }
    public static string Bericht() { return Sauber(Diagnose(), Environment.UserName, Environment.MachineName, Weather.City, Tier.Name); }
    static Form MeldeFenster()
    {
        var f = Dark(Sp.T("Fehler melden", "Report a problem"), 720, 560); Lab(f, Sp.T("Was ist passiert? Was hast du gerade gemacht?", "What happened? What were you doing?"), 24, 16, 670, 26, 17, true, CGold); Func<int, int, string, TextBox> feld = delegate(int y, int h, string s) { var t = new TextBox(); t.Multiline = true; t.AcceptsReturn = true; t.ScrollBars = ScrollBars.Vertical; t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = CCard; t.ForeColor = CWhite; t.SetBounds(24, y, 672, h); t.Text = s; f.Controls.Add(t); return t; };
        var was = feld(46, 90, ""); Lab(f, Sp.T("Das kommt dazu. Namen, Ort, E-Mail-Adressen und Schl\u00fcssel sind schon entfernt. Lies kurz dr\u00fcber, du kannst alles \u00e4ndern oder l\u00f6schen:", "This is added. Names, location, email addresses and keys are already removed. Have a quick look, you can change or delete anything:"), 24, 146, 672, 46, 15, false, Stil.Leise); var bericht = feld(194, 250, Bericht()); bericht.Font = new Font("Consolas", 13, GraphicsUnit.Pixel); var info = Lab(f, "", 24, 450, 672, 44, 15, true, CGold);
        Big(f, Sp.T("Text kopieren", "Copy text"), 24, 500, 190, 42, 16, delegate { try { Clipboard.SetText((was.Text.Trim() == "" ? "" : was.Text.Trim() + "\r\n\r\n") + "```\r\n" + bericht.Text + "\r\n```"); info.Text = Meldeseite == "" ? Sp.T("Kopiert. Jetzt mit Strg+V in den Chat einf\u00fcgen.", "Copied. Now paste it into the chat with Ctrl+V.") : Sp.T("Kopiert. \u00d6ffne jetzt die Projektseite und f\u00fcg den Text mit Strg+V ein. Dort ist alles \u00f6ffentlich.", "Copied. Now open the project page and paste the text with Ctrl+V. Everything there is public."); } catch (ExternalException) { info.Text = Sp.T("Die Zwischenablage ist gerade belegt. Versuch es noch einmal.", "The clipboard is busy. Please try again."); } });
        if (Meldeseite != "") Big(f, Sp.T("Projektseite \u00f6ffnen", "Open project page"), 228, 500, 230, 42, 16, delegate { try { Process.Start(Meldeseite); } catch (Exception e) { info.Text = e.Message; } }); Big(f, Sp.T("Schlie\u00dfen", "Close"), 556, 500, 140, 42, 16, delegate { f.Close(); }); return f;
    }
    static void Melden() { using (var f = MeldeFenster()) f.ShowDialog(); }
}
