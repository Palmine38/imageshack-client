# ImageShack for Windows

The ImageShack image and video host as a native Windows desktop app (WPF, .NET 10), with the look of the Windows 7 Explorer: blurred Aero glass frame, round back/forward buttons, breadcrumb on the glass, command bar, navigation pane and details pane.

It does everything the [website](https://imageshack.vercel.app) does, with the same pages and the same links. It is the public counterpart of [ImageShack Admin](https://github.com/Palmine38/imageshack-soft), whose window and theme it reuses.

**[Download ImageShackClient.exe](https://github.com/Palmine38/imageshack-client/releases/latest/download/ImageShackClient.exe)** (Windows 10 or 11, 64-bit, nothing to install)

![Upload page](docs/envoi.png)

## Features

- Upload images and videos with the file picker (Ctrl+O), drag and drop anywhere on the window, or Ctrl+V for a screenshot or files copied in Explorer. Up to 20 files at once, 200 MB per file (GIF: 20 MB), uploaded one after the other with a progress bar each.
- Upload from a URL with the box on the glass (Ctrl+L) or the "From a URL" page.
- The same route as the site: Catbox through the relay on the home VM, then NoelShack for images of 4 MB or less. Videos have no fallback. A frame of each video is kept as its thumbnail.
- For each file: raw link, ImageShack page, BBCode, HTML and the host's link, each with a Copy button.
- Every page of the site: home and the photo, GIF, video, screenshot and bulk upload pages, From a URL, YouTube Downloader, My images, the viewer page (dial-up style image loading, video player with full screen and keyboard shortcuts), How it works, Help, Terms, Privacy, Site map, Thank you, Remembering Ant. and the 404 page. Links between pages work like on the site.
- French or English (Windows language by default, switch in the command bar).
- The same upload statistics as the site. A failed call never blocks an upload.

## How it works

| Piece | Where it goes |
| --- | --- |
| Catbox upload | `https://googlant.tail33e15b.ts.net/catbox-relay` (the site's relay, sent with the site's `Origin`, since the relay only answers it) |
| NoelShack fallback | `www.noelshack.com/envoi.json` and `telecharger.json`, called directly: a desktop app is not held back by CORS, so the site's `/noelshack/` relay is not needed |
| YouTube | `https://imageshack.vercel.app/youtube/api`, which adds the service key. The app never holds it. The finished file is downloaded from the VM and saved where you choose. |
| Statistics | `enregistrer_envoi`, `compter_vue`, `compter_incident` on the site's Supabase project, with the same parameters as `commun.js` |

The history ("My images") and settings are kept in `%APPDATA%\ImageShack`, in the same format as the site's `localStorage`.

The text of the site's pages is copied into `Contenu/*.xml` by `outils/extraire.mjs` and drawn with WPF controls by `Vues/Rendu.cs`. To refresh it after the site changes:

```bash
node outils/extraire.mjs ../Imageshack
```

## Building

.NET 10 SDK on Windows:

```bash
dotnet run                 # debug
dotnet publish -c Release  # one self-contained ImageShackClient.exe in bin/Release/net10.0-windows/win-x64/publish/
```

Command-line options used for testing: `--page <key>`, `--fichier <link>`, `--langue fr|en`, `--envoyer <file>`, `--position x,y,w,h`. `IMAGESHACK_SANS_STATS=1` turns statistics off.

## Credits

A Palmine & Antquu Production. The Windows 7 icons in `Images/icones` belong to Microsoft (see `Images/icones/LISEZMOI.txt`). The butterfly is a tribute to the MSN butterfly; MSN is a trademark of Microsoft. YouTube is a trademark of Google LLC.

## License

GNU GPL v3 or any later version, see [LICENSE](LICENSE).
