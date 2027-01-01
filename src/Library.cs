using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

// Rename and delete buttons for saved Library entries.
partial class App
{
    TextBox renameBox;
    string renaming = "", confirmDelete = "";
    int libraryPage = 0, libraryPages = 1;

    Rectangle PreviousPage() { return new Rectangle(904, 162, 70, 28); }
    Rectangle NextPage() { return new Rectangle(984, 162, 70, 28); }

    Rectangle DeleteButton(int i) { Rectangle r = PresetButton(i); return new Rectangle(r.Right - 72, r.Y + 7, 64, 28); }
    Rectangle RenameButton(int i) { Rectangle r = PresetButton(i); return new Rectangle(r.Right - 148, r.Y + 7, 70, 28); }

    string HitLibrary(Point p)
    {
        if (page != 3) return null;
        if (renaming != "")
        {
            // while a name is being typed, its row does nothing and no buttons show
            string[] files = Presets();
            int row = Array.IndexOf(files, renaming);
            return row >= 0 && PresetButton(row).Contains(p) ? "" : null;
        }
        if (libraryPages > 1 && PreviousPage().Contains(p)) return "back";
        if (libraryPages > 1 && NextPage().Contains(p)) return "forth";
        for (int i = 0; i < Math.Min(12, Presets().Length); i++)
        {
            if (DeleteButton(i).Contains(p)) return "del" + i;
            if (RenameButton(i).Contains(p)) return "ren" + i;
        }
        return null;
    }

    bool ClickLibrary(string h)
    {
        if (h == "back" || h == "forth")
        {
            libraryPage += h == "back" ? -1 : 1;
            confirmDelete = "";
            StopRename();
            c.Invalidate();
            return true;
        }
        bool delete = h.StartsWith("del"), rename = h.StartsWith("ren");
        if (!delete && !rename) { confirmDelete = ""; StopRename(); return false; }
        try
        {
            int index = int.Parse(h.Substring(3));
            string file = Presets()[index];
            if (rename) StartRename(file, index);
            else if (confirmDelete != file)
            {
                // first click only asks, the second one deletes
                StopRename();
                confirmDelete = file;
                status.Text = "Click Sure? to delete " + Path.GetFileNameWithoutExtension(file) + ".";
            }
            else
            {
                StopRename();
                File.Delete(file);
                File.Delete(Path.ChangeExtension(file, ".photo"));
                confirmDelete = "";
                status.Text = "Deleted from Library.";
            }
        }
        catch (Exception error)
        {
            status.Text = "That didn't work: " + error.Message;
        }
        c.Invalidate();
        return true;
    }

    void StartRename(string file, int index)
    {
        if (renameBox == null)
        {
            renameBox = new TextBox { BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10f) };
            renameBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Escape) return;
                e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.Enter) FinishRename();
                else StopRename();
            };
            c.Controls.Add(renameBox);
        }
        renaming = file;
        confirmDelete = "";
        Rectangle r = PresetButton(index);
        renameBox.SetBounds(r.X + 10, r.Y + 9, r.Width - 20, 26);
        renameBox.BackColor = Card;
        renameBox.ForeColor = Ink;
        renameBox.Text = Path.GetFileNameWithoutExtension(file);
        renameBox.Visible = true;
        renameBox.Focus();
        renameBox.SelectAll();
        status.Text = "Type the new name, then press Enter (Esc cancels).";
    }

    void FinishRename()
    {
        try
        {
            string target_ = Path.Combine(PresetFolder(), SafeName(renameBox.Text) + ".preset");
            if (target_ != renaming && File.Exists(target_) && !string.Equals(target_, renaming, StringComparison.OrdinalIgnoreCase))
            {
                status.Text = "That name is already used.";
                return;
            }
            string oldPicture = Path.ChangeExtension(renaming, ".photo");
            if (target_ != renaming)
            {
                File.Move(renaming, target_);
                if (File.Exists(oldPicture)) File.Move(oldPicture, Path.ChangeExtension(target_, ".photo"));
            }
            status.Text = "Renamed.";
            StopRename();
        }
        catch (Exception error)
        {
            status.Text = "Could not rename: " + error.Message;
        }
        c.Invalidate();
    }

    void StopRename()
    {
        renaming = "";
        if (renameBox != null) renameBox.Visible = false;
    }

    void DrawLibraryButtons(Graphics g, string[] files)
    {
        var middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using (var font_ = new Font("Segoe UI", 9f))
        using (var ink = new SolidBrush(Ink))
            {
            if (libraryPages > 1)
            {
                Fill(g, PreviousPage(), 8, Card);
                Fill(g, NextPage(), 8, Card);
                g.DrawString("< Back", font_, ink, PreviousPage(), middle);
                g.DrawString("Next >", font_, ink, NextPage(), middle);
                g.DrawString((libraryPage + 1) + " / " + libraryPages, font_, ink, new Rectangle(824, 162, 70, 28), middle);
            }
            for (int i = 0; i < Math.Min(12, files.Length); i++)
            {
                bool over = hover == "preset" + i || hover == "ren" + i || hover == "del" + i;
                if (renaming != "" || (!over && confirmDelete != files[i])) continue;
                Fill(g, RenameButton(i), 8, hover == "ren" + i ? Highlight : Side);
                g.DrawString("Rename", font_, hover == "ren" + i ? Brushes.White : ink, RenameButton(i), middle);
                bool red = hover == "del" + i || confirmDelete == files[i];
                Fill(g, DeleteButton(i), 8, red ? Color.FromArgb(232, 60, 80) : Side);
                g.DrawString(confirmDelete == files[i] ? "Sure?" : "Delete", font_, red ? Brushes.White : ink, DeleteButton(i), middle);
            }
        }
    }
}
