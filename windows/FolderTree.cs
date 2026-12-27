using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public class FolderTree : TreeView
    {
        const string Pending = "?";

        public FolderTree()
        {
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            BorderStyle = BorderStyle.FixedSingle;
            HideSelection = false;
            ShowLines = false;
            ItemHeight = 22;
            ImageList = Images();
            Add(Nodes, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), L.T("Pulpit"));
            Add(Nodes, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), L.T("Dokumenty"));
            foreach (var d in DriveInfo.GetDrives())
                if (d.IsReady) Add(Nodes, d.RootDirectory.FullName, d.Name.TrimEnd('\\'));
        }

        public string Folder { get { return SelectedNode == null ? null : (string)SelectedNode.Tag; } }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetWindowTheme(Handle, "DarkMode_Explorer", null);
        }

        protected override void OnBeforeExpand(TreeViewCancelEventArgs e)
        {
            Fill(e.Node);
            base.OnBeforeExpand(e);
        }

        static ImageList Images()
        {
            var picture = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(picture))
            using (var back = new SolidBrush(Color.FromArgb(176, 132, 48)))
            using (var front = new SolidBrush(Theme.Accent))
            {
                g.FillRectangle(back, 1, 3, 6, 3);
                g.FillRectangle(back, 1, 5, 14, 8);
                g.FillRectangle(front, 1, 7, 14, 7);
            }
            var list = new ImageList();
            list.ColorDepth = ColorDepth.Depth32Bit;
            list.Images.Add(picture);
            return list;
        }

        static void Add(TreeNodeCollection nodes, string folder, string name)
        {
            var node = new TreeNode(name);
            node.Tag = folder;
            node.Nodes.Add(Pending);
            nodes.Add(node);
        }

        static void Fill(TreeNode node)
        {
            if (node.Nodes.Count != 1 || node.Nodes[0].Tag != null) return;
            node.Nodes.Clear();
            try
            {
                var folders = new DirectoryInfo((string)node.Tag).GetDirectories();
                Array.Sort(folders, delegate(DirectoryInfo a, DirectoryInfo b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
                foreach (var d in folders)
                    if ((d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0) Add(node.Nodes, d.FullName, d.Name);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        public void Show(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            var full = Path.GetFullPath(folder).TrimEnd('\\');
            var root = Path.GetPathRoot(full + "\\");
            TreeNode node = null;
            foreach (TreeNode n in Nodes)
                if (string.Equals((string)n.Tag, root, StringComparison.OrdinalIgnoreCase)) node = n;
            if (node == null) return;
            if (full.Length > root.Length)
                foreach (var part in full.Substring(root.Length).Split('\\'))
                {
                    Fill(node);
                    TreeNode next = null;
                    foreach (TreeNode n in node.Nodes)
                        if (string.Equals(n.Text, part, StringComparison.OrdinalIgnoreCase)) next = n;
                    if (next == null) break;
                    node = next;
                }
            SelectedNode = node;
            node.EnsureVisible();
        }

        public void Reload(string select)
        {
            var node = SelectedNode;
            if (node == null) return;
            node.Nodes.Clear();
            node.Nodes.Add(Pending);
            Fill(node);
            node.Expand();
            foreach (TreeNode n in node.Nodes)
                if (string.Equals((string)n.Tag, select, StringComparison.OrdinalIgnoreCase)) SelectedNode = n;
        }
    }
}
