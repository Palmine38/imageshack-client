// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Linq;
using ImageShackClient.Donnees;

namespace ImageShackClient.Vues;

// Home page and the dedicated upload pages (index.html + app.js VARIANTES)
public sealed class VueEnvoi : UserControl, IVue
{
    private static readonly Dictionary<string, (string fr, string en)[]> Variantes = new()
    {
        ["accueil"] = new[]
        {
            ("Hébergez vos <span>images</span> et <span>vidéos</span>", "Upload your <span>images</span> and <span>videos</span>"),
            ("Gratuit, rapide, sans inscription.<br/>Déposez vos images et vidéos ici ou cliquez pour parcourir.", "Free, fast, no sign-up.<br/>Drop your images and videos here or click to browse."),
            ("Images et vidéos (MP4, WEBM, MOV...) · 200 Mo max · Ctrl+V pour coller", "Images and videos (MP4, WEBM, MOV...) · 200 MB max · Ctrl+V to paste"),
        },
        ["photo"] = new[]
        {
            ("Hébergez vos <span>photos</span>", "Upload your <span>photos</span>"),
            ("Vos souvenirs en ligne en un clic.<br/>Déposez vos photos ici ou cliquez pour parcourir.", "Your memories online in one click.<br/>Drop your photos here or click to browse."),
            ("JPG, PNG, WEBP, BMP, TIFF · 200 Mo max par photo", "JPG, PNG, WEBP, BMP, TIFF · 200 MB max per photo"),
        },
        ["gif"] = new[]
        {
            ("Hébergez vos <span>GIF</span>", "Upload your <span>GIFs</span>"),
            ("Vos GIF animés restent animés.<br/>Déposez vos GIF ici ou cliquez pour parcourir.", "Animated GIFs stay animated.<br/>Drop your GIFs here or click to browse."),
            ("GIF animés ou fixes · 20 Mo max par GIF", "Animated or still GIFs · 20 MB max per GIF"),
        },
        ["video"] = new[]
        {
            ("Hébergez vos <span>vidéos</span>", "Upload your <span>videos</span>"),
            ("Vos vidéos en ligne, sans inscription.<br/>Déposez vos vidéos ici ou cliquez pour parcourir.", "Your videos online, no sign-up.<br/>Drop your videos here or click to browse."),
            ("MP4, WEBM, MOV, MKV, AVI · 200 Mo max par vidéo", "MP4, WEBM, MOV, MKV, AVI · 200 MB max per video"),
        },
        ["capture"] = new[]
        {
            ("Hébergez vos <span>captures</span>", "Upload your <span>screenshots</span>"),
            ("Faites une capture d'écran puis appuyez sur <strong>Ctrl+V</strong> dans cette fenêtre.<br/>Vous pouvez aussi déposer le fichier ou cliquer pour parcourir.", "Take a screenshot, then press <strong>Ctrl+V</strong> in this window.<br/>You can also drop the file or click to browse."),
            ("Impr. écran ou Windows + Maj + S, puis Ctrl+V", "Print Screen or Windows + Shift + S, then Ctrl+V"),
        },
        ["multiple"] = new[]
        {
            ("Envoi <span>multiple</span>", "Bulk <span>upload</span>"),
            ("Jusqu'à 20 fichiers d'un coup, envoyés les uns après les autres.<br/>Sélectionnez-les tous ou glissez-les ici.", "Up to 20 files at once, uploaded one after the other.<br/>Select them all or drag them here."),
            ("Jusqu'à 20 images ou vidéos · 200 Mo max par fichier", "Up to 20 images or videos · 200 MB max per file"),
        },
    };

    private readonly MainWindow fenetre;
    private readonly Rendu rendu;
    private readonly ScrollViewer defilement;
    private readonly ListeEnvois liste;

    public string? SousTitre => L.T("Gratuit et sans inscription", "Free, no sign-up");

    public VueEnvoi(MainWindow fenetre, string variante)
    {
        this.fenetre = fenetre;
        rendu = new Rendu(fenetre.OuvrirLien);
        (defilement, var corps) = Ui.Page();
        corps.MaxWidth = 900;
        corps.HorizontalAlignment = HorizontalAlignment.Left;
        Content = defilement;

        var v = Variantes[variante];
        corps.Children.Add(ZoneDepot(L.T(v[0].fr, v[0].en), L.T(v[1].fr, v[1].en), L.T(v[2].fr, v[2].en)));

        liste = new ListeEnvois(fenetre);
        corps.Children.Add(liste);
        liste.Ajoute += () => Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () => liste.BringIntoView());

        // The rest of the home page: picks of the day, blog, good to know
        var accueil = Rendu.Charger("accueil");
        foreach (var e in accueil.Descendants().Where(e => (string?)e.Attribute("id") is "upload" or "file").ToList()) e.Remove();
        corps.Children.Add(rendu.Construire(accueil));

        fenetre.AjouterAction(L.T("Copier tous les liens", "Copy all links"), liste.CopierTout);
        fenetre.AjouterAction(L.T("Effacer la liste", "Clear the list"), FileEnvoi.Vider);
    }

    public void Quitter() => liste.Detacher();

    private FrameworkElement ZoneDepot(string titre, string sous, string petit)
    {
        var p = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var t = rendu.Paragraphe(XElement.Parse("<p>" + titre + "</p>").Nodes(), new Thickness(0, 0, 0, 6), 22, Ui.Pinceau("Texte.Bleu"));
        foreach (var r in t.Inlines.OfType<System.Windows.Documents.Run>().Skip(1).Where((_, i) => i % 2 == 0)) r.Foreground = new SolidColorBrush(Color.FromRgb(0xE3, 0x6C, 0x0A));
        t.TextAlignment = TextAlignment.Center;
        p.Children.Add(t);
        var s = rendu.Paragraphe(XElement.Parse("<p>" + sous + "</p>").Nodes(), new Thickness(0, 0, 0, 12), 12.5, Ui.Pinceau("Texte.Gris"));
        s.TextAlignment = TextAlignment.Center;
        p.Children.Add(s);
        var bouton = new Button { Content = L.T("Parcourir...", "Browse..."), MinWidth = 120, Height = 28, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
        bouton.Click += (_, _) => fenetre.Parcourir();
        p.Children.Add(bouton);
        p.Children.Add(new TextBlock { Text = petit, Foreground = Ui.Pinceau("Texte.Gris"), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center });

        var icone = new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Images/papillon-256.png")), Width = 72, Height = 72, Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
        var g = new DockPanel { HorizontalAlignment = HorizontalAlignment.Center };
        DockPanel.SetDock(icone, Dock.Left);
        g.Children.Add(icone);
        g.Children.Add(p);

        var zone = new Border { Style = (Style)Application.Current.FindResource("ZoneDepot"), Child = g, Margin = new Thickness(0, 12, 0, 8), ToolTip = L.T("Choisir des images ou vidéos à envoyer", "Choose images or videos to upload") };
        zone.BorderBrush = new DrawingBrush
        {
            Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute, TileMode = TileMode.Tile,
            Drawing = new GeometryDrawing(new SolidColorBrush(Color.FromRgb(0x7F, 0xA9, 0xDA)), null, Geometry.Parse("M0,0 H4 V4 H0 Z M4,4 H8 V8 H4 Z")),
        };
        zone.BorderThickness = new Thickness(1.5);
        zone.MouseLeftButtonUp += (_, e) => { if (e.OriginalSource is not Button) fenetre.Parcourir(); };
        return zone;
    }
}

// "From a URL" (the bar at the top of the site)
public sealed class VueUrl : UserControl, IVue
{
    private readonly ListeEnvois liste;

    public VueUrl(MainWindow fenetre)
    {
        var (defilement, corps) = Ui.Page();
        corps.MaxWidth = 900;
        corps.HorizontalAlignment = HorizontalAlignment.Left;
        Content = defilement;

        corps.Children.Add(Ui.Entete(L.T("Envoyer une image depuis le Web", "Upload an image from the Web")));
        corps.Children.Add(new TextBlock
        {
            Text = L.T("Collez l'adresse d'une image ou d'une vidéo (http://...)", "Paste the address of an image or video (http://...)"),
            Foreground = Ui.Pinceau("Texte.Gris"), Margin = new Thickness(2, 0, 0, 6), TextWrapping = TextWrapping.Wrap,
        });
        var ligne = new DockPanel { Margin = new Thickness(2, 0, 0, 10), Width = 620, HorizontalAlignment = HorizontalAlignment.Left };
        var bouton = new Button { Content = L.T("envoyer", "upload"), MinWidth = 90, Height = 25, Margin = new Thickness(6, 0, 0, 0) };
        DockPanel.SetDock(bouton, Dock.Right);
        var champ = new TextBox { Height = 25, VerticalContentAlignment = VerticalAlignment.Center };
        ligne.Children.Add(bouton);
        ligne.Children.Add(champ);
        corps.Children.Add(ligne);
        void Envoyer()
        {
            string url = champ.Text;
            fenetre.EnvoyerUrl(url);
            if (System.Text.RegularExpressions.Regex.IsMatch(url.Trim(), "^https?://.+")) champ.Text = "";
        }
        bouton.Click += (_, _) => Envoyer();
        champ.KeyDown += (_, e) => { if (e.Key == Key.Enter) Envoyer(); };
        Loaded += (_, _) => Keyboard.Focus(champ);

        liste = new ListeEnvois(fenetre);
        corps.Children.Add(liste);
        fenetre.AjouterAction(L.T("Copier tous les liens", "Copy all links"), liste.CopierTout);
        fenetre.AjouterAction(L.T("Effacer la liste", "Clear the list"), FileEnvoi.Vider);
    }

    public void Quitter() => liste.Detacher();
}

// "Your uploads": one row per file with a progress bar, then its links
public sealed class ListeEnvois : StackPanel
{
    private readonly MainWindow fenetre;
    private readonly StackPanel lignes = new();
    public event Action? Ajoute;

    public ListeEnvois(MainWindow fenetre)
    {
        this.fenetre = fenetre;
        Children.Add(Ui.Entete(L.T("Vos envois", "Your uploads")));
        Children.Add(lignes);
        FileEnvoi.Lignes.CollectionChanged += Change;
        FileEnvoi.Ajout += SurAjout;
        Construire();
    }

    private void SurAjout() => Ajoute?.Invoke();

    public void Detacher()
    {
        FileEnvoi.Lignes.CollectionChanged -= Change;
        FileEnvoi.Ajout -= SurAjout;
        foreach (var l in lignes.Children.OfType<VueLigne>()) l.Detacher();
    }

    private void Change(object? s, NotifyCollectionChangedEventArgs e) => Construire();

    private void Construire()
    {
        foreach (var l in lignes.Children.OfType<VueLigne>()) l.Detacher();
        lignes.Children.Clear();
        foreach (var l in FileEnvoi.Lignes) lignes.Children.Add(new VueLigne(l, fenetre));
        Visibility = FileEnvoi.Lignes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void CopierTout()
    {
        var urls = FileEnvoi.Lignes.Where(l => l.Resultat != null).Reverse().Select(l => Liens.De(l.Resultat!).Direct).ToList();
        Notification.Copier(string.Join("\n", urls), Notification.NbLiens(urls.Count));
    }
}

public sealed class VueLigne : Border
{
    private readonly LigneEnvoi ligne;
    private readonly MainWindow fenetre;
    private readonly Border cadre = new() { Width = 72, Height = 72, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 0) };
    private readonly TextBlock nom = new() { FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 4) };
    private readonly ProgressBar barre = new() { Height = 15, Maximum = 1, Margin = new Thickness(0, 0, 0, 3) };
    private readonly TextBlock etat = new() { Foreground = Ui.Pinceau("Texte.Gris"), TextWrapping = TextWrapping.Wrap };
    private readonly ContentControl liens = new();

    public VueLigne(LigneEnvoi ligne, MainWindow fenetre)
    {
        this.ligne = ligne;
        this.fenetre = fenetre;
        Padding = new Thickness(4, 8, 4, 8);
        BorderBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xE9, 0xF1));
        BorderThickness = new Thickness(0, 0, 0, 1);
        var g = new DockPanel();
        DockPanel.SetDock(cadre, Dock.Left);
        g.Children.Add(cadre);
        var corps = new StackPanel();
        corps.Children.Add(nom);
        corps.Children.Add(barre);
        corps.Children.Add(etat);
        corps.Children.Add(liens);
        g.Children.Add(corps);
        Child = g;
        ligne.PropertyChanged += Change;
        Maj(null);
    }

    public void Detacher() => ligne.PropertyChanged -= Change;

    private void Change(object? s, PropertyChangedEventArgs e) => Maj(e.PropertyName);

    private void Maj(string? propriete)
    {
        nom.Text = ligne.Nom;
        barre.Value = ligne.Progres;
        etat.Text = ligne.Etat;
        etat.Visibility = string.IsNullOrEmpty(ligne.Etat) ? Visibility.Collapsed : Visibility.Visible;
        etat.Foreground = ligne.Statut == Statut.Erreur ? new SolidColorBrush(Color.FromRgb(0xC0, 0x10, 0x10)) : Ui.Pinceau("Texte.Gris");
        barre.Foreground = ligne.Statut == Statut.Erreur ? new SolidColorBrush(Color.FromRgb(0xD2, 0x2B, 0x2B)) : new SolidColorBrush(Color.FromRgb(0x06, 0xB0, 0x25));
        barre.Visibility = ligne.Statut == Statut.Ok ? Visibility.Collapsed : Visibility.Visible;

        if (propriete is null or nameof(LigneEnvoi.Apercu) or nameof(LigneEnvoi.Resultat))
        {
            if (ligne.Resultat is Fichier f)
            {
                var b = new Button { Style = (Style)Application.Current.FindResource("BoutonAdresse"), Padding = new Thickness(0), Cursor = Cursors.Hand, ToolTip = L.T("Voir la page", "View page") };
                b.Content = new Border { Style = (Style)Application.Current.FindResource("CadreMiniature"), Child = ChampsLiens.Vignette(f, 66) };
                if (Liens.EstVideo(f) && f.Vignette == null && ligne.Apercu != null) b.Content = new Border { Style = (Style)Application.Current.FindResource("CadreMiniature"), Child = new Image { Source = ligne.Apercu, Width = 66, Height = 66 } };
                b.Click += (_, _) => fenetre.OuvrirFichier(f);
                cadre.Child = b;
                liens.Content = ChampsLiens.Creer(f);
            }
            else
            {
                cadre.Child = new Border
                {
                    Style = (Style)Application.Current.FindResource("CadreMiniature"),
                    Child = ligne.Apercu != null ? new Image { Source = ligne.Apercu, Width = 66, Height = 66, Stretch = Stretch.Uniform } : new Image { Source = Ui.Icone(Envoi.EstVideo(ligne.Nom) ? "Ico.Video" : "Ico.Image"), Width = 32, Height = 32, Margin = new Thickness(17) },
                };
            }
        }
    }
}
