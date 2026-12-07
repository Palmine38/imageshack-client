// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;

namespace ImageShackClient;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // An unexpected error is written down instead of closing the app silently
        DispatcherUnhandledException += (_, ev) =>
        {
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "imageshack-erreurs.txt"), DateTime.Now + Environment.NewLine + ev.Exception + Environment.NewLine + Environment.NewLine); } catch { }
            ev.Handled = true;
        };
        var args = e.Args;
        string? Arg(string nom) { int i = Array.IndexOf(args, nom); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        // --langue fr|en overrides the saved choice (used for screenshots)
        if (Arg("--langue") is string l) { var r = Donnees.Reglages.Charger(); r.Langue = l; r.Sauver(); }

        var w = new MainWindow();
        MainWindow = w;
        // --position x,y,w,h places the window (used for screenshots)
        if (Arg("--position") is string p && p.Split(',').Select(double.Parse).ToArray() is { Length: 4 } v)
        {
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            (w.Left, w.Top, w.Width, w.Height) = (v[0], v[1], v[2], v[3]);
            w.Topmost = true;
        }
        w.Show();
        w.Activate();
    }
}
