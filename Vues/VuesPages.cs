// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ImageShackClient.Donnees;

namespace ImageShackClient.Vues;

// Text pages of the site: how it works, help, terms, privacy, site map, thanks, 404
public sealed class VueTexte : UserControl, IVue
{
    private readonly ScrollViewer defilement;
    private readonly Rendu rendu;

    public string? Titre => rendu.Titre;

    public VueTexte(MainWindow fenetre, string cle)
    {
        rendu = new Rendu(fenetre.OuvrirLien);
        (defilement, var corps) = Ui.Page();
        Content = defilement;
        corps.Margin = new Thickness(14, 12, 16, 16);
        string fichier = cle switch { "comment" or "aide" or "conditions" or "vie-privee" or "plan" or "merci" => cle, _ => "introuvable" };
        corps.Children.Add(rendu.Construire(Rendu.Charger(fichier)));
    }

    public void AllerA(string ancre)
    {
        if (!rendu.Ancres.TryGetValue(ancre, out var el)) return;
        UpdateLayout();
        var p = el.TransformToAncestor(defilement).Transform(new Point(0, 0));
        defilement.ScrollToVerticalOffset(defilement.VerticalOffset + p.Y - 8);
        // Brief highlight of the target, like :target on the site
        var fond = new SolidColorBrush(Color.FromArgb(0, 0xFF, 0xF3, 0xB0));
        if (el is Panel pan) pan.Background = fond;
        else if (el is TextBlock tb) tb.Background = fond;
        else if (el is Control c) c.Background = fond;
        var a = new ColorAnimationUsingKeyFrames();
        a.KeyFrames.Add(new LinearColorKeyFrame(Color.FromArgb(0xFF, 0xFF, 0xF3, 0xB0), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200))));
        a.KeyFrames.Add(new LinearColorKeyFrame(Color.FromArgb(0xFF, 0xFF, 0xF3, 0xB0), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1200))));
        a.KeyFrames.Add(new LinearColorKeyFrame(Color.FromArgb(0, 0xFF, 0xF3, 0xB0), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2000))));
        fond.BeginAnimation(SolidColorBrush.ColorProperty, a);
    }
}

// "My images": the history of this PC (my-images.html)
public sealed class VueMesImages : UserControl, IVue
{
    private readonly MainWindow fenetre;
    private readonly StackPanel liste = new();
    private readonly ScrollViewer defilement;

    public string? Titre => L.T("Mes images", "My images") + $" ({Historique.Lire().Count})";
    public string? SousTitre => L.T("Gardées uniquement sur ce PC", "Only kept on this PC");

    public VueMesImages(MainWindow fenetre)
    {
        this.fenetre = fenetre;
        (defilement, var corps) = Ui.Page();
        corps.MaxWidth = 900;
        corps.HorizontalAlignment = HorizontalAlignment.Left;
        Content = defilement;
        corps.Children.Add(new TextBlock
        {
            Text = L.T("Les images que vous avez envoyées depuis ce PC. Cette liste est gardée uniquement sur ce PC : elle n'est envoyée nulle part.",
                "The images you uploaded from this PC. This list is only kept on this PC: it is never sent anywhere."),
            TextWrapping = TextWrapping.Wrap, Foreground = Ui.Pinceau("Texte.Gris"), Margin = new Thickness(2, 10, 0, 6),
        });
        corps.Children.Add(liste);
        fenetre.AjouterAction(L.T("Copier tous les liens", "Copy all links"), fenetre.CopierHistorique);
        fenetre.AjouterAction(L.T("Vider l'historique", "Clear history"), fenetre.ViderHistorique);
        Historique.Change += Afficher;
        Afficher();
    }

    public void Quitter() => Historique.Change -= Afficher;

    public void AllerA(string ancre) { if (ancre == "all") fenetre.CopierHistorique(); }

    private void Afficher()
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(Afficher); return; }
        var h = Historique.Lire();
        fenetre.MajTitre(Titre!);
        liste.Children.Clear();
        if (h.Count == 0)
        {
            var vide = new StackPanel { Margin = new Thickness(0, 30, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            vide.Children.Add(new Image { Source = Ui.Icone("Ico.Bibliotheque"), Width = 48, Height = 48, Margin = new Thickness(0, 0, 0, 8) });
            vide.Children.Add(new TextBlock { Text = L.T("Vous n'avez encore envoyé aucune image depuis ce PC.", "You haven't uploaded any images from this PC yet."), Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Center });
            var b = new Button { Content = L.T("Envoyer une image", "Upload an image"), Padding = new Thickness(14, 3, 14, 3), HorizontalAlignment = HorizontalAlignment.Center };
            b.Click += (_, _) => fenetre.Naviguer("accueil");
            vide.Children.Add(b);
            liste.Children.Add(vide);
            return;
        }
        foreach (var f in h) liste.Children.Add(Ligne(f));
    }

    private FrameworkElement Ligne(Fichier f)
    {
        var l = Liens.De(f);
        var g = new DockPanel();
        var b = new Button { Style = (Style)Application.Current.FindResource("BoutonAdresse"), Padding = new Thickness(0), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 0), Cursor = System.Windows.Input.Cursors.Hand, ToolTip = L.T("Voir la page", "View page") };
        b.Content = new Border { Style = (Style)Application.Current.FindResource("CadreMiniature"), Child = ChampsLiens.Vignette(f, 80) };
        b.Click += (_, _) => fenetre.OuvrirFichier(f);
        DockPanel.SetDock(b, Dock.Left);
        g.Children.Add(b);

        var corps = new StackPanel();
        var titre = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
        titre.Inlines.Add(new System.Windows.Documents.Bold(new System.Windows.Documents.Run(l.Nom)));
        if (f.Date > 0)
            titre.Inlines.Add(new System.Windows.Documents.Run(L.T(" — envoyée le ", " — uploaded on ") + DateTimeOffset.FromUnixTimeMilliseconds(f.Date).LocalDateTime.ToString("g", L.Culture)) { Foreground = Ui.Pinceau("Texte.Gris") });
        corps.Children.Add(titre);
        corps.Children.Add(ChampsLiens.Creer(f));
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        var voir = new Button { Style = (Style)Application.Current.FindResource("Lien"), Content = L.T("Voir la page", "View page") };
        voir.Click += (_, _) => fenetre.OuvrirFichier(f);
        var retirer = new Button { Style = (Style)Application.Current.FindResource("Lien"), Content = L.T("Retirer de l'historique", "Remove from history") };
        retirer.Click += (_, _) => Historique.Retirer(f.Url);
        actions.Children.Add(voir);
        actions.Children.Add(new TextBlock { Text = " | ", Foreground = Ui.Pinceau("Texte.Gris") });
        actions.Children.Add(retirer);
        corps.Children.Add(actions);
        g.Children.Add(corps);
        return new Border { Child = g, Padding = new Thickness(2, 10, 2, 10), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xE9, 0xF1)), BorderThickness = new Thickness(0, 0, 0, 1) };
    }
}

// Viewer page of one file (view.html)
public sealed class VueFichier : UserControl, IVue
{
    private readonly MainWindow fenetre;
    private LecteurVideo? lecteur;
    private string titre = L.T("Fichier introuvable", "File not found");
    private string? sousTitre;

    public string? Titre => titre;
    public string? SousTitre => sousTitre;

    public VueFichier(MainWindow fenetre, Fichier? f)
    {
        this.fenetre = fenetre;
        var (defilement, corps) = Ui.Page();
        Content = defilement;
        if (f == null) { Erreur(corps); return; }

        var l = Liens.De(f);
        titre = l.Nom;
        if (l.Hebergeur == "catbox") sousTitre = L.T("Hébergé sur Catbox", "Hosted on Catbox");
        else
        {
            var p = (Liens.CheminDe(f.Url, "fichiers") ?? "").Split('/');
            sousTitre = p.Length > 1 ? L.T($"Envoyée la semaine {p[1]} de {p[0]} · hébergée sur NoelShack", $"Uploaded in week {p[1]} of {p[0]} · hosted on NoelShack") : L.T("Hébergée sur NoelShack", "Hosted on NoelShack");
        }
        Stats.Vue(f.Url);

        fenetre.AjouterAction(l.Video ? L.T("Lien brut", "Raw link") : L.T("Taille réelle", "Full size"), () => MainWindow.Ouvrir(l.Video ? l.Direct : l.Original));
        fenetre.AjouterAction(L.T("Envoyer un fichier", "Upload a file"), () => fenetre.Naviguer("accueil"));

        corps.Children.Add(new Border { Height = 10 });
        if (l.Video)
        {
            lecteur = new LecteurVideo(l.Original, Vignettes.DepuisDonnees(f.Vignette), l.Nom) { MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
            corps.Children.Add(lecteur);
        }
        else
        {
            var image = new ImageModem(l.Original, maxLargeur: 860) { Cursor = System.Windows.Input.Cursors.Hand, ToolTip = L.T("Taille réelle", "Full size") };
            image.MouseLeftButtonUp += (_, _) => MainWindow.Ouvrir(l.Original);
            image.Echec += () => { corps.Children.Clear(); Erreur(corps); fenetre.MajTitre(titre, ""); };
            corps.Children.Add(image);
        }
        corps.Children.Add(Ui.Entete(L.T("Liens", "Links")));
        var champs = ChampsLiens.Creer(f);
        champs.MaxWidth = 860;
        champs.HorizontalAlignment = HorizontalAlignment.Left;
        corps.Children.Add(champs);
    }

    public void Quitter() => lecteur?.Arreter();

    private void Erreur(StackPanel corps)
    {
        titre = L.T("Fichier introuvable", "File not found");
        var g = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 30, 0, 0) };
        g.Children.Add(new Image { Source = Ui.Icone("Ico.Erreur"), Width = 32, Height = 32, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 0) });
        var p = new StackPanel { MaxWidth = 460 };
        p.Children.Add(new TextBlock { Text = titre, FontSize = 15, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x33, 0x99)), Margin = new Thickness(0, 4, 0, 6) });
        p.Children.Add(new TextBlock { Text = L.T("Ce lien ne correspond à aucune image ni vidéo. Vérifiez qu'il a été copié en entier.", "This link doesn't match any image or video. Check that it was copied in full."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        var b = new Button { Content = L.T("Envoyer une image", "Upload an image"), Padding = new Thickness(14, 3, 14, 3), HorizontalAlignment = HorizontalAlignment.Left };
        b.Click += (_, _) => fenetre.Naviguer("accueil");
        p.Children.Add(b);
        g.Children.Add(p);
        corps.Children.Add(g);
    }
}

// "Remembering Ant." (antoineadam/ and souvenirs.js): ten messages at a time; every
// 5 seconds the last one fades away and a new one fades in at the top
public sealed class VueSouvenir : UserControl, IVue
{
    private const int Visibles = 10;
    private readonly string[][] messages;
    private readonly StackPanel liste = new() { Margin = new Thickness(0, 6, 0, 10) };
    private readonly DispatcherTimer minuterie = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly Random hasard = new();
    private List<int> pioche = new();
    private readonly Rendu rendu;

    public string? Titre => rendu.Titre ?? L.T("En souvenir d'Ant.", "Remembering Ant.");

    public VueSouvenir(MainWindow fenetre)
    {
        using (var flux = typeof(VueSouvenir).Assembly.GetManifestResourceStream("Contenu.souvenirs.json")!)
            messages = JsonSerializer.Deserialize<string[][]>(flux)!;
        rendu = new Rendu(fenetre.OuvrirLien) { GarderTitre = true, Remplacer = e => (string?)e.Attribute("id") == "messages" ? liste : null };
        var (defilement, corps) = Ui.Page();
        corps.MaxWidth = 760;
        corps.HorizontalAlignment = HorizontalAlignment.Left;
        Content = defilement;
        corps.Children.Add(new Border { Height = 10 });
        corps.Children.Add(rendu.Construire(Rendu.Charger("souvenir")));
        for (int i = 0; i < Visibles; i++) liste.Children.Add(Message(Suivant()));
        minuterie.Tick += (_, _) => Tourner();
        minuterie.Start();
    }

    public void Quitter() => minuterie.Stop();

    // Next message, never one that is already on screen
    private int Suivant()
    {
        if (pioche.Count == 0)
        {
            var affiches = liste.Children.OfType<FrameworkElement>().Select(x => (int)x.Tag).ToHashSet();
            pioche = Enumerable.Range(0, messages.Length).Where(i => !affiches.Contains(i)).OrderBy(_ => hasard.Next()).ToList();
        }
        int n = pioche[^1];
        pioche.RemoveAt(pioche.Count - 1);
        return n;
    }

    private Border Message(int n)
    {
        var m = messages[n];
        var p = new StackPanel();
        p.Children.Add(new TextBlock { Text = m[1], FontSize = 14, Foreground = Ui.Pinceau("Texte.Groupe"), Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap });
        p.Children.Add(new TextBlock { Text = m[2], TextWrapping = TextWrapping.Wrap, LineHeight = 18, Margin = new Thickness(0, 0, 0, 4) });
        p.Children.Add(new TextBlock { Text = m[3], Foreground = Ui.Pinceau("Texte.Gris"), FontStyle = FontStyles.Italic, HorizontalAlignment = HorizontalAlignment.Right });
        return new Border
        {
            Tag = n, Child = p, Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 8),
            Background = new LinearGradientBrush(Color.FromRgb(0xFA, 0xFC, 0xFE), Color.FromRgb(0xF0, 0xF5, 0xFB), 90),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xE0, 0xEC)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
        };
    }

    private void Tourner()
    {
        if (!IsVisible) return;
        var duree = TimeSpan.FromMilliseconds(900);
        if (liste.Children.Count > 0 && liste.Children[^1] is FrameworkElement dernier)
        {
            var fondu = new DoubleAnimation(0, duree);
            fondu.Completed += (_, _) => liste.Children.Remove(dernier);
            dernier.BeginAnimation(OpacityProperty, fondu);
        }
        var nouveau = Message(Suivant());
        nouveau.Opacity = 0;
        nouveau.LayoutTransform = new ScaleTransform(1, 0);
        liste.Children.Insert(0, nouveau);
        nouveau.BeginAnimation(OpacityProperty, new DoubleAnimation(1, duree) { BeginTime = TimeSpan.FromMilliseconds(300) });
        ((ScaleTransform)nouveau.LayoutTransform).BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(500)) { EasingFunction = new CubicEase() });
    }
}
