// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json.Serialization;

namespace ImageShackClient.Donnees;

// One uploaded file, with the same fields as the website's history (localStorage)
public sealed class Fichier
{
    [JsonPropertyName("hebergeur")] public string Hebergeur { get; set; } = "catbox";
    [JsonPropertyName("nom")] public string? Nom { get; set; }
    [JsonPropertyName("url")] public string Url { get; set; } = "";
    [JsonPropertyName("page")] public string? Page { get; set; }
    [JsonPropertyName("mini")] public string? Mini { get; set; }
    [JsonPropertyName("type")] public string Type { get; set; } = "image";
    // Frame taken from a video before the upload (data:image/jpeg;base64,...)
    [JsonPropertyName("vignette")] public string? Vignette { get; set; }
    [JsonPropertyName("date")] public long Date { get; set; }
}

// "My images": the files uploaded from this PC, newest first, 200 at most
public static class Historique
{
    private const string Fichier = "historique.json";
    private const int Max = 200;
    private static List<Donnees.Fichier>? cache;

    public static event Action? Change;

    public static IReadOnlyList<Donnees.Fichier> Lire() => cache ??= Stockage.Lire<List<Donnees.Fichier>>(Fichier) ?? new();

    private static void Ecrire(List<Donnees.Fichier> h)
    {
        cache = h.Take(Max).ToList();
        Stockage.Ecrire(Fichier, cache);
        Change?.Invoke();
    }

    public static void Ajouter(Donnees.Fichier f) => Ecrire(new[] { f }.Concat(Lire().Where(x => x.Url != f.Url)).ToList());
    public static void Retirer(string url) => Ecrire(Lire().Where(x => x.Url != url).ToList());
    public static void Vider() => Ecrire(new());
}
