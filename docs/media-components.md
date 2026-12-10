# Média : tuile vidéo et scène de vignettes (famille Media)

La famille Media regroupe les composants des scènes de vidéo : un appel, un partage d'écran (une tuile vidéo, une scène qui en place plusieurs). Elle ne dépend d'aucun
service : le flux et ce qui le porte restent dans le navigateur, et l'application relie ses participants à la scène.

| Composant | Rôle |
| --- | --- |
| `OmniMediaTile` | Une vidéo en direct (un `MediaStream` de l'application) avec son nom, ses icônes d'état, les boutons de l'hôte, le plein écran et un calque de dessin posé exactement sur l'image ; export PNG de l'image avec les traits. |
| `OmniMediaStage` | Scène d'un grand élément principal et d'au plus six vignettes (au-delà, la bande défile), ou grille d'éléments de même taille : l'élément principal se change d'un clic ou au clavier, sans recréer les éléments qui jouent un flux. |

## OmniMediaStage

`OmniMediaStage<TItem>` place des éléments ; il ne dessine rien d'eux. Ce que contient un élément (une vidéo, une
image, une carte) est le rendu de `ItemTemplate`, qui remplit le cadre 16:9 que la scène lui donne.

```razor
<OmniMediaStage TItem="Participant"
                Items="Participants"
                KeyOf="participant => participant.Id"
                ItemLabel="participant => participant.Name"
                @bind-MainItem="Main"
                Label="Appel">
    <ItemTemplate Context="participant">
        <ParticipantVideo Participant="participant" />
    </ItemTemplate>
</OmniMediaStage>
```

### Paramètres

- `Items` (obligatoire) : `IReadOnlyList<TItem>`. Une liste nulle est lue comme une liste vide. Les éléments gardent leur
  ordre dans le document et au clavier ; l'élément principal n'est pas déplacé dans la liste, il est seulement dessiné
  en grand.
- `ItemTemplate` (obligatoire) : `RenderFragment<TItem>`, rendu de chaque élément, principal ou vignette. Sans lui, la
  scène refuse de s'afficher (`ArgumentNullException`).
- `KeyOf` : identité stable d'un élément, posée en `@key`. Par défaut l'élément lui-même. Deux éléments ne partagent pas
  la même clé.
- `ItemLabel` : nom d'un élément pour le bouton de sa vignette et pour l'annonce (le nom d'un participant). Sans lui, ou
  avec un texte vide, l'élément est nommé par sa position (« Élément 3 »).
- `MainItem` et `MainItemChanged` : l'élément principal, lié dans les deux sens (`@bind-MainItem`). `null`, ou un élément
  qui n'est pas dans `Items` (comparé par `KeyOf` quand il est posé), laisse le premier élément principal. Le choix fait
  par un clic reste tant que le parent ne donne pas une autre valeur : un parent qui ne lie pas le paramètre ne le
  reprend pas. L'événement est levé avec l'élément devenu principal ; il ne l'est pas quand c'est le parent qui change la
  valeur, ni quand l'élément principal disparaît de `Items`.
- `Label` : nom accessible de la scène (groupe). Un texte localisé « Scène média » par défaut.
- `Id`, `Class` et les attributs supplémentaires vont sur l'élément le plus externe, comme pour les autres composants.
- `Layout` : `OmniMediaStageLayout`, `Spotlight` par défaut (un grand élément principal et une bande de vignettes) ou
  `Grid` (tous les éléments à la même taille, voir « Disposition en grille »). Changer de disposition ne change que des
  classes : aucun élément n'est recréé, et l'élément principal est gardé pour le retour en `Spotlight`.
- `Columns` : `int?`, colonnes de la grille, de 1 à 6 (hors de cet intervalle : `ArgumentOutOfRangeException`). `null`,
  le défaut, choisit selon le nombre d'éléments : autant de colonnes que d'éléments jusqu'à trois, deux pour quatre (deux
  par deux), trois de cinq à neuf, puis quatre, cinq et six. Les rangées suivent du nombre d'éléments. Sans effet en
  `Spotlight`.

### Un conteneur plat, des clés stables

Tous les éléments sont les enfants directs d'un même élément, dans l'ordre de `Items`, chacun sous sa clé. Le rôle
(principal ou vignette) est une classe, `omni-media-stage__item--main`, et la place est celle de la feuille de style :
changer l'élément principal change une classe, jamais la structure. Le navigateur déplace les éléments existants au lieu
de les recréer : une `<video>` à l'intérieur continue de jouer, sans coupure ni nouveau flux. Les tests le prouvent par
la durée de vie des composants que rend le gabarit (aucun n'est supprimé ni recréé quand le principal change, et un
élément suit sa clé quand l'hôte réordonne la liste) et la sonde navigateur par l'identité de l'élément DOM.

### Une vignette se choisit à la souris, au toucher et au clavier

Chaque vignette porte son propre bouton, `<button type="button">` nommé « Afficher … en grand » (traduit dans les
24 langues), qui couvre la vignette sous son contenu. Un clic sur l'image tombe donc sur ce bouton, alors que les
contrôles que le contenu dessine (un bouton de micro, un lien, un champ) gardent leurs propres clics : le contenu ne
reçoit les événements du pointeur que sur ses contrôles interactifs. Le bouton est un frère du contenu et jamais un
parent ni un enfant d'un autre contrôle : aucun élément interactif n'en contient un autre. Il est dans l'ordre de
tabulation (Tab pour l'atteindre, Entrée ou Espace pour l'activer) et montre, au survol et au focus, un cadre complet et
une icône d'agrandissement ; sur un écran sans survol l'icône est toujours visible. L'élément principal n'a pas de bouton : une fois le choix fait, le focus passe à son
élément (`tabindex="-1"`, cadre de focus visible au clavier), pour qu'un utilisateur du clavier ne perde pas sa place
quand le bouton qu'il vient d'activer quitte la vignette.

Le changement est annoncé poliment (`role="status"`, `aria-live="polite"`) : « Grace est affiché en grand ».

### Disposition

La disposition suit la largeur de la scène elle-même (requêtes de conteneur), pas celle de la fenêtre :

- **Large (40rem et plus)** : l'élément principal à gauche en 16:9, jamais plus haut que `40rem`, et les vignettes en une
  colonne à droite, de la hauteur de l'élément principal ; la colonne défile verticalement quand toutes les vignettes n'y
  tiennent pas.
- **Étroit (moins de 40rem, par exemple 375 px)** : l'élément principal en haut, les vignettes en une seule rangée dessous
  qui défile de côté.
- Une vignette garde son cadre 16:9. L'élément principal est de 16:9 à la largeur qui lui reste ; plafonné en hauteur, il
  reste de la même largeur et son contenu s'y centre.
- **Un seul élément** : il est l'élément principal, sans bande de vignettes. **Aucun élément** : la scène est vide : son
  élément et son nom accessible sont dessinés, elle ne montre rien.

La disposition n'emploie ni liseré ni attribut `style` : cadres complets, fond, ombre et espacement, et des longueurs de
conteneur seulement. Le placement de l'élément principal (hors flux, contre un cadre qui ne défile pas) est ce qui le
garde en place quand la rangée de vignettes défile.

Variables CSS (lues avec une valeur de repli, posées sur la scène ou un ancêtre) :

| Variable | Défaut | Effet |
|---|---|---|
| `--omni-media-stage-main-max-height` | `40rem` | Hauteur maximale de l'élément principal. |
| `--omni-media-stage-thumb-width` | `9rem` en étroit, `14%` de la scène entre `8rem` et `12rem` en large | Largeur d'une vignette. |
| `--omni-media-stage-gap` | l'espace petit du thème (`--omni-space-sm`) | Espace entre les éléments. |

### Disposition en grille

Avec `Layout="OmniMediaStageLayout.Grid"`, tous les éléments ont la même taille et se partagent la scène, chacun dans un
cadre 16:9 : deux côte à côte (2x1), trois (3x1), quatre en deux par deux (2x2), cinq ou six en trois par deux (3x2).
Un cadre a la largeur de sa colonne, réduite pour que toutes les rangées tiennent dans `--omni-media-stage-main-max-height`
(`40rem`, le plafond de l'élément principal) ; les cadres sont alors centrés. Au-delà de six rangées (plus de 36
éléments, ou peu de colonnes imposées), les cadres gardent la largeur de leur colonne. Rien ne défile et il n'y a pas de
bande de vignettes, à toutes les largeurs.

Aucun élément n'y est principal et aucun n'a de bouton « Afficher en grand » : le contenu reçoit tous ses clics, et
ses propres contrôles restent dans l'ordre de tabulation. `MainItem` reste défini (la valeur du parent ou le dernier
choix) et redevient l'élément principal au retour en `Spotlight`. La bascule ne fait qu'ajouter ou retirer des classes
et les boutons posés à côté des contenus : une `<video>` continue de jouer (sonde `mediastage`).

Un choix qui arrive pendant la grille (un clic parti juste avant la bascule) ne change rien et ne lève rien.

### Limites

- Les vignettes ne sont pas réordonnées selon qui parle, et la scène ne choisit jamais l'élément principal elle-même :
  c'est le parent, par `MainItem`.
- Le placement des vignettes à droite ou dessous est celui de la largeur de la scène ; il n'y a pas de paramètre pour
  forcer l'une des deux.

## OmniMediaTile

`OmniMediaTile` montre une vidéo en direct que l'application possède (un pair WebRTC, un partage d'écran, une caméra) :
son nom, des icônes d'état, les boutons de l'hôte, un bouton plein écran, une fenêtre séparée et, en option, un calque de dessin posé
exactement sur l'image. Rien ne part vers un serveur : le flux et les traits restent dans le navigateur, et l'hôte
transporte lui-même les traits d'une tuile à l'autre.

```razor
<OmniMediaTile Stream="peerStream"
               Name="Ada Lovelace"
               Muted="false"
               MicrophoneMuted="peer.MicrophoneMuted"
               Drawing="true"
               @bind-Strokes="strokes"
               StrokeAdded="SendToPeers"
               StrokesRemoved="TellPeersRemoved">
    <ActionsContent>
        <OmniButton Label="Capturer" OnClick="Capture"><Icon><OmniIcon Name="OmniIconName.Image" /></Icon></OmniButton>
    </ActionsContent>
</OmniMediaTile>
```

### Le flux appartient à l'application

`Stream` est un `IJSObjectReference` vers un `MediaStream` JavaScript que l'application a créé dans son propre module
(`getUserMedia`, `getDisplayMedia`, une connexion pair à pair, `canvas.captureStream`) et rendu à .NET comme référence.
La tuile le pose en `srcObject` de son `<video>`, le remplace quand le paramètre change et vide `srcObject` quand il
devient nul. **Elle n'arrête, ne clone et n'ajoute aucune piste** : le flux, ses pistes et la référence restent à
l'application, qui les arrête et les libère, et la référence doit vivre tant qu'elle est le `Stream` d'une tuile.
Détruire la tuile vide son `srcObject` et libère son module, sans toucher au flux ; plusieurs tuiles peuvent montrer le
même flux. Un flux qui n'est pas un `MediaStream` est refusé par le navigateur (une `JSException`).

Sans flux, la tuile est dans l'état « pas de flux » : un disque d'initiales sur un fond de surface, avec son nom et ses
icônes. Les initiales viennent de `Initials`, sinon de `Name` (la première lettre des deux premiers mots, en majuscules) ;
sans l'un ni l'autre, le disque montre une icône de personne.

### Paramètres

- `Stream` (`IJSObjectReference?`), `Name` (`string?`, affiché dans une pastille sur le bas de la vidéo : un fond sombre
  translucide, lisible sur toute image) et `Initials` (`string?`).
- `MicrophoneMuted`, `ScreenSharing`, `CameraActive` (`bool`, faux par défaut) : icônes d'état en haut à gauche
  (`OmniIconName.MicrophoneSlash`, `Monitor`, `VideoCamera`), chacune avec son nom accessible localisé.
- `Status` (`string?`) et `StatusTone` (`OmniTone`, `Info` par défaut) : un état court du flux, écrit par l'application
  dans sa langue (« Connexion… », « Connexion impossible, nouvel essai »), au milieu de la tuile, par-dessus la vidéo, les
  initiales et le dessin, dans une pastille remplie de la couleur pleine du ton (celle des badges `Solid`, encre blanche
  lisible à 4.5:1 dans chaque thème, clair ou sombre). La pastille est `role="status"` et `aria-live="polite"` : un lecteur
  d'écran l'annonce, et un nouveau texte remplace celui de la même région, ce qui est lu comme une mise à jour. Elle laisse
  passer le pointeur vers le dessin. `null`, la valeur par défaut, ou un texte vide ne rendent rien de plus qu'avant. Pour
  la négociation d'un flux qui tarde ou échoue : la tuile reste sinon sur les initiales ou une vidéo noire.
- `Muted` (`bool`, **vrai par défaut**) : la vidéo se joue sans son, ce qui la laisse démarrer seule (la politique de lecture
  automatique des navigateurs) et évite l'écho de son propre flux. Un hôte le passe à faux pour le flux d'un pair distant ;
  le navigateur peut alors attendre le premier appui ou la première touche pour jouer le son (la tuile le relance alors).
  La vidéo est `autoplay` et `playsinline`.
- `Fit` (`OmniMediaFit`) : `Contain` (par défaut) montre toute l'image avec des bandes là où les proportions diffèrent,
  `Cover` remplit la tuile et coupe le reste (le `object-fit` de la vidéo).
- `ShowFullscreen` (`bool`, vrai par défaut) : le bouton plein écran de la barre d'actions. La tuile entière passe en
  plein écran (calque, pastilles et barre avec elle) ; l'icône et le nom du bouton suivent l'état réel du navigateur
  (`fullscreenchange`), y compris une sortie par Échap. `ToggleFullscreenAsync()` fait de même depuis le code, que le bouton
  soit montré ou non ; si le navigateur refuse (pas de geste de l'utilisateur, pas de prise en charge) rien ne change.
  Ce paramètre s'appelle `ShowFullscreen` et non `AllowFullscreen`, parce que la convention des bascules d'affichage est
  `Show` + élément ([public-api-conventions.md](public-api-conventions.md)).
- `ShowPopOut` (`bool`, faux par défaut) : le bouton « Ouvrir dans une nouvelle fenêtre » de la barre d'actions, juste
  avant le bouton plein écran (voir « Fenêtre séparée » plus bas). Il suffit à afficher la barre, même sans
  `ShowFullscreen` ni `ActionsContent`, et il est désactivé tant qu'il n'y a pas de `Stream`.
- `PopOutChanged` (`EventCallback<bool>`) et `PopOutBlocked` (`EventCallback`) : l'ouverture et la fermeture de la
  fenêtre séparée, et son refus par le navigateur ; `PoppedOut` (`bool`, lecture seule) en donne l'état réel.
  Exception à la convention d'événement (`On` + sujet + verbe, [public-api-conventions.md](public-api-conventions.md)) :
  `PopOutBlocked` garde le nom demandé par une application consommatrice pour la fenêtre séparée (décision du propriétaire du
  2026-12-01).
- `ActionsContent` (`RenderFragment?`) : les boutons de l'hôte (capturer, enregistrer, arrêter), dans la barre d'actions en
  haut à droite de la vidéo, avant les boutons fenêtre séparée et plein écran. Un bouton `Ghost` y est blanc sur le fond sombre de la barre.
- `Label` (`string?`) : nom accessible de la tuile (un groupe). Par défaut « Vidéo de {Name} », ou « Vidéo » sans nom.
- `Id`, `Class` et les attributs supplémentaires vont sur l'élément le plus externe, comme pour les autres composants.

### Le calque de dessin

`Drawing` (faux par défaut) pose un `OmniInkCanvas` **exactement sur l'image que la vidéo montre** : en `Contain` sur
l'image seule (les bandes noires sont exclues), en `Cover` sur toute l'image, qui déborde de la tuile et que la tuile
coupe. Le script de la tuile calcule ce rectangle à partir de `videoWidth` par `videoHeight` et de la boîte de l'élément,
à `loadedmetadata`, à `resize` (la piste change de taille) et par un `ResizeObserver`, et le pose par des propriétés
personnalisées écrites dans le CSSOM, jamais par un attribut `style` (CSP stricte). Les coordonnées 0 à 1 d'un trait sont
donc celles de l'image vidéo : elles sont les mêmes sur toutes les tailles de tuile, et un trait envoyé à une tuile plus
petite, carrée ou en plein écran se pose au même endroit de l'image. Tant qu'il n'y a pas d'image (pas de flux, ou
pas encore de taille), le calque n'a pas de taille.

Les paramètres sont ceux de la zone de dessin : `Strokes` et `StrokesChanged` (la valeur), `StrokeAdded`, `StrokesRemoved`
(ce que fait l'utilisateur sur cette tuile, jamais ce que l'hôte donne par `Strokes`), `DrawingTool` (`OmniInkTool`) et
`DrawingToolChanged`, `StrokeColor` (un rouge vif `#ff3b30` par défaut, lisible sur la plupart des vidéos : la couleur du
thème de la zone seule serait sombre sur une image) et `StrokeWidth` (2 par défaut). Voir « Dessin partagé » de
[editor-components.md](editor-components.md) pour le transport des traits : la tuile n'en fait aucun, l'hôte envoie
chaque `StrokeAdded` aux autres tuiles (avec le même `Id`) et retire par `Id` ce que `StrokesRemoved` annonce.

`ShowDrawingToolbar` (vrai par défaut) montre la barre de dessin (crayon, gomme, couleur, épaisseur, Annuler, Effacer)
**au-dessus de la vidéo** et non sur l'image, pour qu'elle ne la couvre jamais. C'est une barre de la tuile, avec les
textes de la zone de dessin ; le canevas, lui, n'a pas de barre propre. Sans elle, l'hôte pilote le dessin par
`DrawingTool` et ses propres boutons.

`DrawingReadOnly` (faux par défaut) garde les traits visibles sans en accepter : ils sont dessinés exactement comme en
édition (même place sur l'image, présents dans l'export), mais ni le pointeur ni le clavier ne dessinent, n'effacent,
n'annulent ou ne vident, donc ni `StrokeAdded`, ni `StrokesChanged`, ni `StrokesRemoved` ne sont levés. La barre de dessin
est absente et le calque laisse passer le pointeur jusqu'à la tuile : dans un `OmniMediaStage`, un clic sur une vignette
la choisit toujours comme principale. C'est le mode d'une salle où l'écriture s'active par un bouton de l'hôte tout en
montrant les traits des autres quand elle est coupée.

Le cadre du canevas est transparent sur la vidéo (`--omni-ink-background: transparent`) et sans bordure : un cadre qui
aurait une bordure rognerait le canevas et décalerait tous les traits.

### Zoom et déplacement

`Zoomable` (faux par défaut) permet d'agrandir l'image pour lire le détail d'un écran partagé, puis de s'y déplacer.
Rien ne change tant qu'il est faux.

- `Zoom` (`double`, 1 par défaut, 1 = 100 %) et `ZoomChanged` (`EventCallback<double>`) : le niveau, liable par
  `@bind-Zoom`. Il est gardé entre 1 et `MaxZoom`, au centième. Les commandes de la tuile le remplacent et lèvent
  `ZoomChanged`, jusqu'à ce que l'hôte donne une autre valeur à `Zoom`.
- `MaxZoom` (`double`, 4 par défaut) : le niveau le plus haut ; une valeur sous 1 ou qui n'est pas un nombre fini lève
  `ArgumentOutOfRangeException`.
- `ShowZoom` (`bool`, vrai par défaut) : les boutons Zoom arrière, Revenir à 100 % et Zoom avant de la barre d'actions,
  avant les boutons fenêtre séparée et plein écran, désactivés aux bornes. Sans eux, la molette, les touches et le
  pincement marchent toujours.

Les commandes : Ctrl et la molette (ou le pincement du pavé tactile, que le navigateur transmet ainsi) zooment autour du
pointeur ; `+` (ou `=`), `-` et `0` zooment, dézooment et reviennent à 100 % quand le focus est dans la tuile (elle devient
alors focalisable) ou sur l'élément principal d'un `OmniMediaStage` qui la contient, jamais dans un champ de saisie. Un
bouton ou une touche multiplie ou divise le niveau par 1,25. Une image agrandie se déplace en la faisant glisser à la
souris ou au doigt, et deux doigts la pincent et la déplacent ; elle ne laisse jamais de bord vide (sur un axe où elle
reste plus petite que la tuile, elle reste centrée). Au-dessus d'un calque de dessin modifiable, le glisser du bouton
principal dessine : le déplacement se fait alors avec le bouton du milieu, ou à deux doigts. À 100 %, un glisser au doigt
fait toujours défiler la page.

Le niveau s'affiche un instant en bas de la tuile, dans une pastille `role="status"` annoncée poliment, avec un texte
localisé (« Zoom 200 % »). Le script pose la même transformation CSS sur la vidéo et sur le calque de dessin, par des
propriétés personnalisées du CSSOM (`--omni-media-zoom-x`, `-y` et `-scale`, CSP stricte) : un trait reste sur le même
point de l'image, ses coordonnées 0 à 1 ne dépendent pas du zoom (un trait dessiné à 200 % se retrouve au même endroit à
100 % et sur les autres tuiles), et l'export PNG du calque n'en dépend pas non plus. Le zoom est propre à ce navigateur :
il n'est envoyé à personne. Il marche en `Contain` et en `Cover`, en plein écran, et la fenêtre séparée montre la même
partie de l'image et accepte les mêmes commandes. Repasser `Zoomable` à faux ramène l'image à 100 %.

### Fenêtre séparée

Une salle de conférence met le partage d'écran d'un participant sur un second écran pendant que la salle reste ouverte :
`PopOutAsync()` (ou le bouton de `ShowPopOut`) ouvre une fenêtre du navigateur à part (`window.open` en `popup`,
même origine) qui montre **le même objet `MediaStream`** que la tuile : ni clone, ni nouvelle connexion, aucune piste
arrêtée. La fenêtre est construite par le script avec les API du DOM (aucun balisage, aucun script en ligne, styles par
le CSSOM, compatible avec la CSP stricte) : fond noir, une seule `<video>` `autoplay`, `playsinline`, en `contain` sur
toute la fenêtre. Elle prend la `lang` et la `dir` de la page, pour titre le `Name` de la tuile (son nom accessible
sans nom), tenu à jour quand il change, et pour taille environ 960 px de large aux proportions de la vidéo (16:9 tant
qu'elles sont inconnues), dans les neuf dixièmes de l'écran. **Elle est toujours muette** : le son reste à la tuile, deux
lecteurs du même flux feraient écho. Un nouveau `Stream` non nul y est posé aussi.

`PopOutAsync()` rend `true` quand une fenêtre est ouverte ensuite (une fenêtre déjà ouverte revient au premier plan),
`false` quand le navigateur l'a refusée (bloqueur de fenêtres, souvent sans geste de l'utilisateur) : rien ne s'ouvre et
`PopOutBlocked` est levé, depuis le bouton comme depuis le code, pour que l'hôte demande d'autoriser les fenêtres du
site. Sans `Stream` elle lève `InvalidOperationException`, après la destruction `ObjectDisposedException`.
`ClosePopOutAsync()` ferme la fenêtre ouverte et ne fait rien sinon.

La fenêtre se ferme quand l'utilisateur la ferme (vu par son `pagehide`, et par un contrôle de `closed` chaque seconde
au cas où), par `ClosePopOutAsync()` ou le bouton, quand `Stream` devient nul, quand la page est quittée (`pagehide`)
et quand la tuile est détruite. `PopOutChanged` est levé avec `true` à l'ouverture et `false` à chaque fermeture,
sauf celle de la destruction (le composant n'est plus là). Une fermeture par l'utilisateur pendant une coupure de la
connexion est signalée au retour de la connexion (attente abandonnée si la tuile est détruite ou si une nouvelle fenêtre
s'ouvre) ; une fenêtre fermée mais pas encore vue par le contrôle est signalée par `PopOutAsync()` quand le navigateur
refuse la nouvelle fenêtre. Le libellé du bouton suit l'état : « Ouvrir dans une nouvelle
fenêtre », puis « Fermer la fenêtre » ; son icône est `OmniIconName.OpenExternal`.

### Export

`ExportPngAsync(CancellationToken)` et `ExportDataUrlAsync(CancellationToken)` rendent l'image vidéo courante **à sa
résolution native** (`videoWidth` par `videoHeight`, ramenée à 8192 au plus sur le grand côté en gardant les proportions)
avec les traits par-dessus aux mêmes positions relatives et à la même épaisseur proportionnelle que
`OmniInkCanvas.ExportPngAsync` (le même moteur de tracé, `wwwroot/shared/ink-render.js`, dans le navigateur). Un trait sans
couleur propre est noir. L'image ne contient ni la pastille du nom, ni les icônes, ni la barre. Avec `Drawing` éteint, les
traits ne sont pas dessinés. Sans `Stream`, ou tant que la vidéo n'a pas décodé sa première image, l'export lève
`InvalidOperationException` ; après la destruction de la tuile, `ObjectDisposedException`.

### Aspect

Une tuile 16:9 aux coins arrondis, sur un fond sombre, dont les pastilles (nom, icônes, barre) sont des boîtes pleines à
fond sombre translucide : aucun liseré, ni bordure d'un seul côté ni ombre intérieure. Elle ne bouge rien, donc
`prefers-reduced-motion` n'a rien à calmer, et elle tient à 375 px. Les pastilles laissent passer le pointeur vers le dessin, sauf les boutons.

Variables CSS (lues avec une valeur de repli, posées sur la tuile ou un ancêtre) :

| Variable | Défaut | Effet |
|---|---|---|
| `--omni-media-tile-aspect` | `16 / 9` | Proportions de la scène de la tuile (`4 / 3`, `1`). |
| `--omni-media-tile-background` | `#0b0d12` | Fond derrière la vidéo (les bandes de `Contain`). |

### Limites

- La tuile ne crée aucun flux et ne gère aucune connexion : ni `getUserMedia`, ni WebRTC, ni signalisation. La
  démonstration de la vitrine fabrique son flux dans un petit module à elle (`canvas.captureStream`), et propose la caméra en option.
- Pas de sous-titres : la vidéo est un flux en direct. Elle est cachée aux lecteurs d'écran (`aria-hidden`), la tuile est
  nommée par son `Label` et ses icônes d'état ont un texte.
- Le son d'un flux non coupé peut attendre un geste de l'utilisateur (politique du navigateur).
- La fenêtre séparée ne montre que la vidéo : ni nom, ni icônes, ni dessin, ni son. Elle dépend des fenêtres
  surgissantes du navigateur ; une application MAUI Hybrid (WebView) peut ne pas en ouvrir, `PopOutBlocked` le dit.
- Le déploiement statique de la vitrine répond `Permissions-Policy: camera=()` : la caméra y est refusée, le bouton « Utiliser ma caméra »
  de la démonstration le dit au lieu d'échouer en silence.
