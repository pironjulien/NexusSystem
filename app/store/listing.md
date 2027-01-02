# Fiche Microsoft Store de l'appli NexusSystem

Champs de Partner Center (Store listings), en français puis en anglais : la fiche en ligne reprend ce texte, mis à
jour à chaque soumission. Captures : `dist/captures/` (1920 × 1117 : `-Size 1920x1080` plus la barre de titre), choix plus bas.

## Réglages hors fiche
- **Nom réservé** : « NexusSystem », dans le Partner Center de Julien.
  - Store ID : 9NSH2P3QLWT1, page https://apps.microsoft.com/detail/9NSH2P3QLWT1.
  - Identité du paquet : Name `julienpiron.fr.NexusSystem`, Publisher `CN=C3E3A6F0-11D2-4EE1-B3F2-34EED4CAE7FA`,
    PublisherDisplayName `julienpiron.fr`. PFN : `julienpiron.fr.NexusSystem_yq2nr3sn86fpg`.
  - Paquet : `tools/package.ps1 -Store -IdentityName julienpiron.fr.NexusSystem -Publisher CN=C3E3A6F0-…
    -PublisherDisplayName julienpiron.fr -Version <version>` (dossier par défaut `~\.nexus\build\NexusSystem\store<version>`). Le logo est celui du kit d'icônes Nexus : la puce cyan avec le π dans le médaillon du site.
- **Catégorie** : Productivité (secondaire : Outils de développement).
- **Classification d'âge (IARC)** : pas de contenu généré ni d'échange entre utilisateurs, pas d'achat : 3+ attendu.
- **Prix** : gratuit. Pas d'achats dans l'appli, pas de publicité.
- **Marchés** : tous. Langues de la fiche : français (fr-FR) et anglais (en-US).
- **Confidentialité** : https://julienpiron.fr/nexussystem/confidentialite/ (fr-FR) et
  https://julienpiron.fr/en/nexussystem/confidentialite/ (en-US).
- **Site web** : https://julienpiron.fr/
- **Support** : https://github.com/pironjulien/NexusSystem/issues
- **Copyright** : © 2026 Julien Piron
- **Configuration requise** : Windows 10 version 2004 (19041) ou plus récent, x64 ou ARM64. Au moins une IA parmi Claude
  Code, Codex ou Antigravity pour installer les produits IA.

## Français (fr-FR)

**Description**

Pour installer les produits IA, il faut au moins une IA sur le PC : Claude Code, Codex ou Antigravity. NexusRelay en
demande deux, et NexusKeypad demande aussi Logi Options+. NexusWpp fonctionne sans IA.

NexusSystem est la boutique des outils Nexus : ils donnent à vos IA l'usage de votre PC, de votre téléphone et de
Chrome, en arrière-plan, pendant que vous continuez à travailler.

Comme dans le Microsoft Store, chaque produit a sa carte : installé ou non, à jour ou non, et un seul bouton pour
l'avoir. « Installer par l'IA » ouvre Claude Code ou Codex avec la demande déjà écrite : vous appuyez sur Entrée et
votre IA installe le produit avec son installeur officiel (pour Antigravity, la demande est copiée et Antigravity
s'ouvre). Un produit vendu sur un store s'obtient sur ce store. « Rechercher des mises à jour » vérifie tout d'un
coup, et « Tout installer par l'IA » prépare les produits IA qui manquent ou sont en retard et qui conviennent à votre
PC. NexusFree, qui donne les droits administrateur, s'installe seulement depuis sa propre carte, et NexusWpp depuis le
Microsoft Store. Une nouvelle version se voit d'un coup d'œil : un compteur sur « Mises à jour », un point sur le
produit concerné et un bandeau en haut de l'accueil.

La page de chaque produit montre sa présentation et sa vidéo, toujours à jour, et ce qu'il reste à faire sur votre
PC (Chrome à relier, le débogage USB du téléphone), avec un bouton quand l'appli peut faire le clic à votre place.

Produits IA :
• NexusWindows : vos applications Windows, sans prendre votre souris ni votre clavier.
• NexusAndroid : votre téléphone Android par ADB (écran, gestes, SMS, notifications, fichiers, réglages).
• NexusBrowser : votre vrai Chrome, avec vos sessions, dans des onglets de fond.
• NexusRelay : vos IA se parlent entre elles.
• NexusKeypad : le MX Creative Keypad de Logitech devient le tableau de bord de vos IA.
• NexusFree (en option) : les commandes Administrateur et SYSTEM pour vos IA, avec une seule élévation, à l'installation.
Produits Windows :
• NexusWpp : votre PC en un coup d'œil, en direct sur votre fond d'écran (Microsoft Store).

Pas de compte, pas de publicité, pas de télémétrie.

**Nouveautés de cette version** : le contenu de `release-notes.fr.txt`, écrit à côté du paquet par
`tools/package.ps1 -Store` depuis `store/release-notes.fr.md` ; jamais saisi à la main.

**Fonctionnalités** (20 au plus, 200 caractères chacune)
1. Une carte par produit : installé ou non, à jour ou non.
2. « Installer par l'IA » : Claude Code ou Codex s'ouvre avec la demande déjà écrite.
3. Antigravity aussi : la demande est copiée et Antigravity s'ouvre.
4. « Tout installer par l'IA » et « Rechercher des mises à jour », comme dans le Microsoft Store.
5. La page de chaque produit, avec sa présentation et sa vidéo toujours à jour.
6. Un état simple par IA : prêt, à installer ou à réparer.
7. Chrome relié au pont NexusBrowser en un clic, une fois son extension ajoutée.
8. Les produits vendus sur un store s'obtiennent sur leur store.
9. Français et anglais, thème clair et sombre, style Windows 11.
10. Sans compte, sans publicité, sans télémétrie.
11. Une mise à jour disponible se voit d'un coup d'œil : compteur, point sur le produit et bandeau.
12. Ce que vos IA ont fait avec chaque produit ces dernières 24 heures.
13. Avant d'installer : ce que chaque produit peut faire sur votre PC, ce qu'il fait seulement avec votre accord et ce qu'il ne peut pas faire.

**Mots-clés** (7 au plus, jamais le nom d'un produit d'un autre éditeur : règle 10.1.3 du Store) : IA, agent IA, MCP,
serveur MCP, assistant IA, automatisation, computer use

**Description courte** : La boutique des outils Nexus : vos IA utilisent votre PC, votre téléphone et Chrome, en
arrière-plan.

## English (en-US)

**Description**

Installing the AI products requires at least one AI app on the PC: Claude Code, Codex or Antigravity. NexusRelay needs
two of them, and NexusKeypad also needs Logi Options+. NexusWpp works without any.

NexusSystem is the store of the Nexus tools: they let your AI apps use your PC, your phone and Chrome, in the
background, while you keep working.

As in the Microsoft Store, each product has its card: installed or not, up to date or not, and one button to get it.
"Install with my AI" opens Claude Code or Codex with the request already written: you press Enter and your AI app
installs the product with its official installer (for Antigravity, the request is copied and Antigravity opens). A
product sold on a store is got from that store. "Get updates" checks everything at once, and "Install all with my AI"
prepares the AI products that are missing or out of date and fit your PC. NexusFree, which gives administrator rights,
is installed only from its own card, and NexusWpp from the Microsoft Store. A new version is seen at a glance: a count
on "Updates", a dot on the product and a banner at the top of the home page.

Each product's page shows its presentation and its video, always up to date, and what is left to do on your PC (Chrome
to pair, USB debugging on the phone), with a button whenever the app can make the click for you.

AI products:
• NexusWindows: your Windows apps, without taking your mouse or keyboard.
• NexusAndroid: your Android phone over ADB (screen, gestures, SMS, notifications, files, settings).
• NexusBrowser: your real Chrome, with your sessions, in background tabs.
• NexusRelay: your AI apps talk to each other.
• NexusKeypad: Logitech's MX Creative Keypad becomes your AI apps' dashboard.
• NexusFree (optional): Administrator and SYSTEM commands for your AI apps, with a single elevation, at install.
Windows products:
• NexusWpp: your PC at a glance, live on your wallpaper (Microsoft Store).

No account, no ads, no telemetry.

**What's new in this version**: the content of `release-notes.en.txt`, written next to the package by
`tools/package.ps1 -Store` from the `[app <version>]` section of `CHANGELOG.md`; never typed by hand.

**Product features**
1. One card per product: installed or not, up to date or not.
2. "Install with my AI": Claude Code or Codex opens with the request already written.
3. Antigravity too: the request is copied and Antigravity opens.
4. "Install all with my AI" and "Get updates", as in the Microsoft Store.
5. Each product's page, with its presentation and video always up to date.
6. One simple state per AI app: ready, to install or needs repair.
7. Chrome paired with the NexusBrowser bridge in one click, once its extension is added.
8. Products sold on a store are got from their store.
9. French and English, light and dark theme, Windows 11 style.
10. No account, no ads, no telemetry.
11. An available update is seen at a glance: a count, a dot on the product and a banner.
12. What your AI apps did with each product in the last 24 hours.
13. Before you install: what each product can do on your PC, what it does only with your agreement and what it cannot do.

**Search terms**: AI, AI agent, MCP, MCP server, AI assistant, automation, computer use

**Short description**: The store of the Nexus tools: your AI apps use your PC, your phone and Chrome, in the
background.

## Captures retenues (dans cet ordre, pour chaque langue)
Thème sombre en premier, en français pour la fiche fr-FR et en anglais pour en-US (`tools/capture.ps1 -Size 1920x1080`) :
1. `home-<lang>-dark.png` : la boutique, produits par groupe, installé et à jour.
2. `windows-<lang>-dark.png` : la page de NexusWindows et sa présentation du site.
3. `browser-<lang>-light.png` : NexusBrowser, en thème clair.
4. `android-<lang>-dark.png` : NexusAndroid.
5. `wpp-<lang>-dark.png` : un produit du Microsoft Store.
6. `relay-<lang>-dark.png` : NexusRelay.

À refaire quand l'accueil, les pages ou la liste des produits changent : jusqu'au 28/12/2026, la fiche montrait encore
NexusAGYmail et NexusInDesign, retirés un mois plus tôt. Regarder chaque image avant l'envoi.

## Visuels et vidéo
- « 2:3 Poster art », « 1:1 Box art » et « 16:9 Super hero art » : `store/art.html` (la commande est dans le fichier),
  avec les médaillons de `NexusCommunication/icones/svg`. Le visuel 16:9 prend ceux de `svg/hd/*-round.svg`, sans
  lettrage : Microsoft y interdit tout texte, nom du produit compris. Sur le « Poster art », le texte reste au-dessus du
  tiers bas, que le Store peut recouvrir.
- Vidéo (« Trailer ») : `nexussystem-tour-2027-launch.mp4` (une minute) de NexusCommunication, 1920 × 1080, choisie pour le haut de la fiche
  (le visuel 16:9 est alors obligatoire) ; vignette PNG 1920 × 1080 : la
  première image de `nexussystem-tour-2027-x.mp4`. Un changement de vidéo se fait dans les deux langues, sans nouveau paquet.

## Notes pour la certification (anglais, champ « Notes for certification »)
NexusSystem is a WinUI 3 desktop app (Windows App SDK, full trust). It is a catalog of the Nexus products (separate
open-source tools for AI apps): it shows whether each one is installed and up to date, and hands its installation to
the user's AI app (Claude Code or Codex opens through its own documented link with the request written, which the user
sends; for Antigravity the request is copied and the app is opened). Store products open their Microsoft Store page.
Each product's page shows the product's own page of julienpiron.fr (WebView2); other links open in the default browser.

How it stays inside the MSIX model, stated plainly:
- No restricted capability other than runFullTrust; no unvirtualizedResources; nothing written to HKLM; no service or
  driver. The app installs no product itself: the user's AI app runs each product's official installer.
- The app ships no script. Without a click, it starts only:
  - schtasks.exe /Query at launch, to see whether NexusSystem's per-user maintenance task exists;
  - "adb devices -l" every 5 seconds while the NexusAndroid page is open, only when adb is already on the PC, to show
    whether a phone is connected (adb may start its own local server);
  - NexusSystem's maintenance task, right after setting it up at launch (Windows then runs it at sign-in and every
    hour). This happens only when NexusWindows or NexusBrowser is already installed without that task, or when the task
    is there without its engine, and never when automatic updates are turned off. The app then downloads NexusSystem's own maintenance engine
    (NexusMaintenance.exe of the app's catalog release, checked against that release's SHA-256 list and its build
    provenance) under %USERPROFILE%\.nexus and registers its per-user task through the Task Scheduler API.
- On a click of the user, it starts: the chosen AI app; Chrome on the NexusBrowser extension's pairing page; NexusBrowser's
  own Chrome-extension guide (guide-extension.ps1, installed by NexusBrowser, run with Windows PowerShell); File Explorer
  on a downloaded Claude Desktop extension (checksum and build provenance checked), which the user then adds in Claude
  Desktop; winget, to update a Store product to the Store's current package; and that maintenance task (schtasks /Run),
  or a product's own local interface (127.0.0.1), to request updates. The app shows the state the products report.
- Uninstalling the app removes the app and its data; the products stay, and each one is removed as its page explains.

Testing: no account or sign-in is needed. Without an AI app on the PC, "Install all with my AI" is disabled and each AI
product shows what it needs instead of an install button (only NexusKeypad, when Logi Options+ is present, still offers
to copy the request); NexusWpp keeps its Microsoft Store button and every page can still be opened. To try an install,
install Claude Code, Codex or Antigravity first, open it once, then restart NexusSystem.
runFullTrust: required by a packaged desktop app that reads the user's AI app configurations and starts NexusSystem's
maintenance task.
Network: GitHub (release feeds and the product list), julienpiron.fr (product pages), the Microsoft Store catalog
and winget (Store products' current version and package), and 127.0.0.1 (the products' local bridges). No telemetry, no ads, no account.
