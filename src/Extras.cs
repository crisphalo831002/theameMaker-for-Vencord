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
        second = (int)read("second", second, 0, 7);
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
        return Directory.GetFiles(PresetFolder(), "*.preset");
    }

    void SavePreset()
    {
        Directory.CreateDirectory(PresetFolder());
        File.WriteAllText(Path.Combine(PresetFolder(), SafeName(name.Text) + ".preset"), Serialize());
        status.Text = "Preset saved.";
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
        int start = css.IndexOf("url(\"data:image/", StringComparison.Ordinal);
        if (!settings.Success || start < 0)
        {
            status.Text = "Only themes made with this version can be edited.";
            return;
        }
        int comma = css.IndexOf(',', start + 5);
        int end = css.IndexOf('"', comma);
        string type = css.Substring(start, comma - start).Contains("gif") ? ".gif" : ".jpg";
        Directory.CreateDirectory(Path.GetDirectoryName(Prefs()));
        string picture = Path.Combine(Path.GetDirectoryName(Prefs()), "editing" + type);
        photo.Text = "";
        File.WriteAllBytes(picture, Convert.FromBase64String(css.Substring(comma + 1, end - comma - 1)));
        Restore(settings.Groups[1].Value);
        photo.Text = picture;
        folder.Text = Path.GetDirectoryName(path);
        name.Text = Path.GetFileName(path).Replace(".theme.css", "");
        ShowPage(0);
    }

    // A theme made only from our own CSS, with no online files
    string Standalone(string title)
    {
        string panel = "rgba(0,0,0," + (dark / 200.0).ToString(Inv) + ")";
        return "/**\n * @name " + title.Replace("*/", "") + "\n * @author Crisp\n * @version 1.0.1\n */\n"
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
            else if (h.StartsWith("base")) standalone = h == "base1";
            else if (h.StartsWith("preset"))
            {
                string file = Presets()[int.Parse(h.Substring(6))];
                Restore(File.ReadAllText(file));
                status.Text = "Loaded " + Path.GetFileNameWithoutExtension(file) + ".";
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
            g.DrawString("PRESETS (click to load; named after your Theme name)", font_, muted, 204, 168);
            string[] files = Presets();
            for (int i = 0; i < Math.Min(12, files.Length); i++) button(PresetButton(i), Path.GetFileNameWithoutExtension(files[i]), false);
            if (files.Length == 0) g.DrawString("No presets yet.", font_, muted, 204, 204);
        }
    }

    // Draws a rough Discord layout on top of the picture
    void DrawPreview(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int w = preview.Width, h = preview.Height;
        using (var shade = new SolidBrush(Color.FromArgb(dark * 2, 0, 0, 0))) g.FillRectangle(shade, 0, 0, w, h);
        using (var side = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillRectangle(side, 0, 0, 108, h);
        using (var icon = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
        using (var line = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
        using (var chosen = new SolidBrush(Color.FromArgb(200, accent)))
        {
            for (int i = 0; i < 6; i++) g.FillEllipse(icon, 8, 10 + i * 32, 22, 22);
            g.FillRectangle(chosen, 38, 38, 64, 18);
            for (int i = 0; i < 6; i++) g.FillRectangle(line, 44, 20 + i * 22, 46, 5);
            for (int i = 0; i < 5; i++)
            {
                g.FillEllipse(chosen, 120, 26 + i * 36, 18, 18);
                g.FillRectangle(line, 146, 28 + i * 36, 60, 5);
                g.FillRectangle(line, 146, 39 + i * 36, 130 + (i * 37) % 80, 4);
            }
            g.FillRectangle(chosen, 38, h - 34, 64, 26);
            g.FillRectangle(line, 118, h - 28, w - 130, 18);
        }
    }
}
