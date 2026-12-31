// Installieren und Entfernen mit Fenster. Aufruf als Langblick-Setup.exe oder mit --entfernen (aus der Windows-Programmliste).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup
{
    public const string Version = "1.1"; const string Un = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Langblick", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Data: fester Ort fuer Protokoll und Bauteile. Der Programmordner selbst ist frei waehlbar.
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Langblick"); static string dir = Current(); static string Exe { get { return Path.Combine(dir, "Langblick.exe"); } }
    static string Current()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Un)) { string d = k == null ? null : k.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "Langblick.exe"))) return d; }
        return File.Exists(Path.Combine(Data, "Langblick.exe")) ? Data : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Langblick");
    }
    // Immer ein eigener Unterordner, damit sich nichts mit fremden Dateien mischt
    public static string Target(string pick)
    {
        string p = Path.GetFullPath(pick); string n = Path.GetFileName(p.TrimEnd(Path.DirectorySeparatorChar)); return n.Equals("Langblick", StringComparison.OrdinalIgnoreCase) || n == "Langblick" ? p.TrimEnd(Path.DirectorySeparatorChar) : Path.Combine(p, "Langblick");
    }
    public static void Choose(string to) { string old = dir; try { dir = to; Directory.CreateDirectory(dir); string t = Path.Combine(dir, "probe.tmp"); File.WriteAllText(t, "x"); File.Delete(t); } catch (Exception e) { dir = old; throw new IOException(e is UnauthorizedAccessException ? Sp.T("In diesem Ordner darf nur der Administrator schreiben. Bitte such einen anderen aus.", "Only the administrator may write to this folder. Please choose another one.") : e.Message); } }
    static string Desktop { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
    public static bool Installed { get { using (var k = Registry.CurrentUser.OpenSubKey(Un)) return k != null; } }
    static bool Run { get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Langblick") != null; } }

    // Laufendes Programm sauber beenden, erst danach notfalls abbrechen. Betrifft nur unser eigenes Programm.
    static readonly string before = Path.Combine(Current(), "Langblick.exe");
    static void StopApp()
    {
        int me = Process.GetCurrentProcess().Id; Func<Process[]> all = delegate { return Process.GetProcessesByName("Langblick").Where(delegate(Process p) { try { return p.Id != me && (string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase) || string.Equals(p.MainModule.FileName, before, StringComparison.OrdinalIgnoreCase)); } catch (Exception) { return false; } }).ToArray(); };
        if (all().Length == 0) return; using (var q = new EventWaitHandle(false, EventResetMode.AutoReset, "LangblickBeenden")) { q.Set(); for (int i = 0; i < 40 && all().Length > 0; i++) Thread.Sleep(200); }
        foreach (var p in all()) try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { }
    }
    // Liefert einen Hinweis, wenn nur ein Symbol nicht geklappt hat
    public static string Install(bool desk, bool auto, bool temp, Action<int, string> step)
    {
        step(10, Sp.T("Alte Version wird beendet \u2026", "Closing the old version \u2026")); Choose(dir); Directory.CreateDirectory(Data); StopApp(); string alt = ""; try { using (var k = Registry.CurrentUser.OpenSubKey(Un)) if (k != null) alt = k.GetValue("DisplayVersion") as string; } catch (Exception) { } Zurueck.Merken(before, alt);
        step(35, Sp.T("Programm wird kopiert \u2026", "Copying program \u2026")); for (int i = 0; ; i++) try { File.WriteAllBytes(Exe, File.ReadAllBytes(Application.ExecutablePath)); break; } catch (IOException) { if (i >= 12) throw; Thread.Sleep(400); } catch (UnauthorizedAccessException) { if (i >= 12) throw; Thread.Sleep(400); }
        string ico = Path.Combine(dir, "Langblick.ico"); File.WriteAllBytes(ico, Symbol.Bytes());
        step(60, Sp.T("Symbole werden angelegt \u2026", "Creating icons \u2026")); bool ok = Program.Link(Environment.SpecialFolder.Programs, Exe); if (desk) ok &= Program.Link(Environment.SpecialFolder.DesktopDirectory, Exe); else File.Delete(Path.Combine(Desktop, "Langblick.lnk"));
        step(80, Sp.T("Eintrag in Windows \u2026", "Registering with Windows \u2026")); using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) if (auto) k.SetValue("Langblick", "\"" + Exe + "\""); else k.DeleteValue("Langblick", false);
        using (var k = Registry.CurrentUser.CreateSubKey(Un))
        {
            k.SetValue("DisplayName", "Langblick"); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "Steffo"); k.SetValue("DisplayIcon", ico); k.SetValue("InstallLocation", dir); k.SetValue("UninstallString", "\"" + Exe + "\" --entfernen");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord); k.SetValue("EstimatedSize", 1000, RegistryValueKind.DWord);
        }
        // Umgezogen: Programm am alten Ort wegraeumen
        if (!string.Equals(before, Exe, StringComparison.OrdinalIgnoreCase)) try { File.Delete(before); string o = Path.GetDirectoryName(before); File.Delete(Path.Combine(o, "Langblick.ico")); if (o != Data && Directory.Exists(o) && Directory.GetFileSystemEntries(o).Length == 0) Directory.Delete(o); } catch (Exception) { }
        string note = ok ? "" : Sp.T("Ein Symbol lie\u00df sich nicht anlegen, der Rest ist fertig.", "One icon could not be created, everything else is done."); if (temp) { step(90, Sp.T("Temperaturmessung wird eingebaut, Windows fragt gleich \u2026", "Installing temperature measurement, Windows will ask in a moment \u2026")); string m = Messdienst.Ask(Exe, true); if (m != "") note = m; }
        step(100, Sp.T("Fertig", "Done")); return note;
    }
    // Ohne Fenster, fuer automatische Updates. Klappt etwas nicht, laeuft danach die bisherige Version weiter
    public static void Still()
    {
        bool gut = false; try { Install(File.Exists(Path.Combine(Desktop, "Langblick.lnk")), Run, false, delegate { }); gut = true; } catch (Exception e) { Log.Add("Update", e); }
        if (gut) Store.SetB("StillNeu", true); bool zu = !Store.B("FensterWieder", false); Store.SetB("FensterWieder", false); try { Process.Start(File.Exists(Exe) ? Exe : before, zu ? "--still" : "--fenster --still"); } catch (Exception e) { Log.Add("Update", e); }
    }
    public static string Remove(bool settings)
    {
        string note = Messdienst.Installed ? Messdienst.Ask(Application.ExecutablePath, false) : ""; StopApp(); foreach (string f in new[] { Path.Combine(Desktop, "Langblick.lnk"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Langblick.lnk") }) try { File.Delete(f); } catch (Exception) { }
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("Langblick", false);
        Registry.CurrentUser.DeleteSubKeyTree(Un, false); if (settings) Registry.CurrentUser.DeleteSubKeyTree(@"Software\Langblick", false); return note;
    }
    // Das laufende Programm kann sich nicht selbst loeschen, das erledigt danach die Windows-Konsole. Nur unsere eigenen Dateien.
    static void Sweep()
    {
        if (dir != Data) Sweep(dir, ""); Sweep(Data, " Langblick.cs neu.exe app.ico Muell.ics Protokoll.txt Deinstallieren.exe Quellcode\\*.cs Vorige\\Langblick.exe 2>nul & rmdir Quellcode 2>nul & rmdir Vorige");
    }
    static void Sweep(string at, string more)
    {
        if (!Directory.Exists(at)) return; var p = new ProcessStartInfo("cmd.exe", "/c ping -n 4 127.0.0.1 >nul & del /q Langblick.exe Langblick.ico" + more + " 2>nul & cd .. & rmdir \"" + Path.GetFileName(at) + "\" 2>nul"); p.WorkingDirectory = at; p.CreateNoWindow = true; p.UseShellExecute = false; Process.Start(p);
    }

    static readonly Color bg = Stil.Grund, card = Stil.Feld, acc = Stil.Akzent, white = Stil.Text, dim = Stil.Leise, gold = Stil.Gold;
    static Label Text(Form f, string t, int x, int y, int w, int h, float size, Color c, bool bold) { var l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); l.ForeColor = c; l.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); f.Controls.Add(l); return l; }
    static CheckBox Check(Form f, string t, int y, bool on) { var c = new Schalter(); c.Text = t; c.Checked = on; c.ForeColor = white; c.SetBounds(204, y, 390, 28); f.Controls.Add(c); return c; }
    static Button Push(Form f, string t, int x, int w, Color c) { var b = new Knopf(); b.Text = t; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = c; b.ForeColor = white; b.SetBounds(x, 346, w, 38); f.Controls.Add(b); return b; }
    static Form Window(string title)
    {
        var f = new Form(); f.Text = title; f.BackColor = bg; f.ForeColor = white; f.Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel); f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.StartPosition = FormStartPosition.CenterScreen; f.AutoScaleMode = AutoScaleMode.None; f.ClientSize = new Size(620, 400); Stil.Fenster(f); try { f.Icon = Symbol.Get(); } catch (Exception) { }
        Image im = null; try { im = Image.FromStream(new MemoryStream(Convert.FromBase64String(Symbol.Png))); } catch (Exception) { }
        var p = new Panel(); p.SetBounds(0, 0, 180, 400); p.Paint += delegate(object o, PaintEventArgs e) { using (var b = new LinearGradientBrush(p.ClientRectangle, Color.FromArgb(16, 26, 58), Color.FromArgb(10, 12, 20), 90f)) e.Graphics.FillRectangle(b, p.ClientRectangle); if (im != null) { e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic; e.Graphics.DrawImage(im, 40, 60, 100, 100); } using (var sf = new StringFormat()) using (var ft = new Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Stil.Akzent)) { sf.Alignment = StringAlignment.Center; e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; e.Graphics.DrawString("Langblick", ft, b, new RectangleF(0, 176, 180, 34), sf); } }; f.Controls.Add(p); return f;
    }
    public static Form InstallForm(bool quick)
    {
        bool old = File.Exists(before); var f = Window(Sp.T("Langblick installieren", "Install Langblick")); var head = Text(f, old ? Sp.T("Langblick aktualisieren", "Update Langblick") : Sp.T("Langblick installieren", "Install Langblick"), 204, 28, 400, 36, 24, gold, true);
        var info = Text(f, old ? "Version " + Version + Sp.T(" ersetzt deine bisherige Version. Einstellungen, Bilder und Anmeldungen bleiben. F\u00fcr die CPU-Temperatur fragt Windows einmal nach.", " replaces your current version. Settings, pictures and logins stay. Windows asks once more for the CPU temperature.") : "Version " + Version + Sp.T(" f\u00fcr dein Display. Nur f\u00fcr die CPU-Temperatur fragt Windows einmal um Erlaubnis.", " for your display. Windows asks for permission once, only for the CPU temperature."), 204, 76, 392, 66, 15, white, false);
        var c1 = Check(f, Sp.T("Symbol auf den Desktop legen", "Put an icon on the desktop"), 200, !Installed || File.Exists(Path.Combine(Desktop, "Langblick.lnk"))); var c2 = Check(f, Sp.T("Mit Windows starten", "Start with Windows"), 226, !old || Run); var c3 = Check(f, Sp.T("CPU-Temperatur selbst messen", "Measure CPU temperature"), 252, !quick && !Messdienst.Installed); if (Messdienst.Installed) c3.Text = Sp.T("Temperaturmessung neu einbauen", "Reinstall temperature measurement");
        var bar = new ProgressBar(); bar.SetBounds(204, 286, 392, 14); bar.Visible = false; f.Controls.Add(bar); var st = Text(f, "", 204, 302, 392, 42, 14, dim, false);
        var pl = Text(f, Sp.T("Installieren nach:", "Install to:"), 204, 144, 300, 22, 14, dim, false); var path = new TextBox(); path.Text = dir; path.ReadOnly = true; path.BackColor = card; path.ForeColor = white; path.BorderStyle = BorderStyle.FixedSingle; path.SetBounds(204, 169, 290, 28); f.Controls.Add(path);
        var pick = Push(f, Sp.T("\u00c4ndern \u2026", "Change \u2026"), 502, 94, card); pick.Top = 167; pick.Height = 30; pick.Click += delegate { using (var d = new FolderBrowserDialog()) { d.Description = Sp.T("Wo soll Langblick hin? Dort wird ein Ordner \u201eLangblick\u201c angelegt.", "Where should Langblick go? A folder called \u201cLangblick\u201d will be created there."); d.ShowNewFolderButton = true; if (d.ShowDialog(f) == DialogResult.OK) path.Text = Target(d.SelectedPath); } };
        int sac = 0; try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CI\Policy")) { object o = k == null ? null : k.GetValue("VerifiedAndReputablePolicyState"); if (o is int) sac = (int)o; } } catch (Exception) { }
        bool wait = sac == 2; var hint = Text(f, wait ? Sp.T("Achtung: Smart App Control steht auf \u201eAuswertung\u201c. Schaltet Windows den Schutz sp\u00e4ter ein, l\u00e4sst sich diese Testversion nicht mehr starten. Warte besser auf die Version mit Signatur.", "Careful: Smart App Control is set to \u201cEvaluation\u201d. If Windows turns the protection on later, this test version will no longer start. Better wait for the signed version.") : Sp.T("Kostenloses Hobbyprojekt ohne Garantie. Verlass dich bei wichtigen Dingen nicht allein darauf, zum Beispiel bei Unwettern oder beim 3D-Drucker.", "Free hobby project without warranty. Don't rely on it alone for important things, for example storms or your 3D printer."), 204, 284, 400, 60, 14, wait ? gold : dim, false); hint.BringToFront(); if (quick) hint.Visible = false;
        Action<string, int, int, string> link = delegate(string s, int x, int w, string to) { var l = new LinkLabel(); l.Text = s; l.LinkColor = l.ActiveLinkColor = dim; l.Font = new Font("Segoe UI", 13, GraphicsUnit.Pixel); l.SetBounds(x, 356, w, 22); l.LinkClicked += delegate { try { Process.Start(Update.Page + to); } catch (Exception) { } }; f.Controls.Add(l); }; link(Sp.T("Lizenz", "License"), 204, 54, "/blob/main/LICENSE"); link(Sp.T("Datenschutz", "Privacy"), 256, 78, "#datenschutz");
        var no = Push(f, Sp.T("Abbrechen", "Cancel"), 330, 120, card); var go = Push(f, old ? Sp.T("Aktualisieren", "Update") : Sp.T("Installieren", "Install"), 462, 134, acc); f.AcceptButton = go; bool busy = false, done = false; no.Click += delegate { f.Close(); }; if (quick) f.Shown += delegate { go.PerformClick(); }; f.FormClosing += delegate(object o, FormClosingEventArgs e) { if (busy) e.Cancel = true; };
        go.Click += delegate
        {
            if (done) { f.Close(); return; } busy = true; hint.Visible = false; string to = path.Text; pick.Enabled = go.Enabled = no.Enabled = c1.Enabled = c2.Enabled = c3.Enabled = false; st.ForeColor = dim; bar.Visible = true; bool a = c1.Checked, b = c2.Checked, m = c3.Checked;
            var t = new Thread(delegate()
            {
                string note = "", err = null; try { Choose(to); note = Install(a, b, m, delegate(int v, string s) { f.BeginInvoke((MethodInvoker)delegate { bar.Value = v; st.Text = s; }); Thread.Sleep(250); }); } catch (Exception e) { err = e.Message; }
                f.BeginInvoke((MethodInvoker)delegate
                {
                    busy = false; if (err == null) try { Process.Start(Exe, "--fenster"); } catch (Exception e) { note = Sp.T("Bitte Langblick \u00fcber das Startmen\u00fc \u00f6ffnen. (", "Please open Langblick from the Start menu. (") + e.Message + ")"; }
                    if (err != null) { bar.Visible = false; st.ForeColor = Color.FromArgb(255, 140, 120); st.Text = Sp.T("Hat nicht geklappt: ", "Didn't work: ") + err; go.Text = Sp.T("Noch einmal", "Try again"); pick.Enabled = go.Enabled = no.Enabled = c1.Enabled = c2.Enabled = c3.Enabled = true; return; }
                    done = true; head.Text = Sp.T("Fertig!", "Done!"); info.Text = Sp.T("Langblick ist installiert und l\u00e4uft. Du findest es im Startmen\u00fc und als Auge unten rechts neben der Uhr.", "Langblick is installed and running. You can find it in the Start menu and as an eye at the bottom right next to the clock."); st.Text = note; pl.Visible = path.Visible = pick.Visible = c1.Visible = c2.Visible = c3.Visible = no.Visible = false; go.Text = Sp.T("Schlie\u00dfen", "Close"); go.Enabled = true; go.Focus(); if (quick && note == "") { var tm = new System.Windows.Forms.Timer(); tm.Interval = 1500; tm.Tick += delegate { tm.Dispose(); f.Close(); }; tm.Start(); }
                });
            }); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }; return f;
    }
    public static Form RemoveForm()
    {
        var f = Window(Sp.T("Langblick entfernen", "Remove Langblick")); var head = Text(f, Sp.T("Langblick entfernen?", "Remove Langblick?"), 204, 28, 400, 36, 24, gold, true); var info = Text(f, Sp.T("Das Programm und seine Symbole werden gel\u00f6scht. Deine Bilder bleiben auf jeden Fall erhalten.", "The program and its icons will be deleted. Your pictures are always kept."), 204, 76, 392, 66, 15, white, false);
        var c = Check(f, Sp.T("Auch Einstellungen und Anmeldungen l\u00f6schen", "Also delete settings and logins"), 158, false); var st = Text(f, "", 204, 292, 392, 44, 14, Color.FromArgb(255, 140, 120), false); var no = Push(f, Sp.T("Abbrechen", "Cancel"), 330, 120, card); var go = Push(f, Sp.T("Entfernen", "Remove"), 462, 134, Color.FromArgb(190, 60, 60)); f.CancelButton = no; bool done = false; no.Click += delegate { f.Close(); };
        go.Click += delegate
        {
            if (done) { f.Close(); return; } f.Cursor = Cursors.WaitCursor; go.Enabled = no.Enabled = false; try { st.Text = Remove(c.Checked); done = true; head.Text = Sp.T("Entfernt", "Removed"); info.Text = c.Checked ? Sp.T("Langblick und alle Einstellungen sind weg.", "Langblick and all settings are gone.") : Sp.T("Langblick ist weg. Installierst du es wieder, sind deine Einstellungen noch da.", "Langblick is gone. If you install it again, your settings will still be there."); c.Visible = no.Visible = false; go.Text = Sp.T("Schlie\u00dfen", "Close"); go.BackColor = card; } catch (Exception e) { st.Text = Sp.T("Hat nicht geklappt: ", "Didn't work: ") + e.Message; no.Enabled = true; } go.Enabled = true; f.Cursor = Cursors.Default;
        }; f.FormClosed += delegate { if (done) try { Sweep(); } catch (Exception) { } }; return f;
    }
}
