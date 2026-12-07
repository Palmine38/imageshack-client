// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace ImageShackClient.Donnees;

// Same upload statistics as the website (commun.js, IS.stat). A failed call never
// blocks an upload or a page. No IP address or visitor id is sent.
public static class Stats
{
    private const string Adresse = "https://hwseqppvbkbiiwdakskh.supabase.co/rest/v1/rpc/";
    private const string Cle = "sb_publishable_gaHcUArp0TEVVQxpPL9lWw_ijWgqoSk";

    // Values the database accepts for p_source and p_page
    public static readonly string[] Sources = { "fichier", "glisser", "coller", "url", "api" };
    public static readonly string[] Pages = { "/", "/upload-photo", "/upload-gif", "/upload-video", "/upload-screenshot", "/bulk-upload", "api" };

    public static void Envoi(Fichier f, string source, string page, long? taille, string? mime)
    {
        var p = new Dictionary<string, object?>
        {
            ["p_url"] = f.Url, ["p_nom"] = f.Nom, ["p_type"] = f.Type,
            ["p_source"] = Sources.Contains(source) ? source : "fichier",
            ["p_page"] = Pages.Contains(page) ? page : "/",
            ["p_langue"] = L.Code,
        };
        if (taille != null) p["p_taille"] = taille;
        if (mime != null) p["p_mime"] = mime;
        if (f.Mini != null) p["p_mini"] = f.Mini;
        Appeler("enregistrer_envoi", p);
    }

    public static void Vue(string url) => Appeler("compter_vue", new Dictionary<string, object?> { ["p_url"] = url });
    public static void Erreur() => Appeler("compter_incident", new Dictionary<string, object?> { ["p_quoi"] = "erreur" });
    public static void Echec() => Appeler("compter_incident", new Dictionary<string, object?> { ["p_quoi"] = "echec" });

    // Set by the tests: no statistics at all
    public static bool Coupees = Environment.GetEnvironmentVariable("IMAGESHACK_SANS_STATS") == "1";

    private static void Appeler(string fonction, Dictionary<string, object?> parametres)
    {
        if (Coupees) return;
        _ = Task.Run(async () =>
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, Adresse + fonction)
                {
                    Content = new StringContent(JsonSerializer.Serialize(parametres), Encoding.UTF8, "application/json"),
                };
                req.Headers.Add("apikey", Cle);
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                using var r = await Donnees.Envoi.Http.SendAsync(req, cts.Token);
            }
            catch { /* statistics never block anything */ }
        });
    }
}
