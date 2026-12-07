// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ImageShackClient.Vues;

// Video player of the viewer page (lecteur.js): play/pause, stop, seek bar, volume,
// full screen, loading spinner. Keyboard: Space/K play, arrows seek 5 s, M mute, F full screen.
// Formats Windows can't play get an "Open the video" tile instead.
public sealed class LecteurVideo : Border
{
    private readonly MediaElement media = new() { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform, ScrubbingEnabled = true };
    private readonly Grid ecran = new() { Background = Brushes.Black, MinHeight = 240, Focusable = true, FocusVisualStyle = null };
    private readonly Image affiche = new() { Stretch = Stretch.Uniform };
    private readonly Grid roue = new() { Width = 40, Height = 40, IsHitTestVisible = false };
    private readonly Slider position = new() { Minimum = 0, Maximum = 1, IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center, Focusable = false };
    private readonly Slider volume = new() { Minimum = 0, Maximum = 1, Value = 0.8, Width = 70, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true, Focusable = false };
    private readonly TextBlock temps = new() { Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0), FontFamily = new FontFamily("Segoe UI"), MinWidth = 86 };
    private readonly Button lecture = new(), muet = new(), pleinEcran = new(), stop = new();
    private readonly Border barre;
    private readonly DispatcherTimer tic = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly DispatcherTimer masquage = new() { Interval = TimeSpan.FromSeconds(2.5) };
    private readonly string lien, nom;
    private bool enLecture, glisse, ouvert;
    private Window? fenetrePleinEcran;
    private Grid? conteneur;

    public LecteurVideo(string url, ImageSource? poster, string nom)
    {
        lien = url;
        this.nom = nom;
        BorderBrush = new SolidColorBrush(Color.FromRgb(0x30, 0x38, 0x44));
        BorderThickness = new Thickness(1);

        affiche.Source = poster;
        ecran.Children.Add(affiche);
        ecran.Children.Add(media);
        for (int i = 0; i < 12; i++)
            roue.Children.Add(new Rectangle { Width = 3, Height = 10, RadiusX = 1.5, RadiusY = 1.5, Fill = Brushes.White, Opacity = 0.15 + i / 11.0 * 0.85, VerticalAlignment = VerticalAlignment.Top, RenderTransformOrigin = new Point(0.5, 2), RenderTransform = new RotateTransform(i * 30), HorizontalAlignment = HorizontalAlignment.Center });
        roue.RenderTransformOrigin = new Point(0.5, 0.5);
        roue.RenderTransform = new RotateTransform();
        ((RotateTransform)roue.RenderTransform).BeginAnimation(RotateTransform.AngleProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever });
        ecran.Children.Add(roue);

        Bouton(lecture, "M0,0 L9,5.5 L0,11 Z", L.T("Lecture (Espace)", "Play (Space)"), (_, _) => Basculer());
        Bouton(stop, "M0,0 H9 V9 H0 Z", L.T("Arrêt", "Stop"), (_, _) => Arreter());
        Bouton(muet, "M0,3 H3 L7,0 V11 L3,8 H0 Z M9,2 Q12,5.5 9,9", L.T("Couper le son (M)", "Mute (M)"), (_, _) => { media.IsMuted = !media.IsMuted; MajBoutons(); });
        Bouton(pleinEcran, "M0,0 H4 M0,0 V4 M11,0 H7 M11,0 V4 M0,11 H4 M0,11 V7 M11,11 H7 M11,11 V7", L.T("Plein écran (F)", "Full screen (F)"), (_, _) => BasculerPleinEcran());

        var commandes = new DockPanel { Margin = new Thickness(4, 3, 4, 3) };
        DockPanel.SetDock(lecture, Dock.Left); DockPanel.SetDock(stop, Dock.Left); DockPanel.SetDock(temps, Dock.Left);
        DockPanel.SetDock(pleinEcran, Dock.Right); DockPanel.SetDock(volume, Dock.Right); DockPanel.SetDock(muet, Dock.Right);
        commandes.Children.Add(lecture); commandes.Children.Add(stop); commandes.Children.Add(temps);
        commandes.Children.Add(pleinEcran); commandes.Children.Add(volume); commandes.Children.Add(muet);
        commandes.Children.Add(position);
        barre = new Border
        {
            Child = commandes, VerticalAlignment = VerticalAlignment.Bottom,
            Background = new LinearGradientBrush(new GradientStopCollection { new(Color.FromArgb(0xE6, 0x3A, 0x44, 0x52), 0), new(Color.FromArgb(0xF0, 0x16, 0x1B, 0x22), 0.5), new(Color.FromArgb(0xF5, 0x0C, 0x0F, 0x14), 1) }, 90),
        };

        conteneur = new Grid();
        conteneur.RowDefinitions.Add(new RowDefinition());
        conteneur.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        conteneur.Children.Add(ecran);
        Grid.SetRow(barre, 1);
        conteneur.Children.Add(barre);
        Child = conteneur;

        media.Volume = volume.Value;
        volume.ValueChanged += (_, _) => { media.Volume = volume.Value; media.IsMuted = false; MajBoutons(); };
        position.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => glisse = true));
        position.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) => { glisse = false; Chercher(position.Value); }));
        position.PreviewMouseLeftButtonUp += (_, _) => { if (!glisse) Chercher(position.Value); };
        media.MediaOpened += (_, _) =>
        {
            ouvert = true;
            roue.Visibility = Visibility.Collapsed;
            if (media.NaturalDuration.HasTimeSpan) position.Maximum = media.NaturalDuration.TimeSpan.TotalSeconds;
            if (media.NaturalVideoWidth > 0) ecran.Height = double.NaN;
            MajTemps();
        };
        media.MediaEnded += (_, _) => { enLecture = false; media.Pause(); MajBoutons(); };
        media.MediaFailed += (_, _) => Ouvrir();
        media.BufferingStarted += (_, _) => roue.Visibility = Visibility.Visible;
        media.BufferingEnded += (_, _) => roue.Visibility = Visibility.Collapsed;
        tic.Tick += (_, _) => { if (!glisse) MajTemps(); };
        masquage.Tick += (_, _) => { masquage.Stop(); if (fenetrePleinEcran != null && enLecture) { barre.Visibility = Visibility.Collapsed; Mouse.OverrideCursor = Cursors.None; } };
        ecran.MouseLeftButtonDown += (_, e) => { ecran.Focus(); if (e.ClickCount == 2) BasculerPleinEcran(); else Basculer(); };
        ecran.KeyDown += Touche;
        conteneur.MouseMove += (_, _) => Reveiller();
        SizeChanged += (_, _) => { if (fenetrePleinEcran == null) ecran.Height = Math.Max(240, ActualWidth * 9 / 16); };

        media.Source = new Uri(url);
        // Loads the first frame without playing
        media.Play();
        media.Pause();
        media.IsMuted = false;
        MajBoutons();
        tic.Start();
    }

    private void Bouton(Button b, string chemin, string infobulle, RoutedEventHandler clic)
    {
        b.Style = (Style)Application.Current.FindResource("BoutonAdresse");
        b.Padding = new Thickness(7, 4, 7, 4);
        b.Focusable = false;
        b.ToolTip = infobulle;
        b.Content = new Path { Data = Geometry.Parse(chemin), Fill = Brushes.White, Stroke = Brushes.White, StrokeThickness = 1.2, Width = 11, Height = 11, Stretch = Stretch.Uniform };
        b.Click += clic;
    }

    private void MajBoutons()
    {
        ((Path)lecture.Content).Data = Geometry.Parse(enLecture ? "M0,0 H3.5 V11 H0 Z M6.5,0 H10 V11 H6.5 Z" : "M0,0 L9,5.5 L0,11 Z");
        lecture.ToolTip = enLecture ? L.T("Pause (Espace)", "Pause (Space)") : L.T("Lecture (Espace)", "Play (Space)");
        ((Path)muet.Content).Opacity = media.IsMuted || volume.Value == 0 ? 0.4 : 1;
    }

    private static string Format(double s) => TimeSpan.FromSeconds(Math.Max(0, s)).ToString(s >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

    private void MajTemps()
    {
        double t = media.Position.TotalSeconds;
        position.Value = Math.Min(t, position.Maximum);
        temps.Text = Format(t) + " / " + (ouvert && media.NaturalDuration.HasTimeSpan ? Format(media.NaturalDuration.TimeSpan.TotalSeconds) : "0:00");
    }

    private void Chercher(double s)
    {
        media.Position = TimeSpan.FromSeconds(Math.Clamp(s, 0, position.Maximum));
        MajTemps();
    }

    private void Basculer()
    {
        if (enLecture) media.Pause(); else { affiche.Visibility = Visibility.Collapsed; media.Play(); }
        enLecture = !enLecture;
        MajBoutons();
        Reveiller();
    }

    public void Arreter()
    {
        media.Stop();
        enLecture = false;
        MajBoutons();
        MajTemps();
    }

    private void Touche(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space or Key.K: Basculer(); break;
            case Key.Left: Chercher(media.Position.TotalSeconds - 5); break;
            case Key.Right: Chercher(media.Position.TotalSeconds + 5); break;
            case Key.Up: volume.Value = Math.Min(1, volume.Value + 0.1); break;
            case Key.Down: volume.Value = Math.Max(0, volume.Value - 0.1); break;
            case Key.M: media.IsMuted = !media.IsMuted; MajBoutons(); break;
            case Key.F: BasculerPleinEcran(); break;
            case Key.Escape when fenetrePleinEcran != null: BasculerPleinEcran(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void Reveiller()
    {
        barre.Visibility = Visibility.Visible;
        Mouse.OverrideCursor = null;
        masquage.Stop();
        masquage.Start();
    }

    // The player moves into a black borderless window covering the screen
    private void BasculerPleinEcran()
    {
        if (fenetrePleinEcran == null)
        {
            Child = null;
            fenetrePleinEcran = new Window
            {
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, WindowState = WindowState.Maximized, Topmost = true,
                Background = Brushes.Black, Content = conteneur, Title = nom, Owner = Window.GetWindow(this),
            };
            ecran.Height = double.NaN;
            barre.VerticalAlignment = VerticalAlignment.Bottom;
            Grid.SetRow(barre, 0);
            fenetrePleinEcran.KeyDown += Touche;
            fenetrePleinEcran.Closed += (_, _) => { if (fenetrePleinEcran != null) BasculerPleinEcran(); };
            fenetrePleinEcran.Show();
            ecran.Focus();
            Reveiller();
        }
        else
        {
            var f = fenetrePleinEcran;
            fenetrePleinEcran = null;
            f.Content = null;
            f.Close();
            Grid.SetRow(barre, 1);
            barre.Visibility = Visibility.Visible;
            Mouse.OverrideCursor = null;
            Child = conteneur;
            ecran.Height = Math.Max(240, ActualWidth * 9 / 16);
            ecran.Focus();
        }
    }

    // Formats Windows can't play (MKV, AVI...) get an "open" button instead
    private void Ouvrir()
    {
        tic.Stop();
        media.Close();
        var tuile = new Grid { Background = Brushes.Black, MinHeight = 240, Cursor = Cursors.Hand };
        if (affiche.Source != null) tuile.Children.Add(new Image { Source = affiche.Source, Stretch = Stretch.Uniform, Opacity = 0.55 });
        tuile.Children.Add(new TextBlock { Text = L.T("▶ Ouvrir la vidéo", "▶ Open the video"), Foreground = Brushes.White, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        tuile.MouseLeftButtonUp += (_, _) => MainWindow.Ouvrir(lien);
        Child = tuile;
    }
}
