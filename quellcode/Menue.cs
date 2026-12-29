// Ordnung im Einstellungsfenster: fuenf Bereiche links, darin oben wenige Reiter. Die Seiten selbst baut weiterhin BuildSettings.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

static partial class Program
{
    public class Gruppe { public string Name; public int[] Views; }
    public static readonly Gruppe[] Gruppen =
    {
        new Gruppe { Name = Sp.T("Alltag", "Everyday"), Views = new[] { 9, 1, 4, 12, 14, 11, 2, 24 } },
        new Gruppe { Name = Sp.T("PC und Ger\u00e4te", "PC and devices"), Views = new[] { 6, 0, 3, 22, 17, 5, 15, 16, 7 } },
        new Gruppe { Name = Sp.T("Spa\u00df", "Fun"), Views = new[] { 23, 18, 19 } }
    };
    static readonly string[] Bereiche = { Sp.T("Anzeige", "Display"), Sp.T("Inhalte", "Content"), Sp.T("Wetter und M\u00fcll", "Weather, bins"), Sp.T("Ger\u00e4te", "Devices"), "System" };
    static readonly string[] Worum = { Sp.T("Ansicht, Farbe, Helligkeit", "View, colour, brightness"), Sp.T("Bilder, Haustier, Termine", "Pictures, pet, events"), Sp.T("Ort, Regen, Tonnen", "Location, rain, bins"), Sp.T("Drucker, Handy, Mikro", "Printer, phone, mic"), Sp.T("Start, Warnungen, Hilfe", "Start, warnings, help") };
    static readonly string[][] Reiter = { new[] { Sp.T("Ansicht", "View"), Sp.T("Aussehen", "Look"), Sp.T("Eigene Ansicht", "Custom view"), Sp.T("Wechseln", "Switching"), Sp.T("Helligkeit", "Brightness") }, new[] { Sp.T("Bilder", "Pictures"), Sp.T("Haustier", "Pet"), Sp.T("Termine", "Events"), Sp.T("Nachrichten", "News"), Sp.T("Feste", "Holidays") }, new[] { Sp.T("Wetter", "Weather"), Sp.T("M\u00fcllabfuhr", "Bin collection") }, new[] { Sp.T("3D-Drucker", "3D printer"), Sp.T("Druckkosten", "Print costs"), Sp.T("Handy", "Phone"), Sp.T("Mikro", "Mic"), Sp.T("Solar", "Solar") }, new[] { Sp.T("Allgemein", "General"), Sp.T("Warnungen", "Warnings"), "Extras" } };
    // Je Reiter: Seite, von, bis (Hoehe auf der alten Seite)
    static readonly int[][][] Teile =
    {
        new[] { new[] { 0, 0, 900 }, new[] { 13, 0, 900, 3, 288, 900, 6, 318, 900 }, new[] { 5, 0, 344 }, new[] { 14, 0, 900, 5, 344, 900 }, new[] { 3, 0, 288 } },
        new[] { new[] { 1, 0, 900 }, new[] { 6, 0, 318 }, new[] { 7, 0, 222 }, new[] { 7, 222, 900 }, new[] { 12, 0, 282 } },
        new[] { new[] { 2, 0, 90, 12, 282, 900 }, new[] { 11, 0, 900 } },
        new[] { new[] { 2, 90, 900 }, new[] { 8, 248, 900 }, new[] { 9, 0, 900 }, new[] { 10, 0, 220 }, new[] { 8, 0, 248 } },
        new[] { new[] { 4, 0, 86, 4, 284, 900 }, new[] { 10, 220, 900 }, new[] { 15, 0, 900, 4, 86, 284 } }
    };
    static int lastArea; static readonly int[] lastTab = new int[5]; static Action<int, int> goTo;

    static void Arrange(Form f, Panel nav, Panel[] pg)
    {
        var card = Color.FromArgb(48, 50, 58); var side = nav.BackColor; var area = new Button[Bereiche.Length]; var bars = new Panel[Bereiche.Length]; var sheets = new Panel[Bereiche.Length][]; var tabs = new Button[Bereiche.Length][];
        var titleFont = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel); var smallFont = new Font("Segoe UI", 13, GraphicsUnit.Pixel); f.Disposed += delegate { titleFont.Dispose(); smallFont.Dispose(); };
        for (int a = 0; a < Bereiche.Length; a++)
        {
            int x = a; var b = area[a] = new Button(); b.AccessibleName = Bereiche[a] + ". " + Worum[a]; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.SetBounds(10, 14 + a * 78, 160, 70); b.BackColor = side; b.ForeColor = CWhite; nav.Controls.Add(b);
            b.Paint += delegate(object o, PaintEventArgs e) { e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit; using (var w = new SolidBrush(CWhite)) using (var d = new SolidBrush(x == lastArea ? Color.FromArgb(214, 218, 250) : CDim)) using (var q = new StringFormat()) { e.Graphics.DrawString(Bereiche[x], titleFont, w, 9, 9); e.Graphics.DrawString(Worum[x], smallFont, d, new RectangleF(10, 34, 148, 34), q); } };
            b.Click += delegate { goTo(x, lastTab[x]); };
            bars[a] = new Panel(); bars[a].SetBounds(200, 166, 650, 36); f.Controls.Add(bars[a]); sheets[a] = new Panel[Reiter[a].Length]; tabs[a] = new Button[Reiter[a].Length];
            for (int t = 0; t < Reiter[a].Length; t++)
            {
                int y = t; var s = sheets[a][t] = new Panel(); s.SetBounds(200, 214, 650, 424); s.Visible = false; f.Controls.Add(s); var part = Teile[a][t]; int top = 0;
                for (int k = 0; k < part.Length; k += 3)
                {
                    var from = pg[part[k]]; int lo = part[k + 1], hi = part[k + 2], low = 0; foreach (Control c in from.Controls.Cast<Control>().Where(delegate(Control q) { return q.Top >= lo && q.Top < hi; }).ToArray()) { from.Controls.Remove(c); c.Top += top - lo; s.Controls.Add(c); low = Math.Max(low, c.Bottom); } top = low + 26;
                }
                var h = tabs[a][t] = new Button(); h.Text = Reiter[a][t]; h.FlatStyle = FlatStyle.Flat; h.FlatAppearance.BorderSize = 0; h.SetBounds(t * 128, 0, 122, 34); h.ForeColor = CWhite; h.BackColor = card; h.Click += delegate { goTo(x, y); }; bars[a].Controls.Add(h);
            }
        }
        goTo = delegate(int a, int t) { lastArea = a; lastTab[a] = t; for (int i = 0; i < area.Length; i++) { area[i].BackColor = i == a ? CAcc : side; area[i].Invalidate(); bars[i].Visible = i == a; for (int k = 0; k < sheets[i].Length; k++) { sheets[i][k].Visible = i == a && k == t; tabs[i][k].BackColor = k == t ? CAcc : card; } } }; goTo(lastArea, lastTab[lastArea]);
    }
}
