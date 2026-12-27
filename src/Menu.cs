using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HueEditor
{
    public class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new Colors()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Theme.Dim : e.Item.BackColor == Theme.Accent ? Theme.Back : Theme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            TextRenderer.DrawText(e.Graphics, "✓", e.Item.Font, e.ImageRectangle, Theme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.Text;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.BackColor != Theme.Accent) { base.OnRenderMenuItemBackground(e); return; }
            using (var b = new SolidBrush(e.Item.Selected ? ControlPaint.Light(Theme.Accent, 0.4f) : Theme.Accent))
                e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size));
        }

        class Colors : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin { get { return Theme.Panel; } }
            public override Color MenuStripGradientEnd { get { return Theme.Panel; } }
            public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
            public override Color MenuItemSelected { get { return Theme.Input; } }
            public override Color MenuItemSelectedGradientBegin { get { return Theme.Input; } }
            public override Color MenuItemSelectedGradientEnd { get { return Theme.Input; } }
            public override Color MenuItemPressedGradientBegin { get { return Theme.Input; } }
            public override Color MenuItemPressedGradientMiddle { get { return Theme.Input; } }
            public override Color MenuItemPressedGradientEnd { get { return Theme.Input; } }
            public override Color MenuItemBorder { get { return Theme.Input; } }
            public override Color MenuBorder { get { return Theme.Input; } }
            public override Color SeparatorDark { get { return Theme.Input; } }
            public override Color SeparatorLight { get { return Theme.Panel; } }
            public override Color CheckBackground { get { return Theme.Accent; } }
            public override Color CheckSelectedBackground { get { return Theme.Accent; } }
            public override Color CheckPressedBackground { get { return Theme.Accent; } }
        }
    }

    public partial class MainForm
    {
        MenuStrip menu;
        ToolStripMenuItem viewMenu;

        void BuildMenu()
        {
            menu = new MenuStrip();
            menu.Renderer = new DarkRenderer();
            menu.BackColor = Theme.Panel;
            menu.Padding = new Padding(6, 4, 6, 4);
            menu.ShowItemToolTips = true;

            var options = TopMenu(L.T("Opcje"));
            Item(options.DropDownItems, L.T("Profile i folder klienta…"), ChooseProfile);
            Item(options.DropDownItems, L.T("Zapisz hues jako…"), delegate { Save(true); }).ToolTipText = L.T("Zapis do innego pliku, oryginał bez zmian");
            Item(options.DropDownItems, "UOP ↔ MUL…", delegate { using (var f = new ToolsForm(uo == null ? "" : uo.Dir)) f.ShowDialog(this); })
                .ToolTipText = L.T("Rozpakuj lub spakuj art i gumpy");
            options.DropDownItems.Add(new ToolStripSeparator());
            var skip = Item(options.DropDownItems, L.T("Pomijaj okno profilu przy starcie"), delegate { ProfileStore.SetSkip(SettingsFile, !ProfileStore.Skip(SettingsFile)); });
            skip.ToolTipText = L.T("Po zaznaczeniu program otwiera od razu ostatnio używany profil");
            options.DropDownOpening += delegate { skip.Checked = ProfileStore.Skip(SettingsFile); };
            options.DropDownItems.Add(new ToolStripSeparator());
            Item(options.DropDownItems, L.T("Zakończ"), Close);

            viewMenu = TopMenu(L.T("Widok"));
            viewMenu.DropDownOpening += delegate { FillViewMenu(); };
            FillViewMenu();

            var help = TopMenu(L.T("Pomoc"));
            Item(help.DropDownItems, L.T("Jak używać"), ShowHelp);
            Item(help.DropDownItems, L.T("Sprawdź aktualizacje"), delegate { CheckUpdates(true); });

            var save = new ToolStripMenuItem(L.T("Zapisz do hues.mul"));
            save.Alignment = ToolStripItemAlignment.Right;
            save.BackColor = Theme.Accent;
            save.ToolTipText = L.T("Ctrl+S. Przed zapisem powstaje kopia zapasowa.");
            save.Click += delegate { Save(false); };
            menu.Items.Add(save);
        }

        ToolStripMenuItem TopMenu(string text)
        {
            var m = new ToolStripMenuItem(text);
            menu.Items.Add(m);
            return m;
        }

        static ToolStripMenuItem Item(ToolStripItemCollection to, string text, Action click)
        {
            var m = new ToolStripMenuItem(text);
            m.Click += delegate { click(); };
            to.Add(m);
            return m;
        }

        void FillViewMenu()
        {
            viewMenu.DropDownItems.Clear();
            foreach (var page in dock == null ? new List<DockPage>() : dock.Pages)
            {
                var id = page.Id;
                Item(viewMenu.DropDownItems, page.Title.Replace("&", "&&"), delegate { if (dock.IsOpen(id)) dock.Close(id); else dock.Open(id); })
                    .Checked = dock.IsOpen(id);
            }
            viewMenu.DropDownItems.Add(new ToolStripSeparator());
            var layouts = new ToolStripMenuItem(L.T("Układ okien"));
            foreach (var name in WorkspaceNames())
            {
                var n = name;
                Item(layouts.DropDownItems, n == DefaultLayoutName ? L.T("Domyślny") : n, delegate { SwitchWorkspace(n); }).Checked = n == workspace;
            }
            layouts.DropDownItems.Add(new ToolStripSeparator());
            Item(layouts.DropDownItems, L.T("Nowy układ…"), NewWorkspace).ToolTipText = L.T("Zapisuje obecny układ pod nową nazwą");
            Item(layouts.DropDownItems, L.T("Resetuj układ"), ResetWorkspace);
            Item(layouts.DropDownItems, L.T("Usuń układ"), DeleteWorkspace).Enabled = workspace != DefaultLayoutName;
            viewMenu.DropDownItems.Add(layouts);
        }
    }
}
