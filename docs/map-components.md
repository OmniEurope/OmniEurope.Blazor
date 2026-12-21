# Cartes : carte à tuiles, tracés et repères (famille Maps)

La famille Maps montre des lieux et des trajets sur une carte du monde. Le moteur est celui de la bibliothèque
(décision du propriétaire du 2026-11-19) : aucune bibliothèque de cartes tierce n'est utilisée ni copiée. La carte pose
des tuiles d'images de 256 pixels en Web Mercator, comme OpenStreetMap, et dessine par-dessus les tracés en SVG et les
repères en vrais boutons.

| Composant | Rôle |
| --- | --- |
| `LyraMap` | Carte à tuiles qu'on déplace et qu'on zoome à la souris, au doigt et au clavier, avec des tracés colorés, des repères cliquables et l'attribution des données toujours visible. |

## LyraMap

```razor
<LyraMap @bind-Center="Center"
         @bind-Zoom="Zoom"
         FitToContent="true"
         Lines="Lines"
         Markers="Markers"
         OnMarkerClick="Open"
         OnMapClick="Pick"
         Label="Trajet du jour" />

@code {
    private LyraGeoPoint Center { get; set; } = new(50.8466, 4.3528);
    private int Zoom { get; set; } = 13;

    private readonly IReadOnlyList<LyraMapLine> Lines =
    [
        new() { Points = [new(50.8270, 4.3720), new(50.8450, 4.3570)], Tone = LyraTone.Success, Tooltip = "08:00 à 08:05, sec", Text = "5 min" },
        new() { Points = [new(50.8450, 4.3570), new(50.8600, 4.3610)], Tone = LyraTone.Danger, Width = 7, Tooltip = "08:05 à 08:10, forte pluie", Text = "5 min" },
    ];

    private readonly IReadOnlyList<LyraMapMarker> Markers =
    [
        new() { Point = new(50.8270, 4.3720), Label = "Départ : place Flagey", Kind = LyraMapMarkerKind.Start },
        new() { Point = new(50.8600, 4.3610), Label = "Arrivée : gare du Nord", Kind = LyraMapMarkerKind.End },
    ];
}
```

### Paramètres

| Paramètre | Défaut | Rôle |
| --- | --- | --- |
| `Center` | Bruxelles (50.8466, 4.3528) | Centre de la vue, lié dans les deux sens avec `CenterChanged` : la carte le rapporte après un déplacement ou un zoom de l'utilisateur. |
| `Zoom` | `13` | Niveau de zoom entier, lié dans les deux sens avec `ZoomChanged`, borné par `MinZoom` et `MaxZoom`. |
| `MinZoom`, `MaxZoom` | `2`, `19` | Bornes du zoom, ramenées entre 0 et 22 ; `MinZoom` au-dessus de `MaxZoom` est refusé. |
| `FitToContent` | `false` | Cadre la vue sur tous les tracés et les repères : au premier rendu, puis chaque fois que la liste `Lines` ou `Markers` est remplacée (une autre liste, pas la même liste modifiée) et quand l'option passe à `true`. |
| `Lines` | vide | Les tracés (`LyraMapLine`). |
| `Markers` | vide | Les repères (`LyraMapMarker`). |
| `OnMarkerClick` | aucun | Un repère cliqué, ou activé par Entrée ou Espace (ce sont de vrais boutons). |
| `OnMapClick` | aucun | Le lieu sous le pointeur quand on clique la carte sans la glisser ; un glisser, un clic sur un repère, sur un tracé écouté (`OnLineClick`), sur les boutons de zoom ou sur l'attribution n'en lève pas. |
| `OnMarkerMoved` | aucun | Un repère `Draggable` déposé après un glisser (la carte ne bouge pas pendant ce glisser) ou déplacé par une flèche sur son bouton focalisé : `LyraMapMarkerMove` (le repère tel que l'hôte l'a donné, et sa nouvelle place). Le glisser n'est pas un clic : `OnMarkerClick` n'est pas levé. |
| `OnLineClick` | aucun | Le tracé cliqué sans glisser (pour choisir un trajet parmi des alternatives). Tant qu'il a un gestionnaire, chaque tracé prend le pointeur sur une bande d'au moins 16 pixels. |
| `OnLineDrag` | aucun | Un tracé `Draggable` tiré puis relâché : `LyraMapLineDrag` (le tracé, `Segment`, l'indice du point qui ouvre le tronçon saisi, `From`, le point du tracé où le glisser a commencé, `To`, le point du relâchement). Pendant le glisser, la carte reste immobile et un tronçon en pointillé suit le pointeur. |
| `TileLayers` | vide | Couches de tuiles (`LyraMapTileLayer`) posées sur le fond et sous les tracés et les repères, la première en bas : trafic, radar de pluie... Relues quand la liste est remplacée, sans recharger la carte. |
| `TileUrl` | `LyraMap.DefaultTileUrl` (les tuiles d'OpenStreetMap) | Modèle d'adresse des tuiles avec exactement `{z}`, `{x}` et `{y}`, commençant par `https://`, `http://` ou un seul `/` ; tout autre modèle est refusé par une `ArgumentException`. |
| `Attribution` | l'attribution d'OpenStreetMap traduite, liée à sa page de copyright | Texte d'attribution des tuiles, toujours affiché dans le coin bas de la carte. Un serveur de tuiles autre que celui d'OpenStreetMap donne ici sa propre attribution. |
| `Label` | « Carte » traduit | Nom accessible de la région de la carte. |

`ZoomInAsync()` et `ZoomOutAsync()` zooment d'un niveau autour du centre, comme les boutons + et -.

`LyraGeoPoint` est un lieu en degrés décimaux (WGS 84) : `Latitude`, nord positif, et `Longitude`, est positif. Le Web
Mercator ne montre pas les pôles : une latitude est ramenée entre plus et moins `LyraGeoPoint.MaxLatitude`, une
longitude entre -180 et 180.

`LyraMapLine` est un tracé d'au moins deux `Points` : `Tone` (`LyraTone`, `Accent` par défaut) donne sa couleur au
thème ; `Color` la remplace par une couleur littérale (hexadécimale, `rgb()`, `rgba()`, `hsl()` ou `hsla()`), écrite en
attribut SVG `stroke`, et toute autre valeur est ignorée ; `Width` est l'épaisseur en pixels (`5` par défaut, au-dessus
de 0 et au plus 40) ; `Tooltip` s'affiche au survol par l'infobulle de la bibliothèque et figure dans la description
accessible de la carte ; `Text` (nul par défaut) est un texte toujours affiché au milieu du tracé, mesuré le long du
tracé (une durée, une distance, un nom) : une plaque cadrée sur ses quatre côtés aux couleurs de surface, de texte et de
bordure du thème, lisible en clair comme en sombre, qui ne prend pas le pointeur (le tracé dessous reste cliquable et
tirable) ; c'est du vrai texte de la page, lu par un lecteur d'écran avec la carte, contrairement à `Tooltip` qui n'apparaît
qu'au survol ; il s'appelle `Text` et non `Label` : dans cette bibliothèque `Label` est le nom accessible, jamais un texte affiché ; `Class` s'ajoute au groupe SVG du tracé ; `Draggable` (faux par défaut) le laisse tirer quand la carte a un gestionnaire
`OnLineDrag` ; `Key` le suit d'un rendu à l'autre.

`LyraMapTileLayer` est une couche de tuiles : `TileUrl` (obligatoire, vérifié comme le `TileUrl` de la carte), `Opacity`
(de 0 à 1, `1` par défaut), `Attribution` (affichée après celle du fond tant que la couche est visible), `Visible` (vrai par
défaut ; une couche masquée ne charge aucune tuile) et `Key`. Un modèle invalide, une opacité hors de 0 à 1 ou une couche
nulle lèvent une `ArgumentException`. L'hôte autorise le serveur de chaque couche dans `img-src`.

`LyraMapMarker` est un repère : `Point`, `Label` (obligatoire, nom du bouton et infobulle), `Kind`, `Icon` (remplace
l'icône du genre), `Draggable` (faux par défaut : vrai, le lecteur le déplace, voir `OnMarkerMoved` ; il reste là où il a
été posé jusqu'à ce que l'hôte donne une autre liste) et `Key`. `LyraMapMarkerKind` donne la forme : `Point` (épingle, par défaut), `Start` (départ, disque
vert), `Waypoint` (étape, petit disque), `End` (arrivée, disque rouge).

### Gestes et clavier

- Glisser (souris, doigt ou stylet) déplace la carte ; au-delà de 4 pixels, ce n'est plus un clic.
- La molette zoome d'un niveau autour du pointeur ; un double clic zoome autour du point cliqué, Maj et double clic
  dézoome. Les boutons + et - du coin haut zooment autour du centre, désactivés aux bornes.
- La carte reçoit le focus au clavier (anneau de focus visible) : les flèches la déplacent de 80 pixels, + et -
  zooment. Tab parcourt ensuite les repères ; un repère hors de la vue qui reçoit le focus est ramené au centre.
- Un repère `Draggable` se glisse à la souris, au doigt ou au stylet sans déplacer la carte ; focalisé, les flèches le
  déplacent de 10 pixels, 50 avec Maj, et sa description accessible le dit. Le clic qui termine un glisser est absorbé.
- Un tracé écouté se clique ; un tracé `Draggable` se tire depuis le tronçon sous le pointeur. Ces deux gestes sont au
  pointeur seulement (les tracés ne sont pas focalisables) : l'hôte offre aussi une autre voie, par exemple une liste des
  trajets et des repères déplaçables au clavier.
- Il n'y a aucune animation : la préférence de mouvement réduit est respectée sans réglage.

### Rendu et réseau

- Seules les tuiles de la vue et d'un anneau autour d'elle sont dans la page ; une tuile qui ne se charge pas reste
  cachée et laisse voir la surface de la carte, sans image cassée.
- Les tuiles sont demandées avec la politique de référent `strict-origin-when-cross-origin` : le serveur d'OpenStreetMap
  exige un référent, même quand la page sert `Referrer-Policy: no-referrer`.
- Les positions sont écrites par le CSSOM (propriétés personnalisées), jamais par un attribut `style` ; l'hôte doit
  autoriser l'origine des tuiles dans `img-src` (voir [le contrat CSP](contracts/csp-contract.md)).
- La hauteur se règle par `--lyra-map-height` (`24rem` par défaut) sur la carte ou sur un ancêtre.
- Les couleurs viennent des jetons du thème, en clair comme en sombre ; un tracé est posé sur une bordure de la couleur
  de la surface, pour rester lisible sur les tuiles.

### Limites

- Les étiquettes de deux tracés qui se rejoignent peuvent se recouvrir : l'hôte ne les pose que sur les tracés où elles
  disent quelque chose.
- Pas de zoom à deux doigts ; les boutons, la molette et le double clic zooment.
- Les tracés et les repères ne se répètent pas quand on fait le tour du monde vers l'est ou l'ouest ; les tuiles, si.
- Chaque clic d'un double clic lève aussi `OnMapClick`.
