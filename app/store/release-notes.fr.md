# Notes de version de l'appli NexusSystem (Microsoft Store, fr-FR)

Traduction française des sections `## [app a.b.c.d]` de `CHANGELOG.md`, champ « Nouveautés de cette version » de
Partner Center. Une section par version de l'appli, avec les mêmes entrées que l'anglais, ajoutée en même temps que la
section anglaise. `tools/release-notes.ps1` (appelé par `tools/package.ps1 -Store`) en tire
`release-notes.fr.txt` et refuse le paquet si la section de la version manque, n'a pas autant d'entrées que l'anglais
ou dépasse 1 500 caractères.

## [app 1.0.44.0] - 2026-12-29

### Corrigé
- Installe le moteur de maintenance NexusSystem 1.12.34 : le module NexusKeypad de Claude Code et de Codex se met à jour avec le pavé.

## [app 1.0.43.0] - 2026-12-29

### Corrigé
- « Rechercher des mises à jour » vérifie vraiment, pour tous les produits, et ne dit « Tout est à jour » qu'ensuite. Un produit en
  retard est nommé, sans promettre une mise à jour qui vous revient.
- L'extension NexusBrowser pour Claude Desktop se télécharge à nouveau, et un PC ARM64 reçoit la version ARM64. Une extension n'est
  enregistrée qu'une fois son empreinte et sa provenance vérifiées.
- La fenêtre s'ouvre à la bonne taille sur un écran réglé à 125 %, 150 % ou plus.
- Un lien cliqué dans la présentation d'un produit s'ouvre dans le navigateur, et la présentation reste.
- NexusBrowser n'affiche plus de panne quand Chrome est simplement fermé, et NexusKeypad retiré de Logi Options+ est dit non installé.
- Claude Code utilisé dans l'appli Claude (onglet Code) est reconnu.
- Quitter la page pendant une mise à jour du Microsoft Store ne la propose plus une seconde fois.
- L'activité d'un produit se lit correctement avec une seule action ou un seul échec, et au-delà de 200 actions par jour.
- L'appli ne relit plus tout le moteur NexusWindows toutes les quelques secondes.
- Installe le moteur de maintenance NexusSystem 1.12.33 : les mises à jour de chaque produit vont à ses propres applis IA, et une IA
  mal configurée n'arrête plus les autres.

## [app 1.0.42.0] - 2026-12-28

### Corrigé
- « Tout installer par l'IA » ne demande plus NexusFree, qui donne des droits d'administrateur : il s'installe seulement depuis sa
  propre carte. Une fois installé, le bouton le met à jour comme les autres.
- « Tout est à jour » n'est dit que si toutes les versions publiées ont pu être lues. Sans réseau, l'appli nomme les produits
  qu'elle n'a pas pu vérifier.
- Un produit mis à jour à la main n'est plus proposé à nouveau : la version lue sur ce PC passe avant un ancien rapport de
  maintenance.
- Une demande confiée à votre IA est affichée comme prête à envoyer, et son bouton reste pour la rouvrir. Elle était affichée comme
  une installation en cours pendant 15 minutes, envoyée ou non.
- Une mise à jour de NexusWpp qui échoue, ou que Windows n'a pas encore prise, est signalée avec un bouton vers le Microsoft
  Store, et ne compte comme faite qu'une fois la nouvelle version présente dans Windows.

## [app 1.0.41.0] - 2026-12-28

### Corrigé
- Installe le moteur de maintenance NexusSystem 1.12.32 : un réglage de Codex dont le nom contient un code de caractère rare
  est lu correctement au lieu d'être refusé.

## [app 1.0.40.0] - 2026-12-26

### Corrigé
- Installe le moteur de maintenance NexusSystem 1.12.31 : une coupure de courant, les réglages illisibles d'une appli d'IA
  ou une connexion lente n'arrêtent plus la mise à jour des autres produits.
- Une installation réussie n'est plus affichée en échec au bout de 10 minutes parce qu'un programme qu'elle a lancé tourne
  encore.

## [app 1.0.39.0] - 2026-12-25

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.30 : NexusBrowser n'est plus affiché en attente, ni réinstallé toutes
  les trois heures, quand seul son moteur a une nouvelle version.

## [app 1.0.38.0] - 2026-12-23

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.29 : une mise à jour bloquée est arrêtée au bout de 10 minutes,
  affichée en échec, et n'empêche plus la vérification des autres produits.

## [app 1.0.37.0] - 2026-12-22

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.27, qui vérifie avec Sigstore 1.2.0 où chaque version a été
  construite.

## [app 1.0.36.0] - 2026-12-22

### Modifié
- Le projet Codex de NexusRelay est un guide, plus une étape à faire (facultatif depuis NexusRelay 1.22.0).
- Ce que NexusAndroid peut faire suit sa version 1.1.0 : les sites bancaires sont protégés comme les applis bancaires, et
  une suppression que l'écran annonce comme définitive demande votre accord.
- Installe le moteur de maintenance NexusSystem 1.12.26 : sa propre mise à jour résiste à une coupure de courant, à un
  fichier tenu par un autre programme et à un antivirus, et une vérification ne télécharge plus tout le catalogue de
  plugins de Codex (240 Mo).

### Corrigé
- Les mises à jour automatiques restées sans leur moteur (supprimé, ou remplacement interrompu) le retrouvent au
  démarrage de l'appli, quels que soient les produits installés.
- NexusBrowser s'affichait en attente, puis était réinstallé dans la même version, quand son pont était simplement arrêté
  et Chrome fermé, comme après un redémarrage du PC.

## [app 1.0.35.0] - 2026-12-22

### Ajouté
- La page de chaque produit dit ce qu'il peut faire sur ce PC, avant de l'installer : ce qu'il fait de lui-même, ce qui
  demande votre accord, ce qu'il ne peut pas faire. Écrit d'après le code de chaque produit, points sensibles compris.

### Modifié
- L'activité de vos IA et les guides sont maintenant deux onglets d'une même carte : chacun se lit en entier.
- Le premier démarrage sans réseau montre la liste complète des produits.
- Première version du Store depuis la 1.0.32.0 : elle apporte aussi la 1.0.33.0 (téléchargement de 32 Mo au lieu de 118,
  code natif) et la 1.0.34.0 (NexusKeypad en attente de votre accord dans Logi Options+ est signalé, avec les étapes),
  remplacées avant leur publication.

## [app 1.0.34.0] - 2026-12-22

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.22 : un plugin Relay, Android ou Free en retard suit son moteur, et
  NexusKeypad reste en attente tant que Logi Options+ ne l'a pas chargé.

### Corrigé
- NexusKeypad s'affichait à jour alors que Logi Options+ attendait votre accord pour le charger (triangles jaunes sur le
  pad). L'appli le dit maintenant, avec les étapes pour l'approuver, et repasse à « À jour » quelques secondes après.

## [app 1.0.33.0] - 2026-12-22

### Modifié
- Une appli bien plus légère : compilée en code natif, sans les modules Windows d'IA, de recherche et de widgets
  qu'elle n'utilisait pas. Le téléchargement passe de 118 Mo à 32 Mo, et l'appli installée de 303 Mo à 76 Mo (x64).
- Installe le moteur de maintenance NexusSystem 1.12.21 : une vérification sans nouveauté prend environ deux secondes
  au lieu de vingt, et un nouveau moteur qui ne peut pas tourner sur ce PC est remplacé par le précédent.

## [app 1.0.32.0] - 2026-12-18

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.19 : la vérification horaire n'est plus repoussée que par la
  vérification horaire précédente, si bien qu'une vérification forcée ne la retarde plus, et une vérification
  interrompue en cours de route ne compte plus comme récente.

### Corrigé
- Claude Desktop : un serveur déclaré dans sa propre configuration s'affiche avec l'état de cette configuration, et un
  plugin Claude Code ne compte pour lui que s'il est réellement installé.

## [app 1.0.31.0] - 2026-12-18

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.18 : les conversations ouvertes avant une mise à jour, qui
  gardent leur version jusqu'à leur redémarrage, ne sont plus signalées « en attente », et chaque vérification horaire
  laisse une ligne dans son historique.

### Corrigé
- La tuile d'accueil de NexusFree affichait la clé brute `Free.About` au lieu de sa description ; la description de
  chaque produit intégré est désormais vérifiée par un test.

## [app 1.0.30.0] - 2026-12-16

### Modifié
- Construite sur Windows App SDK 2.7.2 et les outils de compilation du SDK Windows 10.0.28000.3231, les dernières
  versions de la base Windows de l'appli publiées par Microsoft.
- Installe le moteur de maintenance NexusSystem 1.12.12.

## [app 1.0.29.0] - 2026-12-16

### Modifié
- « Installer avec Antigravity » ouvre Antigravity et copie la demande pour que vous la colliez dans son agent
  (Ctrl+V), au lieu de l'écrire dans sa zone de saisie par un port de débogage : Antigravity n'offre aucune voie
  prévue pour préparer un message.
- Installe le moteur de maintenance NexusSystem 1.12.11.

## [app 1.0.28.0] - 2026-12-16

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.10 : la mise à jour d'un plugin Nexus dans Codex n'échoue plus
  quand l'un de ses fichiers est brièvement utilisé (par l'appli Codex ou un antivirus) ; la maintenance attend
  quelques secondes et réessaie. Une étape Codex qui échoue encore dit pourquoi dans l'historique et le journal de la
  maintenance.

## [app 1.0.27.0] - 2026-12-13

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.9 : son passage horaire ne finit plus « en attente » pour un
  produit que rien n'exécute (NexusWindows quand aucune appli d'IA ne l'utilise, NexusBrowser quand Chrome est fermé),
  et il ne réinstalle plus NexusBrowser toutes les heures quand Chrome est fermé.

### Corrigé
- Quand l'appli vérifie la provenance de build du moteur de maintenance, son téléchargement depuis GitHub est retenté
  après une panne réseau passagère, et un échec qui persiste nomme l'adresse demandée.

## [app 1.0.26.0] - 2026-12-11

### Sécurité
- Construite avec .NET 11.0.1, la mise à jour de sécurité de Microsoft du 8 décembre 2026.

### Modifié
- Installe le moteur de maintenance NexusSystem 1.12.7, lui aussi construit avec .NET 11.0.1.

## [app 1.0.25.0] - 2026-12-01

### Corrigé
- Un produit dont le moteur a été retiré après son installation (une mise en quarantaine par un antivirus, par
  exemple) est désormais signalé en échec, avec le fichier manquant nommé, au lieu d'être omis comme s'il n'avait
  jamais été installé.
- Une mise à jour en échec dit désormais quel fichier n'a pas pu être écrit et pourquoi.

## [app 1.0.24.0] - 2026-11-28

### Modifié
- L'appli prouve désormais elle-même que le moteur de maintenance qu'elle installe a été construit par le workflow
  de publication officiel de NexusSystem (provenance de build Sigstore), sans rien d'autre à installer ni à
  connecter. Un moteur dont la preuve est refusée ou ne peut pas être vérifiée n'est pas installé.

## [app 1.0.23.0] - 2026-11-27

### Modifié
- Fonctionne sous .NET 11, que l'appli emporte avec elle : rien à installer sur votre PC.

## [app 1.0.22.0] - 2026-11-27

### Modifié
- Construite sur Windows App SDK 2.7.0, la dernière version de la base Windows de l'appli publiée par Microsoft.

### Supprimé
- NexusInDesign n'est plus proposé : le connecteur officiel d'Adobe couvre désormais InDesign. Sa page, son onglet
  « Produits Adobe » et ses mises à jour disparaissent ; une installation déjà présente sur votre PC reste telle quelle.

## [app 1.0.21.0] - 2026-11-24

### Supprimé
- NexusAGYmail n'est plus proposé : le connecteur Gmail officiel d'Antigravity le remplace. Sa page, sa connexion
  Gmail et ses mises à jour disparaissent ; une installation déjà présente sur votre PC reste telle quelle.

## [app 1.0.20.0] - 2026-11-08

### Modifié
- La page d'un produit tient dans la fenêtre : « Sur ce PC », puis l'aide et les guides, puis ce qu'ont fait vos IA,
  chaque carte défilant en elle-même quand la fenêtre est basse, et une marge sous la page du produit sur le site.

## [app 1.0.19.0] - 2026-11-08

### Modifié
- L'appli n'extrait et n'exécute plus `get-nexus.ps1` dans `%TEMP%` : quand une ancienne installation n'a pas la tâche
  de maintenance, elle installe le moteur natif de sa version du catalogue (`NexusMaintenance.exe` 1.8.0, vérifié
  avec le `SHA256SUMS.txt` de la version et, quand `gh` est connecté, sa provenance de build) dans
  `%USERPROFILE%\.nexus` et enregistre sa tâche par l'API du Planificateur de tâches, dans le processus de l'appli.
