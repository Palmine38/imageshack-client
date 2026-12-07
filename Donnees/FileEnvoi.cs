// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageShackClient.Donnees;

public enum Statut { Attente, EnCours, Ok, Erreur }

// One row of "Your uploads": name, preview, progress bar and state
public sealed class LigneEnvoi : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changer<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        champ = valeur;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
    }

    private string nom = "";
    private ImageSource? apercu;
    private double progres;
    private string etat = L.T("En attente...", "Waiting...");
    private Statut statut = Statut.Attente;
    private Fichier? resultat;

    public string Nom { get => nom; set => Changer(ref nom, value); }
    public ImageSource? Apercu { get => apercu; set => Changer(ref apercu, value); }
    public double Progres { get => progres; set => Changer(ref progres, value); }
    public string Etat { get => etat; set => Changer(ref etat, value); }
    public Statut Statut { get => statut; set => Changer(ref statut, value); }
    public Fichier? Resultat { get => resultat; set => Changer(ref resultat, value); }

    public void Avancer(double p)
    {
        Progres = p;
        Etat = p < 1 ? L.T("Envoi... ", "Uploading... ") + Math.Round(p * 100) + L.T(" %", "%") : L.T("Traitement...", "Processing...");
    }

    public void Echouer(string message)
    {
        Statut = Statut.Erreur;
        Progres = 1;
        Etat = message;
    }
}

// The upload queue, one file at a time, shared by every upload page (app.js)
public static class FileEnvoi
{
    public static readonly ObservableCollection<LigneEnvoi> Lignes = new();
    private static Task suite = Task.CompletedTask;

    // A file was added to the list: the page brings it into view
    public static event Action? Ajout;

    private static void Sur(Action a) => Application.Current.Dispatcher.BeginInvoke(a);

    private static LigneEnvoi NouvelleLigne(string nom, ImageSource? apercu)
    {
        var l = new LigneEnvoi { Nom = nom, Apercu = apercu };
        Lignes.Insert(0, l);
        return l;
    }

    private static void EnFile(Func<Task> travail)
    {
        suite = suite.ContinueWith(_ => travail(), TaskScheduler.FromCurrentSynchronizationContext()).Unwrap();
    }

    // source: fichier (file picker), glisser (drag and drop) or coller (Ctrl+V)
    public static void Fichiers(IEnumerable<string> chemins, string source, string page, Func<string, string>? nomAffiche = null)
    {
        var lot = chemins.ToList();
        if (lot.Count == 0) return;
        if (lot.Count > Envoi.MaxParLot)
        {
            Notification.Afficher(L.T($"Maximum {Envoi.MaxParLot} fichiers à la fois, les autres sont ignorés.", $"Maximum {Envoi.MaxParLot} files at once, the others were skipped."));
            lot = lot.Take(Envoi.MaxParLot).ToList();
        }
        foreach (var chemin in lot)
        {
            string nom = nomAffiche?.Invoke(chemin) ?? Path.GetFileName(chemin);
            long taille = File.Exists(chemin) ? new FileInfo(chemin).Length : 0;
            bool video = Envoi.EstVideo(nom);
            var ligne = NouvelleLigne(nom, !video && Envoi.EstImage(nom) ? Vignettes.Locale(chemin) : null);
            if (Envoi.Verifier(nom, taille) is string pb) { ligne.Echouer(pb); continue; }

            Task<string?> vignette = video ? Vignettes.CapturerVideo(chemin) : Task.FromResult<string?>(null);
            if (video) vignette.ContinueWith(t => { if (t.Result != null) Sur(() => ligne.Apercu = Vignettes.DepuisDonnees(t.Result)); });

            EnFile(async () =>
            {
                ligne.Statut = Statut.EnCours;
                try
                {
                    var res = await Envoyer(chemin, nom, taille, video, ligne, await vignette);
                    Terminer(ligne, res);
                    Stats.Envoi(res, source, page, taille, Envoi.Mime(nom));
                }
                catch (Exception e)
                {
                    ligne.Echouer(e is ErreurEnvoi ? e.Message : L.T("Erreur lors du transfert de données.", "Error while transferring data."));
                    Stats.Echec();
                }
            });
        }
        Ajout?.Invoke();
    }

    // Catbox first, then NoelShack for images that fit its limits
    private static async Task<Fichier> Envoyer(string chemin, string nom, long taille, bool video, LigneEnvoi ligne, string? vignette)
    {
        void P(double p) => Sur(() => ligne.Avancer(p));
        try
        {
            string url = await Task.Run(() => Envoi.Catbox(chemin, nom, P));
            return new Fichier { Hebergeur = "catbox", Nom = nom, Url = url, Type = video ? "video" : "image", Vignette = vignette, Date = Envoi.Maintenant() };
        }
        catch (ErreurEnvoi) when (Envoi.PeutAllerSurNoelShack(nom, taille))
        {
            Stats.Erreur();
            ligne.Progres = 0;
            ligne.Etat = L.T("Catbox indisponible, envoi sur NoelShack...", "Catbox unavailable, trying NoelShack...");
            return await Task.Run(() => Envoi.NoelShack(chemin, nom, p => Sur(() =>
            {
                ligne.Progres = p;
                if (p < 1) ligne.Etat = L.T("NoelShack : ", "NoelShack: ") + Math.Round(p * 100) + L.T(" %", "%");
            })));
        }
    }

    private static void Terminer(LigneEnvoi ligne, Fichier res)
    {
        ligne.Progres = 1;
        ligne.Nom = Liens.De(res).Nom;
        ligne.Resultat = res;
        ligne.Statut = Statut.Ok;
        ligne.Etat = "";
        Historique.Ajouter(res);
    }

    // "From a URL"
    public static void Url(string url, string page)
    {
        var ligne = NouvelleLigne(url, null);
        ligne.Avancer(1);
        EnFile(async () =>
        {
            ligne.Statut = Statut.EnCours;
            try
            {
                Fichier res;
                try
                {
                    string lien = await Task.Run(() => Envoi.CatboxDepuisUrl(url));
                    string nom = Uri.UnescapeDataString(url.Split('?', '#')[0].Split('/').Last());
                    res = new Fichier
                    {
                        Hebergeur = "catbox",
                        Nom = nom.Length > 0 ? nom : lien.Split('/').Last(),
                        Url = lien,
                        Type = Liens.ExtVideo.IsMatch(lien) ? "video" : "image",
                        Date = Envoi.Maintenant(),
                    };
                }
                catch (ErreurEnvoi)
                {
                    Stats.Erreur();
                    ligne.Etat = L.T("Catbox indisponible, envoi sur NoelShack...", "Catbox unavailable, trying NoelShack...");
                    res = await Task.Run(() => Envoi.NoelShackDepuisUrl(url));
                }
                Terminer(ligne, res);
                Stats.Envoi(res, "url", page, null, null);
            }
            catch (Exception e)
            {
                ligne.Echouer(e is ErreurEnvoi ? e.Message : L.T("Erreur lors du transfert de données.", "Error while transferring data."));
                Stats.Echec();
            }
        });
        Ajout?.Invoke();
    }

    public static void Vider()
    {
        foreach (var l in Lignes.Where(l => l.Statut is Statut.Ok or Statut.Erreur).ToList()) Lignes.Remove(l);
    }
}
