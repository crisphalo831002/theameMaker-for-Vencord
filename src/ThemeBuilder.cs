using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// Turns a picture and the chosen options into a .theme.css file.
partial class App
{
    void Make()
    {
        try
        {
            string n = name.Text.Trim();

            if (n.Length == 0) n = "My Theme";

            string file = n;

            foreach (char c in Path.GetInvalidFileNameChars()) file = file.Replace(c, '_');

            string data = null;
            if (new FileInfo(Clean(photo.Text)).Length > 25000000) throw new Exception("the picture is over 25 MB. Pick a smaller one.");
            byte[] raw = File.ReadAllBytes(Clean(photo.Text));
            bool gif = IsGif(raw);

            if (gif) data = "data:image/gif;base64," + Convert.ToBase64String(raw);
            else using (var src = ReadImage(photo.Text))
                {
                    double k = Math.Min(1.0, 2560.0 / Math.Max(src.Width, src.Height));

                    using (var b = new Bitmap((int)(src.Width * k), (int)(src.Height * k)))
                    {
                        using (var g = Graphics.FromImage(b))
                        {
                            g.Clear(Color.Black);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(src, 0, 0, b.Width, b.Height);
                        }

                        using (var m = new MemoryStream())
                        {
                            if (fit == 0) using (var w = Whole(b)) w.Save(m, ImageFormat.Jpeg);
                            else b.Save(m, ImageFormat.Jpeg);

                            data = "data:image/jpeg;base64," + Convert.ToBase64String(m.ToArray());
                        }
                    }
                }

            string css;

            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("template.css"))) css = r.ReadToEnd();

            css = css.Replace("__MAIN__", Hex(accent, 1)).Replace("__HOVER__", Hex(accent, 0.7)).Replace("__RGB__", Shade(1)).Replace("__D1__", Shade(0.55)).Replace("__D2__", Shade(0.22)).Replace("__D3__", Shade(0.1))
                  .Replace("__DARK__", (dark / 100.0).ToString(CultureInfo.InvariantCulture)).Replace("__SIZE__", fit == 1 ? "cover" : (fit == 2 ? "100% 100%" : (gif ? "contain" : "100% 100%"))).Replace("__NAME__", n.Replace("*/", "")).Replace("__IMAGE__", data);

            css = css.Replace("url(\"" + data + "\")", "none") + Effects(data, gif);
            if (standalone) css = Standalone(n) + Effects(data, gif);

            css += "\n/* tm-settings " + Serialize() + " */\n";
            Directory.CreateDirectory(folder.Text);
            string path = Path.Combine(folder.Text, file + ".theme.css");

            if (File.Exists(path) && MessageBox.Show("Replace the existing theme?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            File.WriteAllText(path, css);
            try
            {
                SavePreset();
                status.Text = "Saved " + file + ".theme.css. Turn it on in Vencord → Themes.";
            }
            catch (Exception error)
            {
                status.Text = "Theme saved, but it couldn't be added to Library: " + error.Message;
            }
        }
        catch (Exception x)
        {
            status.Text = "Could not create the theme: " + x.Message;
        }
    }

    string Effects(string data, bool gif)
    {
        var inv = CultureInfo.InvariantCulture;
        string a = Hex(accent, 1), shade = (dark / 200.0).ToString(inv);
        string size = fit == 1 ? "cover" : (fit == 2 ? "100% 100%" : (gif ? "contain" : "100% 100%"));
        // blurring a moving GIF every frame is far too slow, so only still pictures are blurred
        int blur = gif ? 0 : effectValues[2] * 20 / 100, rad = effectValues[3] * 24 / 100;
        Func<int, string> col = i => (animation > 0 && target[i]) ? "var(--tm-c)" : a;
        Func<string, int, string> mix = (v, p) => "color-mix(in srgb, " + v + " " + p + "%, transparent)";
        var o = new System.Text.StringBuilder("\n/* ===== EFFECTS ===== */\n");

        if (animation > 0)
        {
            string frames = animation == 1 ? "0%,100%{--tm-c:#ff2d55} 17%{--tm-c:#ff9500} 33%{--tm-c:#ffd60a} 50%{--tm-c:#30d158} 67%{--tm-c:#0a84ff} 83%{--tm-c:#bf5af2}"
                            : "0%,100%{--tm-c:" + a + "} 50%{--tm-c:" + (animation == 2 ? Palette[second] : Hex(accent, 0.35)) + "}";
            o.Append("@property --tm-c { syntax: '<color>'; inherits: false; initial-value: " + a + "; }\n@keyframes tm-colour { " + frames + " }\n");

            // Animate only the chosen parts, a few times a second. Animating the whole
            // page on every frame makes Discord very slow.
            int seconds = 30 - effectValues[0] * 27 / 100;
            int intervals = animation == 1 ? 6 : 2;
            string[] parts = { "body::after", "[class*=\"modeSelected\"] [class*=\"link\"]", "[class*=\"panels_\"]", "[class*=\"channelTextArea\"] [class*=\"scrollableContainer\"]" };
            for (int i = 0; i < 4; i++)
            {
                if (!target[i] || (i == 0 && effectValues[1] == 0)) continue;
                int perSecond = i == 0 ? 5 : 8; // the full-screen glow costs the most
                int steps = Math.Max(1, seconds * perSecond / intervals);
                o.Append(parts[i] + " { animation: tm-colour " + seconds + "s steps(" + steps + ") infinite; }\n");
            }
        }

        o.Append("body::before { content: \"\"; position: fixed; inset: -" + (blur * 2) + "px; z-index: -1; pointer-events: none; " + (blur > 0 ? "filter: blur(" + blur + "px); " : "") + "will-change: transform; background: linear-gradient(rgba(0,0,0," + shade + "), rgba(0,0,0," + shade + ")), url(\"" + data + "\") center / " + size + " no-repeat #000 !important; }\n");
        o.Append("/* glow sits behind the interface, never on top of it */\nbody::after { content: \"\"; position: fixed; inset: 0; z-index: -1; pointer-events: none; opacity: " + (effectValues[1] / 100.0).ToString(inv) + "; background: radial-gradient(ellipse at 50% 45%, " + mix(col(0), 35) + ", transparent 55%), linear-gradient(105deg, " + col(0) + ", transparent 38%, transparent 62%, " + mix(col(0), 75) + "); }\n");
        o.Append("[class*=\"modeSelected\"] [class*=\"link\"] { background: linear-gradient(90deg, " + mix(col(1), 85) + ", " + mix(col(1), 8) + ") !important; border-radius: " + rad + "px !important; }\n");
        o.Append("[class*=\"message_\"]:hover { background: linear-gradient(90deg, " + mix(a, 25) + ", transparent 75%) !important; }\n");
        o.Append("[class*=\"panels_\"] { background: linear-gradient(135deg, " + mix(col(2), 55) + ", rgba(10,8,14,0.85) 65%) !important; border: 1px solid " + mix(col(2), 60) + " !important; border-radius: " + rad + "px !important; }\n[class*=\"panels_\"] > * { background: transparent !important; }\n");
        o.Append("[class*=\"channelTextArea\"] [class*=\"scrollableContainer\"] { background: linear-gradient(90deg, " + mix(col(3), 35) + ", rgba(10,8,14,0.4)) !important; border: 1px solid " + mix(col(3), 45) + "; border-radius: " + rad + "px !important; }\n");

        if (font > 0) o.Append(":root, body { --font-primary: '" + Fonts[font] + "', sans-serif !important; --font-display: '" + Fonts[font] + "', sans-serif !important; --font-headline: '" + Fonts[font] + "', sans-serif !important; }\n");

        return o.ToString();
    }

    static Bitmap Whole(Bitmap src)
    {
        var o = new Bitmap(1920, 1080);

        using (var tiny = new Bitmap(src, 48, 27)) using (var g = Graphics.FromImage(o))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(tiny, -40, -22, 2000, 1124);

                using (var shade = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(shade, 0, 0, 1920, 1080);

                double k = Math.Min(1920.0 / src.Width, 1080.0 / src.Height);
                int w = (int)(src.Width * k), h = (int)(src.Height * k);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, (1920 - w) / 2, (1080 - h) / 2, w, h);
            }

        return o;
    }

    static Bitmap ReadImage(string p)
    {
        using (var i = Image.FromFile(p.Trim().Trim(new char[] {'"'}))) return new Bitmap(i);
    }

    static string Clean(string p)
    {
        return p.Trim().Trim(new char[] {'"'});
    }

    static bool IsGif(byte[] b)
    {
        return b.Length > 4 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8';
    }

    string Shade(double k)
    {
        return (int)(accent.R * k) + "," + (int)(accent.G * k) + "," + (int)(accent.B * k);
    }

    static string Hex(Color c, double k)
    {
        return string.Format("#{0:x2}{1:x2}{2:x2}", (int)(c.R * k), (int)(c.G * k), (int)(c.B * k));
    }
}
