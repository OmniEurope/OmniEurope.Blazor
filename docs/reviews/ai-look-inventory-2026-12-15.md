# Inventaire des motifs « look IA » des thèmes et styles partagés (2026-12-15)

Inventaire seul, sans aucune modification de style (décision du propriétaire du 2026-12-15 : seules la barre
d'accent à gauche et les dégradés « look IA » sont des liserés interdits ; établir la liste des motifs « look IA »
à éviter, avec recommandations). Chaque constat a été lu dans la source ; les chemins sont relatifs à
`src/OmniEurope.Blazor/`. Les numéros de ligne sont ceux du commit `8b286ecb` (branche `wt/oet1`).

Périmètre lu : `Styles/01` à `16-*.css`, `Internal/Theming/ThemeCatalog.cs` (15 thèmes), `PaletteCatalog.cs`
(15 palettes), `Internal/Theming/Backdrops/*.cs` (14 fonds animés), et les looks par défaut des tuiles, badges,
menus et alertes. Aucun émoji n'est présent dans `src` (`.razor`, `.css`, `.resx` : 0 occurrence).

## Comptes par catégorie

| Catégorie | Constats |
| --- | --- |
| Barre d'accent à gauche | 0 (la garde `SingleSideBorderGuardTests` l'interdit) |
| Dégradés violet, bleu, rose (fonds, tuiles) | 6 |
| Texte en dégradé | 0 |
| Verre dépoli et flou | 3 |
| Lueurs et ombres colorées | 4 |
| Grandes cartes très arrondies, toutes pareilles | 6 thèmes |
| Émojis et icônes décoratives | 1 (icône dans un carré teinté, 3 tuiles) |
| Abus de pilules et de badges | 3 |
| Chiffres géants | 1 |
| Bleu nuit par défaut avec accent violet ou cyan | 4 |
| Survol qui soulève ou fait briller tout | 1 |
| Mises en page centrées et symétriques | 0 dans les styles partagés |
| **Total** | **29** |

## Les 10 plus marqués

1. **Givre** (thème complet) : verre dépoli sur orbes pastel lavande, ciel et menthe, l'archétype du « look IA ».
2. **Halo** : palette Lavande, fond Bokeh, ombres teintées d'accent, boutons pilule.
3. **Néon** : palette Électrique (cyan et violet sur bleu nuit), fond synthwave lumineux, lueurs.
4. **`OmniNavTile` teintée** : dégradé diagonal à 135° du ton de la tuile.
5. **Menus et popovers d'Essentiel** : acrylique flou `blur(28px)` dans le thème par défaut.
6. **Palette Opale** : accent `#4f46e5`, l'indigo par défaut des gabarits générés.
7. **Icône dans un carré teinté d'accent** des tuiles de statistique, de réglage et de navigation.
8. **Trou noir** : boutons auréolés d'accent.
9. **Accent d'Essentiel `#4340d2`** (indigo), gardé par décision du propriétaire.
10. **Pilules** : badges par défaut et boutons pilule de quatre thèmes.

## Constats détaillés

### Barre d'accent à gauche (0)

Aucune règle ne dessine de trait sur le seul côté gauche ou de début (`border-left`, `border-inline-start`, quatre
valeurs ne laissant que la gauche) ; la garde le vérifie à chaque test. Hors constat :
`Styles/08-navigation-data.css:623` (barre de 3 px d'accent sur un en-tête de grille) est l'indicateur d'insertion
d'un glisser de colonne, fonctionnel et temporaire, pas une décoration.

### Dégradés violet, bleu, rose (6)

| Où | Thème | Ce que c'est | Pourquoi ça fait IA | Alternative proposée |
| --- | --- | --- | --- | --- |
| `Internal/Theming/Backdrops/GivreBackdrop.cs:6`, `:23` | Givre | Quatre grandes orbes pastel (accent en lavande, ciel, menthe, lueur chaude) en dégradés radiaux qui dérivent | Les « blobs » pastel flous derrière du verre sont la signature des pages générées | Fond uni légèrement teinté, ou une texture neutre (grain, trame) sans couleur d'accent |
| `Internal/Theming/Backdrops/BokehBackdrop.cs:7`, `:25` | Halo | Huit disques de lumière flous aux couleurs de la palette | Même famille que les orbes : halos colorés décoratifs sans fonction | Fond uni, ou un motif géométrique discret monochrome |
| `Internal/Theming/Backdrops/HorizonBackdrop.cs:7`, `:45` | Néon | Grille synthwave en perspective sous un horizon lumineux | Esthétique « rétro-futur néon » sur fond nuit, très reprise par les visuels générés | Fond sombre uni ; garder la grille sans lueur ni horizon, en gris |
| `Internal/Theming/Backdrops/NenupharBackdrop.cs:24`, `:30` | Nénuphar | Lavis bleu vers l'accent avec anneaux de lumière | Dégradé bleu-vert lumineux en plein écran | Lavis d'une seule teinte très pâle, anneaux en gris |
| `Internal/Theming/Backdrops/AquarelleBackdrop.cs:8`, `:29` | Papier | Taches d'encre colorées qui s'étalent | Moins marqué (rendu organique), mais quatre teintes de palette en dégradés radiaux | Une seule encre, celle du texte, à faible opacité |
| `Styles/10-editors-settings.css:414-415` | Tous | `.omni-nav-tile--tinted` : dégradé à 135° du ton de la tuile vers la carte, plus fort au survol | Le dégradé diagonal sur carte est le motif de tuile le plus fréquent des interfaces générées | Aplat de `--omni-nav-tile-tint` (une teinte), le survol foncé d'un cran |

Non retenus : le scintillement du squelette (`Styles/04-actions-content.css:522`, convention de chargement), les
fondus de bord des onglets (`Styles/08-navigation-data.css:78-85`, indicateurs de défilement), les dégradés à une
seule couleur de la grille et du planificateur (technique de superposition de fonds), les hachures des créneaux
passés et des choix désactivés (états fonctionnels).

### Texte en dégradé (0)

Aucun `background-clip: text` ni `text-fill-color` dans les styles.

### Verre dépoli et flou (3)

| Où | Thème | Ce que c'est | Pourquoi ça fait IA | Alternative proposée |
| --- | --- | --- | --- | --- |
| `Styles/02-theme-tokens.css:132`, `Internal/Theming/ThemeCatalog.cs:49-50` | Essentiel (défaut) | Menus, popovers, listes et notifications en acrylique translucide (`--omni-layer-acrylic` à 84 %) floutés à 28 px | Le flou d'arrière-plan systématique, même discret, signe le look « verre » ; il coûte aussi en rendu | Fond opaque `--omni-color-surface` et ombre neutre ; garder le flou pour un thème explicite |
| `Internal/Theming/ThemeCatalog.cs:290`, `:293`, `:314`, `:317` | Givre | Coquille translucide, cartes dépolies `blur(22px) saturate(1.6)`, calques `blur(24px)`, voile flouté des dialogues | Glassmorphisme complet, style le plus associé aux maquettes générées | Garder le thème comme option assumée, mais pas comme vitrine ; cartes opaques à 92 % minimum |
| `Styles/05-layout.css:187`, `Styles/04-actions-content.css:166` | Givre (crochet) | Le pseudo-élément qui dépolit la barre latérale et les cartes | Support du point précédent | Lié au sort du thème Givre |

### Lueurs et ombres colorées (4)

| Où | Thème | Ce que c'est | Pourquoi ça fait IA | Alternative proposée |
| --- | --- | --- | --- | --- |
| `Internal/Theming/ThemeCatalog.cs:99-100`, `:107-108` | Halo | Ombres des boutons et des cartes teintées d'accent (35 à 45 %) | L'ombre colorée « néon doux » sous chaque bouton est un tic des interfaces générées | Ombre neutre noire à faible opacité, l'accent réservé au remplissage |
| `Internal/Theming/ThemeCatalog.cs:119-120`, `:127-128` | Néon | Lueur d'accent autour des boutons et des cartes, plus forte la nuit | Lueur cyan ou violette sur fond nuit | Garder la lueur au seul focus ou au seul bouton principal |
| `Internal/Theming/ThemeCatalog.cs:200-201`, `:207-208` | Nénuphar | Ombres de cartes et boutons teintées d'accent, halo de carte la nuit | Même motif que Halo | Ombre neutre |
| `Internal/Theming/ThemeCatalog.cs:446`, `:468-469` | Trou noir | Boutons auréolés d'accent (14 % le jour, 26 % la nuit), calques avec halo d'accent | Auréole colorée sur fond noir | Contour fin de la couleur du texte à 14 %, sans halo |

### Grandes cartes très arrondies, toutes pareilles (6 thèmes)

`Internal/Theming/ThemeCatalog.cs:78` (Galet, cartes 1.5rem), `:98` (Halo, 1.25rem), `:194` (Nénuphar, 2rem
asymétrique), `:245` (Relief, 1.5rem), `:289` (Givre, 1.5rem), `:353` (Aplat, 1.25rem). Pourquoi : des cartes
de 20 à 32 px d'arrondi, identiques, posées en grille, sont le gabarit des tableaux de bord générés. Alternative :
un arrondi de carte de 0.5 à 0.75rem au plus, plus petit que celui des boutons pilule quand il y en a, et une
hiérarchie (carte principale plus large, cartes secondaires plates) plutôt qu'une mosaïque uniforme. Essentiel
(2.5 px), Ardoise, Papier, Octet et Épure (0) ne sont pas concernés.

### Émojis et icônes décoratives (1)

Aucun émoji. Un motif : l'icône posée dans un carré arrondi teinté d'accent en tête de tuile,
`Styles/10-editors-settings.css:220` (`.omni-stat-tile__icon`), `:342` (`.omni-nav-tile__icon`) et `:419`
(`.omni-settings-tile__icon`). Pourquoi : « icône dans une pastille d'accent pâle » répété sur chaque carte est
le décor par défaut des maquettes générées. Alternative : icône nue de la couleur du texte discret, ou pastille
seulement quand l'icône porte un état (succès, alerte).

### Abus de pilules et de badges (3)

| Où | Thème | Ce que c'est | Alternative proposée |
| --- | --- | --- | --- |
| `Styles/04-actions-content.css:414` | Tous | `.omni-badge` en pilule (`--omni-radius-pill`) avec fond et contour teintés | Arrondi `--omni-radius-sm` ; réserver la pilule aux compteurs |
| `Internal/Theming/ThemeCatalog.cs:78`, `:98`, `:289`, `:353` | Galet, Halo, Givre, Aplat | Tous les boutons en pilule (`999px`) | Arrondi moyen (0.5rem) ; pilule seulement pour les filtres à bascule |
| `Styles/15-media.css:112`, `:114`, `:117`, `:133` | Tous | Nom, actions, badge et zoom des tuiles média en pilules noires à 60 % | Faible : convention des visioconférences ; un bandeau bas uni suffirait |

### Chiffres géants (1)

`Internal/Theming/ThemeCatalog.cs:411` (Épure) : titres `h1` jusqu'à 3.25rem en 800 avec interlettrage serré.
Pourquoi : les très gros titres gras en tête de page sont un code des pages vitrines générées. Alternative : 2 à
2.25rem au plus. Non retenu : la valeur d'`OmniStatTile` (1.375rem, 1.75rem en `Large`,
`Styles/10-editors-settings.css:215`, `:235`) reste mesurée.

### Bleu nuit par défaut avec accent violet ou cyan (4)

| Où | Palette | Ce que c'est | Alternative proposée |
| --- | --- | --- | --- |
| `Internal/Theming/PaletteCatalog.cs:38` | Opale (Givre) | Accent `#4f46e5`, l'indigo des gabarits générés, nuit `#10151f` | Un bleu moins saturé ou une teinte non bleue (ardoise, sarcelle) |
| `Internal/Theming/PaletteCatalog.cs:24` | Électrique (Néon) | Accent cyan `#008c9e`, information violette `#7c4dff`, nuit `#1a1036` / `#0b0a1a` | Nuit neutre (gris presque noir), un seul accent |
| `Internal/Theming/PaletteCatalog.cs:22`, `:40` | Lavande (Halo), Pastel (Aplat) | Accents violets `#7c5cbf`, `#b04fd0` | Garder comme choix, ne pas les mettre en avant par défaut |
| `Internal/Theming/PaletteCatalog.cs:16` | Essentiel (défaut) | Accent indigo `#4340d2` | **Décision du propriétaire** (2026-09-27, indigo de la production du propriétaire) : signalé, à ne changer que sur sa décision |

### Survol qui soulève ou fait briller tout (1)

Aucune `transform` au survol dans les styles. Un cas proche : `Styles/10-editors-settings.css:330`, le survol
d'`OmniNavTile` ajoute une ombre `--omni-shadow-md` et un contour d'accent à 55 %. Pourquoi : l'effet « la carte
se soulève et s'allume » au survol de chaque tuile. Alternative : seulement le fond un cran plus foncé.

### Mises en page centrées et symétriques (0)

Les styles partagés alignent au début (`text-align: start` par défaut) ; les 29 `text-align: center` relevés
sont des cellules, compteurs, badges et états vides. La composition des pages relève des applications.

## Recommandations générales

- Garder les thèmes expressifs (Givre, Halo, Néon) comme options, mais jamais comme thème par défaut ni première
  image de la vitrine.
- Ombres neutres partout ; l'accent sert au remplissage et au focus, pas à l'éclairage.
- Pas de flou d'arrière-plan dans le thème par défaut.
- Un seul ton par surface : pas de dégradé sur les tuiles.
- Toute suppression ou modification de ces styles reste une décision du propriétaire ; cet inventaire ne change rien.
