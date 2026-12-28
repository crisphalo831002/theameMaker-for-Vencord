using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// Everything the window paints.
partial class App
{
    void Draw(object s, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.Clear(Bg);

        using (var b = new SolidBrush(Side)) g.FillRectangle(b, 0, 0, 180, 610);

        var mid = new StringFormat {Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center};

        using (var f = new Font("Segoe UI", 9.5f)) using (var bold = new Font("Segoe UI", 10.5f, FontStyle.Bold)) using (var big = new Font("Segoe UI", 17f, FontStyle.Bold))
                    using (var dim = new SolidBrush(Muted)) using (var fg = new SolidBrush(Ink))
                        {
                            Fill(g, new Rectangle(18, 22, 34, 34), 10, Highlight);
                            g.DrawString("T", big, Brushes.White, new Rectangle(18, 22, 34, 34), mid);
                            g.DrawString("Theme Maker", bold, fg, 60, 22);
                            g.DrawString("by Crisp", f, dim, 60, 40);
                            string[] nav = { "Create", "Settings", "Effects", "Library" };

                            for (int i = 0; i < 4; i++)
                            {
                                var r = Nav(i);

                                if (page == i || hover == "n" + i) Fill(g, r, 10, Card);

                                if (page == i) Fill(g, new Rectangle(r.X, r.Y + 10, 4, 22), 2, Highlight);

                                g.DrawString(nav[i], bold, page == i ? fg : dim, r.X + 18, r.Y + 11);
                            }

                            g.DrawString(page == 0 ? "New theme" : (page == 3 ? "Library" : page == 2 ? "Effects" : "App settings"), big, fg, 204, 20);

                            if (hover == "min") Fill(g, minimizeButton, 8, Card);

                            if (hover == "close") Fill(g, closeButton, 8, Color.FromArgb(232, 60, 80));

                            using (var pen = new Pen(Ink, 1.6f))
                            {
                                g.DrawLine(pen, 1010, 28, 1022, 28);
                                g.DrawLine(pen, 1048, 22, 1060, 34);
                                g.DrawLine(pen, 1060, 22, 1048, 34);
                            }

                            DrawExtra(g);

            if (page == 3) return;

            if (page == 1)
                            {
                                g.DrawString("APP LOOK", f, dim, 212, 110);

                                for (int i = 0; i < 5; i++)
                                {
                                    var r = LookCard(i);
                                    var l = Looks[i];
                                    Fill(g, r, 12, FromHex(l[0]));
                                    Fill(g, new Rectangle(r.X + 10, r.Y + 10, 34, 58), 6, FromHex(l[1]));
                                    Fill(g, new Rectangle(r.X + 52, r.Y + 10, 90, 24), 6, FromHex(l[2]));
                                    Fill(g, new Rectangle(r.X + 52, r.Y + 44, 90, 24), 6, Highlight);

                                    using (var b = new SolidBrush(FromHex(l[3]))) g.DrawString(LookNames[i], f, b, r.X + 10, r.Y + 76);

                                    using (var pen = new Pen(look == i ? Highlight : Card, look == i ? 3 : 1)) using (var p = Round(r, 12)) g.DrawPath(pen, p);
                                }

                                g.DrawString("APP HIGHLIGHT COLOUR", f, dim, 212, 288);

                                for (int i = 0; i < 8; i++)
                                {
                                    var r = HighlightDot(i);

                                    using (var b = new SolidBrush(FromHex(Highlights[i]))) g.FillEllipse(b, r);

                                    if (high == i) using (var pen = new Pen(Ink, 3)) g.DrawEllipse(pen, Rectangle.Inflate(r, 4, 4));
                                }

                                return;
                            }

                            if (page == 2)
                            {
                                Action<Rectangle, string, bool> pill = (r, t, on) =>
                                {
                                    Fill(g, r, 10, on ? Highlight : Card);
                                    g.DrawString(t, f, on ? Brushes.White : fg, r, mid);
                                };
                                g.DrawString("ANIMATION", f, dim, 204, 76);
                                g.DrawString("WHAT CHANGES COLOUR (pick any)", f, dim, 204, 150);
                                g.DrawString("SECOND COLOUR (for Two colours; the first is your accent)", f, dim, 204, 224);
                                g.DrawString("TEXT FONT", f, dim, 204, 442);

                                for (int i = 0; i < 4; i++)
                                {
                                    pill(AnimationButton(i), Anims[i], animation == i);
                                    pill(TargetButton(i), Targets[i], target[i]);
                                    pill(FontButton(i), Fonts[i], font == i);
                                    var r = EffectSlider(i);
                                    g.DrawString(Fx[i] + "  " + effectValues[i] + "%", f, dim, r.X - 2, r.Y - 28);
                                    Fill(g, r, 5, Card);
                                    int wd = Math.Max(10, effectValues[i] * r.Width / 100);
                                    Fill(g, new Rectangle(r.X, r.Y, wd, 10), 5, Highlight);
                                    g.FillEllipse(Brushes.White, r.X + wd - 10, r.Y - 5, 20, 20);
                                }

                                for (int i = 0; i < 8; i++)
                                {
                                    var r = SecondSwatch(i);

                                    using (var b = new SolidBrush(FromHex(Swatches[i]))) g.FillEllipse(b, r);

                                    if (second == i) using (var pen = new Pen(Ink, 3)) g.DrawEllipse(pen, Rectangle.Inflate(r, 3, 3));
                                }

                                Fill(g, createButton, 12, hover == "make" ? ControlPaint.Light(Highlight, 0.2f) : Highlight);
                                g.DrawString("Create theme", bold, Brushes.White, createButton, mid);
                                return;
                            }

                            var drop = new Rectangle(206, 100, 396, 260);
                            Fill(g, drop, 14, Card);

                            if (!preview.Visible) g.DrawString("Drop a picture here", bold, dim, drop, mid);

                            string[] labels = {"PHOTO", "SAVE THEMES TO", "THEME NAME", "DISCORD ACCENT COLOUR"};
                            int[] ys = {76, 146, 216, 286};

                            for (int i = 0; i < 4; i++) g.DrawString(labels[i], f, dim, 634, ys[i]);

                            Fill(g, new Rectangle(636, 97, 310, 36), 10, Card);
                            Fill(g, new Rectangle(636, 167, 310, 36), 10, Card);
                            Fill(g, new Rectangle(636, 237, 418, 36), 10, Card);

                            foreach (var r in new[] {photoBrowse, folderBrowse})
                            {
                                bool on = hover == (r == photoBrowse ? "photo" : "folder");
                                Fill(g, r, 10, on ? Highlight : Card);
                                g.DrawString("Browse", bold, on ? Brushes.White : fg, r, mid);
                            }

                            using (var b = new LinearGradientBrush(shadeSquare, Color.White, FromHsv(hue, 1, 1), 0f)) g.FillRectangle(b, shadeSquare);

                            using (var b = new LinearGradientBrush(shadeSquare, Color.Transparent, Color.Black, 90f)) g.FillRectangle(b, shadeSquare);

                            for (int x = 0; x < hueBar.Width; x++) using (var pen = new Pen(FromHsv(x * 359f / hueBar.Width, 1, 1))) g.DrawLine(pen, hueBar.X + x, hueBar.Y, hueBar.X + x, hueBar.Bottom);

                            using (var pen = new Pen(Color.White, 3))
                            {
                                g.DrawEllipse(pen, shadeSquare.X + saturation * shadeSquare.Width - 7, shadeSquare.Y + (1 - brightness)*shadeSquare.Height - 7, 14, 14);
                                g.DrawEllipse(pen, hueBar.X + hue / 360f * hueBar.Width - 9, hueBar.Y - 1, 18, 18);
                            }

                            for (int i = 0; i < 8; i++)
                            {
                                var r = Swatch(i);
                                Fill(g, r, 8, FromHex(Swatches[i]));

                                if (hover == "s" + i) using (var pen = new Pen(Ink, 2)) using (var p = Round(r, 8)) g.DrawPath(pen, p);
                            }

                            Fill(g, new Rectangle(932, 388, 122, 42), 10, accent);
                            g.DrawString(Hex(accent, 1).ToUpper(), bold, accent.GetBrightness() > 0.6f ? Brushes.Black : Brushes.White, new Rectangle(932, 388, 122, 42), mid);
                            g.DrawString("PHOTO FIT", f, dim, 204, 366);
                            string[] fits = {"Whole photo", "Fill screen", "Stretch"};

                            for (int i = 0; i < 3; i++)
                            {
                                var r = Fit(i);
                                Fill(g, r, 9, fit == i ? Highlight : Card);
                                g.DrawString(fits[i], f, fit == i ? Brushes.White : fg, r, mid);
                            }

                            g.DrawString("BACKGROUND DARKNESS  " + dark + "%", f, dim, 204, 448);
                            Fill(g, darknessBar, 5, Card);
                            int w = Math.Max(10, (dark - 20) * darknessBar.Width / 65);
                            Fill(g, new Rectangle(darknessBar.X, darknessBar.Y, w, 10), 5, Highlight);
                            g.FillEllipse(Brushes.White, darknessBar.X + w - 10, darknessBar.Y - 5, 20, 20);
                            Fill(g, createButton, 12, hover == "make" ? ControlPaint.Light(Highlight, 0.2f) : Highlight);
                            g.DrawString("Create theme", bold, Brushes.White, createButton, mid);
                        }
    }

    static GraphicsPath Round(Rectangle r, int d)
    {
        var p = new GraphicsPath();
        d *= 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Fill(Graphics g, Rectangle r, int d, Brush b)
    {
        using (var p = Round(r, d)) g.FillPath(b, p);
    }

    static Color FromHsv(float h, float s, float v)
    {
        Func<int, int> f = n =>
        {
            float k = (n + h / 60f) % 6;
            return (int)(255 * (v - v * s * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k)))));
        };
        return Color.FromArgb(f(5), f(3), f(1));
    }
}
