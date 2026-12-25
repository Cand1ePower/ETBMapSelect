using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

// Offline tests. No game process, install directory or saved games are accessed.
static class Checks {
    static void Assert(bool value, string description) {
        if (!value)
            throw new InvalidOperationException(description);
    }
    [STAThread]
    public static void Main(string[] args) {
        try {
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(args[0]);
            Application.EnableVisualStyles();
            Run(args[0]);
            Console.WriteLine(args[0] + " OK");
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            Environment.ExitCode = 1;
        }
    }
    static void Run(string language) {
        bool zh = language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        Assert(Ui.Chinese == zh, "Windows UI language");
        Assert(Ui.Name == (zh ? "ETB选图v1.0.1" : "ETB Map Select v1.0.1"), Ui.Name);
        Assert(new Uri(Ui.Url).Host == "etbmapselect.candlepower.cool", "website");
        string common =
            "\"APPID\" \"1943950\"\r\n  \"InstallDir\" \"EscapeTheBackrooms\"\r\n \"TargetBuildID\" \"99999999\"\n";
        Func<string, bool> newer = x =>
            GameVersion.NewerManifest(common + "\t\"BuildID\" \"" + x + "\"\r\n", "escapethebackrooms");
        foreach (string value in new[] { "", "x", "-1", "27108561", "27108562", "9999999999999999999999" })
            Assert(!newer(value), "false update prompt for " + value);
        Assert(newer("27108563"), "newer local build");
        Assert(!GameVersion.NewerManifest(common, "EscapeTheBackrooms"), "pending update");
        Assert(!GameVersion.NewerManifest(common.Replace("1943950", "1") + "\"buildid\" \"99999999\"",
                                          "EscapeTheBackrooms"),
               "wrong app");
        Assert(!GameVersion.NewerManifest(common + "\"buildid\" \"99999999\"", "different"), "wrong library");
        using (var menu = new ContextMenuStrip()) {
            bool quit = false;
            Ui.Menu(menu, () => quit = true);
            Assert(menu.Items.Count == 4 && menu.Items[0].Text == Ui.Name && menu.Items[1].Text.EndsWith(Ui.Game) &&
                       menu.Items[2] is ToolStripSeparator && menu.Items[3].Text == (zh ? "退出" : "Exit"),
                   "tray menu");
            menu.AutoSize = false;
            menu.Size = menu.GetPreferredSize(Size.Empty);
            menu.PerformLayout();
            using (var b = new Bitmap(menu.Width, menu.Height)) {
                menu.DrawToBitmap(b, menu.ClientRectangle);
                b.Save("dist/" + language + "-tray.png");
            }
            menu.Items[3].PerformClick();
            Assert(quit, "exit");
        }
        using (var bar = new GameRoomBar()) {
            Assert(bar.Count == 8, "default limit");
            bar.SetValue(17);
            Assert(bar.Count == 16, "max");
            bar.SetValue(4);
            Assert(bar.Count == 5, "min");
        }
        Assert(!GameRoomBar.Banners((x, y) => 0x2288bb), "yellow room");
        Assert(!GameRoomBar.Banners((x, y) => x > 0 ? 0xeeeeee : 0x222222), "missing second card");
        Assert(GameRoomBar.Banners((x, y) => 0xeeeeee), "two title strips");
        using (var tip = new StartupTip(SystemIcons.Application)) {
            Assert(tip.Hint.Contains(zh ? "玩游戏" : "Play"), "launch tip");
            for (int i = 0; i < 10; i++) {
                Assert(StartupTip.SecondsLeft(i * 1000) == 10 - i, "countdown tick");
                Assert(StartupTip.SecondsLeft(i * 1000 + 999) == 10 - i, "full final second");
            }
            Assert(StartupTip.SecondsLeft(10000) == 0 && StartupTip.SecondsLeft(10500) == 0, "auto close");
            Assert(StartupTip.CountdownText(10) == (zh ? "10 秒后自动关闭弹窗" : "This window closes in 10 seconds."), "countdown");
            Assert(StartupTip.CountdownText(1) == (zh ? "1 秒后自动关闭弹窗" : "This window closes in 1 second."), "last second");
            using (var b = new Bitmap(tip.Width, tip.Height)) {
                tip.DrawToBitmap(b, tip.ClientRectangle);
                var button = tip.Controls[0];
                Assert(button.Text == (zh ? "知道了" : "OK"), "dismiss button");
                button.DrawToBitmap(b, button.Bounds);
                b.Save("dist/" + language + "-start.png");
            }
        }
        using (var tree = new TravelTree()) {
            Assert(Routes.rows.Length == 49 && Routes.rows.Count(x => x[2] != "") == 32, "route counts");
            foreach (var r in Routes.rows) {
                tree.ResetSelection();
                string hit = null;
                tree.Travel = id => hit = id;
                tree.Choose(r[0]);
                Assert(hit == null, "sent before confirmation");
                tree.Choose("ok");
                Assert(hit == TravelTree.Target(r[0]) && Routes.Find(hit)[2] != "", "invalid target " + r[0]);
                Assert(zh || !Ui.Branch(r[3]).Any(ch => ch >= 0x4e00 && ch <= 0x9fff), "untranslated branch");
            }
            Assert(TravelTree.Target("1") == "0" && TravelTree.Target("winter") == "plus", "walk destinations");
            tree.ResetSelection();
            tree.Choose("#0");
            tree.Choose("1");
            Render(tree, language + "-map", 1420, 864);
            tree.Choose("#8");
            tree.Choose("8b");
            var landing = typeof(TravelTree).GetField("landing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert((string)landing.GetValue(tree) == "8", "LEVEL 8 landing must stay highlighted");
            Render(tree, language + "-walk", 1477, 899);
            tree.Choose("winter");
            Render(tree, language + "-winter", 1420, 864);
            tree.Choose("final:back");
            Render(tree, language + "-small", 1024, 623);
        }
    }
    static void Render(TravelTree tree, string name, int width, int height) {
        tree.ClientSize = new Size(width, height);
        using (var b = new Bitmap(width, height)) using (var g = Graphics.FromImage(b)) {
            typeof(TravelTree)
                .GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(tree, new object[] { new PaintEventArgs(g, tree.ClientRectangle) });
            b.Save("dist/" + name + ".png");
        }
    }
}
