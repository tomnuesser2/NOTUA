// NOTUA Installer: eigenes Fenster im NOTUA-Look. Entpackt die eingebettete NSIS-Nutzlast und installiert sie still (/S).
// Nur C# 5 Syntax (csc auf dem GitHub-Windows-Runner).
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("NOTUA Installer")]
[assembly: AssemblyProduct("NOTUA")]
[assembly: AssemblyCompany("Tom Nüßer")]
[assembly: AssemblyVersion("1.0.0.0")]

class InstallerForm : Form
{
    const int W = 460, H = 320;
    static readonly Color Bg = ColorTranslator.FromHtml("#F4F4F6");
    static readonly Color Ink = ColorTranslator.FromHtml("#1D1E22");
    static readonly Color Muted = ColorTranslator.FromHtml("#6B6E78");
    static readonly Color Dark = ColorTranslator.FromHtml("#2B2D33");
    static readonly Color Blue = ColorTranslator.FromHtml("#9AA8DA");
    static readonly Color Line = ColorTranslator.FromHtml("#DCDDE2");

    enum Stage { Welcome, Installing, Done, Error }
    Stage stage = Stage.Welcome;
    string errorText = "";
    float anim = 0f;
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    Rectangle btnMain = new Rectangle(W / 2 - 100, 232, 200, 42);
    Rectangle btnClose = new Rectangle(W - 40, 10, 30, 28);
    bool hoverMain, hoverClose;
    Point dragStart; bool dragging;
    string exePath;

    public InstallerForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(W, H);
        Text = "NOTUA installieren";
        DoubleBuffered = true;
        BackColor = Bg;
        ShowInTaskbar = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Region = new Region(Round(new Rectangle(0, 0, W, H), 18));
        timer.Interval = 30;
        timer.Tick += delegate { anim += 0.04f; if (anim > 1000f) anim = 0f; if (stage == Stage.Installing) Invalidate(); };
        timer.Start();
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    static GraphicsPath Round(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath(); int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Bg);
        using (Pen p = new Pen(Line)) g.DrawPath(p, Round(new Rectangle(0, 0, W - 1, H - 1), 18));

        // Schließen-Kreuz
        using (Pen p = new Pen(hoverClose ? Ink : Muted, 1.6f))
        {
            int cx = btnClose.X + 15, cy = btnClose.Y + 14;
            g.DrawLine(p, cx - 5, cy - 5, cx + 5, cy + 5); g.DrawLine(p, cx - 5, cy + 5, cx + 5, cy - 5);
        }

        // Logo: dunkler Kreis, hellblaues N
        Rectangle logo = new Rectangle(W / 2 - 36, 34, 72, 72);
        using (SolidBrush b = new SolidBrush(Dark)) g.FillEllipse(b, logo);
        using (Font f = new Font("Segoe UI", 30, FontStyle.Bold, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(Blue))
        {
            StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
            g.DrawString("N", f, b, new RectangleF(logo.X, logo.Y - 1, logo.Width, logo.Height), sf);
        }

        string title, sub, btn = null;
        switch (stage)
        {
            case Stage.Welcome: title = "NOTUA"; sub = "Deine Ideen, Boards und Pläne an einem Ort.\nKostenlos, direkt auf deinem Rechner."; btn = "Installieren"; break;
            case Stage.Installing: title = "Wird installiert …"; sub = "Das dauert nur einen Moment."; break;
            case Stage.Done: title = "Fertig"; sub = "NOTUA ist installiert."; btn = "NOTUA öffnen"; break;
            default: title = "Das hat nicht geklappt"; sub = errorText; btn = "Schließen"; break;
        }
        using (Font f = new Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(Ink))
        {
            StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center;
            g.DrawString(title, f, b, new RectangleF(0, 120, W, 34), sf);
        }
        using (Font f = new Font("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(Muted))
        {
            StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center;
            g.DrawString(sub, f, b, new RectangleF(24, 160, W - 48, 60), sf);
        }

        if (stage == Stage.Installing)
        {
            Rectangle bar = new Rectangle(60, 244, W - 120, 8);
            using (GraphicsPath gp = Round(bar, 4)) using (SolidBrush b = new SolidBrush(Line)) g.FillPath(b, gp);
            float seg = bar.Width * 0.35f;
            float t = (float)((Math.Sin(anim * 1.6) + 1) / 2);
            float x = bar.X + (bar.Width - seg) * t;
            Region old = g.Clip;
            g.SetClip(Round(bar, 4));
            using (SolidBrush b = new SolidBrush(Dark)) g.FillRectangle(b, x, bar.Y, seg, bar.Height);
            g.Clip = old;
        }
        else if (btn != null)
        {
            using (GraphicsPath gp = Round(btnMain, 12))
            using (SolidBrush b = new SolidBrush(hoverMain ? ColorTranslator.FromHtml("#3A3D45") : Dark)) g.FillPath(b, gp);
            using (Font f = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                g.DrawString(btn, f, b, btnMain, sf);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool hm = btnMain.Contains(e.Location) && (stage != Stage.Installing);
        bool hc = btnClose.Contains(e.Location);
        if (hm != hoverMain || hc != hoverClose) { hoverMain = hm; hoverClose = hc; Cursor = (hm || hc) ? Cursors.Hand : Cursors.Default; Invalidate(); }
        if (dragging) Location = new Point(Location.X + e.X - dragStart.X, Location.Y + e.Y - dragStart.Y);
        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        if (btnClose.Contains(e.Location)) { if (stage != Stage.Installing) Close(); return; }
        if (btnMain.Contains(e.Location) && stage != Stage.Installing)
        {
            if (stage == Stage.Welcome) StartInstall();
            else if (stage == Stage.Done) { LaunchApp(); Close(); }
            else Close();
            return;
        }
        dragging = true; dragStart = e.Location;
    }

    protected override void OnMouseUp(MouseEventArgs e) { dragging = false; base.OnMouseUp(e); }

    void StartInstall()
    {
        stage = Stage.Installing; hoverMain = false; Cursor = Cursors.Default; Invalidate();
        Thread th = new Thread(DoInstall); th.IsBackground = true; th.Start();
    }

    void DoInstall()
    {
        string err = null;
        try
        {
            string tmp = Path.Combine(Path.GetTempPath(), "notua-setup-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            string payload = Path.Combine(tmp, "NOTUA-Payload.exe");
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload.exe"))
            {
                if (s == null) throw new Exception("Installationsdaten fehlen in dieser Datei.");
                using (FileStream f = File.Create(payload)) s.CopyTo(f);
            }
            ProcessStartInfo psi = new ProcessStartInfo(payload, "/S");
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            using (Process p = Process.Start(psi))
            {
                p.WaitForExit();
                if (p.ExitCode != 0) throw new Exception("Der Installer meldete Fehlercode " + p.ExitCode + ".");
            }
            try { Directory.Delete(tmp, true); } catch { }
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            exePath = Path.Combine(local, Path.Combine("Programs", Path.Combine("NOTUA", "NOTUA.exe")));
            if (!File.Exists(exePath)) exePath = null;
        }
        catch (Exception ex) { err = ex.Message; }
        BeginInvoke((MethodInvoker)delegate
        {
            if (err == null) stage = Stage.Done; else { stage = Stage.Error; errorText = err; }
            Invalidate();
        });
    }

    void LaunchApp()
    {
        try { if (exePath != null) Process.Start(exePath); } catch { }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new InstallerForm());
    }
}
