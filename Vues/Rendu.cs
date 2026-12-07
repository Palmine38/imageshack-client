// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace ImageShackClient.Vues;

// Draws the text of the website pages (Contenu/*.xml, copied from the site's HTML)
// with WPF controls, in the current language (data-l="fr" / data-l="en").
public sealed class Rendu
{
    private static readonly HashSet<string> Blocs = new() { "div", "p", "h1", "h2", "h3", "ul", "ol", "li", "dl", "dt", "dd", "pre", "figure", "figcaption", "header", "footer", "img", "section" };
    private static readonly Brush Bleu = Ui.Pinceau("Texte.Bleu");
    private static readonly Brush Groupe = Ui.Pinceau("Texte.Groupe");
    private static readonly Brush Gris = Ui.Pinceau("Texte.Gris");

    private readonly Action<string> ouvrirLien;
    public Dictionary<string, FrameworkElement> Ancres { get; } = new();
    // Text of the page's first h1.titre-page, shown in the library header instead
    public string? Titre { get; private set; }
    public bool GarderTitre { get; init; }
    // Lets a page draw some elements itself (e.g. the messages of "Remembering Ant.")
    public Func<XElement, FrameworkElement?>? Remplacer { get; init; }

    public Rendu(Action<string> ouvrirLien) => this.ouvrirLien = ouvrirLien;

    public static XElement Charger(string nom)
    {
        using var flux = typeof(Rendu).Assembly.GetManifestResourceStream("Contenu." + nom + ".xml")
            ?? throw new FileNotFoundException(nom);
        return XElement.Load(flux, LoadOptions.PreserveWhitespace);
    }

    private static string? Attr(XElement e, string n) => e.Attribute(n)?.Value;
    private static bool A(XElement e, string classe) => (Attr(e, "class") ?? "").Split(' ').Contains(classe);
    private static bool Visible(XElement e) => Attr(e, "data-l") is not string l || l == L.Code;
    private static bool EstBloc(XElement e) => Blocs.Contains(e.Name.LocalName) || (e.Name.LocalName == "a" && e.Elements().Any(EstBloc)) || A(e, "blog-billet");

    public StackPanel Construire(XElement racine)
    {
        var corps = new StackPanel();
        AjouterBlocs(racine, corps);
        return corps;
    }

    // ---------- Blocks ----------
    public void AjouterBlocs(XElement parent, Panel cible)
    {
        var enLigne = new List<XNode>();
        void Vider()
        {
            if (enLigne.Any(n => n is XElement || (n is XText t && !string.IsNullOrWhiteSpace(t.Value))))
                cible.Children.Add(Paragraphe(enLigne, new Thickness(0, 0, 0, 8)));
            enLigne.Clear();
        }
        foreach (var n in parent.Nodes())
        {
            if (n is XElement e)
            {
                if (!Visible(e)) continue;
                if (Remplacer?.Invoke(e) is FrameworkElement remplace) { Vider(); cible.Children.Add(remplace); continue; }
                if (EstBloc(e)) { Vider(); if (Bloc(e) is FrameworkElement el) { Ancrer(e, el); cible.Children.Add(el); } }
                else enLigne.Add(e);
            }
            else if (n is XText) enLigne.Add(n);
        }
        Vider();
    }

    private void Ancrer(XElement e, FrameworkElement el)
    {
        if (Attr(e, "id") is string id) Ancres.TryAdd(id, el);
        foreach (var d in e.Descendants().Where(d => !EstBloc(d) && Attr(d, "id") != null)) Ancres.TryAdd(Attr(d, "id")!, el);
    }

    private StackPanel Pile(XElement e, Thickness? marge = null)
    {
        var p = new StackPanel { Margin = marge ?? new Thickness(0) };
        AjouterBlocs(e, p);
        return p;
    }

    private FrameworkElement? Bloc(XElement e)
    {
        string tag = e.Name.LocalName;
        if (A(e, "duo")) return Colonnes(e.Elements().Where(Visible), 2);
        if (A(e, "carte")) return Carte(e);
        if (A(e, "plan")) return Colonnes(e.Elements().Where(Visible), 3);
        if (A(e, "encadre")) return Encadre(e);
        if (A(e, "titre-section")) return Entete(e.Elements().FirstOrDefault(x => x.Name.LocalName.StartsWith('h')) ?? e);
        if (A(e, "sommaire")) return Sommaire(e);
        if (A(e, "etapes")) return Etapes(e);
        if (A(e, "blog-billet") || A(e, "encart")) return Encart(e);
        if (A(e, "modem")) return Modem(e);

        switch (tag)
        {
            case "h1":
                if (A(e, "titre-page") && Titre == null && !GarderTitre) { Titre = TexteBrut(e); return null; }
                return Paragraphe(e.Nodes(), new Thickness(0, 4, 0, 10), 18, Bleu);
            case "h2":
                if (e.Parent is XElement par && A(par, "cgu"))
                    return Paragraphe(e.Nodes(), new Thickness(0, 10, 0, 4), 13, Groupe, FontWeights.SemiBold);
                return Entete(e);
            case "h3":
                return Paragraphe(e.Nodes(), new Thickness(0, 8, 0, 3), 12.5, Bleu, FontWeights.SemiBold);
            case "p":
                if (A(e, "maj")) return Paragraphe(e.Nodes(), new Thickness(0, 0, 0, 6), 11, Gris);
                return Paragraphe(e.Nodes(), new Thickness(0, 0, 0, 8));
            case "ul":
            case "ol":
                return Liste(e, tag == "ol");
            case "dl":
                return Pile(e, new Thickness(0, 0, 0, 4));
            case "dt":
                return Paragraphe(e.Nodes(), new Thickness(0, 6, 0, 2), 12, Bleu, FontWeights.SemiBold);
            case "dd":
                return Paragraphe(e.Nodes(), new Thickness(14, 0, 0, 6));
            case "pre":
                return new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xF7, 0xFA)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xDD, 0xE7)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 0, 0, 8),
                    Child = new TextBlock { Text = TexteBrut(e, garderEspaces: true).Trim('\n', '\r'), FontFamily = new FontFamily("Consolas"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap },
                };
            case "img":
                return Image(e);
            case "figure":
                return Pile(e, new Thickness(0, 0, 0, 10));
            case "figcaption":
                return Paragraphe(e.Nodes(), new Thickness(0, 4, 0, 0), 11, Gris);
            default:
                return Pile(e);
        }
    }

    private FrameworkElement Carte(XElement e)
    {
        var p = Pile(e, new Thickness(0, 0, 0, 14));
        p.MaxWidth = 860;
        p.HorizontalAlignment = HorizontalAlignment.Left;
        return p;
    }

    private ContentControl Entete(XElement e)
    {
        var c = Ui.Entete(TexteBrut(e));
        if (Attr(e, "id") is string id) Ancres.TryAdd(id, c);
        return c;
    }

    private Grid Colonnes(IEnumerable<XElement> parties, int n)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 14), MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
        int i = 0;
        foreach (var partie in parties)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var p = (A(partie, "encart") ? Encart(partie) : Pile(partie));
            p.Margin = new Thickness(0, 0, 18, 0);
            Ancrer(partie, p);
            Grid.SetColumn(p, i++);
            g.Children.Add(p);
        }
        return g;
    }

    private Border Encadre(XElement e)
    {
        var g = new DockPanel();
        var ico = new Image { Source = Ui.Icone("Ico.Attention"), Width = 24, Height = 24, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 10, 0) };
        DockPanel.SetDock(ico, Dock.Left);
        g.Children.Add(ico);
        g.Children.Add(Paragraphe(e.Nodes(), new Thickness(0)));
        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFC, 0xE5)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xD9, 0x8B)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 4, 0, 12),
            Child = g,
        };
    }

    private WrapPanel Sommaire(XElement e)
    {
        var w = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        foreach (var li in e.Elements("li"))
        {
            var t = Paragraphe(li.Nodes(), new Thickness(0, 0, 16, 4));
            t.Inlines.InsertBefore(t.Inlines.FirstInline, new Run("▸ ") { Foreground = Gris });
            w.Children.Add(t);
        }
        return w;
    }

    private StackPanel Etapes(XElement e)
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (var li in e.Elements("li"))
        {
            var g = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var num = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top,
                Background = new LinearGradientBrush(Color.FromRgb(0x5B, 0xA8, 0xEA), Color.FromRgb(0x1E, 0x5F, 0xB4), 90),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x17, 0x4A, 0x8C)), BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = TexteBrut(li.Element("b")!), Foreground = Brushes.White, FontSize = 15, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            DockPanel.SetDock(num, Dock.Left);
            g.Children.Add(num);
            var span = li.Element("span")!;
            var titre = span.Element("strong");
            var pile = new StackPanel();
            if (titre != null) pile.Children.Add(Paragraphe(titre.Nodes(), new Thickness(0, 0, 0, 2), 13, Bleu, FontWeights.SemiBold));
            pile.Children.Add(Paragraphe(span.Nodes().Where(n => n != titre), new Thickness(0)));
            g.Children.Add(pile);
            p.Children.Add(g);
        }
        return p;
    }

    private StackPanel Liste(XElement e, bool numerotee)
    {
        var p = new StackPanel { Margin = new Thickness(2, 0, 0, 8) };
        int i = 0;
        foreach (var li in e.Elements("li").Where(Visible))
        {
            i++;
            var g = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
            var puce = new TextBlock { Text = numerotee ? i + "." : "•", Width = 14, Foreground = numerotee ? Brushes.Black : Bleu, VerticalAlignment = VerticalAlignment.Top };
            DockPanel.SetDock(puce, Dock.Left);
            g.Children.Add(puce);
            if (li.Elements().Any(EstBloc)) g.Children.Add(Pile(li));
            else g.Children.Add(Paragraphe(li.Nodes(), new Thickness(0)));
            p.Children.Add(g);
        }
        return p;
    }

    // Home page boxes: a picture, a title and a few lines, all clickable
    private FrameworkElement Encart(XElement e)
    {
        string? href = Attr(e, "href") ?? e.Descendants("a").Select(a => Attr(a, "href")).FirstOrDefault(h => h != null);
        var img = e.Descendants("img").FirstOrDefault();
        var g = new DockPanel { Margin = new Thickness(0, 2, 0, 10), Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand };
        if (img != null && Image(img) is FrameworkElement im)
        {
            var cadre = new Border { Style = (Style)Application.Current.FindResource("CadreMiniature"), Child = im, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 0) };
            if (A(e, "encart")) { cadre.Style = null; cadre.Width = 56; }
            DockPanel.SetDock(cadre, Dock.Left);
            g.Children.Add(cadre);
        }
        var texte = new StackPanel();
        var morceaux = A(e, "encart")
            ? e.Descendants().Where(d => A(d, "encart-titre") || d.Name.LocalName == "p")
            : e.Descendants().Where(d => A(d, "blog-date") || A(d, "blog-titre") || A(d, "blog-resume") || A(d, "blog-suite"));
        foreach (var s in morceaux.Where(Visible))
        {
            bool titre = A(s, "blog-titre") || A(s, "encart-titre");
            bool date = A(s, "blog-date");
            var t = Paragraphe(s.Nodes(), new Thickness(0, 0, 0, 3), titre ? 13.5 : date ? 11 : 12, titre ? Groupe : date ? Gris : Brushes.Black, titre ? FontWeights.SemiBold : FontWeights.Normal, liens: false);
            if (A(s, "blog-suite")) t.Foreground = Ui.Pinceau("Texte.Lien");
            texte.Children.Add(t);
        }
        g.Children.Add(texte);
        if (href != null) g.MouseLeftButtonUp += (_, _) => ouvrirLien(href);
        return g;
    }

    private FrameworkElement Modem(XElement e)
    {
        var img = e.Element("img");
        return img == null ? Pile(e) : new ImageModem(Ressource(Attr(img, "src")) ?? "", maxLargeur: 620);
    }

    public static string? Ressource(string? src) => src switch
    {
        "/papillon.svg" => "pack://application:,,,/Images/papillon-256.png",
        "/we.png" => "pack://application:,,,/Images/we.png",
        "/we-mini.jpg" => "pack://application:,,,/Images/we-mini.jpg",
        _ => null,
    };

    private FrameworkElement? Image(XElement e)
    {
        if (Ressource(Attr(e, "src")) is not string uri) return null;
        double.TryParse(Attr(e, "width"), out double l);
        double.TryParse(Attr(e, "height"), out double h);
        var im = new Image { Source = new BitmapImage(new Uri(uri)), Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left };
        if (l > 0 && l < 400) im.Width = l;
        if (h > 0 && h < 400) im.Height = h;
        if (A(e, "souvenir-papillon")) im.Width = im.Height = 44;
        return im;
    }

    // ---------- Text ----------
    public TextBlock Paragraphe(IEnumerable<XNode> noeuds, Thickness marge, double taille = 12, Brush? couleur = null, FontWeight? poids = null, bool liens = true)
    {
        var t = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = marge, FontSize = taille, Foreground = couleur ?? Brushes.Black, FontWeight = poids ?? FontWeights.Normal, LineHeight = taille * 1.45 };
        foreach (var n in noeuds) AjouterEnLigne(n, t.Inlines, liens);
        Rogner(t.Inlines);
        return t;
    }

    private static readonly Regex Espaces = new(@"\s+");

    private void AjouterEnLigne(XNode n, InlineCollection cible, bool liens)
    {
        if (n is XText txt) { if (txt.Value.Length > 0) cible.Add(new Run(Espaces.Replace(txt.Value, " "))); return; }
        if (n is not XElement e || !Visible(e)) return;
        switch (e.Name.LocalName)
        {
            case "br": cible.Add(new LineBreak()); return;
            case "img": return;
            case "strong":
            case "b":
                var g = new Bold();
                foreach (var c in e.Nodes()) AjouterEnLigne(c, g.Inlines, liens);
                cible.Add(g);
                return;
            case "code":
                cible.Add(new Run(TexteBrut(e)) { FontFamily = new FontFamily("Consolas"), Background = new SolidColorBrush(Color.FromRgb(0xEE, 0xF2, 0xF7)) });
                return;
            case "sup":
                cible.Add(new Run(TexteBrut(e)) { FontSize = 9, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xE8, 0x6A, 0x0C)), BaselineAlignment = BaselineAlignment.Superscript });
                return;
            case "span" when A(e, "js-domaine"):
                cible.Add(new Run("imageshack.vercel.app"));
                return;
            case "a":
                string href = Attr(e, "data-focus-url") != null ? "/#url" : Attr(e, "href") ?? "";
                if (A(e, "btn-bleu"))
                {
                    var b = new Button { Content = TexteBrut(e), Padding = new Thickness(12, 2, 12, 2), MinHeight = 24, Margin = new Thickness(0, 2, 8, 2) };
                    b.Click += (_, _) => ouvrirLien(href);
                    cible.Add(new InlineUIContainer(b) { BaselineAlignment = BaselineAlignment.Center });
                    return;
                }
                Span lien = liens ? new Hyperlink { ToolTip = href.StartsWith("http") || href.StartsWith("mailto") ? href : null } : new Span();
                if (lien is Hyperlink h) h.Click += (_, _) => ouvrirLien(href);
                foreach (var c in e.Nodes()) AjouterEnLigne(c, lien.Inlines, liens);
                cible.Add(lien);
                return;
            default:
                foreach (var c in e.Nodes()) AjouterEnLigne(c, cible, liens);
                return;
        }
    }

    // Like HTML: no space at the start or end of a block, nor right after a line break
    private static void Rogner(InlineCollection inlines)
    {
        var runs = new List<Run>();
        void Collecter(InlineCollection c) { foreach (var i in c) { if (i is Run r) runs.Add(r); else if (i is Span s) Collecter(s.Inlines); else if (i is LineBreak) runs.Add(null!); } }
        Collecter(inlines);
        bool debut = true;
        foreach (var r in runs)
        {
            if (r == null) { debut = true; continue; }
            if (debut) { r.Text = r.Text.TrimStart(); if (r.Text.Length > 0) debut = false; }
        }
        for (int i = runs.Count - 1; i >= 0; i--)
        {
            if (runs[i] == null) continue;
            runs[i].Text = runs[i].Text.TrimEnd();
            if (runs[i].Text.Length > 0) break;
        }
    }

    public static string TexteBrut(XElement e, bool garderEspaces = false)
    {
        var sb = new System.Text.StringBuilder();
        void Parcourir(XElement x)
        {
            foreach (var n in x.Nodes())
            {
                if (n is XText t) sb.Append(t.Value);
                else if (n is XElement c && Visible(c))
                {
                    if (c.Name.LocalName == "br") sb.Append('\n');
                    else if (A(c, "js-domaine")) sb.Append("imageshack.vercel.app");
                    else Parcourir(c);
                }
            }
        }
        Parcourir(e);
        return garderEspaces ? sb.ToString() : Espaces.Replace(sb.ToString(), " ").Trim();
    }
}
