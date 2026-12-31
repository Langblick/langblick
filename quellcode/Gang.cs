// Das Haustier wandert zwischen zwei Displays: hinaus auf der einen Seite, herein auf der anderen. Es gibt immer nur ein Tier.
using System;
using System.Drawing;

static partial class Tier
{
    static readonly int[] basis = { -1, -1 }; static int ort, gang, altB; static double gx = double.NaN; static DateTime losUm = DateTime.MinValue, da0 = DateTime.MinValue, gangAb; static bool wandert, zeigen; // gang: 0 zu Hause oder auf Besuch, 1 geht hinaus, 2 kommt herein
    public static readonly string[] GangWahl = { Sp.T("bleibt auf seinem Display", "stays on its display"), Sp.T("wandert, Display 2 steht rechts", "wanders, display 2 is on the right"), Sp.T("wandert, Display 2 steht links", "wanders, display 2 is on the left") };
    public static void Gang() { if (wandert) { losUm = until = DateTime.Now; folgt = -1; naechste = losUm.AddSeconds(60); before = Mood.Ruhig; } else zeigen = true; } public static bool GangGeht { get { return wandert; } }
    static void Heim() { ort = basis[0] == 23 ? 0 : 1; gang = 0; gx = double.NaN; losUm = DateTime.MinValue; }
    // Welche Ansicht zeigt Display d wirklich? Kommt das Tier zu Besuch, ist es kurz die Haustier-Ansicht
    public static int Ansicht(int d, int v, bool getrennt)
    {
        v = BeiMusik(v); basis[d] = v; if (!getrennt) { if (wandert) { wandert = false; Heim(); } return v; }
        if (d == 0)
        {
            var n = DateTime.Now; bool kann = Store.I("TierGang", 1) != 0 && (basis[0] == 23 || basis[1] == 23) && basis[0] >= 0 && basis[1] >= 0 && !Game.Running && !Da && !Look.Simple; int neuB = basis[0] * 100 + basis[1]; if (kann != wandert || neuB != altB) { wandert = kann; altB = neuB; Heim(); }
            if (wandert)
            {
                bool beide = basis[0] == 23 && basis[1] == 23, weg = !beide && basis[ort] != 23; if (gang > 0 && (n - gangAb).TotalSeconds > 25) Heim(); // steht ein Display still, geht es einfach nach Hause
                if (gang == 0) { if (losUm == DateTime.MinValue) losUm = n.AddSeconds(zeigen ? 2 : weg ? 25 : beide ? 50 + rnd.Next(100) : 420 + rnd.Next(300)); zeigen = false; if (n >= losUm && (n >= until && (before == Mood.Ruhig || before == Mood.Tanzt) || weg)) { gang = 1; gangAb = n; gx = double.NaN; folgt = -1; } }
            }
        }
        return wandert && ort == d && v != 23 && v != 7 ? 23 : v;
    }
    // Ist das Tier gerade auf dem anderen Display?
    static bool Fort { get { return wandert && !Da && (Program.ZDraw ? 1 : 0) != ort; } }
    static bool Schritt(double dt, bool up, ref float x, DateTime n)
    {
        if (!wandert || gang == 0) return false; bool nachRechts = (gang == 1 ? ort == 0 : ort == 1) == (Store.I("TierGang", 1) != 2); int q = nachRechts ? 1 : -1; double tempo = up ? 130 : 260, links = -210, rechts = Lage.W + 210; dir = q; phase += dt * 11;
        if (gang == 1) { if (double.IsNaN(gx)) gx = x; gx += q * dt * tempo; x = (float)gx; if (gx > rechts || gx < links) { ort = 1 - ort; gang = 2; gx = double.NaN; gangAb = n; } }
        else { if (double.IsNaN(gx)) gx = nachRechts ? links : rechts; gx += q * dt * tempo; double ziel = up ? 231 : nachRechts ? 330 : 1050; x = (float)gx; if (q > 0 ? gx >= ziel : gx <= ziel) { gang = 0; at = target = Math.Max(0.02, Math.Min(0.98, up ? (ziel - 170) / 122 : (ziel - 190) / 1000)); wait = 4; losUm = DateTime.MinValue; Say(basis[ort] == 23 && basis[1 - ort] != 23 ? Sp.T("Bin wieder da!", "I'm back!") : Pick(Sp.T("Mal schauen, was hier los ist!", "Let's see what's going on here!"), Sp.T("Huhu, hier bin ich!", "Hello, here I am!"), Sp.T("Sch\u00f6ne Aussicht hier!", "Nice view here!")), 6); } }
        return true;
    }
    static void Zettel(Graphics g, bool up, float gy)
    {
        string s = Sp.T("Bin gleich wieder da!", "Back in a moment!"); float x = up ? 231 : 560, y = gy - (up ? 210 : 190), w = up ? 330 : 420, h = up ? 130 : 96; using (var p = new Pen(Color.FromArgb(120, 84, 52), 16)) g.DrawLine(p, x, y + h - 10, x, gy + 6); Painter.Round(g, Color.FromArgb(150, 104, 62), new RectangleF(x - w / 2 - 6, y - 6, w + 12, h + 12), 30); Painter.Round(g, Color.FromArgb(222, 178, 120), new RectangleF(x - w / 2, y, w, h), 24);
        using (var f = new Font("Segoe UI", 34, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(66, 42, 22))) { Func<string, float> wd = delegate(string q) { return g.MeasureString(q, f, 9999, StringFormat.GenericTypographic).Width; }; var l = Lage.Wrap(wd, s, w - 24, 2); float yy = y + (h - l.Count * 42) / 2 - 2; foreach (string q in l) { g.DrawString(q, f, b, x - wd(q) / 2, yy, StringFormat.GenericTypographic); yy += 42; } }
    }
}
