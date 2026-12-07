// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImageShackClient.Donnees;

// Settings and upload history, kept in %APPDATA%\ImageShack on this PC only
public static class Stockage
{
    public static readonly string Dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ImageShack");

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static T? Lire<T>(string fichier) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Dossier, fichier)), Json); }
        catch { return null; }
    }

    public static void Ecrire<T>(string fichier, T valeur)
    {
        try
        {
            Directory.CreateDirectory(Dossier);
            string chemin = Path.Combine(Dossier, fichier);
            File.WriteAllText(chemin + ".tmp", JsonSerializer.Serialize(valeur, Json));
            File.Move(chemin + ".tmp", chemin, true);
        }
        catch { /* storage unavailable */ }
    }
}

public sealed class Reglages
{
    public string? Langue { get; set; }
    public bool BandeauFerme { get; set; }

    public static Reglages Charger() => Stockage.Lire<Reglages>("reglages.json") ?? new Reglages();
    public void Sauver() => Stockage.Ecrire("reglages.json", this);
}
