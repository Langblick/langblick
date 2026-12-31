// Start auf dem Monitor: dieselbe Animation wie auf den Displays, dazu eine kleine eigene Melodie. Der Ton wird hier berechnet, es gibt keine Tondatei.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;

static class Klang
{
    const int Rate = 44100; const double Laenge = 6.4;
    static double Weich(double t, double a, double b) { double x = Math.Max(0, Math.Min(1, (t - a) / (b - a))); return x * x * (3 - 2 * x); }
    // Ein Ton mit weichen Obertoenen, der wie ein Gloeckchen ausklingt. lr: -1 links, 1 rechts
    static void Glocke(double[] l, double[] r, double ab, double hz, double laut, double lang, double lr)
    {
        int a = (int)(ab * Rate), n = (int)(lang * 5 * Rate); double li = Math.Sqrt((1 - lr) / 2), re = Math.Sqrt((1 + lr) / 2);
        for (int i = 0; i < n && a + i < l.Length; i++) { double t = (double)i / Rate, h = Math.Min(1, t / 0.006) * laut, w = 2 * Math.PI * hz * t; double s = h * (Math.Sin(w) * Math.Exp(-t / lang) + 0.32 * Math.Sin(2 * w) * Math.Exp(-t / lang * 1.8) + 0.12 * Math.Sin(3.01 * w) * Math.Exp(-t / lang * 3) + 0.05 * Math.Sin(5.4 * w) * Math.Exp(-t / lang * 6)); l[a + i] += s * li; r[a + i] += s * re; }
    }
    // Weicher Klangteppich aus leicht verstimmten Schwingungen
    static void Teppich(double[] l, double[] r, double ab, double auf, double bis, double zu, double hz, double laut)
    {
        for (int i = (int)(ab * Rate); i < l.Length && i < bis * Rate; i++) { double t = (double)i / Rate, h = laut * Weich(t, ab, auf) * (1 - Weich(t, zu, bis)), w = 2 * Math.PI * hz * t; l[i] += h * (Math.Sin(w * 0.9985) + 0.3 * Math.Sin(2 * w * 1.001) + 0.1 * Math.Sin(3 * w)); r[i] += h * (Math.Sin(w * 1.0015) + 0.3 * Math.Sin(2 * w * 0.999) + 0.1 * Math.Sin(3 * w)); }
    }
    public static byte[] Wav(double lautstaerke)
    {
        int n = (int)(Laenge * Rate); double[] l = new double[n], r = new double[n]; double ph = 0;
        // Aus der Tiefe nach oben: Das Auge geht auf
        for (int i = 0; i < n && i < 1.6 * Rate; i++) { double t = (double)i / Rate, f = 73.4 * Math.Pow(2, Weich(t, 0.55, 1.25)); ph += 2 * Math.PI * f / Rate; double h = 0.34 * Weich(t, 0.05, 0.7) * (1 - Weich(t, 1.2, 1.6)), s = h * (Math.Sin(ph) + 0.45 * Math.Sin(2 * ph) + 0.18 * Math.Sin(4 * ph)); l[i] += s; r[i] += s; }
        // Blick nach links, Blick nach rechts, Zwinkern
        Glocke(l, r, 1.34, 440, 0.26, 0.16, -0.75); Glocke(l, r, 1.82, 659.26, 0.26, 0.16, 0.75); Glocke(l, r, 2.40, 987.77, 0.15, 0.07, 0); Glocke(l, r, 2.49, 1479.98, 0.17, 0.12, 0);
        // Der Name erscheint: voller Akkord, darueber vier Toene nach oben, zum Schluss winkt das Haustier
        foreach (double f in new[] { 73.42, 146.83, 220.0, 293.66, 369.99 }) Teppich(l, r, 2.72, 3.3, 6.3, 4.4, f, f < 100 ? 0.15 : 0.085);
        double[] m = { 587.33, 739.99, 880, 1174.66 }; for (int i = 0; i < 4; i++) Glocke(l, r, 3.02 + i * 0.14, m[i], 0.22 + i * 0.02, 0.45 + i * 0.12, -0.45 + i * 0.3); Glocke(l, r, 3.86, 1479.98, 0.12, 0.5, 0.5); Glocke(l, r, 4.02, 1760, 0.10, 0.6, 0.6);
        // Etwas Raum
        int[] d = { 5953, 8291, 12127 }; double[] g = { 0.26, 0.21, 0.15 }; for (int k = 0; k < 3; k++) for (int i = d[k]; i < n; i++) { double a = l[i - d[k]], b = r[i - d[k]]; l[i] += b * g[k]; r[i] += a * g[k]; }
        double max = 0.0001; for (int i = 0; i < n; i++) max = Math.Max(max, Math.Max(Math.Abs(l[i]), Math.Abs(r[i]))); double z = lautstaerke / max;
        using (var s = new MemoryStream()) using (var w = new BinaryWriter(s))
        {
            w.Write(0x46464952); w.Write(36 + n * 4); w.Write(0x45564157); w.Write(0x20746D66); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16); w.Write(0x61746164); w.Write(n * 4);
            for (int i = 0; i < n; i++) { double aus = 1 - Weich((double)i / Rate, Laenge - 0.7, Laenge - 0.02); w.Write((short)(l[i] * z * aus * 32767)); w.Write((short)(r[i] * z * aus * 32767)); } w.Flush(); return s.ToArray();
        }
    }

    // Das Fenster nimmt keine Tasten weg und verschwindet von selbst oder mit einem Klick
    class Fenster : Form
    {
        readonly DateTime ab; readonly System.Windows.Forms.Timer uhr = new System.Windows.Forms.Timer(); Bitmap bild;
        public Fenster(DateTime start)
        {
            ab = start; var s = Screen.PrimaryScreen.Bounds; int w = Math.Min(1920, s.Width * 62 / 100), h = w * 462 / 1920; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; BackColor = Color.FromArgb(7, 10, 24); DoubleBuffered = true; Text = "Langblick"; SetBounds(s.X + (s.Width - w) / 2, s.Y + (s.Height - h) / 2, w, h);
            using (var p = new GraphicsPath()) { int d = h / 5; p.AddArc(0, 0, d, d, 180, 90); p.AddArc(w - d, 0, d, d, 270, 90); p.AddArc(w - d, h - d, d, d, 0, 90); p.AddArc(0, h - d, d, d, 90, 90); p.CloseFigure(); Region = new Region(p); }
            Opacity = 0; uhr.Interval = 25; uhr.Tick += delegate { Schritt(); }; uhr.Start(); Click += delegate { Close(); };
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
        void Schritt()
        {
            double t = (DateTime.Now - ab).TotalSeconds; if (t >= Auftakt.Dauer) { uhr.Stop(); Close(); return; }
            try { Bitmap b; Lage.Override(false); try { b = Auftakt.Zeichne(t); } finally { Lage.Override(null); } var alt = bild; bild = b; if (alt != null) alt.Dispose(); Opacity = Math.Min(1, Math.Min(t / 0.25 + 0.05, (Auftakt.Dauer - t) / 0.35)); Invalidate(); } catch (Exception e) { Log.Add("Start", e); uhr.Stop(); Close(); }
        }
        protected override void OnPaint(PaintEventArgs e) { if (bild == null) return; e.Graphics.InterpolationMode = InterpolationMode.Bilinear; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half; e.Graphics.DrawImage(bild, 0, 0, Width, Height); }
        protected override void Dispose(bool d) { if (d) { uhr.Dispose(); if (bild != null) bild.Dispose(); bild = null; } base.Dispose(d); }
    }
    // Wartet kurz auf das Display, damit alle gleichzeitig anfangen
    // Solange die Animation am Monitor laeuft, warten die anderen Fenster
    public static volatile bool Laeuft;
    // 0 aus, 1 leise, 2 normal
    static readonly double[] Hub = { 0, 0.16, 0.42 }; public static readonly string[] Stufen = { Sp.T("ohne Ton", "no sound"), Sp.T("leiser Ton", "quiet sound"), Sp.T("lauter Ton", "loud sound") };
    public static int Laut { get { return !Store.B("AuftaktTon", true) ? 0 : Math.Max(1, Math.Min(2, Store.I("AuftaktLaut", 1))); } set { Store.SetB("AuftaktTon", value > 0); if (value > 0) Store.SetI("AuftaktLaut", value); } }
    static SoundPlayer probe; static int probeNr;
    // Hoerprobe in den Einstellungen, eine neue beendet die alte
    public static void Probe() { int nr = ++probeNr, laut = Laut; if (probe != null) try { probe.Stop(); } catch (Exception) { } if (laut == 0) return; var th = new Thread(delegate() { try { var s = new SoundPlayer(new MemoryStream(Wav(Hub[laut]))); s.Load(); if (nr != probeNr) return; probe = s; s.Play(); } catch (Exception e) { Log.Add("Ton", e); } }); th.IsBackground = true; th.Start(); }
    public static void Start()
    {
        if (!Store.B("Auftakt", true)) return; bool bildAn = Store.B("AuftaktMonitor", true), tonAn = Laut > 0; if (!bildAn && !tonAn) return; Laeuft = bildAn;
        var th = new Thread(delegate()
        {
            try
            {
                SoundPlayer ton = null; if (tonAn) { ton = new SoundPlayer(new MemoryStream(Wav(Hub[Laut]))); ton.Load(); }
                var bis = DateTime.Now.AddSeconds(3.5); while (Auftakt.Beginn == DateTime.MinValue && DateTime.Now < bis) Thread.Sleep(15); if (Game.Running) return;
                var ab = Auftakt.Beginn == DateTime.MinValue ? DateTime.Now : Auftakt.Beginn; if (ton != null) try { ton.Play(); } catch (Exception e) { Log.Add("Ton", e); }
                if (bildAn) using (var f = new Fenster(ab)) Application.Run(f); Laeuft = false; if (ton != null) { Thread.Sleep(Math.Max(0, (int)(Laenge * 1000 - (DateTime.Now - ab).TotalMilliseconds) + 300)); ton.Dispose(); }
            }
            catch (Exception e) { Log.Add("Start", e); } finally { Laeuft = false; }
        }); th.IsBackground = true; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
}
