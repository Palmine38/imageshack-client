// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using ImageShackClient.Aero;
using ImageShackClient.Donnees;
using ImageShackClient.Vues;

namespace ImageShackClient;

public sealed class ElementNav
{
    public string Titre { get; init; } = "";
    public ImageSource? Icone { get; init; }
    public string Cle { get; init; } = "";
    public Thickness Retrait { get; init; }
    public bool Groupe { get; init; }
}

// A page of the site: key, French and English titles, section, icon, address on the site
public sealed record DefPage(string Cle, string Fr, string En, string Section, string Icone, string Chemin, bool Cachee = false)
{
    public string Titre => L.T(Fr, En);
}

// What a page can tell the window
public interface IVue
{
    string? Titre => null;
    string? SousTitre => null;
    void AllerA(string ancre) { }
    void Quitter() { }
}

public partial class MainWindow : FenetreAero
{
    public static readonly (string cle, string fr, string en, string icone)[] Sections =
    {
        ("envoyer", "Envoyer", "Upload", "Ico.Etoile"),
        ("mes", "Mes images", "My images", "Ico.Horloge"),
        ("infos", "Infos", "Info", "Ico.Aide"),
    };

    public static readonly DefPage[] Pages =
    {
        new("accueil", "Accueil", "Home", "envoyer", "Ico.Bibliotheque", "/"),
        new("photo", "Héberger une photo", "Upload a photo", "envoyer", "Ico.Image", "/upload-photo"),
        new("gif", "Héberger un GIF", "Upload a GIF", "envoyer", "Ico.Gif", "/upload-gif"),
        new("video", "Héberger une vidéo", "Upload a video", "envoyer", "Ico.Video", "/upload-video"),
        new("capture", "Héberger une capture", "Upload a screenshot", "envoyer", "Ico.Tableau", "/upload-screenshot"),
        new("multiple", "Envoi multiple", "Bulk upload", "envoyer", "Ico.Camembert", "/bulk-upload"),
        new("url", "Depuis une URL", "From a URL", "envoyer", "Ico.Globe", "/#url"),
        new("youtube", "YouTube Downloader", "YouTube Downloader", "envoyer", "Ico.YouTube", "/youtube-downloader"),
        new("mes-images", "Historique", "History", "mes", "Ico.Horloge", "/my-images"),
        new("fichier", "Fichier", "File", "mes", "Ico.Oeil", "/v/", Cachee: true),
        new("comment", "Comment ça marche", "How it works", "infos", "Ico.Exporter", "/how-it-works"),
        new("aide", "Aide", "Help", "infos", "Ico.Aide", "/help"),
        new("conditions", "Conditions d'utilisation", "Terms of use", "infos", "Ico.Attention", "/terms"),
        new("vie-privee", "Vie privée", "Privacy", "infos", "Ico.Ok", "/privacy"),
        new("plan", "Plan du site", "Site map", "infos", "Ico.Serveur", "/sitemap"),
        new("merci", "Merci", "Thank you", "infos", "Ico.Etoile", "/thanks"),
        new("souvenir", "En souvenir d'Ant", "Remembering Ant", "infos", "Ico.Papillon", "/antoineadam"),
        new("introuvable", "Page introuvable", "Page not found", "infos", "Ico.Erreur", "/404", Cachee: true),
    };

    public static readonly string[] PagesEnvoi = { "accueil", "photo", "gif", "video", "capture", "multiple" };

    private readonly Reglages reglages = Reglages.Charger();
    private readonly List<ElementNav> elements = new();
    private readonly List<(string cle, string? ancre, Fichier? fichier)> historique = new();
    private int position = -1;
    private bool navigationInterne;
    private DefPage page = Pages[0];
    private Fichier? fichierCourant;
    private IVue? vue;

    public MainWindow()
    {
        L.Choisir(reglages.Langue);
        InitializeComponent();
        Notification.Afficheur = AfficherToast;
        Historique.Change += () => Dispatcher.BeginInvoke(MajDetails);
        AppliquerLangue();
        Bandeau.Visibility = reglages.BandeauFerme ? Visibility.Collapsed : Visibility.Visible;

        PreviewKeyDown += Touches;
        DragEnter += (_, e) => { if (AFichiers(e)) VoileDepot.Visibility = Visibility.Visible; };
        DragLeave += (_, e) => { if (!EstDansFenetre(e)) VoileDepot.Visibility = Visibility.Collapsed; };
        DragOver += (_, e) => { e.Effects = AFichiers(e) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        Drop += (_, e) =>
        {
            VoileDepot.Visibility = Visibility.Collapsed;
            if (e.Data.GetData(DataFormats.FileDrop) is string[] fichiers) EnvoyerFichiers(fichiers, "glisser");
        };
        Loaded += (_, _) => Demarrer();
    }

    private void Demarrer()
    {
        var args = Environment.GetCommandLineArgs();
        string? Arg(string nom) { int i = Array.IndexOf(args, nom); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        if (Arg("--fichier") is string lien && Liens.DepuisLien(lien) is Fichier f) OuvrirFichier(f);
        else if (Arg("--lien") is string href) OuvrirLien(href);
        else Naviguer(Arg("--page") ?? "accueil");
        if (Arg("--envoyer") is string chemin) EnvoyerFichiers(new[] { chemin }, "fichier");
    }

    public ImageSource Icone(string cle) => (ImageSource)FindResource(cle);

    // ---------- Language ----------
    private void AppliquerLangue()
    {
        Title = "ImageShack";
        Precedent.ToolTip = L.T("Précédent (Alt+Gauche)", "Back (Alt+Left)");
        Suivant.ToolTip = L.T("Suivant (Alt+Droite)", "Forward (Alt+Right)");
        BoutonRecents.ToolTip = BoutonRecents2.ToolTip = L.T("Pages récentes", "Recent pages");
        BoutonActualiser.ToolTip = L.T("Actualiser (F5)", "Refresh (F5)");
        ChampUrl.Tag = L.T("Envoyer depuis une URL (http://...)", "Upload from a URL (http://...)");
        BoutonUrl.ToolTip = L.T("Envoyer", "Upload");
        TexteOrganiser.Text = L.T("Organiser", "Organize");
        TexteEnvoyer.Text = L.T("Envoyer des fichiers...", "Upload files...");
        TexteColler.Text = L.T("Coller", "Paste");
        TexteCopierTout.Text = L.T("Copier tous mes liens", "Copy all my links");
        TexteSite.Text = L.T("Ouvrir sur le site", "Open on the website");
        BoutonLangue.Content = L.T("English", "Français");
        BoutonAPropos.ToolTip = L.T("À propos d'ImageShack", "About ImageShack");
        TexteBandeau.Inlines.Clear();
        TexteBandeau.Inlines.Add(new System.Windows.Documents.Bold(new System.Windows.Documents.Run(L.T("Merci d'avoir fait partie de l'aventure ImageShack.", "Thank you for being part of ImageShack."))));
        TexteBandeau.Inlines.Add(L.T(" Service retiré le 31 octobre 2014. ", " Retired on October 31, 2014. "));
        var lien = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(L.T("En savoir plus", "Learn more") + " ▸"));
        lien.Click += (_, _) => Naviguer("merci");
        TexteBandeau.Inlines.Add(lien);
        FermerBandeau.ToolTip = L.T("Fermer", "Close");
        TexteVoile.Text = L.T("Lâchez vos fichiers ici", "Drop your files here");
        ConstruireNavigation();
    }

    private void Langue_Click(object sender, RoutedEventArgs e)
    {
        reglages.Langue = L.En ? "fr" : "en";
        reglages.Sauver();
        L.Choisir(reglages.Langue);
        AppliquerLangue();
        if (position >= 0) Afficher(historique[position]);
    }

    // ---------- Navigation pane ----------
    private void ConstruireNavigation()
    {
        elements.Clear();
        foreach (var (cle, fr, en, icone) in Sections)
        {
            var pages = Pages.Where(p => p.Section == cle && !p.Cachee).ToList();
            elements.Add(new ElementNav { Titre = L.T(fr, en), Icone = Icone(icone), Cle = pages[0].Cle, Groupe = true });
            foreach (var p in pages)
                elements.Add(new ElementNav { Titre = p.Titre, Icone = Icone(p.Icone), Cle = p.Cle, Retrait = new Thickness(18, 0, 0, 0) });
        }
        navigationInterne = true;
        Navigation.ItemsSource = null;
        Navigation.ItemsSource = elements;
        Navigation.SelectedItem = elements.FirstOrDefault(e => e.Cle == page.Cle && !e.Groupe);
        navigationInterne = false;
        Navigation.ItemContainerGenerator.StatusChanged += (_, _) =>
        {
            foreach (var e in elements.Where(e => e.Groupe && e != elements[0]))
                if (Navigation.ItemContainerGenerator.ContainerFromItem(e) is ListBoxItem li) li.Margin = new Thickness(0, 12, 0, 0);
        };
    }

    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (navigationInterne || Navigation.SelectedItem is not ElementNav el) return;
        Naviguer(el.Cle);
    }

    // ---------- Pages ----------
    public static DefPage Def(string cle) => Pages.FirstOrDefault(p => p.Cle == cle) ?? Pages.First(p => p.Cle == "introuvable");

    public void Naviguer(string cle, string? ancre = null, Fichier? fichier = null)
    {
        var entree = (Def(cle).Cle, ancre, fichier);
        historique.RemoveRange(position + 1, historique.Count - position - 1);
        historique.Add(entree);
        position = historique.Count - 1;
        Afficher(entree);
    }

    public void OuvrirFichier(Fichier f) => Naviguer("fichier", null, f);

    private void Afficher((string cle, string? ancre, Fichier? fichier) entree)
    {
        vue?.Quitter();
        page = Def(entree.cle);
        fichierCourant = entree.fichier;
        Precedent.IsEnabled = position > 0;
        Suivant.IsEnabled = position < historique.Count - 1;

        navigationInterne = true;
        Navigation.SelectedItem = elements.FirstOrDefault(e => e.Cle == page.Cle && !e.Groupe);
        navigationInterne = false;

        ActionsPage.Children.Clear();
        FrameworkElement contenu = page.Cle switch
        {
            "accueil" or "photo" or "gif" or "video" or "capture" or "multiple" => new VueEnvoi(this, page.Cle),
            "url" => new VueUrl(this),
            "youtube" => new VueYoutube(this),
            "mes-images" => new VueMesImages(this),
            "fichier" => new VueFichier(this, entree.fichier),
            "souvenir" => new VueSouvenir(this),
            _ => new VueTexte(this, page.Cle),
        };
        vue = contenu as IVue;
        Page.Content = contenu;

        string titre = vue?.Titre ?? page.Titre;
        TitrePage.Text = titre;
        SousTitrePage.Text = vue?.SousTitre ?? "";
        SousTitrePage.Visibility = string.IsNullOrEmpty(SousTitrePage.Text) ? Visibility.Collapsed : Visibility.Visible;
        IconeAdresse.Source = Icone(page.Icone);
        MajFilAriane(page.Cle == "fichier" ? titre : page.Titre);
        MajDetails();
        if (entree.ancre is string a) Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () => vue?.AllerA(a));
    }

    public void MajTitre(string titre, string? sousTitre = null)
    {
        TitrePage.Text = titre;
        if (sousTitre != null) { SousTitrePage.Text = sousTitre; SousTitrePage.Visibility = Visibility.Visible; }
        MajFilAriane(titre);
    }

    public void AjouterAction(string texte, Action action)
    {
        if (ActionsPage.Children.Count > 0) ActionsPage.Children.Add(new TextBlock { Text = "|", Foreground = Ui.Pinceau("Texte.Gris"), Margin = new Thickness(6, 0, 6, 0) });
        var b = new Button { Style = (Style)FindResource("Lien"), Content = texte };
        b.Click += (_, _) => action();
        ActionsPage.Children.Add(b);
    }

    private void MajFilAriane(string titre)
    {
        FilAriane.Children.Clear();
        void Partie(string texte, string? cle, string? menu)
        {
            var chevron = new Button { Style = (Style)FindResource("BoutonAdresse"), Padding = new Thickness(3, 0, 3, 0), Content = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L4,3.5 L0,7 Z"), Fill = Brushes.Black } };
            chevron.Click += (_, _) => MenuSection(chevron, menu);
            FilAriane.Children.Add(chevron);
            var b = new Button { Style = (Style)FindResource("BoutonAdresse"), Content = texte, Padding = new Thickness(4, 0, 4, 0) };
            if (cle != null) b.Click += (_, _) => Naviguer(cle);
            FilAriane.Children.Add(b);
        }
        var s = Sections.First(x => x.cle == page.Section);
        Partie("ImageShack", "accueil", null);
        Partie(L.T(s.fr, s.en), Pages.First(p => p.Section == s.cle).Cle, s.cle);
        Partie(titre, null, s.cle);
    }

    // The breadcrumb arrows open the list of pages, as in Explorer
    private void MenuSection(FrameworkElement ancre, string? section)
    {
        var menu = new ContextMenu { PlacementTarget = ancre, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        if (section == null)
            foreach (var (cle, fr, en, icone) in Sections)
            {
                var item = new MenuItem { Header = L.T(fr, en), Icon = new Image { Source = Icone(icone), Width = 16, Height = 16 } };
                string premiere = Pages.First(p => p.Section == cle).Cle;
                item.Click += (_, _) => Naviguer(premiere);
                menu.Items.Add(item);
            }
        else
            foreach (var p in Pages.Where(p => p.Section == section && !p.Cachee))
            {
                var item = new MenuItem { Header = p.Titre, Icon = new Image { Source = Icone(p.Icone), Width = 16, Height = 16 }, FontWeight = p.Cle == page.Cle ? FontWeights.Bold : FontWeights.Normal };
                item.Click += (_, _) => Naviguer(p.Cle);
                menu.Items.Add(item);
            }
        menu.IsOpen = true;
    }

    private void Precedent_Click(object sender, RoutedEventArgs e)
    {
        if (position <= 0) return;
        position--;
        Afficher(historique[position]);
    }

    private void Suivant_Click(object sender, RoutedEventArgs e)
    {
        if (position >= historique.Count - 1) return;
        position++;
        Afficher(historique[position]);
    }

    private void Historique_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        for (int i = historique.Count - 1; i >= Math.Max(0, historique.Count - 12); i--)
        {
            int index = i;
            var h = historique[i];
            string titre = h.fichier != null ? Liens.De(h.fichier).Nom : Def(h.cle).Titre;
            var item = new MenuItem { Header = titre, IsChecked = i == position };
            item.Click += (_, _) => { position = index; Afficher(historique[index]); };
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    private void Actualiser_Click(object sender, RoutedEventArgs e) { if (position >= 0) Afficher(historique[position]); }

    // ---------- Links of the site's pages ----------
    public void OuvrirLien(string href)
    {
        if (href.StartsWith("http://") || href.StartsWith("https://") || href.StartsWith("mailto:"))
        {
            if (href.StartsWith(Liens.Site + "/v/") && Liens.DepuisLien(href) is Fichier f) { OuvrirFichier(f); return; }
            Ouvrir(href);
            return;
        }
        string chemin = href.Split('#')[0];
        string? ancre = href.Contains('#') ? href[(href.IndexOf('#') + 1)..] : null;
        if (chemin == "" && ancre != null) { vue?.AllerA(ancre); return; }
        if (chemin == "/" && ancre == "url") { Naviguer("url"); return; }
        if (chemin == "/" && ancre == "upload") ancre = null;
        if (chemin.StartsWith("/v/") && Liens.DepuisLien(Liens.Site + chemin) is Fichier fv) { OuvrirFichier(fv); return; }
        var p = Pages.FirstOrDefault(x => x.Chemin == chemin);
        Naviguer(p?.Cle ?? "introuvable", ancre);
    }

    public static void Ouvrir(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { /* no browser */ }
    }

    private void Site_Click(object sender, RoutedEventArgs e)
    {
        if (page.Cle == "fichier" && fichierCourant != null) Ouvrir(Liens.De(fichierCourant).Page);
        else Ouvrir(Liens.Site + (page.Chemin == "/#url" ? "/#url" : page.Chemin == "/" ? "" : page.Chemin));
    }

    // ---------- Uploading ----------
    // Page the upload is made from, for the statistics
    private string PageStat => PagesEnvoi.Contains(page.Cle) ? page.Chemin : "/";

    // Uploads go to an upload page so their rows can be seen
    private void VersPageEnvoi()
    {
        if (!PagesEnvoi.Contains(page.Cle) && page.Cle != "url") Naviguer("accueil");
    }

    public void EnvoyerFichiers(IEnumerable<string> chemins, string source)
    {
        string pageStat = PageStat;
        VersPageEnvoi();
        FileEnvoi.Fichiers(chemins, source, pageStat);
    }

    public void EnvoyerUrl(string url)
    {
        url = url.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(url, @"^https?://.+", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            Notification.Afficher(L.T("Entrez une adresse qui commence par http:// ou https://", "Enter an address starting with http:// or https://"));
            return;
        }
        string pageStat = PageStat;
        VersPageEnvoi();
        FileEnvoi.Url(url, pageStat);
        ChampUrl.Text = "";
    }

    private void ChampUrl_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) EnvoyerUrl(ChampUrl.Text);
        else if (e.Key == Key.Escape) ChampUrl.Text = "";
    }

    private void EnvoyerUrl_Click(object sender, RoutedEventArgs e) => EnvoyerUrl(ChampUrl.Text);

    public void FocusUrl()
    {
        ChampUrl.Focus();
        Keyboard.Focus(ChampUrl);
    }

    public void Parcourir() => Parcourir_Click(this, new RoutedEventArgs());

    private void Parcourir_Click(object sender, RoutedEventArgs e)
    {
        string images = "*.jpg;*.jpeg;*.jpe;*.png;*.gif;*.webp;*.bmp;*.svg;*.tif;*.tiff;*.psd";
        string videos = "*.mp4;*.webm;*.mov;*.m4v;*.mkv;*.avi;*.ogv";
        string filtre = page.Cle switch
        {
            "photo" => L.T("Photos", "Photos") + "|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.tif;*.tiff",
            "gif" => "GIF|*.gif",
            "video" => L.T("Vidéos", "Videos") + "|" + videos,
            "capture" => L.T("Images", "Images") + "|" + images,
            _ => L.T("Images et vidéos", "Images and videos") + "|" + images + ";" + videos,
        };
        var d = new Microsoft.Win32.OpenFileDialog
        {
            Title = L.T("Choisir des images ou vidéos à envoyer", "Choose images or videos to upload"),
            Filter = filtre + "|" + L.T("Tous les fichiers", "All files") + "|*.*",
            Multiselect = true,
        };
        if (d.ShowDialog(this) == true) EnvoyerFichiers(d.FileNames, "fichier");
    }

    // Ctrl+V: a screenshot, or files copied in Explorer
    private void Coller_Click(object sender, RoutedEventArgs e) => Coller();

    public bool Coller()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var fichiers = Clipboard.GetFileDropList().Cast<string>().Where(f => Envoi.EstImage(f) || Envoi.EstVideo(f)).ToList();
                if (fichiers.Count > 0) { EnvoyerFichiers(fichiers, "coller"); return true; }
            }
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is BitmapSource img)
            {
                string dossier = Path.Combine(Path.GetTempPath(), "ImageShack");
                Directory.CreateDirectory(dossier);
                string chemin = Path.Combine(dossier, $"capture-{Envoi.Maintenant()}.png");
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(img));
                using (var f = File.Create(chemin)) enc.Save(f);
                EnvoyerFichiers(new[] { chemin }, "coller");
                return true;
            }
        }
        catch { /* clipboard busy */ }
        Notification.Afficher(L.T("Rien à coller : faites d'abord une capture d'écran.", "Nothing to paste: take a screenshot first."));
        return false;
    }

    private static bool AFichiers(DragEventArgs e) => e.Data.GetDataPresent(DataFormats.FileDrop);

    private bool EstDansFenetre(DragEventArgs e)
    {
        var p = e.GetPosition(this);
        return p.X > 0 && p.Y > 0 && p.X < ActualWidth && p.Y < ActualHeight;
    }

    private void Touches(object sender, KeyEventArgs e)
    {
        bool champ = Keyboard.FocusedElement is TextBox;
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && !champ && !(Keyboard.FocusedElement is TextBox))
        {
            e.Handled = true;
            Coller();
        }
        else if (e.Key == Key.F5) { e.Handled = true; Actualiser_Click(this, e); }
        else if (e.SystemKey == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt) { e.Handled = true; Precedent_Click(this, e); }
        else if (e.SystemKey == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt) { e.Handled = true; Suivant_Click(this, e); }
        else if (e.Key == Key.BrowserBack) { e.Handled = true; Precedent_Click(this, e); }
        else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; Parcourir(); }
        else if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; FocusUrl(); }
    }

    // ---------- History actions ----------
    public void CopierHistorique()
    {
        var urls = Historique.Lire().Select(x => Liens.De(x).Direct).ToList();
        Notification.Copier(string.Join("\n", urls), Notification.NbLiens(urls.Count));
    }

    private void CopierTout_Click(object sender, RoutedEventArgs e) => CopierHistorique();

    public void ViderHistorique()
    {
        if (Historique.Lire().Count == 0) { Notification.Afficher(L.T("L'historique est déjà vide.", "History is already empty.")); return; }
        if (!Confirmation.Demander(this, L.T("Vider l'historique de ce PC ?", "Clear the history of this PC?"), L.T("Les images restent en ligne.", "The images stay online."), L.T("Vider", "Clear"))) return;
        Historique.Vider();
        Notification.Afficher(L.T("Historique vidé.", "History cleared."));
    }

    private void Organiser_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        MenuItem Item(string texte, Action action, string? icone = null, string? raccourci = null)
        {
            var m = new MenuItem { Header = texte, InputGestureText = raccourci ?? "" };
            if (icone != null) m.Icon = new Image { Source = Icone(icone), Width = 16, Height = 16 };
            m.Click += (_, _) => action();
            menu.Items.Add(m);
            return m;
        }
        Item(L.T("Envoyer des fichiers...", "Upload files..."), Parcourir, "Ico.Image", "Ctrl+O");
        Item(L.T("Coller une capture", "Paste a screenshot"), () => Coller(), null, "Ctrl+V");
        Item(L.T("Envoyer depuis une URL", "Upload from a URL"), FocusUrl, "Ico.Globe", "Ctrl+L");
        menu.Items.Add(new Separator());
        Item(L.T("Voir mes images", "See my images"), () => Naviguer("mes-images"), "Ico.Horloge");
        Item(L.T("Copier tous mes liens", "Copy all my links"), CopierHistorique);
        Item(L.T("Vider l'historique", "Clear history"), ViderHistorique);
        menu.Items.Add(new Separator());
        Item(L.T("Fermer", "Close"), Close, null, "Alt+F4");
        menu.IsOpen = true;
    }

    private void APropos_Click(object sender, RoutedEventArgs e) => new FenetreAPropos { Owner = this }.ShowDialog();

    private void FermerBandeau_Click(object sender, RoutedEventArgs e)
    {
        Bandeau.Visibility = Visibility.Collapsed;
        reglages.BandeauFerme = true;
        reglages.Sauver();
    }

    // ---------- Toast ----------
    private void AfficherToast(string message)
    {
        TexteToast.Text = message;
        var a = new DoubleAnimationUsingKeyFrames();
        a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150))));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2400))));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2700))));
        Toast.BeginAnimation(OpacityProperty, a);
    }

    // ---------- Details pane: counter and recent images (right column of the site) ----------
    private void MajDetails()
    {
        VoletDetails.Children.Clear();
        VoletDetails.ColumnDefinitions.Clear();
        VoletDetails.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        VoletDetails.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        VoletDetails.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var h = Historique.Lire();
        VoletDetails.Children.Add(new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Images/papillon-48.png")), Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
        var texte = new StackPanel { Margin = new Thickness(0, 2, 20, 0), MinWidth = 150 };
        Grid.SetColumn(texte, 1);
        texte.Children.Add(new TextBlock { Text = h.Count.ToString(L.Culture), FontSize = 20, Foreground = Ui.Pinceau("Texte.Bleu") });
        texte.Children.Add(new TextBlock { Text = L.T("fichier(s) hébergé(s) sur ce PC", "file(s) uploaded from this PC"), Foreground = Ui.Pinceau("Texte.Gris") });
        VoletDetails.Children.Add(texte);

        var bande = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, ClipToBounds = true };
        Grid.SetColumn(bande, 2);
        if (h.Count == 0)
        {
            var vide = new TextBlock { Foreground = Ui.Pinceau("Texte.Gris"), VerticalAlignment = VerticalAlignment.Center };
            vide.Inlines.Add(L.T("Aucune image pour l'instant. ", "No images yet. "));
            var lien = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(L.T("Envoyez la première !", "Upload the first one!")));
            lien.Click += (_, _) => Parcourir();
            vide.Inlines.Add(lien);
            bande.Children.Add(vide);
        }
        foreach (var f in h.Take(16))
        {
            var l = Liens.De(f);
            var b = new Button { Style = (Style)FindResource("BoutonAdresse"), Padding = new Thickness(2), Margin = new Thickness(0, 0, 4, 0), ToolTip = l.Nom + L.T(" (voir)", " (view)") };
            b.Content = new Border { Style = (Style)FindResource("CadreMiniature"), Child = ChampsLiens.Vignette(f, 46) };
            b.Click += (_, _) => OuvrirFichier(f);
            var retirer = new MenuItem { Header = L.T("Retirer de l'historique", "Remove from history") };
            retirer.Click += (_, _) => Historique.Retirer(f.Url);
            var copier = new MenuItem { Header = L.T("Copier le lien brut", "Copy the raw link") };
            copier.Click += (_, _) => Notification.Copier(l.Direct);
            b.ContextMenu = new ContextMenu { Items = { copier, retirer } };
            bande.Children.Add(b);
        }
        VoletDetails.Children.Add(bande);
    }
}
