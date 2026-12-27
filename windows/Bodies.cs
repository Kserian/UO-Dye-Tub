using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HueEditor
{
    public partial class MainForm
    {
        const int MaxBody = 4095;
        DockPage bodyPage;
        TextBox bodySearch;
        ListBox bodyList;
        bool fillingBodies;
        string bodiesDir;
        readonly List<int> bodies = new List<int>();
        readonly Dictionary<int, Bitmap> thumbs = new Dictionary<int, Bitmap>();

        void BuildBodies(Panel p)
        {
            int h = p.Height, w = p.Width - 20;
            bodySearch = Put(p, Box(), 10, 8, w, 24);
            bodySearch.Anchor = TLR;
            tips.SetToolTip(bodySearch, L.T("Numer body (bodyvalue): dziesiętnie 400 albo szesnastkowo 0x190"));
            bodyList = Put(p, List(64), 10, 38, w, h - 48);
            bodyList.Anchor = Fill;
            bodyList.Resize += delegate { bodyList.Invalidate(); };
            bodyList.DrawItem += DrawBodyRow;
            bodySearch.TextChanged += delegate { FillBodies(); };
            bodyList.SelectedIndexChanged += delegate
            {
                if (!fillingBodies && bodyList.SelectedItem != null) ShowBody((int)bodyList.SelectedItem);
            };
            bodyList.MouseDown += delegate
            {
                if (bodyList.SelectedItem != null) ShowBody((int)bodyList.SelectedItem);
            };
        }

        void ShowBody(int body)
        {
            creature.Value = body;
            creatureMode.Checked = true;
        }

        void TabClicked(string id)
        {
            if (id == "items") creatureMode.Checked = false;
            else if (id == "body") ShowBody((int)creature.Value);
        }

        void ResetBodies()
        {
            bodiesDir = null;
            bodies.Clear();
            foreach (var b in thumbs.Values) if (b != null) b.Dispose();
            thumbs.Clear();
            bodyList.Items.Clear();
            if (bodyPage.Visible) LoadBodies();
        }

        void LoadBodies()
        {
            if (uo == null || bodiesDir == uo.Dir) return;
            bodiesDir = uo.Dir;
            var old = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            bodies.Clear();
            for (int b = 1; b <= MaxBody; b++)
                if (!uo.IsEquipment(b) && StandFrames(b) != null) bodies.Add(b);
            Cursor.Current = old;
            FillBodies();
        }

        Sprite[] StandFrames(int body)
        {
            if (uo.IsUopCreature(body))
                return uo.Anim(body, 25, 1) ?? uo.Anim(body, 1, 1) ?? uo.Anim(body, 22, 1) ?? uo.Anim(body, 0, 1);
            int kind = uo.Kind(body);
            return uo.Anim(body, kind == UoClient.High ? 1 : kind == UoClient.Low ? 2 : 4, 1) ?? uo.Anim(body, 0, 1);
        }

        void FillBodies()
        {
            if (uo == null) return;
            if (bodiesDir != uo.Dir) { LoadBodies(); return; }
            var q = bodySearch.Text.Trim();
            int number = ParseNumber(q);
            fillingBodies = true;
            bodyList.BeginUpdate();
            bodyList.Items.Clear();
            if (q.Length == 0)
                foreach (var b in bodies) bodyList.Items.Add(b);
            else if (number >= 0)
            {
                bool exact = bodies.Contains(number);
                if (exact) bodyList.Items.Add(number);
                bool hex = q.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
                if (!hex)
                    foreach (var b in bodies)
                        if (b != number && b.ToString().StartsWith(q)) bodyList.Items.Add(b);
                if (exact) bodyList.SelectedIndex = 0;
            }
            bodyList.EndUpdate();
            fillingBodies = false;
            if (number >= 0 && bodies.Contains(number)) ShowBody(number);
            else if (q.Length > 0 && bodyList.Items.Count == 0) status.Text = L.T("Brak animacji dla body ") + q + ".";
        }

        Bitmap Thumb(int body)
        {
            Bitmap bmp;
            if (thumbs.TryGetValue(body, out bmp)) return bmp;
            var f = StandFrames(body);
            Sprite s = f == null ? null : Array.Find(f, delegate(Sprite x) { return x != null && x.W > 0 && x.H > 0; });
            if (s != null)
            {
                var c = new Canvas(s.W, s.H);
                c.Draw(s, 0, 0, null, false, false);
                bmp = c.ToBitmap();
            }
            thumbs[body] = bmp;
            return bmp;
        }

        void DrawBodyRow(object o, DrawItemEventArgs e)
        {
            if (e.Index < 0 || uo == null) return;
            int body = (int)bodyList.Items[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            var g = e.Graphics;
            Theme.Row(g, e.Bounds, sel);
            var bmp = Thumb(body);
            if (bmp != null)
            {
                float z = Math.Min(1f, Math.Min(76f / bmp.Width, 60f / bmp.Height));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(bmp, e.Bounds.X + (80 - bmp.Width * z) / 2, e.Bounds.Y + (64 - bmp.Height * z) / 2, bmp.Width * z, bmp.Height * z);
            }
            TextRenderer.DrawText(g, body + "\n0x" + body.ToString("X4"), Font,
                new Rectangle(e.Bounds.X + 88, e.Bounds.Y + 16, e.Bounds.Width - 90, 40), Theme.Text,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
