// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ImageShackClient.Vues;

// Dial-up style image loading (commun.js chargerCommeModem): waits for the real
// image, then reveals it from top to bottom in uneven steps (about 10 s)
public sealed class ImageModem : Border
{
    private readonly Image image = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly RectangleGeometry masque = new();
    private double part;
    private readonly Random hasard = new();

    public event Action? Echec;
    public event Action<BitmapSource>? Charge;

    public ImageModem(string uri, double maxLargeur = double.PositiveInfinity, double maxHauteur = double.PositiveInfinity)
    {
        Child = image;
        HorizontalAlignment = HorizontalAlignment.Left;
        image.MaxWidth = maxLargeur;
        image.MaxHeight = maxHauteur;
        image.Clip = masque;
        image.SizeChanged += (_, _) => Masquer();
        Masquer();
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.UriSource = new Uri(uri);
            b.EndInit();
            if (b.IsDownloading)
            {
                b.DownloadCompleted += (_, _) => Pret(b);
                b.DownloadFailed += (_, _) => Echec?.Invoke();
                b.DecodeFailed += (_, _) => Echec?.Invoke();
            }
            image.Source = b;
            if (!b.IsDownloading) Pret(b);
        }
        catch { Dispatcher.BeginInvoke(() => Echec?.Invoke()); }
    }

    private void Masquer() => masque.Rect = new Rect(0, 0, image.ActualWidth, image.ActualHeight * part);

    private void Pret(BitmapSource b)
    {
        Charge?.Invoke(b);
        // Images smaller than the space keep their own size
        if (b.PixelWidth > 0) image.MaxWidth = Math.Min(image.MaxWidth, b.PixelWidth);
        if (SystemParameters.ClientAreaAnimation == false) { part = 1; Masquer(); return; }
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        t.Tick += (_, _) =>
        {
            part = Math.Min(1, part + 0.01 + hasard.NextDouble() * 0.035);
            Masquer();
            if (part >= 1) { t.Stop(); image.Clip = null; return; }
            t.Interval = TimeSpan.FromMilliseconds(hasard.NextDouble() < 0.12 ? 600 + hasard.NextDouble() * 900 : 60 + hasard.NextDouble() * 180);
        };
        t.Start();
    }
}
