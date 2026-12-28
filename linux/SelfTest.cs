using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;

namespace HueEditor
{
    public static class SelfTest
    {
        public static List<string> Report = new List<string>();
        static int failed;

        public static void Check(bool ok, string what)
        {
            if (!ok) failed++;
            Report.Add((ok ? "OK    " : "FAIL  ") + what);
        }

        public static void Shot(Window w, string path)
        {
            Settle();
            var frame = w.CaptureRenderedFrame();
            if (frame != null) frame.Save(path);
            Check(frame != null, "screenshot " + Path.GetFileName(path));
        }

        public static void Settle()
        {
            for (int i = 0; i < 4; i++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }

        public static int Run(string client, string outDir)
        {
            Directory.CreateDirectory(outDir);
            try
            {
                AppBuilder.Configure<DyeApp>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithInterFont().SetupWithoutStarting();
                var work = Path.Combine(outDir, "work");
                if (Directory.Exists(work)) Directory.Delete(work, true);
                Directory.CreateDirectory(work);
                Program.Root = work;
                L.Language = "en";
                var window = new MainWindow { SettingsFile = Config.Profiles(work), WindowState = WindowState.Normal, Width = 1500, Height = 880 };
                window.Show();
                window.Exercise(client, outDir, work);
                Dialogs(window, outDir, work);
                Updates(work);
                Languages(client, outDir, work);
            }
            catch (Exception ex) { Check(false, "exception: " + ex); }
            Report.Add(failed == 0 ? "RESULT OK" : "RESULT FAILED " + failed);
            File.WriteAllLines(Path.Combine(outDir, "report.txt"), Report);
            foreach (var line in Report) Console.WriteLine(line);
            return failed == 0 ? 0 : 1;
        }

        static void Dialogs(MainWindow main, string outDir, string work)
        {
            var list = new List<Profile> { new Profile { Name = "Test", Dir = work } };
            ProfileStore.Save(Config.Profiles(work), list);
            Check(ProfileStore.Load(Config.Profiles(work)).Count == 1, "profile saved and loaded");
            Window[] dialogs =
            {
                new WelcomeWindow(), new ProfileWindow(Config.Profiles(work), true), new SavedWindow(2, Path.Combine(work, "hues.mul"), null),
                new ToolsWindow(""), new HelpWindow(), new ChangelogWindow(), new FolderDialog("Test", work),
                new FileDialog(true, L.T("Zapisz jako"), "hues.mul|*.mul", work, "hues.mul")
            };
            string[] names = { "welcome", "profile", "saved", "tools", "help", "changelog", "folder", "file" };
            for (int i = 0; i < dialogs.Length; i++)
            {
                dialogs[i].Show();
                Shot(dialogs[i], Path.Combine(outDir, names[i] + ".png"));
                var help = dialogs[i] as HelpWindow;
                if (help != null)
                    for (int s = 0; s < Guide.Slides.Length; s++)
                    {
                        help.Index = s;
                        Settle();
                        using (var picture = HelpWindow.Screenshot(Guide.Slides[s].Image)) Check(picture != null, "help slide " + Guide.Slides[s].Image);
                    }
                dialogs[i].Close();
            }
        }

        static void Updates(string work)
        {
            var json = "{\"tag_name\":\"v9.0.0\",\"assets\":[{\"browser_download_url\":\"https://github.com/" + Updater.Repository +
                "/releases/download/v9.0.0/UO-Dye-Tub.zip\"},{\"browser_download_url\":\"https://github.com/" + Updater.Repository +
                "/releases/download/v9.0.0/UO-Dye-Tub-linux-x64-v9.0.0.tar.gz\"}]}";
            var info = Updater.Parse(json);
            bool windows = OperatingSystem.IsWindows();
            var program = windows ? Updater.WindowsProgram : Updater.Program;
            var pending = Updater.Parse("{\"tag_name\":\"v9.0.0\",\"assets\":[]}");
            Check(pending != null && pending.Url == null, "new release without a package is noticed");
            var data = new byte[] { 1, 2, 3 };
            var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data));
            var signed = Updater.Parse(json.Replace("{\"browser_download_url\"", "{\"size\":3,\"digest\":\"sha256:" + digest + "\",\"browser_download_url\""));
            Check(Updater.Matches(data, signed) && !Updater.Matches(new byte[] { 1, 2, 4 }, signed) && !Updater.Matches(new byte[] { 1 }, signed), "download is verified");
            Check(info != null && info.Version == "9.0.0" && info.Url.EndsWith(windows ? ".zip" : ".tar.gz") && Updater.Newer(info.Version, App.Version), "update check picks the archive for this system");
            var source = Path.Combine(work, "release");
            var target = Path.Combine(work, "installed");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(source, program), "new");
            File.WriteAllText(Path.Combine(target, program), "old");
            var archive = Path.Combine(work, windows ? "release.zip" : "release.tar.gz");
            if (windows) ZipFile.CreateFromDirectory(source, archive);
            else
            {
                using (var file = File.Create(archive))
                using (var zip = new GZipStream(file, CompressionMode.Compress))
                    TarFile.CreateFromDirectory(source, zip, false);
            }
            Updater.Apply(archive, target);
            Check(File.ReadAllText(Path.Combine(target, program)) == "new", "update replaces the program");
            Updater.Clean(target);
            Check(Directory.GetFiles(target, "*.old").Length == 0, "old files removed");
        }

        static void Languages(string client, string outDir, string work)
        {
            var folder = Path.Combine(outDir, "languages");
            Directory.CreateDirectory(folder);
            foreach (var code in L.Codes)
            {
                L.Language = code;
                L.Missing.Clear();
                var window = new MainWindow { SettingsFile = Config.Profiles(Path.Combine(work, "lang-" + code)), WindowState = WindowState.Normal, Width = 1500, Height = 880 };
                window.Show();
                Check(window.Load(client) == null, code + ": client loaded");
                Window[] dialogs = { new WelcomeWindow(), new ProfileWindow(Config.Profiles(work), true), new ToolsWindow(""), new HelpWindow(), new ChangelogWindow() };
                foreach (var d in dialogs) { d.Show(); Settle(); }
                var help = (HelpWindow)dialogs[3];
                for (int s = 0; s < Guide.Slides.Length; s++) help.Index = s;
                Shot(window, Path.Combine(folder, code + ".png"));
                foreach (var d in dialogs) d.Close();
                if (code != "en" && code != "pl") Check(L.Missing.Count == 0, code + ": missing texts " + L.Missing.Count + " " + string.Join(" / ", L.Missing.Take(5)));
                window.Close();
                Settle();
            }
        }
    }

    public partial class MainWindow
    {
        void Drag(Control surface, Point from, double down, double right = 0)
        {
            var at = surface.TranslatePoint(from, this).Value;
            var to = at + new Point(right, down);
            this.MouseDown(at, Avalonia.Input.MouseButton.Left);
            this.MouseMove(to, Avalonia.Input.RawInputModifiers.LeftMouseButton);
            this.MouseUp(to, Avalonia.Input.MouseButton.Left);
            SelfTest.Settle();
        }

        void ResizeByEdge(string layout)
        {
            SelfTest.Settle();
            var surface = (DockSurface)dock.Child;
            var group = surface.Groups().First(t => t.Bounds.Bottom >= surface.Bounds.Height - 1);
            double before = group.Bounds.Height;
            Drag(surface, new Point(group.Bounds.Center.X, group.Bounds.Bottom - 2), -150);
            SelfTest.Check(group.Bounds.Height < before - 100 && surface.Gaps().Count() == 1, "panel shortened by its bottom edge: " + before + " -> " + group.Bounds.Height);
            var saved = dock.Serialize();
            SelfTest.Check(dock.Restore(saved) && surface.Gaps().Count() == 1, "shortened panel kept in layout");
            SelfTest.Settle();
            group = surface.Groups().First(t => surface.Gaps().Any(g => g.Bounds.X == t.Bounds.X && g.Bounds.Y > t.Bounds.Y));
            Drag(surface, new Point(group.Bounds.Center.X, group.Bounds.Bottom + 3), 400);
            SelfTest.Check(!surface.Gaps().Any(), "empty area removed when dragged back");
            SelfTest.Settle();
            group = surface.Groups().First(g => g.Sides);
            var others = surface.Groups().Where(g => g != group).Select(g => g.Bounds).ToList();
            double wide = group.Bounds.Width;
            Drag(surface, new Point(group.Bounds.Right - 2, group.Bounds.Center.Y), 0, -150);
            SelfTest.Settle();
            SelfTest.Check(group.Bounds.Width < wide - 100 && surface.Gaps().Count() == 1, "single panel narrowed: " + wide + " -> " + group.Bounds.Width);
            SelfTest.Check(others.SequenceEqual(surface.Groups().Where(g => g != group).Select(g => g.Bounds)), "other panels untouched");
            Drag(surface, new Point(group.Bounds.Right + 3, group.Bounds.Center.Y), 0, 400);
            SelfTest.Check(!surface.Gaps().Any(), "narrowed panel widened back");
            dock.Restore("main h 0.21 0 t hues hues h 0.512 0 v 0.57 0 h 0.479 0 t anim anim t doll doll v 0.77 0 t editor editor e h 0.66 0 v 0.5 0 t sets sets t body body t items items");
            SelfTest.Settle();
            var preview = surface.Groups().First(g => g.Active == "anim");
            var doll = surface.Groups().First(g => g.Active == "doll");
            double start = preview.Bounds.Width, both = start + doll.Bounds.Width;
            Drag(surface, new Point(preview.Bounds.Right + 3, preview.Bounds.Center.Y), 0, 100);
            SelfTest.Check(preview.Bounds.Width > start + 60, "bar between side by side panels moves: " + start + " -> " + preview.Bounds.Width + " of " + both);
            Drag(surface, new Point(preview.Bounds.Right + 3, preview.Bounds.Center.Y), 0, -200);
            SelfTest.Check(preview.Bounds.Width < start - 30, "bar moves back: " + preview.Bounds.Width);
            dock.Restore(layout);
            SelfTest.Settle();
        }

        public void Exercise(string client, string outDir, string work)
        {
            var load = Load(client);
            SelfTest.Check(load == null, "client loaded " + load);
            if (load != null) return;
            SelfTest.Settle();
            SelfTest.Check(hues.Real > 0 && uo.Items.Length > 0, "hues " + hues.Real + ", items " + uo.Items.Length);
            SelfTest.Shot(this, Path.Combine(outDir, "main.png"));

            SelectHue(0);
            var original = (ushort[])Cur.Colors.Clone();
            for (int mode = 0; mode < Variations.Modes.Length; mode++)
            {
                rndMode.SelectedIndex = mode;
                SelfTest.Settle();
                for (int type = 0; type < styleKeys.Length; type++)
                {
                    rndStyle.SelectedIndex = type;
                    Randomize();
                }
                SelfTest.Check(styleKeys.Length > 0 && !Cur.Colors.All(c => c == 0), "random mode " + mode);
            }
            var before = (ushort[])Cur.Colors.Clone();
            strip.SelectAll();
            Reverse();
            SelfTest.Check(!Cur.Colors.SequenceEqual(before), "reverse changes colours");
            UndoRedo(undo, redo);
            SelfTest.Check(Cur.Colors.SequenceEqual(before), "undo");
            UndoRedo(redo, undo);
            SelfTest.Check(!Cur.Colors.SequenceEqual(before), "redo");
            Gradient();
            Smooth();
            foreach (GradientDir d in Enum.GetValues(typeof(GradientDir))) DirectionalGradient(d);
            strip.SelA = 0; strip.SelB = 3;
            CopySegment();
            strip.SelA = strip.SelB = 10;
            PasteSegment();
            SelfTest.Check(Cur.Colors.Skip(10).Take(4).SequenceEqual(Cur.Colors.Take(4)), "segment copy and paste");
            strip.SelA = 5; strip.SelB = 6;
            ToggleLock();
            var locked = Cur.Colors[5];
            strip.SelectAll();
            DeleteSegment();
            SelfTest.Check(Cur.Colors[5] == locked && Cur.Colors[0] == 0, "locked colour survives delete");
            strip.SelA = 5; strip.SelB = 6;
            ToggleLock();
            strip.SelectAll();
            sHue.Value = 40;
            Randomize();
            AdjustSliders();
            CommitSliders();
            picker.SetColor(System.Drawing.Color.FromArgb(200, 40, 40));
            PaintSelection(picker.Value);
            CommitAdjust();
            hex.Text = "#2040C0";
            TypedColor();
            CopyHue();
            SelectHue(1);
            Paste();
            SelfTest.Check(hues.IsModified(1), "paste whole hue");
            Revert();
            SelfTest.Check(!hues.IsModified(1), "revert");

            var txt = Path.Combine(work, "palette.txt");
            var png = Path.Combine(work, "palette.png");
            SelectHue(0);
            WritePalette(txt, Cur);
            WritePalette(png, Cur);
            SelfTest.Check(ReadPalette(txt).SequenceEqual(Cur.Colors), "palette txt round trip");
            SelfTest.Check(ReadPalette(png).Length == 32, "palette from image");

            var target = Path.Combine(work, "hues.mul");
            File.Copy(hues.Path, target);
            var saved = (ushort[])Cur.Colors.Clone();
            Cur.Name = "selftest";
            var backup = hues.Save(target);
            var reread = HueFile.Load(target);
            SelfTest.Check(backup != null && File.Exists(backup), "backup created");
            SelfTest.Check(reread.Hues[0].Colors.SequenceEqual(saved) && reread.Hues[0].Name == "selftest", "saved hues.mul reads back");

            CreateSet("test");
            PutInSet(0);
            PutInSet(1);
            AddEmpty();
            SelfTest.Check(CurrentSet.Hues.Count == 3 && drafts.Count == 1, "hue set with a new colour");
            int draft = drafts[0];
            rndMode.SelectedIndex = Variations.Gradients;
            SelfTest.Settle();
            Randomize();
            int slot = hues.Real - 1;
            Assign(draft, slot);
            SelfTest.Check(drafts.Count == 0 && hues.IsModified(slot), "new colour assigned to an ID");
            LoadSets();
            SelfTest.Check(CurrentSet != null && CurrentSet.Hues.Count == 3, "sets saved to disk");
            RandomFromSet();

            int second = NewDraft();
            int place = hues.Real - 2;
            Assign(second, place);
            SelectHue(place);
            Change(c => c[31] ^= 1);
            var written = assigned.Where(p => hues.IsModified(p.Value)).Select(p => p.Key).ToList();
            var other = Path.Combine(work, "assigned.mul");
            File.Copy(hues.Path, other, true);
            hues.Save(other);
            foreach (int i in written) assigned.Remove(i);
            SaveDrafts();
            SelfTest.Check(DraftStore.Load(DraftsFile, uo.Dir, HueFile.Load(other)).Count == 0, "assigned colour edited before saving does not return");

            SelectHue(2);
            var was = (ushort[])Cur.Colors.Clone();
            Change(c => c[0] ^= 1);
            Rename("kept");
            UndoRedo(undo, redo);
            SelfTest.Check(Cur.Name == "kept" && Cur.Colors.SequenceEqual(was), "undo keeps a name typed later");
            SelectNoColor();
            Change(c => c[0] ^= 1);
            LeaveNoColor();
            UndoRedo(undo, redo);
            var chosen = (ushort[])Cur.Colors.Clone();
            SelectNoColor();
            DeleteSegment();
            colorClip = new ushort[] { 123 };
            PasteSegment();
            SelfTest.Check(Cur.Colors.SequenceEqual(chosen), "no colour: delete and paste change nothing");
            colorClip = null;
            LeaveNoColor();
            rndMode.SelectedIndex = Variations.Cross;
            Randomize();

            SelectHue(0);
            itemSearch.Text = "plate";
            SelfTest.Settle();
            SelfTest.Check(Ids(itemList).Count > 0, "item search by name: " + Ids(itemList).Count);
            var plate = uo.Items.First(t => t.Wearable && t.Anim > 0 && t.Name.Contains("plate") && uo.Art(t.Id) != null);
            SelectItem(plate.Id);
            AddToOutfit();
            SelfTest.Check(scene.Outfit.Count == 1, "item added to outfit");
            itemSearch.Text = "0x1F03";
            SelfTest.Settle();
            SelfTest.Check(scene.Selected.Id == 0x1F03, "item by ID");
            itemSearch.Text = "";
            RandomItem();
            SetGender(true);
            SetGender(false);
            for (int d = 0; d < 8; d++) { direction = d; UpdateAnim(); }
            direction = 1;
            SelfTest.Check(actionIds.Count > 0 && animView.Canvas != null && animView.Canvas.Pixels.Any(p => p != 0), "character animation");
            SelfTest.Check(paperView.Canvas.Pixels.Any(p => p != 0), "paperdoll");
            var jpg = Path.Combine(outDir, "export.jpg");
            SaveJpeg(animView.Canvas, animView.Fill, 4, jpg);
            SelfTest.Check(new FileInfo(jpg).Length > 500, "JPG export");

            dock.Select("body");
            LoadBodies();
            SelfTest.Check(bodies.Count > 0, "creature bodies " + bodies.Count);
            ShowBody(bodies[0]);
            SelfTest.Check(Creature && actionIds.Count > 0, "creature preview");
            SelfTest.Shot(this, Path.Combine(outDir, "creature.png"));
            creatureMode.IsChecked = false;
            dock.Select("items");
            dock.Select("sets");
            SelectHue(0);
            SelfTest.Shot(this, Path.Combine(outDir, "sets.png"));

            var layout = dock.Serialize();
            foreach (var id in new[] { "hues", "doll", "editor", "anim", "items", "body" })
            {
                dock.FloatForTest(id);
                SelfTest.Settle();
                SelfTest.Check(dock.IsOpen(id), "panel floats: " + id);
                dock.Restore(layout);
                SelfTest.Settle();
            }
            dock.Toggle("anim");
            SelfTest.Check(!dock.IsOpen("anim"), "panel closed");
            SelfTest.Check(dock.Restore(layout) && dock.IsOpen("anim"), "layout restored");
            ResizeByEdge(layout);
            var spare = FirstFree();
            SelfTest.Check(spare != null && hues.Hues[int.Parse(spare) - 1].IsFree && int.Parse(spare) > 1 && !hues.Hues.Skip(1).Take(int.Parse(spare) - 2).Any(h => h.IsFree), "first free hue: " + spare);

            var converted = Path.Combine(work, "uop");
            var back = Path.Combine(work, "mul");
            Directory.CreateDirectory(converted);
            Directory.CreateDirectory(back);
            if (File.Exists(Files.Find(client, "art.mul")))
            {
                ToolsWindow.Convert(client, converted, false, true, null);
                ToolsWindow.Convert(converted, back, false, false, null);
                SelfTest.Check(new FileInfo(Path.Combine(back, "art.mul")).Length > 0, "MUL to UOP and back");
            }
            else
            {
                ToolsWindow.Convert(client, back, false, false, null);
                SelfTest.Check(new FileInfo(Path.Combine(back, "art.mul")).Length > 0, "UOP to MUL");
            }

            dock.FloatForTest("items");
            SelfTest.Settle();
            closeNow = true;
            Close();
            SelfTest.Settle();
            SelfTest.Check(File.Exists(LayoutFile(workspace)) && File.ReadAllText(LayoutFile(workspace)).Contains("\nfloat "), "floating panel saved on close");
        }
    }
}
