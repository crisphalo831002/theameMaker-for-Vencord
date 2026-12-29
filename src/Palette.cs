using System;
using System.Drawing;
using System.Windows.Forms;

// The pop-up palette for the second colour.
partial class App
{
    bool paletteOpen = false;

    // The first eight keep the order used by version 1.1, so old presets still match
    static readonly string[] Palette =
    {
        "#ff2d95", "#ff3b5c", "#ff8a00", "#ffd000", "#2ee66b", "#00d9ff", "#3d7bff", "#a64dff",
        "#ff0000", "#c1121f", "#7f0d1c", "#ff6b6b", "#ffa6c9", "#ff5fd2", "#d100a8", "#7b2cbf",
        "#4b0082", "#240046", "#001f8b", "#0057ff", "#4cc9f0", "#90e0ef", "#00ffc8", "#009688",
        "#006d4e", "#0f5132", "#7ae000", "#ccff00", "#fff275", "#ffb703", "#e85d04", "#9c4a1a",
        "#ffffff", "#d0d3dc", "#9aa0ae", "#5c6270", "#33363f", "#000000", "#ffd6e7", "#cdb4ff"
    };

    Rectangle PaletteButton() { return new Rectangle(206, 248, 206, 34); }
    Rectangle PalettePanel() { return new Rectangle(206, 288, 430, 178); }
    Rectangle PaletteColour(int i) { return new Rectangle(214 + (i % 10) * 42, 296 + (i / 10) * 42, 34, 34); }

    string HitPalette(Point p)
    {
        if (page != 2) return null;
        if (PaletteButton().Contains(p)) return "pick";
        if (!paletteOpen) return null;
        for (int i = 0; i < Palette.Length; i++) if (PaletteColour(i).Contains(p)) return "pal" + i;
        // the gaps inside the open panel must not click the sliders underneath
        return PalettePanel().Contains(p) ? "" : null;
    }

    void DrawPalette(Graphics g)
    {
        Rectangle button = PaletteButton();
        Fill(g, button, 10, Card);
        using (var brush = new SolidBrush(FromHex(Palette[second]))) g.FillEllipse(brush, button.X + 10, button.Y + 6, 22, 22);
        using (var font_ = new Font("Segoe UI", 9.5f))
        using (var ink = new SolidBrush(Ink))
            g.DrawString(Palette[second].ToUpper() + (paletteOpen ? "   close" : "   change..."), font_, ink, button.X + 40, button.Y + 8);

        if (!paletteOpen) return;
        Fill(g, PalettePanel(), 12, Side);
        using (var edge = new Pen(Highlight, 1)) using (var path = Round(PalettePanel(), 12)) g.DrawPath(edge, path);
        for (int i = 0; i < Palette.Length; i++)
        {
            using (var brush = new SolidBrush(FromHex(Palette[i]))) g.FillEllipse(brush, PaletteColour(i));
            if (second == i) using (var pen = new Pen(Ink, 3)) g.DrawEllipse(pen, Rectangle.Inflate(PaletteColour(i), 2, 2));
        }
    }
}
