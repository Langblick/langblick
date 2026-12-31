// Dein Jahr in Zahlen: zaehlt nur auf diesem PC mit und zeigt es als grosse Kacheln. An Silvester kommt der Rueckblick von selbst.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;

static class Jahr
{
    static readonly object schloss = new object(); static Dictionary<string, double> z; static int jahr; static bool neu; static readonly CultureInfo Inv = CultureInfo.InvariantCulture; public static bool An { get { return Store.B("JahrAn", true); } }
    static void Lade(int j) { if (z != null && jahr == j) return; if (z != null && neu) Sichern(); jahr = j; z = new Dictionary<string, double>(); foreach (string l in Store.S("Jahr" + j, "").Split('\n')) { int i = l.LastIndexOf('='); double v; if (i > 0 && double.TryParse(l.Substring(i + 1), NumberStyles.Float, Inv, out v)) z[l.Substring(0, i)] = v; } foreach (string k in z.Keys.Where(delegate(string q) { return q.StartsWith("s:") && Game.Kein(q.Substring(2)); }).ToArray()) { z["spiel"] = Math.Max(0, (z.ContainsKey("spiel") ? z["spiel"] : 0) - z[k]); z.Remove(k); neu = true; } if (!z.ContainsKey("ab")) { z["ab"] = Muell.Num(DateTime.Today); neu = true; } }
    static void Sichern() { Store.SetS("Jahr" + jahr, string.Join("\n", z.Select(delegate(KeyValuePair<string, double> k) { return k.Key + "=" + k.Value.ToString("0.##", Inv); }).ToArray())); neu = false; }
    public static void Speichern() { lock (schloss) if (z != null && neu) Sichern(); }
    public static void Plus(string was, double n) { if (!An || n <= 0) return; lock (schloss) { Lade(DateTime.Now.Year); double v; z.TryGetValue(was, out v); z[was] = v + n; neu = true; } }
    public static double Wert(string was) { lock (schloss) { Lade(DateTime.Now.Year); double v; return z.TryGetValue(was, out v) ? v : 0; } }
    public static DateTime Ab { get { return Muell.Day((int)Wert("ab")); } }
    public static void Leeren() { lock (schloss) { z = new Dictionary<string, double>(); jahr = DateTime.Now.Year; z["ab"] = Muell.Num(DateTime.Today); Sichern(); } }
    public static List<KeyValuePair<string, double>> Spiele { get { lock (schloss) { Lade(DateTime.Now.Year); return z.Where(delegate(KeyValuePair<string, double> k) { return k.Key.StartsWith("s:"); }).OrderByDescending(delegate(KeyValuePair<string, double> k) { return k.Value; }).ToList(); } } }
    public static void Spiel(string name, double sek) { if (name == "") return; Plus("spiel", sek); Plus("s:" + name.Replace("\n", " "), sek); }
    public static void Loop()
    {
        var t = DateTime.Now; int k = 0; Thread.Sleep(5000); while (true)
        {
            var n = DateTime.Now; double d = Math.Max(0, Math.Min(15, (n - t).TotalSeconds)); t = n;
            if (An) { if (Program.AmPc) Plus("pc", d); if (Music.Playing && Music.Title != "") Plus("musik", d); if (Printer.Online && Printer.State == "printing") Plus("druck", d); }
            if (++k % 12 == 0) Speichern();
            // Silvester ab 18 Uhr einmal von selbst zeigen, aber nur wenn es genug zu erzaehlen gibt
            if (An && n.Month == 12 && n.Day == 31 && n.Hour >= 18 && n.Hour < 23 && Store.I("JahrGezeigt", 0) != n.Year && (n - Ab).TotalDays >= 30 && !Game.Running && !Alert.On && Program.AmPc) { Store.SetI("JahrGezeigt", n.Year); Program.JahrZeigen(45); }
            Thread.Sleep(5000);
        }
    }
}

static partial class Program
{
    public static int Leerlauf { get { var e = new Eingabe { Size = 8 }; return GetLastInputInfo(ref e) ? (int)(unchecked((uint)Environment.TickCount - e.Zeit) / 1000) : 0; } }
    public static bool AmPc { get { var e = new Eingabe { Size = 8 }; return GetLastInputInfo(ref e) && unchecked((uint)Environment.TickCount - e.Zeit) < 300000; } }
    public static void JahrZeigen(int sek) { var t = new Thread(delegate() { int id = ++rundeAn; runde = 28; Thread.Sleep(sek * 1000); if (id == rundeAn) runde = -1; }); t.IsBackground = true; t.Start(); }
    static void PageJahr(Ui u)
    {
        u.Title(Sp.T("Dein Jahr in Zahlen", "Your year in numbers"), 210); u.Chk(Sp.T("Mitz\u00e4hlen, alles bleibt auf diesem PC", "Keep count, everything stays on this PC"), 0, 246, 376, "JahrAn", true, null); u.Btn(Sp.T("Zeigen", "Show"), 382, 243, 96, delegate { JahrZeigen(20); }); u.Btn(Sp.T("Zahlen l\u00f6schen \u2026", "Delete numbers \u2026"), 486, 243, 160, delegate { if (System.Windows.Forms.MessageBox.Show(Sp.T("Alle gez\u00e4hlten Zahlen von diesem Jahr l\u00f6schen? Das l\u00e4sst sich nicht r\u00fcckg\u00e4ngig machen.", "Delete all numbers counted this year? This cannot be undone."), "Langblick", System.Windows.Forms.MessageBoxButtons.YesNo, System.Windows.Forms.MessageBoxIcon.Question) == System.Windows.Forms.DialogResult.Yes) Jahr.Leeren(); });
    }
}

static partial class Look
{
    static string Std(double sek) { return sek < 3600 ? (int)(sek / 60) + Sp.T(" Min", " min") : sek < 36000 ? (sek / 3600).ToString("0.0", De) + Sp.T(" Std", " h") : (sek / 3600).ToString("N0", De) + Sp.T(" Std", " h"); }
    public static Bitmap MeinJahr(DateTime n)
    {
        bool up = Lage.Hoch; Graphics g; var b = up ? Blank(out g) : New(out g); using (g)
        {
            var k = new List<string[]>(); Color[] f = { Color.FromArgb(255, 176, 32), Color.FromArgb(96, 200, 255), Color.FromArgb(129, 220, 132), Color.FromArgb(255, 120, 150), Color.FromArgb(186, 140, 255), Color.FromArgb(120, 230, 210), Color.FromArgb(255, 150, 90) }; double v; string sp = Jahr.Spiele.Count > 0 ? Jahr.Spiele[0].Key.Substring(2) : "";
            if ((v = Jahr.Wert("spiel")) >= 60) k.Add(new[] { Std(v), Sp.T("gespielt", "played"), sp == "" ? "" : Sp.T("am meisten ", "mostly ") + Game.Schoen(sp) }); if ((v = Jahr.Wert("fertig")) > 0) k.Add(new[] { v.ToString("0"), v == 1 ? Sp.T("Druck fertig", "print finished") : Sp.T("Drucke fertig", "prints finished"), Jahr.Wert("gramm") >= 1 ? (Jahr.Wert("gramm") >= 1000 ? (Jahr.Wert("gramm") / 1000).ToString("0.0", De) + " kg" : Jahr.Wert("gramm").ToString("0") + " g") + " Filament" : "" });
            if ((v = Jahr.Wert("druck")) >= 60) k.Add(new[] { Std(v), Sp.T("hat der Drucker gearbeitet", "of printing"), "" }); if ((v = Jahr.Wert("streicheln")) > 0) k.Add(new[] { v.ToString("N0", De) + Sp.T(" Mal", " times"), Tier.Name == "" ? Sp.T("Haustier gestreichelt", "pet stroked") : Tier.Name + Sp.T(" gestreichelt", " stroked"), Jahr.Wert("leckerli") > 0 ? Jahr.Wert("leckerli").ToString("N0", De) + (Jahr.Wert("leckerli") == 1 ? Sp.T(" Leckerli", " treat") : Sp.T(" Leckerlis", " treats")) : "" });
            if ((v = Jahr.Wert("musik")) >= 60) k.Add(new[] { Std(v), Sp.T("Musik geh\u00f6rt", "of music"), "" }); if ((v = Jahr.Wert("pc")) >= 60) k.Add(new[] { Std(v), Sp.T("am PC", "at the PC"), "" }); if ((v = Jahr.Wert("post")) > 0) k.Add(new[] { v.ToString("N0", De), Sp.T("E-Mails bekommen", "emails received"), "" });
            string titel = Sp.T("Dein Jahr ", "Your year ") + n.Year, seit = Sp.T("gez\u00e4hlt seit ", "counted since ") + Jahr.Ab.ToString(Sp.T("d. MMMM", "d MMMM"), De); Color dim = Color.FromArgb(160, 168, 196);
            if (up)
            {
                C(g, titel, Fit(g, titel, 60, true, 430), White, 231, 40); C(g, seit, Fit(g, seit, 32, false, 430), dim, 231, 118); if (k.Count == 0) { float yy = 700; foreach (string q in Lines(g, Sp.T("Ab jetzt wird gez\u00e4hlt. Schau morgen wieder rein!", "Counting starts now. Check back tomorrow!"), F(48, true), 400, 6)) { C(g, q, F(48, true), White, 231, yy); yy += 62; } }
                float hh = Math.Min(260, (Lage.Boden - 190 - 14 * k.Count) / (float)Math.Max(1, k.Count)), y = 180; for (int i = 0; i < k.Count; i++) { Painter.Round(g, Color.FromArgb(28, 32, 46), new RectangleF(16, y, 430, hh), 40); C(g, k[i][0], Fit(g, k[i][0], 84, true, 390), f[i], 231, y + 14); C(g, k[i][1], Fit(g, k[i][1], 40, true, 400), White, 231, y + 118); if (k[i][2] != "" && hh > 210) C(g, k[i][2], Fit(g, k[i][2], 32, false, 400), dim, 231, y + 170); y += hh + 14; } Under(g);
            }
            else
            {
                T(g, titel, F(52, true), White, 40, 22); T(g, seit, F(34, false), dim, 1880 - W(g, seit, F(34, false)), 38); if (k.Count == 0) C(g, Sp.T("Ab jetzt wird gez\u00e4hlt. Schau morgen wieder rein!", "Counting starts now. Check back tomorrow!"), F(64, true), White, 960, 190);
                int je = 4, seiten = Math.Max(1, (k.Count + je - 1) / je), s = (int)(n.TimeOfDay.TotalSeconds / 8) % seiten; var t = k.Skip(s * je).Take(je).ToList(); if (t.Count < je && k.Count > je) t = k.Skip(k.Count - je).ToList(); float w = t.Count == 0 ? 0 : (1840 - 24 * (t.Count - 1)) / (float)t.Count, x = 40, hh = H - 120; for (int i = 0; i < t.Count; i++) { int c = k.IndexOf(t[i]); float m = x + w / 2; Painter.Round(g, Color.FromArgb(28, 32, 46), new RectangleF(x, 104, w, hh), 44); C(g, t[i][0], Fit(g, t[i][0], 118, true, w - 50), f[c], m, 124); C(g, t[i][1], Fit(g, t[i][1], 44, true, w - 40), White, m, 278); if (t[i][2] != "" && !PrintInfo.On) C(g, t[i][2], Fit(g, t[i][2], 34, false, w - 40), dim, m, 344); x += w + 24; } Foot(g);
            }
        }
        return b;
    }
}
