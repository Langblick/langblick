// Kurze Animation beim Start: Das Auge wacht auf, schaut sich um, zwinkert, und dann erscheinen Name und Haustier.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static class Auftakt
{
    public const double Dauer = 5.2; static readonly object schloss = new object(); static readonly DateTime[] von = new DateTime[2]; static readonly bool[] war = new bool[2];
    public static void Los() { von[0] = von[1] = DateTime.MinValue; war[0] = war[1] = false; }
    // Je Display einmal, sobald es zum ersten Mal bereit ist. Beim Spielen faellt sie aus.
    public static bool An(int d)
    {
        if (!war[d]) { war[d] = true; von[d] = Store.B("Auftakt", true) && !Game.Running ? DateTime.Now : DateTime.MinValue; }
        double t = (DateTime.Now - von[d]).TotalSeconds; return t >= 0 && t < Dauer;
    }
    // Wann es auf dem ersten Display losging, danach richten sich Monitor und Ton
    public static DateTime Beginn { get { return von[0] != DateTime.MinValue ? von[0] : von[1]; } }
    public static Bitmap Bild(int d) { return Zeichne((DateTime.Now - von[d]).TotalSeconds); }
    static double Weich(double t, double a, double b) { double x = Math.Max(0, Math.Min(1, (t - a) / (b - a))); return x * x * (3 - 2 * x); }
    static float Mix(double a, double b, double p) { return (float)(a + (b - a) * p); }
    public static Bitmap Zeichne(double t) { lock (schloss) return Malen(t); }
    static Bitmap Malen(double t)
    {
        bool up = Lage.Hoch; int w = Lage.W, h = Lage.H; var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.Clear(Color.FromArgb(7, 10, 24)); double weg = Weich(t, 2.7, 3.4);
            var r = new Random(7); for (int i = 0; i < 70; i++) { float x = r.Next(w), y = r.Next(h), z = 1 + r.Next(3); int a = (int)(150 * Weich(t, 0.1, 1) * (0.55 + 0.45 * Math.Sin(t * 3 + i))); using (var s = new SolidBrush(Color.FromArgb(Math.Max(0, a), 170, 200, 255))) g.FillEllipse(s, x, y, z, z); }
            // Lid: erst ein Strich, dann auf, am Ende ein Zwinkern
            double auf = Weich(t, 0.7, 1.25) * (1 - Weich(t, 2.3, 2.42) + Weich(t, 2.46, 2.62)); float breit = (up ? 205 : 330) * (float)Weich(t, 0.15, 0.65), gr = Mix(1, up ? 0.82 : 0.72, weg);
            float cx = up ? 231 : Mix(960, 380, weg), cy = up ? Mix(960, 560, weg) : 231, bw = breit * gr, bh = (up ? 150 : 205) * gr * (float)auf; double blick = Weich(t, 1.3, 1.5) * -1 + Weich(t, 1.75, 2.0) * 2 - Weich(t, 2.12, 2.3);
            Auge(g, cx, cy, bw, bh, (float)blick * bw * 0.3f);
            if (weg > 0)
            {
                string n = "Langblick", gruss = DateTime.Now.Hour < 5 ? Sp.T("Hallo!", "Hello!") : DateTime.Now.Hour < 11 ? Sp.T("Guten Morgen!", "Good morning!") : DateTime.Now.Hour < 18 ? Sp.T("Hallo!", "Hello!") : Sp.T("Guten Abend!", "Good evening!"); int a = (int)(255 * Weich(t, 3.0, 3.6)); float rein = 60 * (1 - (float)Weich(t, 3.0, 3.6));
                using (var f = new Font(Look.Schrift, up ? 84 : 170, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font(Look.Schrift, up ? 44 : 64, FontStyle.Regular, GraphicsUnit.Pixel)) using (var s = new SolidBrush(Color.FromArgb(a, 245, 247, 255))) using (var s2 = new SolidBrush(Color.FromArgb(a, 255, 178, 36))) using (var sf = new StringFormat(StringFormat.GenericTypographic))
                {
                    if (up) { sf.Alignment = StringAlignment.Center; g.DrawString(n, f, s, 231, 780 + rein, sf); g.DrawString(gruss, f2, s2, 231, 900 + rein, sf); } else { g.DrawString(n, f, s, 690 + rein, 92, sf); g.DrawString(gruss, f2, s2, 698 + rein, 282, sf); }
                }
                double hoch = Weich(t, 3.3, 3.8); if (hoch > 0) Tier.Draw(g, Tier.Kind, new Tier.Pose { M = Tier.Mood.Winkt, T = t, Blink = false }, up ? 231 : 1690, (up ? 1700 : 425) + (1 - (float)hoch) * (up ? 420 : 460), up ? 1.15f : 1.05f);
            }
            int zu = (int)(255 * Weich(t, Dauer - 0.4, Dauer - 0.05)); if (zu > 0) using (var s = new SolidBrush(Color.FromArgb(zu, 0, 0, 0))) g.FillRectangle(s, 0, 0, w, h);
        }
        return b;
    }
    static void Auge(Graphics g, float cx, float cy, float bw, float bh, float dx)
    {
        if (bw < 4) return; Color rand = Color.FromArgb(255, 170, 24); float st = Math.Max(6, bw * 0.055f); if (bh < 3) { using (var p = new Pen(rand, st)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, cx - bw, cy, cx + bw, cy); } return; }
        using (var form = new GraphicsPath())
        {
            form.AddBezier(cx - bw, cy, cx - bw * 0.45f, cy - bh * 1.15f, cx + bw * 0.45f, cy - bh * 1.15f, cx + bw, cy); form.AddBezier(cx + bw, cy, cx + bw * 0.45f, cy + bh * 1.15f, cx - bw * 0.45f, cy + bh * 1.15f, cx - bw, cy); form.CloseFigure();
            using (var s = new SolidBrush(Color.FromArgb(16, 24, 52))) g.FillPath(s, form); var alt = g.Save(); g.SetClip(form); float r = bw * 0.44f, x = cx + dx;
            using (var iris = new GraphicsPath()) { iris.AddEllipse(x - r, cy - r, 2 * r, 2 * r); using (var q = new PathGradientBrush(iris)) { q.CenterColor = Color.FromArgb(150, 235, 255); q.SurroundColors = new[] { Color.FromArgb(18, 104, 190) }; g.FillPath(q, iris); } }
            using (var p = new Pen(Color.FromArgb(90, 210, 245, 255), 2)) for (int i = 0; i < 28; i++) { double a = i * Math.PI / 14; g.DrawLine(p, x + (float)Math.Cos(a) * r * 0.55f, cy + (float)Math.Sin(a) * r * 0.55f, x + (float)Math.Cos(a) * r * 0.9f, cy + (float)Math.Sin(a) * r * 0.9f); }
            using (var s = new SolidBrush(Color.FromArgb(6, 10, 26))) g.FillEllipse(s, x - r * 0.48f, cy - r * 0.48f, r * 0.96f, r * 0.96f); using (var s = new SolidBrush(Color.White)) g.FillEllipse(s, x + r * 0.12f, cy - r * 0.5f, r * 0.3f, r * 0.3f); g.Restore(alt);
            using (var p = new Pen(rand, st)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, form); }
        }
    }
}
