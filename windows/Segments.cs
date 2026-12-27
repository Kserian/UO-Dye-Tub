using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HueEditor
{
    public enum GradientDir { Right, Left, Outward, Inward }

    public partial class MainForm
    {
        ushort[] colorClip;
        bool clipIsWholeHue;

        void CopySegment()
        {
            if (current < 0) return;
            if (noColor) { status.Text = L.T("Hue 0 to brak koloru - nie ma czego kopiować."); return; }
            int lo = strip.Lo, n = strip.Hi - lo + 1;
            if (n == 32) { CopyHue(); return; }
            colorClip = new ushort[n];
            Array.Copy(Cur.Colors, lo, colorClip, 0, n);
            clipIsWholeHue = false;
            status.Text = n == 1 ? L.T("Skopiowano barwę ") + (lo + 1) + "." : L.T("Skopiowano barwy ") + (lo + 1) + "-" + (lo + n) + ".";
        }

        void CopyColorsOf(int hue)
        {
            clipboard = hues.Hues[hue].Clone();
            colorClip = (ushort[])clipboard.Colors.Clone();
            clipIsWholeHue = true;
            status.Text = L.T("Skopiowano barwy: ") + HueLabel(hue);
        }

        void DeleteSegment()
        {
            int lo = strip.Lo, hi = strip.Hi;
            Change(delegate(ushort[] c) { for (int i = lo; i <= hi; i++) c[i] = 0; });
        }

        void CutSegment()
        {
            if (current < 0 || noColor) return;
            CopySegment();
            DeleteSegment();
        }

        void PasteSegment()
        {
            if (colorClip == null || current < 0) { status.Text = L.T("Najpierw skopiuj barwy."); return; }
            var src = colorClip;
            int lo = strip.Lo, hi = strip.Hi;
            int end = hi > lo ? hi : Math.Min(31, lo + src.Length - 1);
            int len = end - lo + 1;
            bool stretch = hi > lo;
            Change(delegate(ushort[] c)
            {
                for (int i = 0; i < len; i++) c[lo + i] = src[stretch ? i * src.Length / len : i];
            });
            strip.SelA = lo; strip.SelB = end;
            strip.Invalidate();
        }

        void PasteShortcut()
        {
            if (clipIsWholeHue && strip.Lo == 0 && strip.Hi == 31) Paste(); else PasteSegment();
        }

        void ToggleLock()
        {
            bool on = false;
            for (int i = strip.Lo; i <= strip.Hi; i++) on |= !strip.Locked[i];
            for (int i = strip.Lo; i <= strip.Hi; i++) strip.Locked[i] = on;
            strip.Invalidate();
        }

        static double Luma(Color c) { return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; }

        void DirectionalGradient(GradientDir dir)
        {
            int lo = strip.Lo, hi = strip.Hi, n = hi - lo + 1;
            if (n < 3) { status.Text = L.T("Zaznacz przeciągnięciem co najmniej 3 barwy."); return; }
            Change(delegate(ushort[] c)
            {
                var ramp = new List<Color>();
                for (int i = lo; i <= hi; i++) ramp.Add(Col.From555(c[i]));
                ramp.Sort(delegate(Color a, Color b) { return Luma(a).CompareTo(Luma(b)); });
                var top = ramp[n - 1];
                if (Luma(top) - Luma(ramp[0]) < 40)
                {
                    ramp.Clear();
                    ramp.Add(Color.FromArgb(top.R / 6, top.G / 6, top.B / 6));
                    ramp.Add(top);
                }
                double half = (n - 1) / 2.0, nearest = n % 2 == 0 ? 0.5 : 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)(n - 1);
                    double edge = (Math.Abs(i - half) - nearest) / (half - nearest);
                    if (dir == GradientDir.Left) t = 1 - t;
                    else if (dir == GradientDir.Outward) t = edge;
                    else if (dir == GradientDir.Inward) t = 1 - edge;
                    double at = t * (ramp.Count - 1);
                    int k = Math.Min(ramp.Count - 2, (int)at);
                    c[lo + i] = Col.To555(Col.Lerp(ramp[k], ramp[k + 1], at - k));
                }
            });
        }

        ContextMenuStrip StripMenu()
        {
            var m = new ContextMenuStrip();
            m.Renderer = new DarkRenderer();
            m.BackColor = Theme.Panel;
            int n = strip.Hi - strip.Lo + 1;
            var head = m.Items.Add(n == 1 ? L.T("Barwa ") + (strip.Lo + 1) : L.T("Barwy ") + (strip.Lo + 1) + "-" + (strip.Hi + 1));
            head.Enabled = false;
            Item(m.Items, L.T("Kopiuj"), CopySegment).ShortcutKeyDisplayString = "Ctrl+C";
            Item(m.Items, L.T("Wytnij"), CutSegment).ShortcutKeyDisplayString = "Ctrl+X";
            var paste = Item(m.Items, colorClip != null && n > 1 ? L.T("Wklej na zaznaczenie") : L.T("Wklej od tej barwy"), PasteSegment);
            paste.ShortcutKeyDisplayString = "Ctrl+V";
            paste.Enabled = colorClip != null;
            Item(m.Items, L.T("Usuń (czarny)"), DeleteSegment).ShortcutKeyDisplayString = "Del";
            m.Items.Add(new ToolStripSeparator());
            var grad = new ToolStripMenuItem("Gradient");
            grad.Enabled = n >= 3;
            Item(grad.DropDownItems, L.T("W prawo"), delegate { DirectionalGradient(GradientDir.Right); });
            Item(grad.DropDownItems, L.T("W lewo"), delegate { DirectionalGradient(GradientDir.Left); });
            Item(grad.DropDownItems, L.T("Na zewnątrz"), delegate { DirectionalGradient(GradientDir.Outward); });
            Item(grad.DropDownItems, L.T("Do środka"), delegate { DirectionalGradient(GradientDir.Inward); });
            m.Items.Add(grad);
            bool allLocked = true;
            for (int i = strip.Lo; i <= strip.Hi; i++) allLocked &= strip.Locked[i];
            Item(m.Items, allLocked ? L.T("Odblokuj") : L.T("Zablokuj (kłódka)"), ToggleLock);
            return m;
        }
    }
}
