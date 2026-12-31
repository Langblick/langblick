// Aussehen aller Fenster: Farben, runde Knoepfe, Schiebeschalter, Auswahllisten und Karten. Alles selbst gezeichnet, ohne fremde Bausteine.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Stil
{
    public static Color Grund, Leiste, Karte, Feld, Rand, Akzent, Gold, Text, Leise, Dunkel; public static bool Tag; // Tag: heller Modus. Gold: Akzentfarbe, die auch als Schrift gut lesbar ist
    public static readonly string[] Namen = { Sp.T("Fenster dunkel", "Dark windows"), Sp.T("Fenster hell", "Light windows"), Sp.T("Fenster wie bei Windows", "Same as Windows") };
    static Stil() { Laden(); }
    static bool WindowsHell { get { try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 0)) == 1; } catch (Exception) { return false; } } }
    public static void Laden()
    {
        int w = Store.I("FensterArt", 0); Tag = w == 1 || w == 2 && WindowsHell; Akzent = Color.FromArgb(255, 176, 32); Dunkel = Color.FromArgb(22, 18, 6);
        if (Tag) { Grund = Color.FromArgb(233, 237, 246); Leiste = Color.FromArgb(218, 225, 239); Karte = Color.FromArgb(253, 254, 255); Feld = Color.FromArgb(228, 233, 245); Rand = Color.FromArgb(180, 190, 212); Gold = Color.FromArgb(166, 88, 0); Text = Color.FromArgb(24, 30, 48); Leise = Color.FromArgb(84, 94, 122); }
        else { Grund = Color.FromArgb(15, 19, 33); Leiste = Color.FromArgb(10, 13, 25); Karte = Color.FromArgb(25, 31, 50); Feld = Color.FromArgb(41, 49, 76); Rand = Color.FromArgb(58, 68, 102); Gold = Akzent; Text = Color.FromArgb(240, 243, 252); Leise = Color.FromArgb(160, 170, 198); }
    }
    public static Color Drauf(Color c, int d) { return Heller(c, Tag ? -d : d); }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n); [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
    public static bool Hell(Color c) { return c.R * 0.3 + c.G * 0.59 + c.B * 0.11 > 140; }
    public static Color Heller(Color c, int d) { return Color.FromArgb(Math.Max(0, Math.Min(255, c.R + d)), Math.Max(0, Math.Min(255, c.G + d)), Math.Max(0, Math.Min(255, c.B + d))); }
    public static GraphicsPath Rund(RectangleF r, float d) { var p = new GraphicsPath(); d = Math.Min(d, Math.Min(r.Width, r.Height)); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    public static void Flaeche(Graphics g, RectangleF r, float d, Color f, Color rand, float w) { g.SmoothingMode = SmoothingMode.AntiAlias; r.Inflate(-w / 2 - 0.5f, -w / 2 - 0.5f); using (var p = Rund(r, d)) { using (var b = new SolidBrush(f)) g.FillPath(b, p); if (w > 0) using (var s = new Pen(rand, w)) g.DrawPath(s, p); } }
    public static Color Hinter(Control c) { return c.Parent == null ? Grund : c.Parent.BackColor; }
    public static void Schreib(Graphics g, string t, Font f, Rectangle r, Color c, TextFormatFlags a) { TextRenderer.DrawText(g, t, f, r, c, a | TextFormatFlags.NoPrefix); }
    public static void Pfeil(Graphics g, float x, float y, Color c) { using (var p = new Pen(c, 1.8f)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new[] { new PointF(x - 4.5f, y - 2), new PointF(x, y + 2.5f), new PointF(x + 4.5f, y - 2) }); } }
    public static void Rollen(Control c) { c.HandleCreated += delegate { try { SetWindowTheme(c.Handle, Tag ? "Explorer" : "DarkMode_Explorer", null); } catch (Exception) { } }; }
    // Dunkle Titelleiste, dazu dunkle Listen und Eingabefelder in den kleinen Fenstern
    public static void Fenster(Form f)
    {
        f.HandleCreated += delegate { try { int an = Tag ? 0 : 1; if (DwmSetWindowAttribute(f.Handle, 20, ref an, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref an, 4); } catch (Exception) { } };
        f.ControlAdded += delegate(object o, ControlEventArgs e) { Faerben(e.Control); };
    }
    static void Faerben(Control c) { if (c is TextBox || c is ListBox) { c.BackColor = Feld; c.ForeColor = Text; Rollen(c); var t = c as TextBox; if (t != null) t.BorderStyle = BorderStyle.FixedSingle; else ((ListBox)c).BorderStyle = BorderStyle.FixedSingle; } }

    // Kleine Zeichen fuer das Menue links: Anzeige, Inhalte, Wetter und Muell, Geraete, System
    public static void Zeichen(Graphics g, int i, float x, float y, Color c)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; using (var p = new Pen(c, 1.9f)) using (var b = new SolidBrush(c))
        {
            p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            if (i == 0) { using (var r = Rund(new RectangleF(x, y + 3, 22, 13), 5)) g.DrawPath(p, r); g.DrawLine(p, x + 11, y + 16, x + 11, y + 20); g.DrawLine(p, x + 6, y + 20, x + 16, y + 20); }
            else if (i == 1) { using (var r = Rund(new RectangleF(x + 1, y + 2, 20, 18), 6)) g.DrawPath(p, r); g.FillEllipse(b, x + 5, y + 6, 4, 4); g.DrawLines(p, new[] { new PointF(x + 3, y + 17), new PointF(x + 9, y + 12), new PointF(x + 12, y + 14.5f), new PointF(x + 16, y + 9.5f), new PointF(x + 20, y + 14) }); }
            else if (i == 2) { g.DrawArc(p, x + 9, y + 1, 10, 10, 170, 200); using (var w = new GraphicsPath()) { w.AddArc(x + 1, y + 10, 9, 9, 90, 170); w.AddArc(x + 5, y + 6, 10, 10, 190, 130); w.AddArc(x + 13, y + 11, 8, 8, 260, 190); w.CloseFigure(); g.DrawPath(p, w); } }
            else if (i == 3) { using (var r = Rund(new RectangleF(x + 1, y + 2, 11, 18), 5)) g.DrawPath(p, r); g.DrawLine(p, x + 5, y + 16.5f, x + 8, y + 16.5f); using (var r = Rund(new RectangleF(x + 15, y + 2, 6, 10), 6)) g.DrawPath(p, r); g.DrawLine(p, x + 18, y + 14, x + 18, y + 20); g.DrawLine(p, x + 15.5f, y + 20, x + 20.5f, y + 20); }
            else { for (int k = 0; k < 3; k++) { float yy = y + 4 + k * 7, xx = x + (k == 1 ? 6 : 14); g.DrawLine(p, x + 1, yy, xx - 3, yy); g.DrawLine(p, xx + 3, yy, x + 21, yy); g.DrawEllipse(p, xx - 3, yy - 3, 6, 6); } }
        }
    }
}

// Runder Knopf. Hohe Knoepfe (Karten) bekommen bei Auswahl einen Rahmen statt voller Farbe
class Knopf : Button
{
    bool drauf, zu; public int Art; public bool Gewaehlt; public new event PaintEventHandler Paint; // Art: 0 Knopf, 1 Reiter, 2 Menuepunkt
    public Knopf() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; BackColor = Stil.Feld; ForeColor = Stil.Text; Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { drauf = true; base.OnMouseEnter(e); Invalidate(); } protected override void OnMouseLeave(EventArgs e) { drauf = zu = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { zu = true; base.OnMouseDown(e); Invalidate(); } protected override void OnMouseUp(MouseEventArgs e) { zu = false; base.OnMouseUp(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Stil.Hinter(this)); bool karte = Height >= 90, wahl = BackColor == Stil.Akzent; Color f = BackColor, t = ForeColor; var r = new RectangleF(0, 0, Width, Height);
        if (Art == 1) { if (drauf && !Gewaehlt) Stil.Flaeche(g, r, 14, Stil.Karte, Stil.Karte, 0); t = Gewaehlt ? Stil.Gold : drauf ? Stil.Text : Stil.Leise; if (Gewaehlt) using (var b = new SolidBrush(Stil.Akzent)) using (var p = Stil.Rund(new RectangleF(Width / 2f - 16, Height - 4, 32, 3.5f), 3.5f)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(b, p); } }
        else if (Art == 2) { if (Gewaehlt || drauf) Stil.Flaeche(g, r, 18, Gewaehlt ? Stil.Karte : Stil.Drauf(Stil.Leiste, 8), Stil.Karte, 0); if (Gewaehlt) using (var b = new SolidBrush(Stil.Akzent)) using (var p = Stil.Rund(new RectangleF(0, Height / 2f - 14, 4, 28), 4)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(b, p); } }
        else
        {
            if (karte && wahl) { f = Stil.Feld; t = Stil.Text; } if (Stil.Tag && f == Stil.Feld && Stil.Hinter(this) != Stil.Karte) f = Stil.Karte; if (!Enabled) { f = Color.FromArgb((f.R + Stil.Karte.R) / 2, (f.G + Stil.Karte.G) / 2, (f.B + Stil.Karte.B) / 2); t = Stil.Leise; } else { if (wahl && !karte) t = Stil.Dunkel; if (zu) f = Stil.Drauf(f, -10); else if (drauf) f = Stil.Drauf(f, 12); }
            Stil.Flaeche(g, r, karte ? 22 : 15, f, wahl && karte ? Stil.Akzent : Focused && ShowFocusCues ? Stil.Akzent : f, wahl && karte ? 3 : Focused && ShowFocusCues ? 2 : 0);
        }
        if (Image != null) g.DrawImage(Image, ImageAlign == ContentAlignment.TopCenter ? (Width - Image.Width) / 2 : ImageAlign == ContentAlignment.MiddleLeft ? 10 : (Width - Image.Width) / 2, ImageAlign == ContentAlignment.TopCenter ? 10 : (Height - Image.Height) / 2, Image.Width, Image.Height);
        if (Text != "")
        {
            var z = new Rectangle(Padding.Left + 5, Padding.Top + 2, Width - Padding.Horizontal - 10, Height - Padding.Vertical - 4); var fl = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak; if (TextAlign == ContentAlignment.TopLeft || TextAlign == ContentAlignment.MiddleLeft) fl = TextFormatFlags.Left | TextFormatFlags.WordBreak;
            int h = TextRenderer.MeasureText(g, Text, Font, new Size(z.Width, 9999), fl | TextFormatFlags.NoPrefix).Height; if (TextAlign == ContentAlignment.BottomCenter) z = new Rectangle(z.X, z.Bottom - h - 6, z.Width, h); else if (TextAlign != ContentAlignment.TopLeft) z = new Rectangle(z.X, z.Y + (z.Height - h) / 2, z.Width, h + 2); Stil.Schreib(g, Text, Font, z, t, fl);
        }
        if (Paint != null) Paint(this, e);
    }
}

// Schiebeschalter statt Haekchen
class Schalter : CheckBox
{
    public const int Platz = 46; bool drauf; public Schalter() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { drauf = true; base.OnMouseEnter(e); Invalidate(); } protected override void OnMouseLeave(EventArgs e) { drauf = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Stil.Hinter(this)); g.SmoothingMode = SmoothingMode.AntiAlias; float y = (Height - 20) / 2f; var f = Checked ? Stil.Akzent : Stil.Rand; if (drauf) f = Stil.Drauf(f, 14); if (!Enabled) f = Stil.Feld;
        using (var p = Stil.Rund(new RectangleF(1, y, 36, 20), 20)) { using (var b = new SolidBrush(f)) g.FillPath(b, p); if (Focused && ShowFocusCues) using (var s = new Pen(Stil.Text, 1.5f)) g.DrawPath(s, p); } using (var b = new SolidBrush(Checked || Stil.Tag ? Color.White : Stil.Heller(Stil.Leise, 30))) g.FillEllipse(b, Checked ? 19.5f : 3.5f, y + 2.5f, 15, 15);
        Stil.Schreib(g, Text, Font, new Rectangle(Platz - 2, 0, Width - Platz + 2, Height), Enabled ? Stil.Text : Stil.Leise, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }
}

class Liste : ComboBox
{
    public Liste() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = 24; FlatStyle = FlatStyle.Flat; BackColor = Stil.Feld; ForeColor = Stil.Text; Cursor = Cursors.Hand; Stil.Rollen(this); }
    // Das Mausrad soll nichts verstellen, solange die Liste zu ist
    protected override void OnMouseWheel(MouseEventArgs e) { var h = e as HandledMouseEventArgs; if (h != null && !DroppedDown) { h.Handled = true; return; } base.OnMouseWheel(e); }
    protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); } protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); } protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); } protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return; bool an = (e.State & DrawItemState.Selected) != 0; using (var b = new SolidBrush(an ? Stil.Akzent : Stil.Feld)) e.Graphics.FillRectangle(b, e.Bounds); var r = e.Bounds; r.X += 8; r.Width -= 10; Stil.Schreib(e.Graphics, GetItemText(Items[e.Index]), Font, r, an ? Stil.Dunkel : Stil.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Stil.Hinter(this)); Stil.Flaeche(g, new RectangleF(0, 0, Width, Height), 13, Stil.Feld, Focused ? Stil.Akzent : Stil.Feld, Focused ? 1.5f : 0); Stil.Pfeil(g, Width - 16, Height / 2f, Enabled ? Stil.Text : Stil.Leise);
        Stil.Schreib(g, SelectedIndex < 0 ? "" : GetItemText(Items[SelectedIndex]), Font, new Rectangle(8, 0, Width - 34, Height), Enabled ? Stil.Text : Stil.Leise, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

class Datum : DateTimePicker
{
    public Datum() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); CalendarMonthBackground = Stil.Feld; CalendarForeColor = Stil.Text; }
    protected override void OnValueChanged(EventArgs e) { base.OnValueChanged(e); Invalidate(); } protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Stil.Hinter(this)); Stil.Flaeche(g, new RectangleF(0, 0, Width, Height), 13, Enabled ? Stil.Feld : Stil.Karte, Enabled ? Stil.Feld : Stil.Rand, 1); var c = Enabled ? Stil.Text : Stil.Leise; string t = Format == DateTimePickerFormat.Custom ? Value.ToString(CustomFormat, Sp.Kultur) : Value.ToString("d", Sp.Kultur); Stil.Schreib(g, t, Font, new Rectangle(8, 0, Width - 34, Height), c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        float x = Width - 25, y = Height / 2f - 7; using (var p = new Pen(c, 1.5f)) { using (var r = Stil.Rund(new RectangleF(x, y + 1, 14, 13), 4)) g.DrawPath(p, r); g.DrawLine(p, x, y + 5.5f, x + 14, y + 5.5f); g.DrawLine(p, x + 4, y - 1, x + 4, y + 2.5f); g.DrawLine(p, x + 10, y - 1, x + 10, y + 2.5f); }
    }
}

// Schieberegler fuer die Helligkeit
class Regler : Control
{
    public int Minimum = 0, Maximum = 10; int wert; public event EventHandler ValueChanged; public int Value { get { return wert; } set { int v = Math.Max(Minimum, Math.Min(Maximum, value)); if (v == wert) return; wert = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } }
    public Regler() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; }
    void Hin(int x) { Value = Minimum + (int)Math.Round((x - 12.0) / Math.Max(1, Width - 24) * (Maximum - Minimum)); }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); Hin(e.X); base.OnMouseDown(e); } protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Hin(e.X); base.OnMouseMove(e); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); } protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left) Value--; else if (e.KeyCode == Keys.Right) Value++; base.OnKeyDown(e); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); } protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Stil.Hinter(this)); g.SmoothingMode = SmoothingMode.AntiAlias; float y = Height / 2f, x = 12 + (Width - 24f) * (wert - Minimum) / Math.Max(1, Maximum - Minimum); using (var p = Stil.Rund(new RectangleF(8, y - 3, Width - 16, 6), 6)) using (var b = new SolidBrush(Stil.Rand)) g.FillPath(b, p); using (var p = Stil.Rund(new RectangleF(8, y - 3, Math.Max(6, x - 8), 6), 6)) using (var b = new SolidBrush(Stil.Akzent)) g.FillPath(b, p);
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x - 9, y - 9, 18, 18); using (var s = new Pen(Stil.Akzent, Focused ? 4 : 3)) g.DrawEllipse(s, x - 8, y - 8, 16, 16);
    }
}

// Eine Seite mit runden Karten. Jede Ueberschrift beginnt eine neue Karte
class Blatt : Panel
{
    readonly List<Rectangle> karten = new List<Rectangle>(); readonly HashSet<Control> felder = new HashSet<Control>(); public const int Innen = 18;
    public Blatt() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); BackColor = Stil.Karte; }
    static bool Titel(Control c) { return c is Label && c.Font.Bold && c.Font.Size > 20; }
    public void Ordnen(Font titel)
    {
        var alle = Controls.Cast<Control>().OrderBy(delegate(Control c) { return c.Top; }).ToList(); var koepfe = alle.Where(Titel).Select(delegate(Control c) { return c.Top; }).Distinct().ToList(); int y = 0;
        for (int i = koepfe.Count > 0 && alle.Any(delegate(Control c) { return c.Top < koepfe[0] - 2; }) || koepfe.Count == 0 ? -1 : 0; i < koepfe.Count; i++)
        {
            int lo = i < 0 ? 0 : koepfe[i], hi = i + 1 < koepfe.Count ? koepfe[i + 1] : 99999; var teil = alle.Where(delegate(Control c) { return !fertig.Contains(c) && (i < 0 || c.Top >= lo - 2) && c.Top < hi - 2; }).ToList(); if (teil.Count == 0) continue; foreach (var c in teil) fertig.Add(c);
            int oben = teil.Min(delegate(Control c) { return c.Top; }), unten = teil.Max(delegate(Control c) { return c.Bottom; }), dy = y + 12 - oben; foreach (var c in teil) { c.Top += dy; c.Left += Innen; if (Titel(c)) { c.Font = titel; c.ForeColor = Stil.Text; } } karten.Add(new Rectangle(0, y, Width, unten - oben + 26)); y += unten - oben + 26 + 10;
        }
        foreach (Control c in Controls) { var t = c as TextBox; if (t == null) continue; int h = t.Height; t.BorderStyle = BorderStyle.None; if (t.Multiline) t.SetBounds(t.Left + 6, t.Top + 5, t.Width - 12, h - 10); else t.SetBounds(t.Left + 8, t.Top + 5, t.Width - 16, 20); t.BackColor = Stil.Feld; t.ForeColor = Stil.Text; Stil.Rollen(t); felder.Add(t); }
        Hoehe = y - 10; if (Hoehe > Height) { AutoScroll = true; Stil.Rollen(this); }
    }
    readonly HashSet<Control> fertig = new HashSet<Control>(); public int Hoehe;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Stil.Grund); int s = AutoScrollPosition.Y; foreach (var k in karten) Stil.Flaeche(g, new RectangleF(k.X, k.Y + s, k.Width, k.Height), 24, Stil.Karte, Stil.Karte, 0);
        foreach (var t in felder) if (t.Visible) Stil.Flaeche(g, new RectangleF(t.Left - 8, t.Top - 5, t.Width + 16, t.Height + 10), 13, Stil.Feld, Stil.Feld, 0);
    }
}
