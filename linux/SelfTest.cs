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
                new ToolsWindow(""), new HelpWindow(), new ChangelogWindow()
            };
            string[] names = { "welcome", "profile", "saved", "tools", "help", "changelog" };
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
            Check(info != null && info.Version == "9.0.0" && info.Url.EndsWith(".tar.gz") && Updater.Newer(info.Version, App.Version), "update check picks the Linux archive");
            var source = Path.Combine(work, "release");
            var target = Path.Combine(work, "installed");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(source, Updater.Program), "new");
            File.WriteAllText(Path.Combine(target, Updater.Program), "old");
            var archive = Path.Combine(work, "release.tar.gz");
            using (var file = File.Create(archive))
            using (var zip = new GZipStream(file, CompressionMode.Compress))
                TarFile.CreateFromDirectory(source, zip, false);
            Updater.Apply(archive, target);
            Check(File.ReadAllText(Path.Combine(target, Updater.Program)) == "new", "update replaces the program");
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
            SelfTest.Check(File.Exists(LayoutFile(workspace)) && File.ReadAllText(LayoutFile(workspace)).Contains("\"items\""), "floating panel saved on close");
        }
    }
}
