// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageShackClient.Donnees;

namespace ImageShackClient.Vues;

// YouTube downloader (youtube-downloader.html, youtube.js). The link goes to the
// site's /youtube/api, which adds the service key; the app never holds it.
public sealed class VueYoutube : UserControl, IVue
{
    private const string Api = Liens.Site + "/youtube/api";

    private static readonly Dictionary<string, (string fr, string en)> Messages = new()
    {
        ["imageshack.not_configured"] = ("Le téléchargeur n'est pas encore branché à son serveur.", "The downloader isn't connected to its server yet."),
        ["imageshack.unreachable"] = ("Le serveur de téléchargement ne répond pas. Réessayez plus tard.", "The download server isn't responding. Try again later."),
        ["imageshack.job_not_found"] = ("Ce téléchargement a expiré. Relancez-le.", "This download has expired. Start it again."),
        ["imageshack.timeout"] = ("La préparation prend trop de temps. Réessayez avec une qualité plus basse.", "Preparing the file is taking too long. Try a lower quality."),
        ["error.api.fetch.fail"] = ("Impossible de récupérer cette vidéo pour le moment. Réessayez plus tard.", "Couldn't fetch this video right now. Try again later."),
        ["error.api.link.invalid"] = ("Ce lien n'est pas reconnu. Vérifiez que c'est bien une vidéo YouTube.", "This link isn't recognized. Check that it's a YouTube video."),
        ["error.api.link.unsupported"] = ("Ce lien n'est pas reconnu. Vérifiez que c'est bien une vidéo YouTube.", "This link isn't recognized. Check that it's a YouTube video."),
        ["error.api.content.video.unavailable"] = ("Cette vidéo n'est pas disponible.", "This video is not available."),
        ["error.api.content.video.private"] = ("Cette vidéo est privée.", "This video is private."),
        ["error.api.content.video.age"] = ("Cette vidéo est réservée aux adultes et ne peut pas être téléchargée.", "This video is age-restricted and can't be downloaded."),
        ["error.api.content.video.live"] = ("Cette vidéo est en direct. Réessayez quand le direct sera terminé.", "This video is live. Try again once the stream has ended."),
        ["error.api.content.video.region"] = ("Cette vidéo n'est pas disponible dans le pays du serveur.", "This video isn't available in the server's country."),
        ["error.api.content.too_long"] = ("Cette vidéo est trop longue (1 heure maximum).", "This video is too long (1 hour maximum)."),
        ["error.api.content.paid"] = ("Cette vidéo est payante.", "This video requires a purchase."),
        ["error.api.youtube.drm"] = ("Cette vidéo est protégée et ne peut pas être téléchargée.", "This video is protected and can't be downloaded."),
        ["error.api.youtube.login"] = ("YouTube bloque le serveur pour le moment. Réessayez dans quelques minutes.", "YouTube is blocking the server for now. Try again in a few minutes."),
        ["error.api.youtube.token_expired"] = ("YouTube bloque le serveur pour le moment. Réessayez dans quelques minutes.", "YouTube is blocking the server for now. Try again in a few minutes."),
        ["error.api.youtube.no_session_tokens"] = ("YouTube bloque le serveur pour le moment. Réessayez dans quelques minutes.", "YouTube is blocking the server for now. Try again in a few minutes."),
        ["error.api.rate_exceeded"] = ("Trop de téléchargements en même temps. Réessayez dans une minute.", "Too many downloads at once. Try again in a minute."),
        ["error.api.fetch.rate"] = ("Trop de téléchargements en même temps. Réessayez dans une minute.", "Too many downloads at once. Try again in a minute."),
        ["error.api.fetch.empty"] = ("Aucune vidéo trouvée à ce lien.", "No video found at this link."),
    };

    private readonly TextBox champ = new() { Height = 25, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Button bouton = new() { Content = L.T("télécharger", "download"), MinWidth = 100, Height = 25, Margin = new Thickness(6, 0, 0, 0) };
    private readonly ComboBox mode = new() { Width = 180, Margin = new Thickness(6, 0, 18, 0) };
    private readonly ComboBox qualite = new() { Width = 110, Margin = new Thickness(6, 0, 0, 0) };
    private readonly StackPanel blocQualite = new() { Orientation = Orientation.Horizontal };
    private readonly Border apercu = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 12) };
    private readonly Image miniature = new() { Width = 160, Height = 90, Stretch = Stretch.UniformToFill };
    private readonly TextBlock etat = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
    private readonly ProgressBar roue = new() { Height = 15, Width = 220, IsIndeterminate = true, HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Collapsed };
    private readonly StackPanel resultat = new();
    private CancellationTokenSource? annuler;

    public string? SousTitre => L.T("MP4 ou MP3", "MP4 or MP3");

    public VueYoutube(MainWindow fenetre)
    {
        var (defilement, corps) = Ui.Page();
        corps.MaxWidth = 760;
        corps.HorizontalAlignment = HorizontalAlignment.Left;
        Content = defilement;

        var tete = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 8) };
        tete.Children.Add(new Image { Source = Ui.Icone("Ico.YouTube"), Width = 40, Height = 40, Margin = new Thickness(0, 0, 10, 0) });
        tete.Children.Add(new TextBlock { Text = "YouTube Downloader", FontSize = 22, Foreground = Ui.Pinceau("Texte.Bleu"), VerticalAlignment = VerticalAlignment.Center });
        corps.Children.Add(tete);
        corps.Children.Add(new TextBlock { Text = L.T("Collez le lien d'une vidéo YouTube pour la télécharger en MP4, ou n'en garder que le son en MP3.", "Paste a YouTube video link to download it as MP4, or keep only the sound as MP3."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });

        corps.Children.Add(new TextBlock { Text = L.T("Lien de la vidéo :", "Video link:"), Margin = new Thickness(0, 0, 0, 3) });
        var ligne = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(bouton, Dock.Right);
        ligne.Children.Add(bouton);
        ligne.Children.Add(champ);
        corps.Children.Add(ligne);
        champ.Tag = "https://www.youtube.com/watch?v=...";

        foreach (var (v, fr, en) in new[] { ("auto", "Vidéo (MP4)", "Video (MP4)"), ("audio", "Audio seulement (MP3)", "Audio only (MP3)"), ("mute", "Vidéo sans le son", "Video without sound") })
            mode.Items.Add(new ComboBoxItem { Content = L.T(fr, en), Tag = v });
        mode.SelectedIndex = 0;
        foreach (var (v, t) in new[] { ("1080", "1080p"), ("720", "720p"), ("480", "480p"), ("360", "360p"), ("max", L.T("La meilleure", "Best available")) })
            qualite.Items.Add(new ComboBoxItem { Content = t, Tag = v });
        qualite.SelectedIndex = 1;
        var options = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        options.Children.Add(new TextBlock { Text = L.T("Format :", "Format:"), VerticalAlignment = VerticalAlignment.Center });
        options.Children.Add(mode);
        blocQualite.Children.Add(new TextBlock { Text = L.T("Qualité :", "Quality:"), VerticalAlignment = VerticalAlignment.Center });
        blocQualite.Children.Add(qualite);
        options.Children.Add(blocQualite);
        corps.Children.Add(options);
        mode.SelectionChanged += (_, _) => blocQualite.Visibility = Valeur(mode) == "audio" ? Visibility.Collapsed : Visibility.Visible;

        var g = new DockPanel();
        var cadre = new Border { Style = (Style)Application.Current.FindResource("CadreMiniature"), Child = miniature, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 14, 0) };
        DockPanel.SetDock(cadre, Dock.Left);
        g.Children.Add(cadre);
        var droite = new StackPanel();
        droite.Children.Add(etat);
        droite.Children.Add(roue);
        droite.Children.Add(resultat);
        g.Children.Add(droite);
        apercu.Child = g;
        corps.Children.Add(apercu);

        var avert = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xF9, 0xFC)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xDD, 0xE7)), BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 6),
        };
        var pa = new StackPanel();
        var t1 = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6), FontSize = 11.5 };
        t1.Inlines.Add(new System.Windows.Documents.Bold(new System.Windows.Documents.Run(L.T("À lire :", "Please note:"))));
        t1.Inlines.Add(L.T(" téléchargez uniquement des vidéos dont vous avez les droits (les vôtres, ou celles sous licence libre). Les conditions de YouTube interdisent de télécharger les autres vidéos.", " only download videos you have the rights to (your own, or ones under a free license). YouTube's terms forbid downloading other videos."));
        pa.Children.Add(t1);
        pa.Children.Add(new TextBlock { Text = L.T("ImageShack n'est pas affilié à YouTube. YouTube est une marque de Google LLC.", "ImageShack is not affiliated with YouTube. YouTube is a trademark of Google LLC."), TextWrapping = TextWrapping.Wrap, Foreground = Ui.Pinceau("Texte.Gris"), FontSize = 11 });
        avert.Child = pa;
        corps.Children.Add(avert);

        bouton.Click += async (_, _) => await Lancer();
        champ.KeyDown += async (_, e) => { if (e.Key == Key.Enter) await Lancer(); };
        Loaded += (_, _) => Keyboard.Focus(champ);
    }

    public void Quitter() => annuler?.Cancel();

    private static string Valeur(ComboBox c) => (string)((ComboBoxItem)c.SelectedItem).Tag;

    // Video id from the usual YouTube link shapes (watch, youtu.be, shorts, embed, live, music)
    public static string? IdVideo(string lien)
    {
        if (!Uri.TryCreate(lien.Trim(), UriKind.Absolute, out var u)) return null;
        string hote = Regex.Replace(u.Host, @"^(www|m|music)\.", "");
        string? id = null;
        if (hote == "youtu.be") id = u.AbsolutePath.TrimStart('/').Split('/')[0];
        else if (hote is "youtube.com" or "youtube-nocookie.com")
        {
            var q = System.Web.HttpUtility.ParseQueryString(u.Query);
            id = q["v"] ?? Regex.Match(u.AbsolutePath, @"^/(?:shorts|embed|live|v)/([^/?#]+)").Groups[1].Value;
        }
        return id != null && Regex.IsMatch(id, @"^[\w-]{11}$") ? id : null;
    }

    private static string Message(string? code)
    {
        code ??= "";
        if (Messages.TryGetValue(code, out var m) || Messages.TryGetValue("error.api." + code, out m)) return L.T(m.fr, m.en);
        return L.T("Le téléchargement a échoué", "The download failed") + $" ({code}).";
    }

    private void Etat(string texte, bool chargement)
    {
        etat.Text = texte;
        roue.Visibility = chargement ? Visibility.Visible : Visibility.Collapsed;
        roue.IsIndeterminate = true;
    }

    private async Task Lancer()
    {
        if (IdVideo(champ.Text) is not string id)
        {
            Notification.Afficher(L.T("Collez un lien de vidéo YouTube (youtube.com ou youtu.be).", "Paste a YouTube video link (youtube.com or youtu.be)."));
            champ.Focus();
            return;
        }
        annuler?.Cancel();
        annuler = new CancellationTokenSource();
        var jeton = annuler.Token;
        apercu.Visibility = Visibility.Visible;
        resultat.Children.Clear();
        miniature.Source = new BitmapImage(new Uri($"https://i.ytimg.com/vi/{id}/hqdefault.jpg"));
        Etat(L.T("Récupération de la vidéo...", "Fetching the video..."), true);
        bouton.IsEnabled = false;
        try
        {
            var corps = JsonSerializer.Serialize(new
            {
                url = $"https://www.youtube.com/watch?v={id}",
                downloadMode = Valeur(mode),
                videoQuality = Valeur(qualite),
                audioFormat = "mp3",
                filenameStyle = "pretty",
                youtubeVideoCodec = "h264",
                youtubeVideoContainer = "mp4",
            });
            using var req = new HttpRequestMessage(HttpMethod.Post, Api) { Content = new StringContent(corps, Encoding.UTF8, "application/json") };
            req.Headers.Accept.ParseAdd("application/json");
            JsonElement r;
            try
            {
                using var rep = await Envoi.Http.SendAsync(req, jeton);
                r = JsonDocument.Parse(await rep.Content.ReadAsStringAsync(jeton)).RootElement;
            }
            catch (OperationCanceledException) when (jeton.IsCancellationRequested) { return; }
            catch { r = Erreur("imageshack.unreachable"); }
            if (Texte(r, "status") == "job" && Texte(r, "statusUrl") is string suivi) r = await Suivre(suivi, jeton);
            Afficher(r);
        }
        catch (OperationCanceledException) { }
        finally { bouton.IsEnabled = true; }
    }

    private static JsonElement Erreur(string code) => JsonDocument.Parse(JsonSerializer.Serialize(new { status = "error", error = new { code } })).RootElement;
    private static string? Texte(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    // The service prepares the file on the VM: poll its progress until it's ready
    private async Task<JsonElement> Suivre(string url, CancellationToken jeton)
    {
        var fin = DateTime.UtcNow.AddMinutes(16);
        while (DateTime.UtcNow < fin)
        {
            JsonElement? e = null;
            try { e = JsonDocument.Parse(await Envoi.Http.GetStringAsync(url, jeton)).RootElement; }
            catch (OperationCanceledException) when (jeton.IsCancellationRequested) { throw; }
            catch { }
            if (e is JsonElement x)
            {
                string? s = Texte(x, "state");
                if (s == "done") return JsonDocument.Parse(JsonSerializer.Serialize(new { status = "tunnel", url = Texte(x, "url"), filename = Texte(x, "filename") })).RootElement;
                if (s == "error" || Texte(x, "status") == "error")
                {
                    string? code = Texte(x, "code") ?? (x.TryGetProperty("error", out var er) ? Texte(er, "code") : null);
                    return Erreur(code ?? "");
                }
                if (s == "queued") Etat(L.T("En file d'attente...", "Waiting in line..."), true);
                else if (s == "convert") Etat(L.T("Assemblage du fichier...", "Putting the file together..."), true);
                else
                {
                    int p = x.TryGetProperty("progress", out var pr) && pr.TryGetDouble(out var d) ? (int)d : 0;
                    Etat(L.T("Préparation de la vidéo... ", "Preparing the video... ") + p + L.T(" %", "%"), true);
                }
            }
            await Task.Delay(1500, jeton);
        }
        return Erreur("imageshack.timeout");
    }

    private void Afficher(JsonElement r)
    {
        resultat.Children.Clear();
        string? status = Texte(r, "status");
        if (status is "tunnel" or "redirect" && Texte(r, "url") is string url)
        {
            string nom = Texte(r, "filename") ?? "video.mp4";
            Etat(L.T("Votre fichier est prêt :", "Your file is ready:"), false);
            resultat.Children.Add(new TextBlock { Text = nom, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
            var b = new Button { Content = L.T("▼ Enregistrer le fichier", "▼ Save the file"), Padding = new Thickness(14, 3, 14, 3), HorizontalAlignment = HorizontalAlignment.Left };
            b.Click += async (_, _) => await Enregistrer(url, nom, b);
            resultat.Children.Add(b);
        }
        else if (status == "error")
        {
            string? code = r.TryGetProperty("error", out var er) ? Texte(er, "code") : null;
            Etat(Message(code), false);
        }
        else Etat(L.T("Ce format n'est pas pris en charge. Essayez en MP4 ou en MP3.", "This format isn't supported. Try MP4 or MP3."), false);
    }

    // The file comes straight from the VM, saved where the user wants it
    private async Task Enregistrer(string url, string nom, Button b)
    {
        var d = new Microsoft.Win32.SaveFileDialog
        {
            FileName = string.Concat(nom.Split(Path.GetInvalidFileNameChars())),
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads",
            Filter = (nom.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ? "MP3|*.mp3" : "MP4|*.mp4") + "|" + L.T("Tous les fichiers", "All files") + "|*.*",
        };
        if (d.ShowDialog(Window.GetWindow(this)) != true) return;
        b.IsEnabled = false;
        roue.Visibility = Visibility.Visible;
        roue.IsIndeterminate = false;
        roue.Maximum = 1;
        try
        {
            using var rep = await Envoi.Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            rep.EnsureSuccessStatusCode();
            long? total = rep.Content.Headers.ContentLength;
            await using var source = await rep.Content.ReadAsStreamAsync();
            await using var dest = File.Create(d.FileName);
            var tampon = new byte[81920];
            long lu = 0;
            int n;
            while ((n = await source.ReadAsync(tampon)) > 0)
            {
                await dest.WriteAsync(tampon.AsMemory(0, n));
                lu += n;
                if (total > 0) roue.Value = (double)lu / total.Value;
                else roue.IsIndeterminate = true;
            }
            Etat(L.T("Fichier enregistré.", "File saved."), false);
            var ouvrir = new Button { Style = (Style)Application.Current.FindResource("Lien"), Content = L.T("Ouvrir le dossier", "Open the folder"), Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            ouvrir.Click += (_, _) => System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{d.FileName}\"");
            resultat.Children.Add(ouvrir);
        }
        catch
        {
            Etat(Message("imageshack.job_not_found"), false);
        }
        finally { b.IsEnabled = true; }
    }
}
