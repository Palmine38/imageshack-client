// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageShackClient.Aero;
using ImageShackClient.Vues;

namespace ImageShackClient;

// Windows 7 dialog layout: white content with a blue main instruction, grey button
// strip at the bottom, inside the glass frame
internal static class Dialogue
{
    public static FrameworkElement Corps(UIElement contenu, UIElement? gauche, params Button[] boutons)
    {
        var bas = new DockPanel { LastChildFill = false };
        if (gauche != null)
        {
            DockPanel.SetDock(gauche, Dock.Left);
            bas.Children.Add(gauche);
        }
        foreach (var b in boutons.Reverse())
        {
            b.MinWidth = 75;
            b.Height = 23;
            b.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(b, Dock.Right);
            bas.Children.Add(b);
        }
        var bande = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF0, 0xF0)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xDF, 0xDF, 0xDF)),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(12, 10, 12, 10),
            Child = bas,
        };
        DockPanel.SetDock(bande, Dock.Bottom);
        var dock = new DockPanel();
        dock.Children.Add(bande);
        dock.Children.Add(new Border { Padding = new Thickness(12, 12, 14, 14), Child = contenu });
        return new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xDB, 0xEC, 0xFD)),
            BorderThickness = new Thickness(1),
            Child = new Border { BorderBrush = new SolidColorBrush(Color.FromRgb(0x62, 0x6C, 0x76)), BorderThickness = new Thickness(1), Background = Brushes.White, Child = dock },
        };
    }

    public static TextBlock Instruction(string texte) => new()
    {
        Text = texte,
        FontSize = 15.5,
        Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x33, 0x99)),
        Margin = new Thickness(0, 0, 0, 8),
        TextWrapping = TextWrapping.Wrap,
    };
}

// Yes / no question in the Windows 7 style
public sealed class Confirmation : FenetreAero
{
    private Confirmation(string question, string detail, string oui)
    {
        Title = "ImageShack";
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Images/app.ico"));
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        AfficherAgrandir = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var g = new DockPanel();
        var ico = new Image { Source = Ui.Icone("Ico.Attention"), Width = 32, Height = 32, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 0) };
        DockPanel.SetDock(ico, Dock.Left);
        g.Children.Add(ico);
        var p = new StackPanel();
        p.Children.Add(Dialogue.Instruction(question));
        p.Children.Add(new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap });
        g.Children.Add(p);
        var ok = new Button { Content = oui, IsDefault = true };
        ok.Click += (_, _) => DialogResult = true;
        var non = new Button { Content = L.T("Annuler", "Cancel"), IsCancel = true };
        Content = Dialogue.Corps(g, null, ok, non);
    }

    public static bool Demander(Window owner, string question, string detail, string oui)
        => new Confirmation(question, detail, oui) { Owner = owner }.ShowDialog() == true;
}

public sealed class FenetreAPropos : FenetreAero
{
    public FenetreAPropos()
    {
        Title = L.T("À propos d'ImageShack", "About ImageShack");
        Icon = Ui.Icone("Ico.Aide");
        Width = 430;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        AfficherAgrandir = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var pile = new StackPanel();
        var entete = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        entete.Children.Add(new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Images/papillon-48.png")), Width = 48, Height = 48, Margin = new Thickness(0, 0, 12, 0) });
        var titre = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titre.Children.Add(new TextBlock { Text = "ImageShack", FontSize = 20, Foreground = Ui.Pinceau("Texte.Bleu") });
        titre.Children.Add(Ui.Gris($"Version {typeof(FenetreAPropos).Assembly.GetName().Version?.ToString(3)}"));
        entete.Children.Add(titre);
        pile.Children.Add(entete);
        pile.Children.Add(new Separator { Margin = new Thickness(0, 0, 0, 10) });
        pile.Children.Add(new TextBlock { Text = L.T("Hébergement d'images et vidéos gratuit, sans inscription.", "Free image and video hosting, no sign-up."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
        pile.Children.Add(new TextBlock { Text = "© 2026 ImageShack. A Palmine & Antquu Production.", Margin = new Thickness(0, 0, 0, 2) });
        pile.Children.Add(Ui.Gris(L.T("Logiciel libre sous licence GNU GPL v3 ou ultérieure.", "Free software under the GNU GPL v3 or later.")));
        var lien = new Button { Style = (Style)Application.Current.FindResource("Lien"), Content = "imageshack.vercel.app", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        lien.Click += (_, _) => MainWindow.Ouvrir(Donnees.Liens.Site);
        pile.Children.Add(lien);
        var ok = new Button { Content = "OK", IsDefault = true, IsCancel = true };
        ok.Click += (_, _) => Close();
        Content = Dialogue.Corps(pile, null, ok);
    }
}
