// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ImageShackClient.Donnees;

namespace ImageShackClient.Vues;

// The five links of a file, each with a Copy button (commun.js champsLiens)
public static class ChampsLiens
{
    public static Grid Creer(Fichier f)
    {
        var l = Liens.De(f);
        var g = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 120 });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        (string, string)[] lignes =
        {
            (L.T("Lien brut", "Raw link"), l.Direct),
            (L.T("Page ImageShack", "ImageShack page"), l.Page),
            (L.T("Forum (BBCode)", "Forum (BBCode)"), l.BBCode),
            (L.T("Site / blog (HTML)", "Website / blog (HTML)"), l.Html),
            l.Hebergeur == "catbox" ? (L.T("Lien Catbox", "Catbox link"), l.Original) : (L.T("Lien NoelShack (JVC)", "NoelShack link (JVC)"), l.Original),
        };
        for (int i = 0; i < lignes.Length; i++)
        {
            var (libelle, valeur) = lignes[i];
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var etiquette = new TextBlock { Text = libelle + L.T(" :", ":"), Foreground = Ui.Pinceau("Texte.Gris"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 3) };
            var champ = new TextBox { Text = valeur, Style = (Style)Application.Current.FindResource("ChampLien"), Margin = new Thickness(0, 0, 4, 3) };
            champ.GotKeyboardFocus += (_, _) => champ.SelectAll();
            champ.PreviewMouseLeftButtonDown += (_, e) => { if (!champ.IsKeyboardFocusWithin) { e.Handled = true; champ.Focus(); } };
            var bouton = new Button { Content = L.T("Copier", "Copy"), MinWidth = 64, Height = 22, Margin = new Thickness(0, 0, 0, 3) };
            bouton.Click += (_, _) => Notification.Copier(valeur, L.T(libelle + " copié !", libelle + " copied!"));
            Grid.SetRow(etiquette, i); Grid.SetRow(champ, i); Grid.SetRow(bouton, i);
            Grid.SetColumn(champ, 1); Grid.SetColumn(bouton, 2);
            g.Children.Add(etiquette); g.Children.Add(champ); g.Children.Add(bouton);
        }
        return g;
    }

    // Thumbnail of a file: the image, the frame taken from a video, or a video tile
    public static FrameworkElement Vignette(Fichier f, double taille)
    {
        var l = Liens.De(f);
        var source = Vignettes.Distante(l.MiniDirecte, (int)(taille * 2));
        var cadre = new Grid { Width = taille, Height = taille, Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF6, 0xFA)) };
        if (source != null) cadre.Children.Add(new Image { Source = source, Stretch = Stretch.Uniform });
        if (l.Video)
        {
            if (source == null) cadre.Background = new LinearGradientBrush(Color.FromRgb(0x3A, 0x45, 0x55), Color.FromRgb(0x14, 0x1A, 0x22), 90);
            cadre.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M0,0 L10,6 L0,12 Z"), Fill = Brushes.White, Stroke = new SolidColorBrush(Color.FromArgb(0x90, 0, 0, 0)), StrokeThickness = 0.8,
                Width = 12, Height = 14, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.92,
            });
        }
        return cadre;
    }
}
