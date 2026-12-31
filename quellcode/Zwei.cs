// Zwei Displays getrennt steuern: das zweite (AJAZZ) bekommt auf Wunsch eine eigene Ansicht, Drehung und Helligkeit.
// Gezeichnet wird im selben Thread wie das Hauptdisplay, damit sich die Ansichten nicht in die Quere kommen.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static partial class Program
{
    // Eigene Einstellungen des zweiten Displays
    static volatile bool zOn, zHoch, zFlip; static volatile int zMode, zBright = 80, zCycle, zSet = 1 << 6 | 1 << 4 | 1 << 0, zRev, ziel; static volatile string[] zFiles = new string[0];
    // Worauf sich das Einstellungsfenster gerade bezieht
    static bool Z { get { return zOn && ziel == 1; } }
    public static bool Zwei { get { return Akp.Both; } }
    static void LoadZ()
    {
        zOn = Get("AjazzEigen", 0) == 1; zHoch = Get("AjazzHochkant", 0) == 1; zFlip = Get("AjazzGedreht", 0) == 1; zMode = Get("AjazzAnsicht", 0); if (!Order2.Contains(zMode)) zMode = 0; zBright = Math.Max(5, Math.Min(100, Get("AjazzHelligkeit", 80))); zCycle = Math.Max(0, Get("AjazzWechsel", 0)); zSet = Get("AjazzAnsichten", zSet);
        try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var f = k == null ? null : k.GetValue("AjazzBilder") as string[]; if (f != null) zFiles = f; } } catch (Exception) { }
    }
    static void Split(bool on, int which) { if (on && !zOn && Get("AjazzHochkant", -1) < 0) { zHoch = Lage.Wunsch; zFlip = flip; zBright = bright; Set("AjazzHochkant", zHoch ? 1 : 0); Set("AjazzGedreht", zFlip ? 1 : 0); Set("AjazzHelligkeit", zBright); } ziel = which; zOn = on; Set("AjazzEigen", on ? 1 : 0); zRev++; Marks.Kick = true; }
    static void ChooseZ(int w)
    {
        if (w == 7) { MessageBox.Show(Sp.T("Der 4. Bildschirm geht nur auf dem ersten Display.", "The 4th screen only works on the first display."), "Langblick"); return; }
        if (!zOn) Split(true, ziel); zMode = w; Set("AjazzAnsicht", w); zRev++; if ((w == 2 || w == 3) && zFiles.Length == 0) PickFiles(true); if (w == 4 && Weather.Lat == "") PickCity(); if (w == 5 && Printer.Host == "" && CloudApi.Token == "") PickCloud();
    }
    static void TurnZ() { bool h2, k2; Lage.Next(zHoch, zFlip, out h2, out k2); zFlip = k2; zHoch = h2; Set("AjazzGedreht", k2 ? 1 : 0); Set("AjazzHochkant", h2 ? 1 : 0); zRev++; }
    public static bool ZOwn { get { return zOn; } }
    public static bool ZDraw { get { return zDraw; } }
    static bool WantedZ(int v) { return zOn && Akp.Both && (zMode == v || zCycle > 0 && (zSet & 1 << v) != 0); }

    // Zustand des Zeichners
    static volatile int zShown = -1; static volatile bool zAlone; [ThreadStatic] static bool zDraw;
    static int zCur, zSeen = -1, zLast = -1, zIdx, zFrame, zBad, zLoad; static long zNextView, zNextPic, zNextFrame; static Picture zPic; static Bitmap zBack; static Video zVid; static volatile Picture zNew; static volatile string zErr;
    static void ClearZ() { if (zVid != null) zVid.Stop(); zVid = null; if (zBack != null) zBack.Dispose(); zBack = null; if (zPic != null && zPic.Face != null) zPic.Face.Dispose(); zPic = null; zNew = null; zErr = null; zLoad++; zBad = 0; zNextPic = 0; }
    static double zMs; static void PutZ(Bitmap b, long q, bool f) { Marks.Draw(b, Alert.For(true)); Preview(b); Akp.Put(b, f, q); }
    // Jede Lage hat eigene Zwischenspeicher, sonst wuerden sie bei jedem Bild neu aufgebaut
    static void Tausch() { Rain.Tausch(); Tier.Tausch(); Himmel.Tausch(); Look.Tausch(); Pages.Tausch(); }
    static bool Live(int m) { return m == 26 || m == 29 || m == 27 || m == 1 && Look.UhrLebt || m == 18 || m == 19 || m == 21 || m == 23 || m == 11 && Film.On || m == 4 && Himmel.On && Weather.Now != null && !Look.Simple; }

    static void StepZ(Stats s, int first, int below, bool tick, bool night, long now)
    {
        bool on = zOn, mic = Marks.Ort != 0 && (Mic.Warn || Alert.Mikro); bool eh = on ? zHoch : Lage.Hoch, ef = on ? zFlip : flip; int key = on ? zRev * 2 : rev * 2 + 1;
        if (!Akp.Both || !on && (!mic || first == 7 || first == 8 || first == 21 || below == 8)) { if (zAlone || zSeen >= 0) { ClearZ(); zSeen = -1; zShown = -1; zAlone = false; } Akp.Follow(true, 0, false); return; }
        if (zSeen != key) { zSeen = key; zCur = zMode; zNextView = now + zCycle * 1000L; zLast = -1; tick = true; } else if (on && zCycle > 0 && now >= zNextView) { zCur = NextView(zCur, zSet, zFiles); zNextView = now + zCycle * 1000L; }
        int m = !on ? (Alert.For(true) ? 20 : first == 20 ? below : first) : Party.Full ? 21 : Licht.An ? 29 : Auftakt.An(1) ? 26 : Alert.For(true) ? 20 : Tier.Da ? 23 : runde >= 0 ? runde : Tier.Ansicht(1, zCycle > 0 ? zCur : zMode, true);
        bool files2 = m == 2 || m == 3 || m == 6; if (m != zLast) { zLast = m; ClearZ(); zIdx = zCycle > 0 ? zIdx + 1 : 0; zNextFrame = 0; tick = true; }
        zShown = m; int light = Licht.An ? 100 : night ? nightLight : zBright;
        if (on && (m == first && !(m == 23 && Tier.GangGeht) && !mic && !files2 && eh == Lage.Hoch && ef == flip)) { zAlone = false; Akp.Follow(true, light, true); return; }
        if (!zAlone) tick = true; zAlone = true; Akp.Follow(false, light, on); if (light == 0) return;
        bool swap = eh != Lage.Hoch; if (swap) Tausch(); Lage.Override(eh); zDraw = true; var sw = Stopwatch.StartNew();
        try
        {
            string[] fs = on ? zFiles : files; var t = DateTime.Now;
            if (files2 && fs.Length > 0 && zBad < fs.Length)
            {
                bool have = m == 2 ? zPic != null || zVid != null : zBack != null; if (zVid != null && zVid.Error != null) { zVid.Stop(); zVid = null; have = false; zBad++; zIdx++; }
                if (zErr != null) { zErr = null; zBad++; zIdx++; zNextPic = 0; } var np = zNew; if (np != null) { zNew = null; if (zVid != null) { zVid.Stop(); zVid = null; } if (zPic != null && zPic.Face != null) zPic.Face.Dispose(); zPic = np; zFrame = 0; zNextFrame = 0; zBad = 0; have = true; zNextPic = now + every * 1000L; }
                bool due = !have ? now >= zNextPic : fs.Length > 1 && (zVid != null ? zVid.Ended : now >= zNextPic);
                if (due && zBad < fs.Length)
                {
                    if (have) zIdx++; string file = fs[zIdx % fs.Length]; zNextPic = now + every * 1000L;
                    if (m != 2) try { var nb = m == 6 ? Picture.Still(file, whole, Tech.PicW, Tech.PicH) : Picture.Still(file, whole); if (zBack != null) zBack.Dispose(); zBack = nb; tick = true; zBad = 0; } catch (Exception) { zBad++; zIdx++; zNextPic = 0; }
                    else if (Video.Is(file)) { if (zVid != null) zVid.Stop(); if (zPic != null && zPic.Face != null) zPic.Face.Dispose(); zPic = null; zVid = new Video(file, whole, fs.Length == 1); }
                    else
                    {
                        // Lange GIFs werden nebenbei geladen, damit das erste Display weiterlaeuft
                        int id = ++zLoad; bool up = eh, kopf = ef, all = whole; var th = new Thread(delegate() { try { Lage.Override(up); var p = Picture.Load(file, all, kopf, null); if (id == zLoad) zNew = p; } catch (Exception) { if (id == zLoad) zErr = file; } }); th.IsBackground = true; th.Start();
                    }
                }
            }
            if (m == 2)
            {
                if (zVid != null)
                {
                    var px = zVid.Take(); if (px == null) return; zBad = 0; if (px.Length != 462 * 1920) return;
                    if (PrintInfo.On || Marks.Any) using (var vb = Painter.Plain(px, Lage.W, Lage.H)) px = Painter.Pixels(PrintInfo.Badge(vb)); if (tick && wantPreview) using (var vb = Painter.Plain(px, Lage.W, Lage.H)) Preview(vb);
                    using (var q = Painter.Rotate(px, Lage.W, Lage.H, ef)) Akp.Put(D92.Frame(Painter.Jpeg(q, 72)));
                }
                else if (zPic != null)
                {
                    if (zPic.Packets.Count == 1 && zPic.Face != null && zPic.Note != PrintInfo.Text + Marks.Key) { zPic.Note = PrintInfo.Text + Marks.Key; zNextFrame = 0; using (var c = PrintInfo.Badge(new Bitmap(zPic.Face))) using (var q = Painter.Rotate(c, ef)) zPic.Packets[0] = D92.Frame(Painter.Jpeg(q, 90)); }
                    if (tick && zPic.Face != null) Preview(zPic.Face);
                    if (now >= zNextFrame) { bool gif = zPic.Packets.Count > 1; Akp.Put(gif && Marks.Any ? Marked(zPic.Packets[zFrame], ef) : zPic.Packets[zFrame]); zNextFrame = gif ? now + zPic.Delays[zFrame] : now + 5000; zFrame = (zFrame + 1) % zPic.Packets.Count; }
                }
                else if (tick) PutZ(fs.Length > 0 && zBad < fs.Length ? Painter.Note(Sp.T("Bild wird geladen \u2026", "Loading picture \u2026"), "") : Painter.Note(fs.Length == 0 ? Sp.T("Noch kein Bild da", "No picture yet") : Sp.T("Das l\u00e4sst sich nicht zeigen", "This can't be shown"), Sp.T("Klick auf das Auge neben der Uhr, dann links auf \u201eInhalte\u201c", "Click the eye next to the clock, then \u201cContent\u201d on the left")), 88, ef);
                return;
            }
            if (Live(m) ? now < zNextFrame : !tick) return; zNextFrame = now + 65;
            PutZ(m == 26 ? Auftakt.Bild(on ? 1 : 0) : m == 21 ? Party.Fire(t) : m >= 9 ? NewView(m, s) : m == 6 ? Tech.Draw(s, t, zBack) : m == 4 ? Pages.Wetter(t) : m == 5 ? Pages.Drucker(t) : m == 1 ? Look.Uhr(t) : Painter.Draw(s, t, m == 3 ? zBack : null), Live(m) ? 78 : 86, ef); zMs = zMs * 0.9 + sw.Elapsed.TotalMilliseconds * 0.1;
        }
        finally { Lage.Override(null); zDraw = false; if (swap) Tausch(); }
    }

    // Drei Knoepfe neben der Vorschau: beide gleich, erstes, zweites
    static void Chooser(Form f, List<Action> refresh, Color card, Color acc)
    {
        string[] n = { Sp.T("Beide gleich", "Both the same"), "upHere", "AJAZZ" }; var b = new Button[3];
        for (int i = 0; i < 3; i++) { int k = i; b[i] = new Knopf(); b[i].Text = n[i]; b[i].FlatStyle = FlatStyle.Flat; b[i].FlatAppearance.BorderSize = 0; b[i].ForeColor = CWhite; b[i].SetBounds(772, 16 + i * 43, 148, 38); b[i].Click += delegate { Split(k > 0, k == 2 ? 1 : 0); foreach (var q in refresh) q(); }; f.Controls.Add(b[i]); }
        Action p = delegate { for (int i = 0; i < 3; i++) { b[i].Visible = Akp.Both; b[i].BackColor = i == (!zOn ? 0 : ziel == 1 ? 2 : 1) ? acc : card; } if (!Akp.Both && ziel == 1) ziel = 0; }; p(); refresh.Add(p);
    }
    static void TrayZ(ContextMenuStrip menu)
    {
        var top = new ToolStripMenuItem("AJAZZ-Display"); var same = new ToolStripMenuItem(Sp.T("Dasselbe wie upHere", "Same as upHere")); same.Click += delegate { Split(false, 0); }; top.DropDownItems.Add(same); top.DropDownItems.Add(Sp.T("Display drehen", "Rotate display"), null, delegate { if (!zOn) Split(true, ziel); TurnZ(); }); top.DropDownItems.Add(new ToolStripSeparator()); var l = new List<ToolStripMenuItem>();
        foreach (var gr in Gruppen) { var g = new ToolStripMenuItem(gr.Name); top.DropDownItems.Add(g); foreach (int id in gr.Views) { if (id == 7) continue; int w = id; var it = new ToolStripMenuItem(ViewNames[w]); it.Tag = w; it.Click += delegate { ChooseZ(w); }; g.DropDownItems.Add(it); l.Add(it); } }
        menu.Items.Add(top); menu.Opening += delegate { top.Visible = Akp.Both; same.Checked = !zOn; foreach (var it in l) it.Checked = zOn && (int)it.Tag == zMode; };
    }
}
