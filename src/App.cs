using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
[assembly:AssemblyTitle("Theme Maker")]
[assembly:AssemblyProduct("Theme Maker")]
[assembly:AssemblyCompany("Crisp")]
[assembly:AssemblyDescription("Makes Vencord themes from pictures")]
[assembly:AssemblyVersion("1.3.0.0")]
class Canvas : Panel
{
    public Canvas()
    {
        DoubleBuffered = true;
    }
}
partial class App : Form
{
    static readonly string[] LookNames = {"Midnight", "Graphite", "OLED Black", "Ocean", "Light"};
    static readonly string[][] Looks = {new[]{"#0f1117", "#171a23", "#222633", "#f2f4f8", "#8b93a7"}, new[]{"#161616", "#1f1f1f", "#2b2b2b", "#f4f4f4", "#999999"}, new[]{"#000000", "#0b0b0d", "#17171b", "#ffffff", "#85858f"}, new[]{"#08151f", "#0d2130", "#153246", "#eaf6ff", "#7fa6bf"}, new[]{"#f3f4f8", "#ffffff", "#e8eaf1", "#171a23", "#6b7286"}};
    static readonly string[] Highlights = {"#6366f1", "#3b82f6", "#14b8a6", "#22c55e", "#f59e0b", "#ef4444", "#ec4899", "#a855f7"};
    Color Bg, Side, Card, Ink, Muted, Highlight;
    int look = 0, high = 0, page = 0, fit = 0;
    int animation = 0, second = 5, font = 0;
    bool[] target = {true, true, true, false};
    int[] effectValues = {40, 50, 0, 40};
    static readonly string[] Anims = {"Off", "Rainbow", "Two colours", "Pulse"}, Targets = {"Background glow", "Selected channel", "Profile panel", "Message box"}, Fx = {"Animation speed", "Colour glow strength", "Photo blur", "Corner roundness"}, Fonts = {"Discord default", "Segoe UI", "Consolas", "Comic Sans MS"};
    Rectangle AnimationButton(int i)
    {
        return new Rectangle(206 + i * 214, 100, 206, 36);
    }
    Rectangle TargetButton(int i)
    {
        return new Rectangle(206 + i * 214, 174, 206, 36);
    }
    Rectangle EffectSlider(int i)
    {
        return new Rectangle(206 + (i % 2) * 436, 330 + (i / 2) * 66, 412, 10);
    }
    Rectangle FontButton(int i)
    {
        return new Rectangle(206 + i * 214, 466, 206, 36);
    }
    static string Prefs()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThemeMaker", "settings.txt");
    }
    static Color FromHex(string h)
    {
        return ColorTranslator.FromHtml(h);
    }
    void Apply()
    {
        var l = Looks[look];
        Bg = FromHex(l[0]);
        Side = FromHex(l[1]);
        Card = FromHex(l[2]);
        Ink = FromHex(l[3]);
        Muted = FromHex(l[4]);
        Highlight = FromHex(Highlights[high]);
        BackColor = Bg;

        foreach (var t in new[] {photo, folder, name})
        {
            t.BackColor = Card;
            t.ForeColor = Ink;
        }
        status.BackColor = Bg;
        status.ForeColor = Muted;
        preview.BackColor = Card;
        c.Invalidate();
    }
    void SavePrefs()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Prefs()));
            File.WriteAllText(Prefs(), look + " " + high);
        }
        catch {}
    }
    void ShowPage(int p)
    {
        StopRename();
        confirmDelete = "";

        if (p != page) status.Text = ""; // messages belong to the page they appeared on

        paletteOpen = false;

        page = p;
        photo.Visible = folder.Visible = name.Visible = p == 0;
        status.Visible = p != 1;
        preview.Visible = p == 0 && preview.Image != null;
        c.Invalidate();
    }
    Rectangle Nav(int i)
    {
        int[] slot = { 0, 3, 1, 2 };
        return new Rectangle(14, 92 + slot[i] * 52, 152, 42);
    }
    Rectangle Fit(int i)
    {
        return new Rectangle(206 + i * 134, 388, 128, 34);
    }
    Rectangle LookCard(int i)
    {
        return new Rectangle(214 + i * 168, 140, 152, 104);
    }
    Rectangle HighlightDot(int i)
    {
        return new Rectangle(214 + i * 56, 322, 40, 40);
    }
    Color accent = Color.FromArgb(255, 45, 149);
    float hue = 331, saturation = 0.82f, brightness = 1f;
    int dark = 60;
    TextBox photo, folder, name;
    Label status; // a label, so it can't be clicked into or typed in
    Canvas c = new Canvas();
    PictureBox preview = new PictureBox();
    string hover = "", held = "";
    Point grab;
    Rectangle closeButton = new Rectangle(1038, 12, 32, 32), minimizeButton = new Rectangle(1000, 12, 32, 32), photoBrowse = new Rectangle(954, 97, 100, 36), folderBrowse = new Rectangle(954, 167, 100, 36),
    shadeSquare = new Rectangle(636, 310, 280, 120), hueBar = new Rectangle(636, 442, 280, 16), darknessBar = new Rectangle(206, 478, 396, 10), createButton = new Rectangle(206, 536, 848, 50);
    static readonly string[] Swatches = {"#ff2d95", "#ff3b5c", "#ff8a00", "#ffd000", "#2ee66b", "#00d9ff", "#3d7bff", "#a64dff"};
    static void Fill(Graphics g, Rectangle r, int d, Color col)
    {
        using (var b = new SolidBrush(col)) Fill(g, r, d, b);
    }
    Rectangle Swatch(int i)
    {
        return new Rectangle(932 + (i % 4) * 31, 310 + (i / 4) * 33, 26, 27);
    }
    TextBox Box(int x, int y, int w)
    {
        var t = new TextBox {Left = x, Top = y, Width = w, BorderStyle = BorderStyle.None, BackColor = Card, ForeColor = Ink, Font = new Font("Segoe UI", 10f)};
        c.Controls.Add(t);
        return t;
    }
    App()
    {
        Text = "Theme Maker by Crisp";

        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch {} ClientSize = new Size(1084, 610);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Bg;

        using (var p = Round(new Rectangle(0, 0, 1084, 610), 16)) Region = new Region(p);

        c.Dock = DockStyle.Fill;
        Controls.Add(c);
        c.Paint += Draw;
        photo = Box(648, 106, 280);
        folder = Box(648, 176, 280);
        name = Box(648, 246, 394);
        status = new Label { Left = 206, Top = 508, Width = 848, Height = 22, Font = new Font("Segoe UI", 10f), UseMnemonic = false };
        c.Controls.Add(status);
        status.Text = "Pick a picture to start.";
        folder.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vencord", "themes");
        name.Text = "My Theme";
        preview.SetBounds(214, 108, 380, 244);
        preview.SizeMode = PictureBoxSizeMode.StretchImage;
        preview.Visible = false;
        c.Controls.Add(preview);
        preview.Paint += (s, e) => { if (preview.Image != null) DrawPreview(s, e); };

        try
        {
            var v = File.ReadAllText(Prefs()).Split(new char[] {' '});
            look = Math.Min(4, Math.Max(0, int.Parse(v[0])));
            high = Math.Min(7, Math.Max(0, int.Parse(v[1])));
        }
        catch {}

        Apply();
        photo.TextChanged += (s, e) =>
        {
            var old = preview.Image;

            try
            {
                var bytes = File.ReadAllBytes(Clean(photo.Text));
                preview.Image = Image.FromStream(new MemoryStream(bytes));
                status.Text = preview.Image.Width + " × " + preview.Image.Height + (IsGif(bytes) ? (bytes.Length > 8000000 ? "  GIF (very big, Discord may lag)" : "  GIF, will stay animated") : (preview.Image.Width < 1600 ? "  (small, may look blurry)" : "  (good size)"));
            }
            catch
            {
                preview.Image = null;
                status.Text = "Can't open that picture.";
            }

            preview.Visible = page == 0 && preview.Image != null;

            if (old != null) old.Dispose();

            c.Invalidate();
        };
        DragEventHandler enter = (s, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        };
        DragEventHandler drop = (s, e) =>
        {
            var f = e.Data.GetData(DataFormats.FileDrop) as string[];

            if (f != null && f.Length > 0) photo.Text = f[0];
        };
        c.AllowDrop = true;
        c.DragEnter += enter;
        c.DragDrop += drop;
        preview.AllowDrop = true;
        preview.DragEnter += enter;
        preview.DragDrop += drop;
        c.MouseDown += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;

            held = Hit(e.Location);
            grab = e.Location;
            Track(e.Location);
        };
        c.MouseUp += (s, e) =>
        {
            var h = held;
            held = "";

            if (h != "" && h == Hit(e.Location)) Click_(h, e.Location);
        };
        c.MouseMove += (s, e) =>
        {
            var h = Hit(e.Location);
            c.Cursor = (h == "" || h == "bar") ? Cursors.Default : Cursors.Hand;

            if (h != hover)
            {
                hover = h;
                c.Invalidate();
            }

            if (held == "bar") Location = new Point(Location.X + e.X - grab.X, Location.Y + e.Y - grab.Y);
            else Track(e.Location);
        };
    }
    [STAThread] static void Main(string[] a)
    {
        Application.EnableVisualStyles();
        var f = new App();

        // dropping a picture onto ThemeMaker.exe passes its path here
        if (a.Length > 0 && File.Exists(a[0])) f.photo.Text = a[0];

        // bring back the options used last time, and save them on exit
        f.LoadLast();
        f.FormClosing += (s, e) => f.SaveLast();

        Application.Run(f);
    }
}

