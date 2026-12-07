// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ImageShackClient.Donnees;

// Thumbnails: local previews, frames taken from videos, images from the hosts
public static class Vignettes
{
    public static ImageSource? Locale(string chemin, int largeur = 96)
    {
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.DecodePixelWidth = largeur;
            b.UriSource = new Uri(chemin);
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch { return null; }
    }

    public static ImageSource? DepuisDonnees(string? donnees)
    {
        if (string.IsNullOrEmpty(donnees)) return null;
        try
        {
            int virgule = donnees.IndexOf(',');
            var octets = Convert.FromBase64String(virgule >= 0 ? donnees[(virgule + 1)..] : donnees);
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.StreamSource = new MemoryStream(octets);
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch { return null; }
    }

    // Image on the Web, decoded small. The download runs in the background.
    public static ImageSource? Distante(string? url, int largeur = 160)
    {
        if (string.IsNullOrEmpty(url)) return null;
        if (url.StartsWith("data:")) return DepuisDonnees(url);
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.DecodePixelWidth = largeur;
            b.UriSource = new Uri(url);
            b.EndInit();
            return b;
        }
        catch { return null; }
    }

    // Grabs a small frame from the local video file before uploading (app.js capturerVignette)
    public static Task<string?> CapturerVideo(string chemin)
    {
        var fin = new TaskCompletionSource<string?>();
        var lecteur = new MediaPlayer { IsMuted = true, ScrubbingEnabled = true };
        bool fini = false;
        void Finir(string? r)
        {
            if (fini) return;
            fini = true;
            try { lecteur.Close(); } catch { }
            fin.TrySetResult(r);
        }
        var delai = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        delai.Tick += (_, _) => { delai.Stop(); Finir(null); };
        delai.Start();
        lecteur.MediaFailed += (_, _) => Finir(null);
        lecteur.MediaOpened += (_, _) =>
        {
            var duree = lecteur.NaturalDuration.HasTimeSpan ? lecteur.NaturalDuration.TimeSpan.TotalSeconds : 2;
            lecteur.Play();
            lecteur.Pause();
            lecteur.Position = TimeSpan.FromSeconds(Math.Min(1, duree / 4));
            var attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            attente.Tick += (_, _) =>
            {
                attente.Stop();
                try
                {
                    int l = 160, w = lecteur.NaturalVideoWidth, h0 = lecteur.NaturalVideoHeight;
                    if (w <= 0 || h0 <= 0) { Finir(null); return; }
                    int h = (int)Math.Round(l * (double)h0 / w);
                    var visuel = new DrawingVisual();
                    using (var dc = visuel.RenderOpen()) dc.DrawVideo(lecteur, new Rect(0, 0, l, h));
                    var rtb = new RenderTargetBitmap(l, h, 96, 96, PixelFormats.Pbgra32);
                    rtb.Render(visuel);
                    var enc = new JpegBitmapEncoder { QualityLevel = 70 };
                    enc.Frames.Add(BitmapFrame.Create(rtb));
                    using var ms = new MemoryStream();
                    enc.Save(ms);
                    Finir("data:image/jpeg;base64," + Convert.ToBase64String(ms.ToArray()));
                }
                catch { Finir(null); }
            };
            attente.Start();
        };
        try { lecteur.Open(new Uri(chemin)); } catch { Finir(null); }
        return fin.Task;
    }
}

// Short message at the bottom of the window ("Copied!"), like the site's toast
public static class Notification
{
    public static Action<string>? Afficheur;
    public static void Afficher(string message) => Afficheur?.Invoke(message);

    public static void Copier(string? texte, string? message = null)
    {
        if (string.IsNullOrEmpty(texte)) { Afficher(L.T("Rien à copier pour le moment.", "Nothing to copy yet.")); return; }
        for (int i = 0; i < 5; i++)
        {
            try { Clipboard.SetDataObject(texte, true); break; }
            catch (System.Runtime.InteropServices.COMException) { Thread.Sleep(40); }
        }
        Afficher(message ?? L.T("Copié !", "Copied!"));
    }

    public static string NbLiens(int n) => L.T(n + " lien(s) copié(s) !", n + " link(s) copied!");
}
