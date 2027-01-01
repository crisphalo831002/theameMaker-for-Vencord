using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// Mouse handling: what was clicked and what it does.
partial class App
{
    string Hit(Point p)
    {
        string popup = HitPalette(p);
        if (popup != null) return popup;

        string entry = HitLibrary(p);
        if (entry != null) return entry;

        string extra = HitExtra(p);
        if (extra != null) return extra;

        if (closeButton.Contains(p)) return "close";

        if (minimizeButton.Contains(p)) return "min";

        for (int i = 0; i < 4; i++) if (Nav(i).Contains(p)) return "n" + i;

        if (page == 1)
        {
            for (int i = 0; i < 5; i++) if (LookCard(i).Contains(p)) return "l" + i;

            for (int i = 0; i < 8; i++) if (HighlightDot(i).Contains(p)) return "h" + i;
        }
        else if (page == 2)
        {
            if (createButton.Contains(p)) return "make";

            for (int i = 0; i < 4; i++)
            {
                if (AnimationButton(i).Contains(p)) return "a" + i;

                if (TargetButton(i).Contains(p)) return "t" + i;

                if (FontButton(i).Contains(p)) return "o" + i;

                if (Rectangle.Inflate(EffectSlider(i), 0, 10).Contains(p)) return "e" + i;
            }

        }
        else
        {
            if (photoBrowse.Contains(p)) return "photo";

            if (folderBrowse.Contains(p)) return "folder";

            if (createButton.Contains(p)) return "make";

            if (shadeSquare.Contains(p)) return "sv";

            if (Rectangle.Inflate(hueBar, 0, 6).Contains(p)) return "hue";

            if (Rectangle.Inflate(darknessBar, 0, 10).Contains(p)) return "dark";

            for (int i = 0; i < 3; i++) if (Fit(i).Contains(p)) return "f" + i;

            for (int i = 0; i < 8; i++) if (Swatch(i).Contains(p)) return "s" + i;
        }

        return p.Y < 60 ? "bar" : "";
    }

    static float Unit(int v, int from, int size)
    {
        return Math.Max(0f, Math.Min(1f, (v - from) / (float)size));
    }

    void Track(Point p)
    {
        preview.Invalidate();

        if (held == "sv")
        {
            saturation = Unit(p.X, shadeSquare.X, shadeSquare.Width);
            brightness = 1 - Unit(p.Y, shadeSquare.Y, shadeSquare.Height);
            accent = FromHsv(hue, saturation, brightness);
        }
        else if (held == "hue")
        {
            hue = Math.Min(359, 360 * Unit(p.X, hueBar.X, hueBar.Width));
            accent = FromHsv(hue, saturation, brightness);
        }
        else if (held == "dark") dark = 20 + (int)(65 * Unit(p.X, darknessBar.X, darknessBar.Width));
        else if (held.Length == 2 && held[0] == 'e')
        {
            var r = EffectSlider(held[1] - '0');
            effectValues[held[1] - '0'] = (int)(100 * Unit(p.X, r.X, r.Width));
        }
        else return;

        c.Invalidate();
    }

    void Click_(string h, Point p)
    {
        if (ClickLibrary(h)) return;
        if (ClickExtra(h)) return;
        preview.Invalidate();

        if (h == "close") Close();
        else if (h == "min") WindowState = FormWindowState.Minimized;
        else if (h == "make") Make();
        else if (h.Length == 2 && "atco".IndexOf(h[0]) >= 0)
        {
            int i = h[1] - '0';

            if (h[0] == 'a') animation = i;
            else if (h[0] == 't') target[i] = !target[i];
            else if (h[0] == 'c') second = i;
            else font = i;

            c.Invalidate();
        }
        else if (h == "photo")
        {
            var d = new OpenFileDialog {Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif"};

            if (d.ShowDialog() == DialogResult.OK) photo.Text = d.FileName;
        }
        else if (h == "folder")
        {
            var d = new FolderBrowserDialog {SelectedPath = folder.Text};

            if (d.ShowDialog() == DialogResult.OK) folder.Text = d.SelectedPath;
        }
        else if (h.Length == 2 && h[0] == 'n') ShowPage(h[1] - '0');
        else if (h.Length == 2 && h[0] == 'f')
        {
            fit = h[1] - '0';
            c.Invalidate();
        }
        else if (h.Length == 2 && h[0] == 'l')
        {
            look = h[1] - '0';
            Apply();
            SavePrefs();
        }
        else if (h.Length == 2 && h[0] == 'h')
        {
            high = h[1] - '0';
            Apply();
            SavePrefs();
        }
        else if (h.Length == 2 && h[0] == 's' && h != "sv")
        {
            accent = ColorTranslator.FromHtml(Swatches[h[1] - '0']);
            hue = accent.GetHue();
            brightness = Math.Max(accent.R, Math.Max(accent.G, accent.B)) / 255f;
            saturation = 1 - Math.Min(accent.R, Math.Min(accent.G, accent.B)) / 255f / brightness;
            c.Invalidate();
        }
    }
}
