# Graphiques (famille Charts)

Les graphiques sont dessinés en SVG dans une boîte de 100 sur 100, sans script ni attribut `style`.
Toutes les parties d'un `OmniChart` (séries, axes, lignes de grille, légende, titres d'axe) lisent
leurs coordonnées dans un même contexte : elles s'alignent par construction.

## Parties d'un graphique

| Composant | Rôle |
| --- | --- |
| `OmniChart` | Conteneur SVG : nom accessible (`Label`, obligatoire, posé en `aria-label` du SVG et en légende du tableau de données ; ce n'est pas un titre visible, comme le `Label` d'`OmniArcGauge`, `OmniLegend` et `OmniRangeNavigator`), description (`Description`, `string?`, posée en `desc` et `aria-describedby` seulement quand elle est donnée), rapport largeur sur hauteur ; toutes les parties y lisent leurs coordonnées. `DataTableContent` fournit l'alternative en tableau ; sans lui, un tableau des données masqué visuellement est généré depuis les séries. `SharedTooltip` donne un texte de survol par catégorie (voir Disposition). `HighlightOnHover` (`bool`, `true` par défaut) montre ce que le pointeur vise (voir Survol). `FooterContent` reçoit les parties HTML posées sous le dessin, avant une légende du dessous (`OmniRangeNavigator`). `MinWidth` (`OmniChartMinWidth`) : `None`, le défaut, laisse le graphique rétrécir avec sa carte ; `Auto`, à activer graphique par graphique, garde une largeur minimale tirée du rapport largeur sur hauteur (environ 12,5 rem par unité : 12,5 rem pour un graphique carré, 50 rem au-delà de 3,5), sous laquelle le graphique défile en largeur dans sa carte avec ses légendes et son pied ; un hôte pose sa propre longueur par `--omni-chart-min-width`. `MaxHeight` (`string?`) plafonne la hauteur du dessin, `min(32rem, 70vh)` par défaut (voir Disposition). |
| `OmniCategoryAxis`, `OmniValueAxis` | Axe des catégories et axe des valeurs (bornes fixes ou automatiques), graduations et libellés. |
| `OmniAxisTitle` | Titre d'un axe : `Orientation` (`OmniOrientation`) `Horizontal` par défaut, centré en bas du tracé, ou `Vertical`, tout à gauche, tourné. |
| `OmniGridLines` | Lignes de grille du tracé. |
| `OmniLineSeries`, `OmniAreaSeries` | Série en courbe, ou en aire, empilable (`Stacked`) ; `Dashed` trace la courbe, ou le contour de l'aire, en tirets. |
| `OmniColumnSeries` | Colonnes verticales groupées par catégorie, empilables (`Stacked`) ; `Horizontal="true"` en fait des barres horizontales sur axes tournés ; `ColorByPoint="true"` donne à chaque rectangle sa couleur de la palette. |
| `OmniPieSeries` | Secteurs d'un disque, ou d'un anneau (`Donut`). `FormatValue` écrit la valeur dans l'infobulle de la part et dans `OutsideLabels`. `SliceGap` (`double`, en degrés, 0 par défaut, 30 au plus) écarte les parts, l'écart gardant sa largeur sur tout l'anneau. `OutsideLabels` (`OmniPieLabels` : `Name`, `NameAndValue` avec `FormatValue`, `NameAndPercent`) écrit chaque part hors du disque, reliée au milieu de son secteur par un trait de rappel ; les étiquettes de chaque côté s'empilent sans se chevaucher et le disque rétrécit pour leur laisser la place (une étiquette encore trop longue est coupée, son texte entier au survol). `InsideLabels` (`OmniPieLabels`, mêmes valeurs, `None` par défaut) écrit le nom de chaque part dans la part elle-même, au milieu de l'anneau (`Donut`) ou aux deux tiers du rayon d'un disque : en noir ou en blanc selon ce qui se lit le mieux sur la couleur de la part (luminance relative, contraste de 4,58 au moins, WCAG AA), à une taille tirée de l'épaisseur de l'anneau, sans prendre le pointeur (l'infobulle de la part reste). Une part trop mince pour contenir son texte à l'écart de `SliceGap` n'écrit rien : son nom et sa valeur restent dans l'infobulle, la légende et le tableau de données. Prévu pour des noms courts (une lettre, une note) ; se combine avec `OutsideLabels`. |
| `OmniMarkers` | Points marqués sur les valeurs d'une série. |
| `OmniSeriesDataLabels` | Valeurs écrites sur les points d'une série, avec leur format (`FormatValue`) ; `Inside="true"` les écrit dans la barre ; `InsideContrast` (`bool`, `true` par défaut) les y rend lisibles (voir Survol et lisibilité). Une étiquette qui sortirait de la zone de tracé, d'après sa largeur estimée, s'ancre au bord qu'elle franchirait (début à gauche, fin à droite), au lieu de déborder de la moitié de sa largeur au premier et au dernier point. Une étiquette qui chevaucherait la précédente gardée est masquée, la dernière toujours gardée (la règle de l'axe des catégories) ; la valeur masquée reste lisible au survol de son point. |
| `OmniLegend` | Légende hors du tracé, à droite, dessous ou dessus. |
| `OmniArcGauge`, `OmniArcGaugeScale`, `OmniArcGaugeScaleValue` | Jauge en demi-cercle, son échelle et la valeur qu'elle montre (`FormatValue`) ; le nom accessible de la jauge porte sa valeur. |
| `OmniRangeNavigator` | Navigateur de plage sous le graphique, écrit dans `FooterContent` d'`OmniChart` : aperçu de toutes les catégories en petites colonnes et deux poignées, début et fin, qui choisissent les catégories dessinées (voir Navigateur de plage). |

Les parties d'un graphique se déclarent par leurs paramètres de contenu et de données. `ChildContent` d'`OmniChart` reçoit ses parties (séries, axes, lignes de grille, légende, titres d'axe) ; celui d'`OmniArcGauge` reçoit l'échelle et ses valeurs, celui d'`OmniArcGaugeScale` les `OmniArcGaugeScaleValue` qu'elle porte. `Labels` d'`OmniCategoryAxis` donne les noms des catégories, dans l'ordre des points ; le tableau de données du graphique les liste tous. `Data` d'`OmniLineSeries`, d'`OmniAreaSeries` et d'`OmniColumnSeries` est une liste d'`OmniChartPoint` : `X` place le point parmi les catégories et `Y` donne sa valeur. `Data` d'`OmniPieSeries` est une liste d'`OmniChartSlice` (un `Label` et une `Value`), dessinée dans le sens horaire à partir du haut. `OmniMarkers` et `OmniSeriesDataLabels` reçoivent par `Data` les mêmes points que la série qu'ils décorent ; `OmniMarkers.Radius` (`double`, 1,5 par défaut) est le rayon de chaque point, dans les unités du dessin (haut de 100). `ColorIndex` (`int`, 0 par défaut) d'`OmniLineSeries`, d'`OmniAreaSeries`, d'`OmniColumnSeries`, d'`OmniMarkers` et d'`OmniArcGaugeScaleValue` est le rang de la couleur dans la palette de huit couleurs de graphique ; un rang plus grand reprend la palette au début.

## Disposition

- La zone de tracé va de 14 à 96 en largeur et de 4 à 86 en hauteur. Les valeurs de l'axe vertical
  se placent à sa gauche, centrées sur leur graduation ; les catégories dessous ; un titre d'axe
  horizontal en bas, un titre vertical tout à gauche, tourné.
- `AspectRatio` non posé, le graphique choisit : 2 pour une série temporelle (plus de 12 catégories,
  libellés ou points d'une série, sur un graphique vertical), 1 (carré) sinon. Toute valeur posée,
  1 compris, est respectée. Un dessin plus large que haut porte `omni-chart__svg--wide` : sous
  40 rem de fenêtre, le texte de ses axes passe de 3 à 4,5 unités, et l'axe des catégories est
  éclairci pour cette taille.
- Le dessin est plafonné en hauteur : `min(32rem, 70vh)` par défaut, propriété `--omni-chart-max-height`
  de la feuille de l'hôte pour tous ses graphiques, `MaxHeight` (`string?` : longueur CSS en px, rem,
  em, vh ou %, ou `none`) pour un seul, écrit par le script d'interop (sans interactivité, le plafond de
  la feuille reste). Plafonné, le dessin garde ses proportions, ajusté entier au milieu de la largeur
  de sa carte, son texte réduit avec lui ; les légendes HTML et le pied gardent toute la largeur. Avec
  `MinWidth`, la largeur minimale reste celle de la boîte du dessin.
- `OmniLegend.Placement` vaut `Auto` par défaut : la légende occupe la colonne à droite du tracé (24
  de large, le tracé s'arrête à 76 dans un carré) tant que son entrée la plus longue y tient ou tient
  dans un cinquième du dessin ; au-delà, elle passe sous le graphique. `Right` la garde à droite et
  élargit la colonne à l'entrée la plus longue, jusqu'à 40 % du dessin. `Bottom` (ou `Auto` avec des
  entrées longues) la dessine sous le SVG en liste HTML (`ul.omni-chart__legend--below`) : elle
  garde la taille de texte de la page au lieu de rétrécir avec le dessin, passe à la ligne sur un
  écran étroit, et le tracé reprend toute la largeur. `Top` dessine la même liste au-dessus du SVG
  (`ul.omni-chart__legend--above`), le tracé gardant lui aussi toute la largeur. Les entrées se construisent depuis les séries du graphique,
  chacune avec la teinte de la série qu'elle nomme ; `Items` les remplace. `Label` (`string?`) nomme la
  légende. `AllowToggle` (`true` par défaut) fait d'une entrée qui nomme une série un
  interrupteur : un clic masque la série (et ses marqueurs et étiquettes), l'axe se recalcule sans elle,
  l'entrée reste atténuée et barrée ; un second clic la réaffiche. Sous ou au-dessus du graphique
  l'entrée est un bouton (`aria-pressed`, clavier) ; à droite, dans le dessin, elle s'atteint aussi par Tab
  et s'active par Entrée ou Espace (`role="button"`, `aria-pressed`). Une image ne peut pas contenir de
  contrôle (ses enfants sont présentationnels, règle axe `nested-interactive`) : tant qu'une telle entrée est
  dans le dessin, le SVG est un groupe nommé (`role="group"`, même `aria-label`) ; sans elle, il reste une
  image (`role="img"`). Le tableau de données reste l'alternative lue par les technologies d'assistance.
  Les parts d'un camembert ne basculent pas.
- La marge à gauche d'un tracé vertical tient la graduation la plus longue de l'axe des valeurs
  (14 unités au moins, 1,7 par caractère) : un montant long n'est jamais dessiné hors du graphique.
- `OmniCategoryAxis` n'écrit que les libellés qui tiennent sans se chevaucher : quand tous ne
  tiennent pas, un sur N, le premier et le dernier toujours gardés. La largeur d'un libellé est
  estimée à 1,7 unité par caractère (0,57 em), ce qui laisse un peu de marge. Le texte de survol de
  chaque colonne, barre ou marqueur sans `Label` propre nomme sa catégorie et sa valeur
  (« 05/09 · 123 »), et le tableau de données du graphique (`DataTableContent`, ou celui généré) reste
  l'alternative accessible complète. Les nombres (graduations, valeurs, texte de survol) suivent la culture
  courante, et `FormatValue` d'`OmniValueAxis`, d'`OmniSeriesDataLabels` et d'`OmniArcGaugeScaleValue`
  remplace leur texte.
- `OmniChart.SharedTooltip` remplace ces textes par point par un texte par catégorie : une bande
  transparente par catégorie (`omni-chart__hover-band`), sur toute la hauteur du tracé (toute sa
  largeur pour des barres), dessinée après les séries pour recevoir le pointeur partout, porte un
  texte de la forme « mars », puis « Ventes · 12 » et « Objectif · 15 », une ligne par série dans
  leur ordre (une série sans titre prend le nom de repli du tableau, « Série 2 »). Les valeurs y sont
  écrites par le `FormatValue` d'`OmniValueAxis`, sinon dans la culture courante. Les catégories se
  comptent par rang, comme pour l'axe et le tableau : la bande `i` couvre les points de rang `i` ;
  avec des colonnes ou des barres elle est exactement leur bande, avec des courbes seules elle va
  d'un point à mi-chemin des points voisins. Les bandes sont `aria-hidden`, le tableau de données
  restant l'alternative accessible ; la bande survolée s'assombrit légèrement. Le texte apparaît dans
  l'infobulle du paquet, sans style inline.
- Des colonnes ou des barres découpent l'axe des catégories en bandes, une par catégorie, et chaque
  libellé se place au milieu de sa bande. Plusieurs `OmniColumnSeries` se rangent côte à côte dans la
  bande ; toutes les séries empilées y partagent une place. Une ligne tracée avec des colonnes passe
  au-dessus de leurs centres.
- Une `OmniColumnSeries Horizontal="true"` tourne le graphique : les catégories descendent à gauche, les
  valeurs courent en bas, les lignes de grille deviennent verticales ; `Stacked` les empile comme des
  colonnes. Les huit couleurs de série sont fixes, une liste en clair et une en sombre, les mêmes dans tous les thèmes et toutes les palettes.
- `OmniGridLines` trace `Count` lignes régulières sur la hauteur du tracé : avec autant de lignes que
  de graduations, chaque ligne passe par une graduation.
- Les traits (lignes, aires, axes, grille, contours des marqueurs) ont une épaisseur en pixels
  d'écran (`vector-effect: non-scaling-stroke`) : un graphique petit dans une carte ou large sur une
  page garde le même trait. Une `OmniLineSeries` n'est jamais remplie, et un marqueur est un cercle de
  la couleur de surface cerclé de la teinte de sa série.
- `Dashed` d'`OmniLineSeries` et d'`OmniAreaSeries` trace la courbe, ou le contour de l'aire, en tirets
  (`omni-chart__line--dashed` : 8 pixels, 7 d'écart, les bouts arrondis allongeant chaque tiret ;
  `omni-chart__area--dashed` : 6 et 4) ; le remplissage d'une aire ne change pas. Le trait restant non
  mis à l'échelle, les tirets se mesurent aussi en pixels d'écran et gardent leur longueur à toute
  taille du dessin.

- `OmniValueAxis.Automatic` cale l'axe sur les séries : bornes arrondies vers l'extérieur (pas de 1, 2, 2,5 ou 5
  fois une puissance de dix) pour `TickCount` graduations, de zéro (ou de la plus basse valeur) à la plus
  haute valeur, piles comprises. Sans lui, un axe garde `Minimum` et `Maximum` (0 et 100 par défaut) et un
  graphique sans axe se cale sur les données sans graduations écrites.

## Survol et lisibilité

Trois comportements actifs par défaut. `OmniChart.HighlightOnHover="false"` retire les deux premiers, et `OmniSeriesDataLabels.InsideContrast="false"` le troisième.

- **Courbes.** Partout sur une `OmniLineSeries`, le point le plus proche prend un disque de la teinte de sa série (rayon 2,5 dans le dessin, cerclé de la couleur de surface) et son texte s'affiche dans l'infobulle du paquet. Le texte est `OmniChartPoint.Label`, tel quel ; sans lui, le titre de la série, la catégorie et la valeur. La ligne est découpée en une zone transparente par point, de 14 pixels d'écran de large, d'un milieu de segment au suivant, dessinée après les parties pour passer aussi au-dessus d'`OmniMarkers`. Le point le plus proche se mesure donc le long de la ligne. Un graphique avec une courbe charge `omni-tooltip.js` ; sans interactivité, les zones et leur disque restent, sans texte de survol. Chaque point visible ajoute trois éléments au dessin (groupe, zone, disque). Les zones sont `aria-hidden`, le tableau de données restant l'alternative accessible. Le survol ne se joue qu'au pointeur.
- **Infobulles.** Seules les parties en ont une : un point, une barre, une part, une étiquette masquée. Le texte est porté par `data-omni-tip`, jamais par un `title` SVG : le navigateur ne dessine aucune boîte à lui, il n'y en a jamais deux. Elle s'affiche tout de suite, au pointeur, et survit 200 ms à la sortie de la partie, le temps d'atteindre la suivante ; quitter le graphique la ferme aussitôt. Sur une courbe, une infobulle ouverte sur la ligne reste où elle s'est ouverte, puis vient sur le point quand le pointeur atteint son disque. Le graphique lui-même n'en a pas, son nom est un `aria-label` ; un hôte qui en veut une pose `data-omni-tip` sur `OmniChart`. `OmniChart.Tooltips="false"` retire celles des parties. Au doigt, un toucher sur une partie (une bande de `SharedTooltip` comprise) ouvre son infobulle au relevé du doigt ; elle reste là jusqu'à un toucher ailleurs ou un second toucher sur la même partie (détail dans [overlay-components.md](overlay-components.md)).
- **Colonnes, barres et parts.** Le rectangle ou la part survolé prend un contour de 2 pixels de la couleur du texte, et les autres parts de sa série passent à 60 % d'opacité (`omni-chart--no-highlight` sur la figure retire ces règles). Le surlignage dure 200 ms après la sortie, ou jusqu'à l'entrée sur la partie suivante : le passage de l'une à l'autre ne clignote pas (`omni-chart__part--held`, posée par `omni-tooltip.js`). Quitter le graphique le relâche aussitôt. Une étiquette ne prend jamais le pointeur à la barre sous elle.
- **`OmniChart.SharedTooltip`.** Ses bandes couvrent les séries : elles remplacent ces deux survols.
- **`OmniChart.IsolateLineOnClick`.** Désactivé par défaut. Un clic sur une courbe ne garde que sa série : les autres se masquent comme par la légende, un axe de valeurs automatique se recale sur ce qui reste, et `OmniLegend.AllowToggle` les rend. Le clic passe par les zones de survol : il demande `HighlightOnHover`, sans `SharedTooltip`, et de l'interactivité. Sans légende, rien ne ramène les autres séries. Le clavier passe par la légende.
- **Étiquettes dans les barres.** Avec `Inside`, une étiquette que sa barre contient, d'après sa largeur estimée, s'écrit en noir ou en blanc selon la clarté de la couleur de cette barre dans le thème courant (`ColorByPoint` compris), sans contour : `oklch(from var(--omni-chart-part-color) ...)`, seuil de clarté 0,58. Un navigateur sans couleurs relatives garde la couleur du texte et son contour. Une étiquette que sa barre ne contient pas passe où elle serait sans `Inside`, après le bout de la barre ou au-dessus de la colonne, dans la couleur du texte. Avec `InsideContrast="false"`, toute étiquette reste dans la barre, couleur du texte et contour de surface, une longue débordant de son bout. Sur une série empilée, l'opacité de 75 % n'entre pas dans le calcul. `Inside` sur une série sans barre (une courbe) garde le contour.

`ChartHoverHighlightTests` fixe les zones (découpe aux milieux, ordre après les marqueurs, texte de l'hôte), l'installation de l'infobulle, les désactivations, le choix dans la barre ou après elle et les règles de feuille. La sonde `charts` d'`eng/Test-ShowcaseScriptsProbe.mjs` (`OMNI_SCRIPTS_ONLY=charts`) mesure dans Chromium, vitrine publiée sous CSP stricte, avec de vrais déplacements de souris : le disque et le texte du point le plus proche à 30 et 70 % des segments et sur un marqueur, le rectangle ressorti sous une étiquette, l'immobilité une fois désactivé, et le contraste réel (au moins 4,5) en clair et en sombre.

## Navigateur de plage

`OmniRangeNavigator` (recette R-034) s'écrit dans `FooterContent` de son `OmniChart`, jamais parmi les
parties du dessin (il y lève `InvalidOperationException`). Il dessine sous le graphique un aperçu de
toutes les catégories, une petite colonne par catégorie (total des séries non masquées par la légende),
et deux poignées : le graphique au-dessus ne montre que les catégories choisies et se redessine pendant
le glissement. Les catégories se comptent par rang, comme l'axe et le tableau de données : l'indice `i`
est le libellé `i` de l'axe et le point `i` de chaque série.

| Paramètre | Type | Rôle |
| --- | --- | --- |
| `RangeStart` / `RangeStartChanged` | `int?` / `EventCallback<int?>` | Indice de la première catégorie montrée, liable (`@bind-RangeStart`) ; `null` : la première. |
| `RangeEnd` / `RangeEndChanged` | `int?` / `EventCallback<int?>` | Indice de la dernière catégorie montrée, incluse, liable ; `null` : la dernière, suivie quand des catégories s'ajoutent. |
| `Label`, `StartLabel`, `EndLabel` | `string?` | Noms accessibles du groupe et des deux poignées ; `null` : textes localisés (« Plage affichée », « Début de la plage », « Fin de la plage », 24 langues). |

- La plage initiale est celle donnée : une année sur trois ans de mois s'écrit `RangeStart="24"`. Une
  valeur hors des catégories est ramenée dedans ; un hôte qui ne lie pas la plage garde les poignées là
  où le lecteur les a laissées.
- Chaque poignée est un `input type="range"` natif (`role="slider"`, `aria-valuemin`,
  `aria-valuemax`, `aria-valuenow`, `aria-valuetext` = nom de la catégorie) : pointeur, doigt et clavier
  du navigateur (flèches d'une catégorie, Page précédente et Page suivante d'un pas plus grand, Début et
  Fin aux bornes). Les poignées ne se croisent pas : le début s'arrête à la fin et inversement, une
  catégorie au moins reste montrée. Les deux entrées se superposent sur l'aperçu, leur piste
  transparente laisse passer le pointeur et seule la poignée le prend ; une poignée est un trait fin
  qui marque le bord de la plage et une prise à l'accent striée de trois traits, dans une cible de
  2,75 rem (44 px) de large et de la hauteur du navigateur, qui suit la densité (hauteur de contrôle
  plus 1 rem : 44 px en Confortable). Deux poignées sur la même catégorie dans la moitié droite : celle
  du début passe au-dessus.
- Sous l'aperçu, des graduations régulières nomment les catégories, éclaircies comme l'axe des
  catégories (la première et la dernière toujours) ; sous elles, le début et la fin de la plage.
- Sans script ni style inline : l'aperçu est de la géométrie SVG, les poignées sont stylées par la
  feuille (`omni-range-navigator__*`).
- Pendant qu'une plage est montrée, les séries, l'axe des catégories, les bandes du texte de survol
  partagé et le tableau de données généré gardent les catégories de la plage ; les domaines X et
  `OmniValueAxis.Automatic` se calculent sur elles seules. L'aspect du dessin (série temporelle) se
  décide toujours sur toutes les données, pour qu'il ne change pas pendant un glissement. Les
  étiquettes de valeur (`OmniSeriesDataLabels`) parcourent tous leurs points : celles hors plage sont
  envoyées loin au-dessus du dessin, hors du découpage (`clipPath`) que le graphique pose sur ses parties
  tant qu'une plage est active. Une plage qui couvre toutes les catégories n'en est pas une : le
  graphique se dessine comme sans navigateur, sans découpage.

`ChartRangeNavigatorTests` fixe la plage initiale (poignées, axe, tableau, aperçu), la liaison levée par
une poignée déplacée et le graphique redessiné, les points dessinés limités à la plage (colonnes,
courbe, marqueurs, bandes de survol, axe des valeurs recalé, étiquettes hors plage hors découpage), les
poignées qui ne se croisent pas, les bornes, le refus dans le dessin et le retour à toutes les catégories
quand le navigateur disparaît. bUnit lève l'événement `input` que le navigateur produit pour une touche
ou un glissement. Contrôlé dans Chromium sur la vitrine publiée en Release et servie sous CSP stricte
(`/components/line-charts`, console sans erreur) : flèche, Page suivante (3 mois sur 36), Début
et Fin sur les vraies touches, poignées arrêtées l'une sur l'autre, glissement à la souris (la poignée
s'arrête sur le mois visé, le graphique se redessine pendant le geste), thème sombre et largeur de
téléphone sans défilement horizontal. Le glissement au doigt n'a pas été joué (le navigateur de contrôle
n'envoie que des événements de souris).

## Jauge

`OmniArcGauge` dessine un demi-cercle qui part de son extrémité gauche et passe par le haut ;
`OmniArcGaugeScale` y inscrit ses bornes sous les deux extrémités, et chaque `OmniArcGaugeScaleValue`
son arc et sa valeur au centre, en gras. Une valeur prend les bornes de son échelle (0 à 100 hors
d'une échelle). La valeur est bornée : au-delà du maximum l'arc est
plein, en deçà du minimum il est vide.

## Secteurs

Un secteur unique est un disque (ou un anneau) entier, tracé en deux demi-arcs : un arc seul ne peut
pas finir là où il commence, et laissait une encoche.

## Preuves

`ChartLayoutTests` et `ChartComponentTests` fixent la géométrie (jauge, bornes héritées, colonnes
côte à côte, barres tournées, légende, disque entier) et la règle de feuille qui garde les lignes
vides. Le rendu des quatre pages de graphiques du module OE Démo d'une application cliente a été contrôlé dans
Chromium sur des pages statiques produites par bUnit avec la feuille réelle, en clair, et en sombre
pour les courbes et les jauges.

`ChartSeriesOptionsTests` fixe les tirets (classes et règles de feuille), les bandes du texte de
survol partagé (une par catégorie, dernières du dessin, `aria-hidden`, géométrie en colonnes, en
courbes seules et en barres, texte et `FormatValue`) et la légende `Top`. Contrôlé dans Chromium sur
une page statique produite par bUnit avec la feuille réelle, servie sous CSP stricte (console vide) :
tirets de 8/7 et 6/4 pixels, trait non mis à l'échelle, remplissage de l'aire gardé, légende avant le
dessin, et le point au centre d'une colonne touche la bande de sa catégorie (dont `data-omni-tip` porte les
trois séries) qui s'assombrit au survol. L'infobulle du paquet porte ce texte.
