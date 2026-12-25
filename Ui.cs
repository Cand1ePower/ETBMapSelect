using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Choose one language per process. All level identifiers are shared by both UIs.
internal static class Ui {
    internal const string Url = "https://ETBMapSelect.candlepower.cool/";
    internal const string Game = "1.6.0 (5424)";
    internal static readonly bool Chinese = String.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
                                                          "zh", StringComparison.OrdinalIgnoreCase);
    internal static string T(string zh, string en) { return Chinese ? zh : en; }
    internal static string Name {
        get { return T("ETB选图v", "ETB Map Select v") + Application.ProductVersion; }
    }
    internal static string Branch(string hint) {
        if (Chinese)
            return hint;
        switch (hint) {
        case "楼上刷卡":
            return "Card ↑";
        case "气球门":
            return "Balloons";
        case "刷卡":
            return "Keycard";
        case "跳井":
            return "Well";
        case "集齐A–D":
            return "All A–D";
        default:
            return hint;
        }
    }
    internal static void OpenSite() {
        try {
            Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
        } catch {
            MessageBox.Show(Url, Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
    internal static void Menu(ContextMenuStrip menu, Action quit) {
        menu.ShowImageMargin = false;
        menu.Items.Add(Name, null, delegate { OpenSite(); });
        menu.Items.Add(new ToolStripLabel(T("逃离后室  ", "Escape the Backrooms  ") + Game));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("退出", "Exit"), null, delegate { quit(); });
    }
}

// This game's shipping executable has no ProductVersion. Compare the installed
// Steam build, never an update target, a timestamp or a file hash as a number.
internal static class GameVersion {
    internal const long SteamBuild = 27108562;
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;
    static string Field(string data, string key) {
        return Regex.Match(data, @"^[ \t]*""" + key + @"""[ \t]+""([^""\r\n]+)""[ \t]*\r?$", Options)
            .Groups[1]
            .Value;
    }
    internal static bool NewerManifest(string data, string folder) {
        long id;
        return Field(data, "appid") == "1943950" &&
               String.Equals(Field(data, "installdir"), folder, StringComparison.OrdinalIgnoreCase) &&
               long.TryParse(Field(data, "buildid"), NumberStyles.None, CultureInfo.InvariantCulture, out id) &&
               id > SteamBuild;
    }
    internal static bool Newer(string exe) {
        if (String.IsNullOrEmpty(exe))
            return false;
        try {
            var folder = new FileInfo(exe).Directory;
            for (int i = 0; i < 3 && folder != null; i++)
                folder = folder.Parent;
            if (folder == null || folder.Parent == null || folder.Parent.Parent == null)
                return false;
            var apps = folder.Parent.Parent;
            if (!String.Equals(folder.Parent.Name, "common", StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(apps.Name, "steamapps", StringComparison.OrdinalIgnoreCase))
                return false;
            string manifest = Path.Combine(apps.FullName, "appmanifest_1943950.acf");
            return File.Exists(manifest) && NewerManifest(File.ReadAllText(manifest), folder.Name);
        } catch (IOException) {
            return false;
        } catch (UnauthorizedAccessException) {
            return false;
        } catch (ArgumentException) {
            return false;
        }
    }
    internal static void Prompt() {
        string question =
            Ui.T("游戏版本高于当前适配的 " + Ui.Game + "。\n前往官网查看更新吗？",
                 "Your game is newer than the supported build " + Ui.Game + ".\nCheck the website for an update?");
        if (MessageBox.Show(question, Ui.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Information) ==
            DialogResult.Yes)
            Ui.OpenSite();
    }
}
