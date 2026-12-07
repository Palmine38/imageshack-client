// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net;
using System.Text.RegularExpressions;

namespace ImageShackClient.Donnees;

// Links built from the file's address at the host, without any database (commun.js)
//   Catbox:    /c/<id>  raw file, /v/c/<id> viewer page
//   NoelShack: /i/<path> raw file, /m/<path> thumbnail, /v/<path> viewer page
public sealed record Liens(string Hebergeur, bool Video, string Nom, string Page, string Direct, string Original, string? Mini, string BBCode, string Html)
{
    public const string Site = "https://imageshack.vercel.app";

    public static readonly Regex CheminOk = new(@"^\d{4}/\d{1,2}/\d{1,2}/[\w.\-]+$");
    public static readonly Regex CatboxOk = new(@"^[a-z0-9]{6,12}\.[a-z0-9]{2,5}$", RegexOptions.IgnoreCase);
    public static readonly Regex ExtVideo = new(@"\.(mp4|webm|mov|m4v|mkv|avi|ogv)$", RegexOptions.IgnoreCase);

    public static string? CheminDe(string? url, string dossier)
    {
        var m = Regex.Match(url ?? "", "/" + dossier + "/(.+)$");
        return m.Success && CheminOk.IsMatch(m.Groups[1].Value) ? m.Groups[1].Value : null;
    }

    public static string? IdCatbox(string? url)
    {
        var m = Regex.Match(url ?? "", @"^https://files\.catbox\.moe/([^/?#]+)$");
        return m.Success && CatboxOk.IsMatch(m.Groups[1].Value) ? m.Groups[1].Value : null;
    }

    public static bool EstVideo(Fichier f) => f.Type == "video" || ExtVideo.IsMatch(f.Url);

    private static string E(string s) => WebUtility.HtmlEncode(s);

    public static Liens De(Fichier f)
    {
        string o = Site;
        if (IdCatbox(f.Url) is string id)
        {
            bool video = EstVideo(f);
            string page = $"{o}/v/c/{id}";
            string nom = f.Nom ?? id;
            return new Liens("catbox", video, nom, page, $"{o}/c/{id}", f.Url, video ? f.Vignette : f.Url,
                video ? $"[url={page}]{nom}[/url]" : $"[url={page}][img]{f.Url}[/img][/url]",
                video ? $"<a href=\"{page}\">{E(nom)}</a>" : $"<a href=\"{page}\"><img src=\"{f.Url}\" alt=\"{E(nom)}\"></a>");
        }

        string? chemin = CheminDe(f.Url, "fichiers");
        string? cheminMini = CheminDe(f.Mini, "minis") ?? chemin;
        string direct = chemin != null ? $"{o}/i/{chemin}" : f.Url;
        string pageN = chemin != null ? $"{o}/v/{chemin}" : f.Page ?? f.Url;
        string mini = cheminMini != null ? $"{o}/m/{cheminMini}" : f.Mini ?? f.Url;
        string nomN = f.Nom ?? ((chemin ?? "").Split('/').Last() is { Length: > 0 } n ? n : "image");
        return new Liens("noelshack", false, nomN, pageN, direct, f.Url, mini,
            $"[url={pageN}][img]{mini}[/img][/url]", $"<a href=\"{pageN}\"><img src=\"{mini}\" alt=\"{E(nomN)}\"></a>");
    }

    // Address to show a thumbnail in the app (the host's own file, not the site's relay)
    public string? MiniDirecte => Hebergeur == "noelshack" && Mini != null && CheminDe(Mini, "m") is string c
        ? "https://image.noelshack.com/minis/" + c : Mini;

    // The file a viewer page shows, from an ImageShack link (/v/..., /c/..., /i/...) or a host address
    public static Fichier? DepuisLien(string lien)
    {
        lien = lien.Trim();
        string chemin = lien;
        foreach (var debut in new[] { Site, "http://imageshack.vercel.app" })
            if (lien.StartsWith(debut + "/", StringComparison.OrdinalIgnoreCase)) chemin = lien[debut.Length..];
        chemin = WebUtility.UrlDecode(chemin.Split('?', '#')[0]);

        string? id = null, cheminN = null;
        if (chemin.StartsWith("/v/c/") || chemin.StartsWith("/c/")) id = chemin.Split('/').Last();
        else if (chemin.StartsWith("/v/")) cheminN = chemin[3..];
        else if (chemin.StartsWith("/i/") || chemin.StartsWith("/m/")) cheminN = chemin[3..];
        else if (IdCatbox(lien) is string idc) id = idc;
        else cheminN = CheminDe(lien, "fichiers") ?? CheminDe(lien, "minis");

        if (id != null && CatboxOk.IsMatch(id))
        {
            string url = "https://files.catbox.moe/" + id;
            var connu = Historique.Lire().FirstOrDefault(x => x.Url == url);
            return new Fichier { Hebergeur = "catbox", Url = url, Nom = connu?.Nom, Vignette = connu?.Vignette, Type = ExtVideo.IsMatch(url) ? "video" : "image" };
        }
        if (cheminN != null && CheminOk.IsMatch(cheminN))
            return new Fichier { Hebergeur = "noelshack", Url = "https://image.noelshack.com/fichiers/" + cheminN, Mini = "https://image.noelshack.com/minis/" + cheminN };
        return null;
    }
}
