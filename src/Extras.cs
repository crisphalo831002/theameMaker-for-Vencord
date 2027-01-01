using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Presets, editing old themes, the standalone style and the live preview.
partial class App
{
    bool standalone = false;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static string PresetFolder()
    {
        return Path.Combine(Path.GetDirectoryName(Prefs()), "presets");
    }

    static string SafeName(string text)
    {
        string result = text.Trim().Length == 0 ? "My Theme" : text.Trim();
        foreach (char bad in Path.GetInvalidFileNameChars()) result = result.Replace(bad, '_');
        // Windows refuses names ending in a dot or space, and device names like CON
        result = result.TrimEnd(new char[] { '.', ' ' });
        if (result.Length == 0) result = "My Theme";
        if (Regex.IsMatch(result, @"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)", RegexOptions.IgnoreCase)) result = "_" + result;
        return result;
    }

    // All options as one line of text, e.g. "dark=60;fit=0;..."
    string Serialize()
    {
        int targets = 0;
        for (int i = 0; i < 4; i++) if (target[i]) targets |= 1 << i;
        return string.Format(Inv, "hue={0};sat={1};bri={2};dark={3};fit={4};anim={5};second={6};font={7};targets={8};speed={9};glow={10};blur={11};round={12};solo={13}",
            hue, saturation, brightness, dark, fit, animation, second, font, targets,
            effectValues[0], effectValues[1], effectValues[2], effectValues[3], standalone ? 1 : 0);
    }

    void Restore(string line)
    {
        var values = new Dictionary<string, float>();
        foreach (string pair in line.Trim().Split(new char[] { ';' }))
        {
            string[] parts = pair.Split(new char[] { '=' });
            float number;
            if (parts.Length == 2 && float.TryParse(parts[1], NumberStyles.Float, Inv, out number)) values[parts[0]] = number;
        }
        Func<string, float, float, float, float> read = (key, fallback, min, max) =>
            values.ContainsKey(key) ? Math.Max(min, Math.Min(max, values[key])) : fallback;

        hue = read("hue", hue, 0, 359);
        saturation = read("sat", saturation, 0, 1);
        brightness = read("bri", brightness, 0, 1);
        accent = FromHsv(hue, saturation, brightness);
        dark = (int)read("dark", dark, 20, 85);
        fit = (int)read("fit", fit, 0, 2);
        animation = (int)read("anim", animation, 0, 3);
        second = (int)read("second", second, 0, Palette.Length - 1);
        font = (int)read("font", font, 0, 3);
        int targets = (int)read("targets", 7, 0, 15);
        for (int i = 0; i < 4; i++) target[i] = (targets & (1 << i)) != 0;
        string[] effects = { "speed", "glow", "blur", "round" };
        for (int i = 0; i < 4; i++) effectValues[i] = (int)read(effects[i], effectValues[i], 0, 100);
        standalone = read("solo", 0, 0, 1) == 1;
    }

    string[] Presets()
    {
        if (!Directory.Exists(PresetFolder())) return new string[0];
        string[] files = Directory.GetFiles(PresetFolder(), "*.preset");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase); // keep the buttons in a steady order
        libraryPages = Math.Max(1, (files.Length + 11) / 12);
        libraryPage = Math.Max(0, Math.Min(libraryPage, libraryPages - 1));
        string[] shown = new string[Math.Min(12, files.Length - libraryPage * 12)];
        Array.Copy(files, libraryPage * 12, shown, 0, shown.Length);
        return shown;
    }

    void SavePreset()
    {
        Directory.CreateDirectory(PresetFolder());
        File.WriteAllText(Path.Combine(PresetFolder(), SafeName(name.Text) + ".preset"), Serialize());

        // keep a copy of the picture, so the preset still works if the original moves
        string copy = Path.Combine(PresetFolder(), SafeName(name.Text) + ".photo");
        string source = Clean(photo.Text);
        bool hasPicture = preview.Image != null && File.Exists(source);
        if (!hasPicture) File.Delete(copy);
        else if (Path.GetFullPath(source) != Path.GetFullPath(copy)) File.Copy(source, copy, true);
        status.Text = hasPicture ? "Preset saved with its picture." : "Preset saved (no picture chosen).";
    }

    // Loads a preset and makes sure its picture ends up on screen
    void LoadPreset(string file)
    {
        string picture = Path.ChangeExtension(file, ".photo");
        string title = Path.GetFileNameWithoutExtension(file);
        string theme = Path.Combine(folder.Text, title + ".theme.css");

        // presets from 1.0 have no picture: take it from the theme with the same name
        if (!File.Exists(picture) && File.Exists(theme)) LoadTheme(theme);

        Restore(File.ReadAllText(file));
        name.Text = title;
        ShowPage(0);
        if (File.Exists(picture))
        {
            photo.Text = "";
            photo.Text = picture;
        }
        bool shown = preview.Image != null;
        preview.Visible = shown;
        if (shown) preview.BringToFront();
        preview.Invalidate();
        status.Text = shown ? "Loaded " + title + "." : title + " has no picture. Choose one and save it again.";
    }

    void EditTheme()
    {
        var dialog = new OpenFileDialog { Filter = "Vencord themes|*.theme.css", InitialDirectory = folder.Text };
        if (dialog.ShowDialog() == DialogResult.OK) LoadTheme(dialog.FileName);
    }

    void LoadTheme(string path)
    {
        string css = File.ReadAllText(path);
        Match settings = Regex.Match(css, @"/\* tm-settings (.*?) \*/");
        int start = css.IndexOf("data:image/", StringComparison.Ordinal);
        if (start < 0)
        {
            status.Text = "That theme has no picture inside it, so it can't be edited.";
            MessageBox.Show(status.Text + "\nThemes that load their picture from a web link aren't supported.", Text);
            return;
        }
        int comma = css.IndexOf(',', start);
        int end = css.IndexOf('"', comma);
        string type = css.Substring(start, comma - start).Contains("gif") ? ".gif" : ".jpg";
        Directory.CreateDirectory(Path.GetDirectoryName(Prefs()));
        string picture = Path.Combine(Path.GetDirectoryName(Prefs()), "editing" + type);
        photo.Text = "";
        File.WriteAllBytes(picture, Convert.FromBase64String(css.Substring(comma + 1, end - comma - 1)));
        // themes from older versions have no saved options, so the current ones stay
        if (settings.Success) Restore(settings.Groups[1].Value);
        photo.Text = picture;
        folder.Text = Path.GetDirectoryName(path);
        name.Text = Path.GetFileName(path).Replace(".theme.css", "");
        ShowPage(0);
        status.Text = settings.Success ? "Editing " + name.Text + "." : "Picture loaded from an older theme. Check your colours, then create it again.";
    }

    static string LastFile()
    {
        return Path.Combine(Path.GetDirectoryName(Prefs()), "last.txt");
    }

    void LoadLast()
    {
        try { if (File.Exists(LastFile())) Restore(File.ReadAllText(LastFile())); }
        catch (Exception error) { status.Text = "Couldn't load your last options: " + error.Message; }
    }

    void SaveLast()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Prefs()));
            File.WriteAllText(LastFile(), Serialize());
        }
        catch (IOException) { } // closing the app matters more than remembering options
        catch (UnauthorizedAccessException) { }
    }

    // A theme made only from our own CSS, with no online files
    string Standalone(string title)
    {
        string panel = "rgba(0,0,0," + (dark / 200.0).ToString(Inv) + ")";
        return "/**\n * @name " + title.Replace("*/", "") + "\n * @author Crisp\n * @version 1.3\n */\n"
            + ".theme-dark, .theme-darker, .theme-midnight, .visual-refresh.theme-dark {\n"
            + "  --background-base-lowest: transparent !important;\n  --background-base-lower: transparent !important;\n  --background-base-low: transparent !important;\n"
            + "  --chat-background-default: " + panel + " !important;\n  --background-surface-high: rgba(20,20,26,0.92) !important;\n  --background-surface-higher: rgba(24,24,32,0.95) !important;\n"
            + "  --brand-500: " + Hex(accent, 1) + " !important;\n}\n"
            + "body, #app-mount, [class*=\"appMount\"], [class*=\"app_\"], [class*=\"bg_\"] { background: transparent !important; }\n";
    }

    Rectangle StyleButton(int i) { return new Rectangle(636 + i * 212, 476, 206, 34); }
    Rectangle SaveButton() { return new Rectangle(206, 100, 412, 42); }
    Rectangle OpenButton() { return new Rectangle(642, 100, 412, 42); }
    Rectangle PresetButton(int i) { return new Rectangle(206 + (i % 2) * 436, 196 + (i / 2) * 52, 412, 42); }

    string HitExtra(Point p)
    {
        if (page == 0)
            for (int i = 0; i < 2; i++) if (StyleButton(i).Contains(p)) return "base" + i;
        if (page != 3) return null;
        if (SaveButton().Contains(p)) return "save";
        if (OpenButton().Contains(p)) return "edit";
        for (int i = 0; i < Math.Min(12, Presets().Length); i++) if (PresetButton(i).Contains(p)) return "preset" + i;
        return null;
    }

    bool ClickExtra(string h)
    {
        try
        {
            if (h == "save") SavePreset();
            else if (h == "edit") EditTheme();
            else if (h == "pick") paletteOpen = !paletteOpen;
            else if (h.StartsWith("pal")) { second = int.Parse(h.Substring(3)); paletteOpen = false; }
            else if (h.StartsWith("base")) standalone = h == "base1";
            else if (h.StartsWith("preset"))
            {
                string file = Presets()[int.Parse(h.Substring(6))];
                Restore(File.ReadAllText(file));
                LoadPreset(file);
            }
            else return false;
        }
        catch (Exception error)
        {
            status.Text = "That didn't work: " + error.Message;
        }
        c.Invalidate();
        preview.Invalidate();
        return true;
    }

    void DrawExtra(Graphics g)
    {
        var middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using (var font_ = new Font("Segoe UI", 9.5f))
        using (var muted = new SolidBrush(Muted))
        using (var ink = new SolidBrush(Ink))
        {
            Action<Rectangle, string, bool> button = (r, text, on) =>
            {
                Fill(g, r, 10, on ? Highlight : Card);
                g.DrawString(text, font_, on ? Brushes.White : ink, r, middle);
            };
            if (page == 0)
            {
                button(StyleButton(0), "ClearVision style", !standalone);
                button(StyleButton(1), "Standalone style", standalone);
            }
            if (page != 3) return;
            button(SaveButton(), "Save current settings as a preset", false);
            button(OpenButton(), "Edit an existing theme...", false);
            g.DrawString("PRESETS (every theme you create is saved here)", font_, muted, 204, 168);
            string[] files = Presets();
            for (int i = 0; i < Math.Min(12, files.Length); i++) button(PresetButton(i), Path.GetFileNameWithoutExtension(files[i]) + (File.Exists(Path.ChangeExtension(files[i], ".photo")) ? "" : "  (no picture)"), false);
            DrawLibraryButtons(g, files);
            if (files.Length == 0) g.DrawString("No presets yet.", font_, muted, 204, 204);
        }
    }

    System.Windows.Forms.Timer previewTimer;

    static Color Blend(Color a, Color b, double t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    // The colour an animated part has right now
    Color AnimatedColour()
    {
        double seconds = 30 - effectValues[0] * 27 / 100;
        double t = (DateTime.Now.TimeOfDay.TotalSeconds % seconds) / seconds;
        if (animation == 1) return FromHsv((float)(t * 359), 0.82f, 1f);
        Color other = animation == 2 ? FromHex(Palette[second]) : Color.FromArgb(accent.R / 3, accent.G / 3, accent.B / 3);
        return Blend(accent, other, 1 - Math.Abs(t * 2 - 1));
    }

    void Box(Graphics g, Rectangle r, Color colour)
    {
        int radius = Math.Min(effectValues[3] * 12 / 100, Math.Min(r.Width, r.Height) / 2);
        using (var brush = new SolidBrush(colour))
        {
            if (radius < 1) g.FillRectangle(brush, r);
            else Fill(g, r, radius, brush);
        }
    }

    // The picture, placed the same way the chosen Photo fit places it in Discord
    void DrawBackground(Graphics g, int w, int h)
    {
        Image picture = preview.Image;
        int soften = 1 + effectValues[2] * 20 / 100 / 2;
        using (var layer = new Bitmap(w / soften, h / soften))
        {
            using (var draw = Graphics.FromImage(layer))
            {
                draw.Clear(Color.Black);
                draw.ScaleTransform(layer.Width / (float)w, layer.Height / (float)h);

                double fill = Math.Max(w / (double)picture.Width, h / (double)picture.Height);
                double whole = Math.Min(w / (double)picture.Width, h / (double)picture.Height);
                Func<double, Rectangle> centred = scale => new Rectangle(
                    (int)(w - picture.Width * scale) / 2, (int)(h - picture.Height * scale) / 2,
                    (int)(picture.Width * scale), (int)(picture.Height * scale));

                if (fit == 1) draw.DrawImage(picture, centred(fill));
                else if (fit == 2) draw.DrawImage(picture, new Rectangle(0, 0, w, h));
                else
                {
                    // still pictures get a blurred copy behind them, GIFs get black bars
                    if (!picture.RawFormat.Equals(System.Drawing.Imaging.ImageFormat.Gif))
                    {
                        using (var tiny = new Bitmap(picture, 48, 27)) draw.DrawImage(tiny, -10, -6, w + 20, h + 12);
                        using (var dim = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) draw.FillRectangle(dim, 0, 0, w, h);
                    }
                    draw.DrawImage(picture, centred(whole));
                }
            }
            g.DrawImage(layer, -1, -1, w + 2, h + 2);
        }
    }

    // Draws a rough Discord layout on top of the picture, with the chosen effects
    void DrawPreview(object sender, PaintEventArgs e)
    {
        if (previewTimer == null)
        {
            previewTimer = new System.Windows.Forms.Timer { Interval = 80 };
            previewTimer.Tick += (s, a) => { if (animation > 0 && page == 0) preview.Invalidate(); };
            previewTimer.Start();
        }

        Graphics g = e.Graphics;
        // draw a 16:9 "screen" inside the preview box, like a maximised Discord window
        int w = preview.Width, h = w * 9 / 16;
        g.Clear(Card);
        g.TranslateTransform(0, (preview.Height - h) / 2);
        g.SetClip(new Rectangle(0, 0, w, h));
        DrawBackground(g, w, h);

        using (var shade = new SolidBrush(Color.FromArgb(dark * 2, 0, 0, 0))) g.FillRectangle(shade, 0, 0, w, h);

        Color moving = AnimatedColour();
        Func<int, Color> part = i => animation > 0 && target[i] ? moving : accent;

        // colour glow on both sides
        Color glow = Color.FromArgb(effectValues[1] * 2, part(0));
        var left = new Rectangle(0, 0, w * 2 / 5, h);
        var right = new Rectangle(w - w * 2 / 5, 0, w * 2 / 5, h);
        using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(left, glow, Color.Transparent, 0f)) g.FillRectangle(brush, left);
        using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(right, Color.Transparent, glow, 0f)) g.FillRectangle(brush, right);

        Box(g, new Rectangle(38, 6, 68, h - 46), Color.FromArgb(90, 0, 0, 0));
        Box(g, new Rectangle(40, 30, 64, 20), Color.FromArgb(210, part(1)));
        Box(g, new Rectangle(4, h - 36, 102, 30), Color.FromArgb(200, part(2)));
        Box(g, new Rectangle(114, h - 34, w - 122, 26), Color.FromArgb(170, part(3)));

        using (var text = new Font(font > 0 ? Fonts[font] : "Segoe UI", 8f))
        using (var white = new SolidBrush(Color.White))
        using (var icon = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
        using (var dot = new SolidBrush(accent))
        {
            for (int i = 0; i < 6; i++) g.FillEllipse(icon, 8, 10 + i * 32, 22, 22);
            string[] channels = { "# welcome", "# general", "# music", "# memes" };
            for (int i = 0; i < channels.Length; i++) g.DrawString(channels[i], text, white, 44, 12 + i * 22);
            string[] messages = { "hey, nice theme!", "thanks, made it myself", "the colours look great" };
            for (int i = 0; i < messages.Length; i++)
            {
                g.FillEllipse(dot, 120, 20 + i * 44, 20, 20);
                g.DrawString(i % 2 == 0 ? "Friend" : "You", text, white, 146, 14 + i * 44);
                g.DrawString(messages[i], text, white, 146, 30 + i * 44);
            }
            g.DrawString("Crisp", text, white, 10, h - 29);
            g.DrawString("Message #general", text, white, 120, h - 29);
        }
    }
}
