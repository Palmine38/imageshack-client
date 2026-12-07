// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ImageShackClient.Donnees;

public sealed class ErreurEnvoi(string message) : Exception(message);

// Same route as the website (app.js): Catbox through the relay on the home VM, then
// NoelShack for images of 4 MB or less. A desktop app is not held back by CORS, so
// NoelShack is called directly instead of through the site's /noelshack/ relay.
public static class Envoi
{
    private const string CatboxRelais = "https://googlant.tail33e15b.ts.net/catbox-relay";
    private const string NoelShackEnvoi = "https://www.noelshack.com/envoi.json";
    private const string NoelShackUrl = "https://www.noelshack.com/telecharger.json?url=";
    public const long Mo = 1024 * 1024;
    public const long MaxCatbox = 200 * Mo;
    public const long MaxGif = 20 * Mo;
    public const long MaxNoelShack = 4 * Mo;
    public const int MaxParLot = 20;

    public static readonly Regex TypesImage = new(@"\.(gif|jpe?g|jpe|png|svg|bmp|tif|tiff|psd|webp)$", RegexOptions.IgnoreCase);
    public static readonly Regex TypesNoelShack = new(@"\.(gif|jpe?g|jpe|png|svg|bmp|tif|tiff|psd)$", RegexOptions.IgnoreCase);
    public static readonly Regex TypesVideo = new(@"\.(mp4|webm|mov|m4v|mkv|avi|ogv|ogg)$", RegexOptions.IgnoreCase);

    public static readonly HttpClient Http = CreerClient();

    private static HttpClient CreerClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; ImageShack)");
        return c;
    }

    public static bool EstVideo(string nom) => TypesVideo.IsMatch(nom);
    public static bool EstImage(string nom) => TypesImage.IsMatch(nom);

    public static string Mime(string nom) => Path.GetExtension(nom).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".jpe" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".svg" => "image/svg+xml",
        ".tif" or ".tiff" => "image/tiff",
        ".psd" => "image/vnd.adobe.photoshop",
        ".mp4" or ".m4v" => "video/mp4",
        ".webm" => "video/webm",
        ".mov" => "video/quicktime",
        ".mkv" => "video/x-matroska",
        ".avi" => "video/x-msvideo",
        ".ogv" or ".ogg" => "video/ogg",
        _ => "application/octet-stream",
    };

    // Problem that stops the upload before it starts, or null
    public static string? Verifier(string nom, long taille)
    {
        if (!EstImage(nom) && !EstVideo(nom)) return L.T("Ce type de fichier n'est pas autorisé (images et vidéos seulement).", "This file type is not allowed (images and videos only).");
        if (taille < 1) return L.T("Fichier vide.", "Empty file.");
        if (nom.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) && taille > MaxGif)
            return L.T("GIF trop lourd (20 Mo max). Convertissez-le en vidéo MP4 ou WEBM.", "GIF too large (20 MB max). Convert it to an MP4 or WEBM video.");
        if (taille > MaxCatbox) return L.T("Fichier trop volumineux (200 Mo max).", "File too large (200 MB max).");
        return null;
    }

    public static bool PeutAllerSurNoelShack(string nom, long taille) => !EstVideo(nom) && taille <= MaxNoelShack && TypesNoelShack.IsMatch(nom);

    // ---------- Posting with progress ----------
    private static async Task<string> Poster(string url, HttpContent contenu, CancellationToken annuler)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = contenu };
        // The relay only answers the site's own origin
        if (url == CatboxRelais) req.Headers.TryAddWithoutValidation("Origin", Liens.Site);
        HttpResponseMessage r;
        try { r = await Http.SendAsync(req, annuler); }
        catch (OperationCanceledException) when (!annuler.IsCancellationRequested) { throw new ErreurEnvoi(L.T("Le serveur met trop de temps à répondre.", "The server is taking too long to respond.")); }
        catch (HttpRequestException) { throw new ErreurEnvoi(L.T("Erreur lors du transfert de données.", "Error while transferring data.")); }
        using (r)
        {
            if (r.StatusCode == HttpStatusCode.RequestEntityTooLarge) throw new ErreurEnvoi(L.T("Fichier trop gros pour passer par le site.", "File too large to go through the site."));
            if ((int)r.StatusCode >= 400) throw new ErreurEnvoi(L.T("Erreur serveur (", "Server error (") + (int)r.StatusCode + ").");
            return await r.Content.ReadAsStringAsync(annuler);
        }
    }

    // Catbox answers in plain text: the file URL or an error message
    private static string LireCatbox(string texte)
    {
        string r = texte.Trim();
        if (Regex.IsMatch(r, @"^https://files\.catbox\.moe/[a-z0-9]+\.[a-z0-9]+$", RegexOptions.IgnoreCase)) return r;
        if (r.Contains("invalid uploader", StringComparison.OrdinalIgnoreCase)) throw new ErreurEnvoi(L.T("Catbox refuse les envois venant du serveur du site.", "Catbox refuses uploads coming from the site's server."));
        throw new ErreurEnvoi("Catbox : " + (r.Length > 0 ? r[..Math.Min(160, r.Length)] : L.T("réponse vide", "empty response")));
    }

    private static MultipartFormDataContent Formulaire(params (string nom, string valeur)[] champs)
    {
        var fd = new MultipartFormDataContent();
        foreach (var (n, v) in champs) fd.Add(new StringContent(v), n);
        return fd;
    }

    private static HttpContent PartieFichier(string chemin, string nom, Action<double>? progres)
    {
        var c = new ContenuProgression(chemin, progres);
        c.Headers.ContentType = new MediaTypeHeaderValue(Mime(nom));
        return c;
    }

    public static async Task<string> Catbox(string chemin, string nom, Action<double>? progres, CancellationToken annuler = default)
    {
        using var fd = Formulaire(("reqtype", "fileupload"), ("userhash", ""));
        fd.Add(PartieFichier(chemin, nom, progres), "fileToUpload", nom);
        return LireCatbox(await Poster(CatboxRelais, fd, annuler));
    }

    public static async Task<string> CatboxDepuisUrl(string url)
    {
        using var fd = Formulaire(("reqtype", "urlupload"), ("userhash", ""), ("url", url));
        return LireCatbox(await Poster(CatboxRelais, fd, default));
    }

    // NoelShack always answers in French, so known messages are translated
    private static string TraduireErreur(string msg)
    {
        if (!L.En) return msg;
        if (Regex.IsMatch(msg, "dimensions, le format ou le poids", RegexOptions.IgnoreCase)) return "The image's dimensions, format or file size were rejected. Please change your image.";
        return "NoelShack refused the image: " + msg;
    }

    private static Fichier LireNoelShack(string texte)
    {
        JsonElement r;
        try { r = JsonDocument.Parse(texte).RootElement; }
        catch { throw new ErreurEnvoi(L.T("Réponse illisible du serveur.", "Unreadable response from the server.")); }
        if (r.TryGetProperty("erreurs", out var e) && e.ValueKind != JsonValueKind.Null && !(e.ValueKind == JsonValueKind.String && e.GetString() is "null" or ""))
            throw new ErreurEnvoi(TraduireErreur(e.ValueKind == JsonValueKind.Array ? string.Join(" ", e.EnumerateArray().Select(x => x.ToString())) : e.ToString()));
        string? Chaine(string n) => r.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        string url = Chaine("url") ?? throw new ErreurEnvoi(L.T("Le serveur n'a pas renvoyé de lien.", "The server did not return a link."));
        return new Fichier { Hebergeur = "noelshack", Nom = Chaine("nom"), Url = url, Page = Chaine("chats"), Mini = Chaine("mini"), Type = "image", Date = Maintenant() };
    }

    public static async Task<Fichier> NoelShack(string chemin, string nom, Action<double>? progres)
    {
        using var fd = new MultipartFormDataContent();
        fd.Add(PartieFichier(chemin, nom, progres), "fichier[]", nom);
        return LireNoelShack(await Poster(NoelShackEnvoi, fd, default));
    }

    public static async Task<Fichier> NoelShackDepuisUrl(string url)
    {
        using var r = await Http.GetAsync(NoelShackUrl + Uri.EscapeDataString(url));
        if (!r.IsSuccessStatusCode) throw new ErreurEnvoi(L.T("Erreur serveur (", "Server error (") + (int)r.StatusCode + ").");
        return LireNoelShack(await r.Content.ReadAsStringAsync());
    }

    public static long Maintenant() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

// File part of a form that reports how much has been sent
internal sealed class ContenuProgression(string chemin, Action<double>? progres) : HttpContent
{
    private readonly long taille = new FileInfo(chemin).Length;

    protected override async Task SerializeToStreamAsync(Stream flux, TransportContext? contexte)
    {
        var tampon = new byte[81920];
        long envoye = 0;
        await using var f = new FileStream(chemin, FileMode.Open, FileAccess.Read, FileShare.Read, 1, true);
        int n;
        while ((n = await f.ReadAsync(tampon)) > 0)
        {
            await flux.WriteAsync(tampon.AsMemory(0, n));
            envoye += n;
            progres?.Invoke(taille == 0 ? 1 : (double)envoye / taille);
        }
    }

    protected override bool TryComputeLength(out long length)
    {
        length = taille;
        return true;
    }
}
