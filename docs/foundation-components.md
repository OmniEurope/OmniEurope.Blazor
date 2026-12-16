| `OmniText` | Texte rendu en `span`, `p`, `strong`, `em` ou `small`, ou en titre et légende de bloc (`strong` et `small` en `display: block`),# Composants de fondation

Ce lot fournit 15 composants. Ils produisent du HTML sémantique, refusent les attributs `style` et les gestionnaires HTML sous forme de chaîne, et utilisent uniquement la feuille CSS statique de la bibliothèque.

## Capacités

| Besoin | Capacité OmniEurope |
|---|---|
| Titres et contenu textuel | `OmniText`, `OmniHeading` |
| Icônes et badges | `OmniIcon`, `OmniBadge` |
| Piles, rangées et colonnes | `OmniStack`, `OmniRow`, `OmniColumn` |
| Coque applicative | `OmniLayout`, `OmniBody`, `OmniMain`, `OmniHeader` |
| Barre latérale et sa bascule | `OmniSidebar`, `OmniSidebarToggle` |
| Progression linéaire ou circulaire | `OmniProgressBar` avec `Shape` |
| Thème, palette, densité et apparence | `OmniThemeScope` (`Preset`, un thème de `OmniThemePresets`, `Palette`, une palette de `OmniThemePalettes`, et `Density`) et `OmniAppearanceSettings` |

| Composant | Rôle |
| --- | --- |
| `OmniText` | Texte rendu en `span`, `p`, `strong`, `em` ou `small`, avec tons (`OmniTextTone` : `Neutral`, `Muted`, `Accent`, `Success`, `Danger`, `Info`, `Warning`) et troncature statiques. |
| `OmniHeading` | Titres `h1` à `h6` déterminés par `OmniHeadingLevel`, sur l'échelle `--omni-font-size-h1` à `h6` (2, 1,5, 1,25, 1,125, 1 et 0,875 rem), nettement décroissante. Le titre d'`OmniPageHeader` suit son niveau, h1 par défaut. `Help` (`string?`) ajoute après le titre le « ? » d'aide d'`OmniFormField.Help`, même rendu et même comportement : infobulle au survol et au focus clavier, texte hors du nom du titre, id `{Id}-help-content` avec un `Id` ; le titre et la marque sont alors dans un `div.omni-heading-row` qui porte la marge basse. Sans `Help`, le balisage est inchangé. |
| `OmniIcon` | Tracés Phosphor `regular` intégrés pour les usages du paquet, décoratifs par défaut ou nommés avec `Label` ; `Glyph` accepte n'importe quel autre tracé sans alourdir le paquet. Sans `Size`, l'icône prend la taille que lui donne son conteneur (badge, bouton partagé, petit bouton), la taille moyenne ailleurs ; `Size` impose une taille fixe. Les icônes de fichier (`FilePdf`, `FileDoc` pour Word, `FileXls`, `FileCsv`, `FileMd`) prennent la couleur de leur format avec `FormatColor` (tons de la palette : PDF danger, Word info, tableurs succès, Markdown atténué) ; seul le tracé change, le bouton garde sa variante. |
| `OmniBadge` | Étiquette courte, texte en contenu enfant, teintée par `Tone` (`OmniTone` : `Neutral` par défaut, `Accent`, `Info`, `Success`, `Warning`, `Danger`). Par défaut (`Fill="OmniFill.Solid"`), elle porte une seule encre blanche pour tous les tons, en clair comme en sombre (décision du 2026-10-23) sur un fond propre au badge (`--omni-badge-solid-fill-<ton>` et `--omni-badge-solid-ink-<ton>`, générés avec chaque palette, encre lue à 4,5:1 au moins ; les boutons ne changent pas) ; `Ink` (`OmniBadgeInk`) choisit les lettres du badge plein : `White` par défaut, `WhiteOutlined` (blanc entouré d'un contour noir de 1 px, huit ombres, une par direction) ou `Black` (noir sans contour, sur `--omni-badge-solid-black-fill-<ton>`, le même ton éclairci pour que le noir y soit lu à 4,5:1), sans effet sur les autres remplissages ; `Fill="OmniFill.Tonal"` en fait une pastille tonale (fond, trait et texte tirés de l'encre du ton mêlée à la surface et au texte du thème) lisible en clair comme en sombre ; `Fill="OmniFill.Outline"` n'en garde que le trait. `Shape` (`OmniBadgeShape` : `Pill` par défaut, `Rounded`, `Square`) règle les coins, quel que soit le remplissage : `Pill` extrémités entièrement arrondies (`--omni-radius-pill`), `Rounded` le petit rayon du thème (`--omni-radius-sm`, l'ancien rendu), `Square` aucun rayon (classes `omni-badge--rounded` et `omni-badge--square`, la pilule étant la règle de base). `Size` (`OmniControlSize`, `Medium` par défaut) règle la hauteur du badge (`--omni-badge-height`, aussi sa largeur minimale et le côté d'un badge d'icône seule) et la taille du texte : `Small` plus bas (1,125 rem), `Large` plus haut (2 rem) avec un texte plus grand, pour une lettre de note ou un score (classes `omni-badge--small` et `omni-badge--large`, aucune pour `Medium`). Le texte est dans un `span.omni-badge__text` rogné à la hauteur des capitales (`text-box: trim-both cap alphabetic`, sous `@supports`) pour que le milieu de la pilule soit celui des lettres ; chiffres `lining-nums tabular-nums`. Il n'existe pas de composant d'étiquette distinct : une étiquette est un badge `Tonal`. `Width` (`OmniBadgeWidth` : `Auto` par défaut, `Small`, `Medium`, `Large`) pose une largeur minimale commune pour que des mots de statut de longueurs différentes (« Échoué », « Annulé », « Succès ») s'alignent sur la même largeur dans une colonne de grille ou une liste : le même pas sur chaque badge de la colonne, un texte plus long élargit son badge sans rien couper, un badge à icône seule reste un carré. Les planchers sont des jetons en `em` du texte du badge (`--omni-badge-width-small`, `-medium`, `-large`, 5,5, 7,5 et 10 em), que l'hôte règle dans sa feuille ; aucun attribut `style`. Un badge n'est jamais plus étroit que haut : un badge d'un seul caractère (« 1 », « F ») est au moins un carré, un texte plus long l'élargit, et un pas `Width` relève ce plancher sans l'abaisser. `OnClick` (`EventCallback<MouseEventArgs>`) en fait un vrai `<button type="button">` (focalisable, Entrée et Espace l'activent), `Href` un vrai lien `<a>` (adresse validée comme celle d'`OmniNavTile` : schéma `javascript:` ou `data:` et `//hôte` refusés) ; les deux ensemble lèvent une `ArgumentException`. `Label` nomme un badge cliquable dont le texte seul ne dit pas l'action (« 2 » ouvre la liste des 2 utilisateurs) et passe avant un `aria-label` de l'hôte ; un badge simple l'ignore. Un badge cliquable garde la forme et le ton du badge (`Tone` s'applique), montre l'anneau de focus du paquet et, au survol, un soulignement et une teinte légère de sa propre encre, sans relief ni ombre ni changement de fond : il ne se lit pas comme un `OmniButton`. Sans `OnClick` ni `Href`, le badge reste un `<span>`, rendu comme avant. `Removable` (`bool`, faux par défaut) ajoute en fin de badge un petit bouton de fermeture (`button.omni-badge__remove`, vrai `<button type="button">`, anneau de focus) et `OnRemove` (`EventCallback`) le signale, par clic, Entrée, Espace, ou Suppr et Retour arrière sur le bouton : le badge ne retire rien lui-même, l'hôte retire la pastille de sa liste, de quoi bâtir une liste de pastilles sans balisage ni CSS propres. Le nom du bouton est `RemoveLabel` s'il est donné, sinon « Retirer {`Label`} », sinon « Retirer » suivi du texte du badge (`aria-labelledby`). Un badge amovible est un badge simple : avec `OnClick` ou `Href`, `ArgumentException`. |
| `OmniLink` | Lien natif, nommé au besoin par `Label` ; un nouvel onglet ajoute automatiquement `noopener noreferrer` (fusionné avec un `rel` de l'hôte), une icône de lien externe et une mention pour les technologies d'assistance. `OnClick` exécute une action au clic en plus de la navigation, sans l'empêcher ; sans lui, aucun gestionnaire n'est attaché. Sans `Href`, le composant est une action : un `<button type="button">` clavier de même apparence (mêmes classes) qui n’exécute que `OnClick`. `StopPropagation` (faux par défaut) arrête la propagation du clic et de la touche vers les ancêtres : dans une cellule de `OmniDataGrid`, activer le lien ne déclenche plus `OnRowClick`. Il est explicite et non automatique, car le composant ne sait pas qu’il est dans une cellule. |
| `OmniImage` | Image responsive avec texte alternatif, chargement différé et dimensions natives optionnelles. |
| `OmniSkeleton` | État de chargement décoratif ou région `status` nommée, avec une à dix lignes. |
| `OmniStack` | Pile flex verticale ou horizontale (`Orientation`, un `OmniOrientation`) avec espacement, alignement et justification typés. `Wrap` (désactivé par défaut) fait passer les éléments à la ligne ; `Overflow` (`Scroll`, `Collapse`) garde au contraire une seule ligne et l'emporte sur `Wrap`. |
| `OmniRow` | Rangée flex des `OmniColumn`, avec espacement, alignement, justification et retour à la ligne typés. Hors colonnes, une `OmniStack` horizontale (`Wrap="true"` pour passer à la ligne) suffit. |
| `OmniColumn` | Colonne sur douze unités avec variantes responsive `SmallSpan`, `MediumSpan` et `LargeSpan`. |
| `OmniLayout` | Conteneur de page pleine largeur (en-tête, corps, barre latérale) ; la largeur du contenu se règle sur `OmniMain.ContentWidth`. |
| `OmniMain` | Landmark `main`, ciblable par un lien d'évitement grâce à `FocusTarget`. `ContentWidth` centre le contenu seul (`Wide`, 90rem, ou `Content`, 72rem) ; `Scrollable` en fait le conteneur de défilement de la page. |
| `OmniHeader` | Landmark `header`, avec position collante optionnelle définie dans la feuille statique. `Brand` (nom de l'application, en gras) et `BrandLogo` (logo en image, décoratif) ouvrent la barre ; `BrandHref` en fait un lien vers l'accueil ; `SidebarToggle` reçoit la bascule de barre latérale, que l'en-tête pose lui-même au bord, avant la marque, sur l'axe des icônes du rail. C'est la seule façon fiable de la placer : enveloppée dans un élément de l'application, sa marge intérieure la décalerait de l'axe ; ne pas envelopper la bascule ni la marque. Une bascule posée parmi les enfants reste dessinée au bord, comme avant. |
| `OmniFieldset` | Groupe de champs natif avec `legend` obligatoire et état désactivé ; `Collapsible` le replie avec l'élément natif `details`, déplié tant que `Expanded` vaut vrai (par défaut). `ExpandedChanged` (facultatif) rapporte l'état quand le lecteur ouvre ou ferme le groupe, ce qui permet `@bind-Expanded` : l'événement natif `toggle` est écouté par `omni-focus.js`, sans gestionnaire en ligne, et seulement si le paramètre a un délégué ; sans lui, le groupe est rendu et se comporte comme avant, sans script. |
| `OmniProgressBar` | Progression linéaire ou circulaire, déterminée ou indéterminée, avec valeurs ARIA. L'indéterminée linéaire glisse d'un mouvement continu, sans arrêt ni retour ; sans mouvement demandé, la piste se remplit à demi-teinte. `Segments` (`IReadOnlyList<OmniProgressSegment>?`, nul par défaut) empile plusieurs valeurs sur le même total `Maximum`, voir « Plusieurs valeurs sur un total » plus bas. |

Paramètres de `OmniText` : `ChildContent` (obligatoire) est le texte ; `Element` (`OmniTextElement` : `Span` par défaut, `Paragraph`, `Strong`, `Emphasis`, `Small`, `Title`, `Caption`) choisit l'élément dessiné ; `Title` (un `strong`) et `Caption` (un `small`) sont des blocs, pour un titre de section posé au-dessus d'une grille ou d'une liste et sa légende : les marges utilitaires (`omni-u-mb-sm`) s'y appliquent sans `omni-u-block` (un titre du plan de la page reste un `OmniHeading`) ; `Truncate` (faux par défaut) garde le texte sur une ligne, coupée d'une ellipse quand elle ne tient pas.

## Barre d'application

Les pièces de la barre supérieure de la maquette de PLAN-004 (`docs/plans/archive/serie-1/PLAN-004-maquette-themes.html`) sont dans le paquet, sans feuille de l'hôte :

- logo et nom : `OmniHeader.BrandLogo` et `OmniHeader.Brand` ;
- recherche : `OmniTextBox` avec `Icon` (voir `docs/form-components.md`) ;
- pastille de la cloche : `OmniButton.Indicator` pose un point du remplissage de danger au coin haut de fin du bouton, cerné de la surface (de l'accent sur le bandeau). Il est décoratif (`aria-hidden`) : ce qu'il signale va dans le nom accessible, par exemple `Label="Notifications, 3 non lues"` ;
- menu de l'application : `OmniAppMenu`, le même dans toutes les applications (utilisateur et rôle, lignes de l'application, langue, mode, thème, paramètres, version et déconnexion ; voir `docs/navigation-components.md`) ;
- avatar et menu de compte : `OmniProfileMenu` sans `SummaryContent`, avec `Initials` et `HeaderContent`, et ses `OmniMenuItem` avec `Icon` (voir `docs/selection-components.md`).

```razor
<OmniHeader Brand="Boutique" BrandLogo="img/logo.svg">
    <SidebarToggle>
        <OmniSidebarToggle Controls="menu" Open="open" OpenChanged="@(value => open = value)" Label="Menu" />
    </SidebarToggle>
    <ChildContent>
    <OmniTextBox Type="OmniTextBoxType.Search" aria-label="Rechercher" @bind-Value="search">
        <Icon><OmniIcon Name="OmniIconName.Search" /></Icon>
    </OmniTextBox>
    <OmniButton Variant="OmniButtonVariant.Ghost" Indicator="true" Label="Notifications, 3 non lues">
        <Icon><OmniIcon Name="OmniIconName.Bell" /></Icon>
    </OmniButton>
    <OmniProfileMenu Label="Compte de Camille Martin" Initials="CM">
        <HeaderContent><strong>Camille Martin</strong><span>Administrateur</span></HeaderContent>
        <ChildContent>
            <OmniMenuItem Href="/parametres">
                <Icon><OmniIcon Name="OmniIconName.Settings" /></Icon>
                <ChildContent>Paramètres</ChildContent>
            </OmniMenuItem>
        </ChildContent>
    </OmniProfileMenu>
    </ChildContent>
</OmniHeader>
```

La mise en page de la barre (où la recherche se place, l'écart entre les actions) reste celle de l'hôte.

## Icônes

Les tracés intégrés proviennent du poids `regular` de [Phosphor Icons](https://github.com/phosphor-icons/core) `2.1.1` (MIT), repris tels quels, sauf `ShieldX` : le jeu n'a pas de bouclier à croix, son tracé assemble le contour de `shield-check` et la croix de `x-circle`. Le paquet embarque un catalogue choisi : les tracés qu'il dessine lui-même et chaque icône que ses applications affichent, un tracé par valeur d'`OmniIconName`. Le catalogue complet n'est jamais distribué ; une application à qui il manque une icône l'ajoute au catalogue, par son nom : une valeur en fin d'`OmniIconName` et une ligne dans `src/OmniEurope.Blazor/Internal/PhosphorIcons.txt` (le nom, une tabulation, le tracé). Ce fichier est incorporé tel quel à l'assembly, en UTF-8, et le paquet le lit une fois, au premier rendu d'une icône.

Pour un tracé ponctuel, Phosphor ou non, le paramètre `Glyph` reste disponible.

```razor
@* Une icône du catalogue. *@
<OmniIcon Name="OmniIconName.Save" Label="Enregistrer" />

@* Un tracé ponctuel, ici une icône Phosphor absente du catalogue. *@
<OmniIcon Glyph="@Compass" Label="Boussole" />

@code {
    private static readonly OmniIconGlyph Compass = OmniIconGlyph.Phosphor(
        "M128,24A104,104,0,1,0,232,128,104.11,104.11,0,0,0,128,24Zm0,192a88,88,0,1,1,88-88A88.1,88.1,0,0,1,128,216Zm50.34-138.34a8,8,0,0,0-8.68-1.73l-56,24a8,8,0,0,0-4.2,4.2l-24,56a8,8,0,0,0,10.41,10.51l56-24a8,8,0,0,0,4.2-4.2l24-56A8,8,0,0,0,178.34,77.66ZM140,140l-33.42,14.32L120.9,120.9,154.32,106.6Z");
}
```

`OmniIconGlyph` n'accepte que de la donnée de tracé SVG et rejette tout le reste : un glyphe porte un contour, pas du balisage. `OmniIconGlyph.Phosphor` fixe la grille de 256 unités du jeu ; le constructeur accepte une autre grille carrée.

Mesure du surcoût des onze tracés Phosphor, publication WebAssembly identique avant et après : **+6656 octets bruts, +1392 octets une fois compressés en brotli**, soit +0,9 % de l'assembly livré. Passage du catalogue à 86 icônes, `OmniEurope.Blazor.dll` en Release avant et après (2026-09-13) : **+57 856 octets bruts, +11 318 octets en brotli** (niveau maximal), soit +5,9 % de l'assembly compressé. Passage à 162 icônes (2026-09-14) : l'assembly Release mesuré par `eng/Test-Budgets.ps1` passe de 778 240 à 839 168 octets bruts, **+60 928 octets** ; la taille brotli n'a pas été mesurée à cette étape. Passage à 170 icônes (2026-09-14) : huit tracés de plus ; `OmniEurope.Blazor.dll` de `bin/Release` à 966 144 octets bruts, mesure qui inclut tout ce qui a été fusionné depuis l'étape précédente et ne s'y compare donc pas. Une garde de test échoue si le nombre de tracés intégrés diffère de celui des valeurs d'`OmniIconName`, afin qu'un import massif du catalogue ne passe pas inaperçu. Passage à 232 icônes (2026-09-27) : vingt-neuf tracés de lecture audio pour une application cliente, valeurs ajoutées en fin d'`OmniIconName`. Passage à 243 icônes (2026-09-27) : onze tracés de plus pour une application cliente, en fin d’`OmniIconName`. Passage à 246 icônes (2026-10-01) : `FileMd`, `FileCsv` et `FileXls`, les icônes de format de la barre d'export d'`OmniDataGrid` (recette R2-009). Catalogue sorti du code (2026-09-30, PLAN-010) : écrits en littéraux C#, les tracés coûtaient deux octets par caractère (UTF-16) ; en ressource UTF-8, `OmniEurope.Blazor.dll` en Release passe de 2 031 104 à 1 900 544 octets bruts avec le lot 2 (attributs de nullabilité réduits, −42 496 octets mesurés à part), soit **−88 064 octets** pour le catalogue. Une ressource compressée en Deflate gagnait 63 000 octets bruts de plus, mais sa lecture charge `System.IO.Compression` dans une application WebAssembly (+11 264 octets en brotli) et l'assembly compressé en brotli, ce que télécharge le navigateur, n'y gagnait que 7 407 octets : au total le téléchargement grossissait. La ressource reste donc non compressée ; `OmniEurope.Blazor.wasm` publié passe de 510 061 à 500 585 octets en brotli, lot 2 compris.

## Thèmes, palettes et densité

Un **thème** décide la forme : arrondis, épaisseur et couleur relative des bordures, ombres et lueurs, polices (piles système ou polices web servies par le paquet, voir le réglage Police), dessin des boutons, des cartes et des titres, et l'effet d'appui des boutons. Il n'écrit aucune couleur en dur : une bordure ou une lueur colorée se dit par rapport à un jeton (`var(--omni-color-accent)`, `color-mix(...)`), si bien qu'elle suit n'importe quelle palette. Une **palette** décide les couleurs : accent (et accent sombre), succès, information, avertissement, danger, surface et texte des deux modes. La fabrique du paquet en dérive les jetons de chaque mode et les déplace jusqu'aux ratios WCAG.

Toute palette peint tout thème : quinze thèmes par quinze palettes, deux cent vingt-cinq combinaisons, quatre cent cinquante jeux de jetons avec les deux modes. Ces nombres ne sont pas figés : les tests et les sondes lisent le catalogue, et un thème ou une palette de plus n'en casse aucun.

Les noms des thèmes, des palettes, des fonds et des polices du catalogue restent en français dans toutes les langues : ce sont les clés des préférences et de l'instantané de démarrage. Leurs descriptions (`Description` d'`OmniThemePreset`, `OmniThemePalette`, `OmniThemeBackdrop` et `OmniThemeFont`) sont des textes du paquet, traduits dans les 24 langues (clés `ThemeDescription*`, `PaletteDescription*`, `BackdropDescription*` et `FontDescription*` d'`AppStrings`) et lus dans la culture d'interface courante à chaque lecture de la propriété, si bien que les entrées partagées du catalogue suivent la langue de chaque circuit. Un preset combiné par `With` garde la description traduite de son thème. Une description écrite par l'hôte, au constructeur ou par `with { Description = ... }`, est la sienne et n'est jamais remplacée. `AddOmniEuropeTextOverrides` ne s'applique pas à ces descriptions : elles se lisent dans les ressources du paquet, sans passer par le localiseur.

| Thème | Signature de forme | Palette par défaut |
|---|---|---|
| Essentiel | Un seul arrondi de 2,5 px partout, bordure de 1 px, élévation discrète, sans empattement, titres en 600 | Essentiel |
| Ardoise | Angles vifs, aucune ombre (cartes, boutons, alertes), boutons et titres en capitales espacées | Océan |
| Galet | Boutons pilule ombrés par-dessous et posés sur une ombre diffuse, grandes cartes sans bordure, liseré et ombre diffuse neutres, police arrondie | Forêt |
| Halo | Grandes rondeurs, boutons pilule, liseré et halo des cartes tirés de l'accent, bordure teintée | Lavande |
| Néon | Rayon court, lueurs d'accent resserrées en clair et larges en sombre, bordure à 45 % d'accent, capitales très espacées | Électrique |
| Papier | Angles vifs, filets de 2 px couleur du texte, aucune ombre (cartes, boutons, alertes), empattements | Or ancien |
| Rétro | Contours de 2 px, ombres dures décalées sans flou jusque sous les alertes pleines, capitales grasses | Braise |
| Octet | Angles vifs, cadres en escalier (cartes, boutons, alertes pleines), police d'écran, titres console en capitales | Mono |
| Nénuphar | Coins asymétriques en feuille, lueur douce d'accent, cartes sans bordure | Lagune |
| Velours | Cartes réchauffées par l'accent, reflet en haut et ombre profonde, boutons en coussin (éclairés dessus, ombrés dessous), titres à empattements | Prune |
| Relief | Néomorphisme : surfaces de la couleur de la page, paire d’ombres douces claire en haut à gauche et sombre en bas à droite, appui et champs en creux, police arrondie | Nuage |
| Givre | Verre dépoli : grandes taches pastel peintes par la portée sous le contenu, qui dérivent lentement, cartes dépolies (flou et saturation) à liseré clair, barre du haut et menu latéral en verre, calques flottants et voile de dialogue floutés, boutons pilule | Opale |
| Aplat | Design plat : aucune ombre ni dégradé, cartes pleines sans bordure, boutons pilule, appui qui ne fait que foncer, police géométrique | Pastel |
| Épure | Minimalisme : angles vifs, filets fins, aucune ombre, action principale à l’encre, très grands titres en 800, Inter | Encre |
| Trou noir | Les deux modes, le même trou lentillé derrière la page dont le disque d'accrétion tourne lentement (shader WebGL) : en sombre, page noire (noir pur avec Horizon) et disque de lumière, blanc au bord intérieur puis couleur d'accent, boutons qui luisent de l'accent ; en clair, page claire et le même disque à l'encre, couleurs inversées. Cartes à peine voilées fermées par un filet fin, police géométrique | Horizon |

| Palette | Accent clair | Allure |
|---|---|---|
| Essentiel | `#4340d2` | Indigo dans les deux modes, sévérités franches |
| Océan | `#0b63ce` | Bleu franc sur fond d'écume, nuit marine en sombre |
| Forêt | `#2f6f4f` | Vert sapin sur fond de mousse, sous-bois en sombre |
| Lavande | `#7c5cbf` | Violet lavande sur blanc lilas, nuit mauve en sombre |
| Électrique | `#008c9e` | Cyan électrique et violet, nuit d'encre en sombre |
| Or ancien | `#8a6a1c` | Or bruni sur papier crème, brun chaud en sombre |
| Braise | `#c2410c` | Orange braise sur fond pêche, rougeoiement en sombre |
| Mono | `#000000` | Noir et blanc purs, seules les sévérités en couleur |
| Lagune | `#0e8a7a` | Turquoise de lagune, bleu-vert profond en sombre |
| Prune | `#7b2d6e` | Prune et rose, velours sombre en sombre |
| Nuage | `#2f6bff` | Bleu vif sur gris nuage, anthracite en sombre, rouge orangé en alerte |
| Opale | `#4f46e5` | Indigo franc sur blanc nacré, ciel, menthe et pêche en sévérités, nuit bleutée en sombre |
| Pastel | `#b04fd0` | Lilas et rose sur blanc, bleu marine en sombre, ciel en information |
| Encre | `#27466f` | Encre noire sur blanc cassé, un seul bleu d’encre discret |
| Horizon | `#d9660b` | Ambre d'accrétion sur blanc pur, noir absolu en sombre |

### Combiner un thème et une palette

`OmniThemePresets.All` donne les quinze thèmes, chacun peint de sa palette par défaut, Essentiel en premier ; `OmniThemePalettes.All` donne les quinze palettes. Sur une `OmniThemeScope` :

- `Preset` seul : le thème avec sa palette par défaut ;
- `Preset` et `Palette` : la forme du thème, les couleurs de la palette ;
- `Palette` seule : les couleurs de la palette sur la forme livrée ;
- ni l'un ni l'autre : l'apparence livrée, sans aucun jeton peint (le script n'est chargé, en mode `System`, que pour résoudre le mode, voir plus bas).

`OmniThemePreset.With(palette)` fait la même combinaison en code : les jetons de la palette, puis `Shape` (la forme, posée sur les deux modes), puis `DarkShape` (les réglages propres au sombre, posés sur le seul mode sombre ; Galet, Halo, Néon, Papier, Nénuphar, Velours, Relief, Givre et Trou noir y relèvent leurs cartes, leurs ombres ou leurs lueurs, et Aplat rapproche ses aplats clairs du texte clair ; Essentiel, Ardoise, Rétro, Octet et Épure n’en ont pas). Le nom et la description restent ceux du thème. Un preset écrit à la main (`new OmniThemePreset(nom, description, clair, sombre)`) a une `Shape` et une `DarkShape` vides.

```razor
<OmniThemeScope Appearance="OmniAppearance.System"
                Preset="@Halo"
                Palette="@Braise"
                Density="OmniDensity.Compact">
    ...
</OmniThemeScope>

@code {
    private static readonly OmniThemePreset Halo = OmniThemePresets.All.Single(theme => theme.Name == "Halo");
    private static readonly OmniThemePalette Braise = OmniThemePalettes.All.Single(palette => palette.Name == "Braise");

    // Même combinaison, calculée une fois : Preset="@HaloBraise", sans Palette.
    private static readonly OmniThemePreset HaloBraise = Halo.With(Braise);
}
```

Le thème ne repeint que sa portée. Les valeurs sont des surcharges des variables de la feuille, écrites par le CSSOM (`omni-theme.js`), jamais par un attribut `style` ; le mode suit `Appearance`, et `System` suit le réglage du système quand il change. Sous un thème marqué `OmniThemePreset.DarkOnly` (aucun thème du catalogue ne l'est depuis 1.7.0 ; un hôte peut en composer un), la portée peint toujours sa moitié sombre, quel que soit `Appearance`, et le choix du mode d'`OmniAppearanceSettings` et d'`OmniAppMenu` est figé sur Sombre avec la mention « Ce thème est toujours sombre ». Les variables de forme (`--omni-button-*`, `--omni-card-*`, `--omni-heading-*`, `--omni-border-width`) valent par défaut l'apparence livrée : une application peut aussi les redéfinir elle-même.

### Liseré des cartes (`--omni-card-border-width`)

L'épaisseur du liseré des cartes est un crochet de forme public, qu'une application règle sans composant ni paramètre. Non réglé, il vaut `--omni-border-width` (1 px) ; `0` retire le liseré. Six thèmes du catalogue le posent déjà à `0` (Galet, Octet, Nénuphar, Velours, Relief, Aplat, qui dessinent leurs surfaces sans cadre) : le jeton est donc le liseré des **surfaces cadrées comme une carte**, pas celui de la seule `OmniCard`.

```css
/* Feuille de l'application, après celle du paquet. */
:root,
[data-omni-theme] {
    --omni-card-border-width: 0;
}
```

- **Où le poser.** Chaque portée de thème (`[data-omni-theme]`, donc `OmniThemeScope`) remet le jeton à `initial` : une règle sur `:root` seule ne passe pas la première portée, d'où le sélecteur double ci-dessus (écrit après la feuille du paquet, à spécificité égale). Pour ne retirer le liseré qu'autour d'une partie de la page, la règle va sur une classe de l'hôte posée sur un ancêtre des cartes (`.page-sans-liseré { --omni-card-border-width: 0; }`), sans portée de thème entre elle et les cartes. Un thème qui pose lui-même une largeur l'emporte sur la feuille de l'application, puisqu'il l'écrit par le CSSOM sur sa portée.
- **Ce qui change.** Les surfaces qui lisent le jeton : `OmniCard` (et les rubriques de réglages, qui en sont une), `OmniAccordion`, le calendrier des sélecteurs de date, le cadre et la fenêtre de défilement de `OmniDataGrid`, `OmniSpreadsheet` (fenêtre de défilement et barre de formule), le corps de `OmniGantt`, les éditeurs `OmniHtmlEditor` et `OmniCodeEditor`, `OmniDiffViewer` et les fichiers d'`OmniUnifiedDiff`, le cadre et les propriétés d'`OmniMindMap`, `OmniLogViewer`, `OmniCodeBlock`, `OmniCodeViewer`, les cartes d'`OmniKanban` et les éléments d'`OmniSortableList`. Une application qui veut des cartes sans liseré mais des grilles cadrées pose le jeton à `0`, puis le redonne à ces surfaces (`.omni-data-grid__frame, .omni-data-grid__viewport { --omni-card-border-width: 1px; }`) : chacune lit le jeton sur son propre élément.
- **Ce qui ne change pas.** Les tuiles (`OmniSettingsTile`, `OmniStatTile`, `OmniNavTile`, `OmniFactTile`), les champs, les fichiers déposés, l'en-tête, les menus et les infobulles gardent leur liseré : ils lisent `--omni-border-width`, et la couleur `--omni-card-border-color`, partagée par toutes ces surfaces, reste un jeton de thème qu'on ne règle pas pour retirer un cadre. Pour les tuiles de réglages, `OmniSettingsSection.Flat` (voir [layout-components.md](layout-components.md)) retire le cadre.
- **Garde.** `CardBorderWidthHookTests` fixe la liste des règles de la feuille qui lisent le jeton : en ajouter une exige de mettre cette liste et cette section à jour.

### Mode résolu

`data-omni-theme` garde la valeur demandée (`light`, `dark` ou `system`). La portée porte en plus `data-omni-theme-resolved`, toujours `light` ou `dark` : le mode réellement dessiné. En clair ou en sombre (et sous un thème `DarkOnly`, toujours `dark`), le balisage le rend directement ; en `System`, seul le navigateur connaît le réglage, si bien que `omni-theme.js` l'écrit après le rendu et le réécrit quand le réglage du système change. Une règle du site vise ainsi le mode dessiné sans recopier la préférence du système :

```css
[data-omni-theme-resolved="dark"] .app-logo { filter: invert(1); }
```

Une portée claire ou sombre sans thème, palette, police ni clé d'instantané, et qui ne suit pas `OmniAppearanceState` (au moins un paramètre d'apparence écrit), ne charge toujours aucun script ; une portée qui suit le système charge `omni-theme.js` pour ce seul attribut. Une portée qui suit l'état, le cas d'une portée posée sans paramètre d'apparence, charge en plus `omni-appearance.js` à son premier rendu pour la taille du texte et des contrôles (voir « Apparence portée par le paquet »).

### Peindre l'apparence avant Blazor

Le thème d'un site est porté entièrement par le paquet, première image comprise, sans aucune clé ni aucun script de l'application. Il suffit d'inclure `omni-boot.js` une fois dans le `head`, sans attribut :

```html
<head>
    <link rel="stylesheet" href="_content/OmniEurope.Blazor/omnieurope.blazor.css" />
    <script src="_content/OmniEurope.Blazor/omni-boot.js"></script>
</head>
```

**Chemin par défaut : le cache d'`OmniPreferences`** (décision du propriétaire du 2026-11-18). Le script lit la copie locale de l'apparence que `OmniPreferences` tient déjà (`localStorage`, entrée `omni:pref:<portée>:omni.appearance`, voir [preferences.md](preferences.md), « Copie d'amorçage ») et pose sur `<html>`, avant la première image : `data-omni-theme`, `data-omni-theme-resolved` (mode `System` résolu par le réglage du système), `data-omni-density`, `data-omni-backdrop-motion`, `data-oe-text-size` et `data-oe-control-size`, plus les jetons de la moitié résolue (thème, palette, police, fond) et `data-omni-theme-boot`. L'écran de démarrage (hors de la racine Blazor) et la première page sont donc dessinés directement dans l'apparence enregistrée. La largeur du contenu n'est pas posée à la racine : `OmniMain` la lit de l'état à son premier rendu.

Les jetons ne sont pas recalculés : la portée la plus extérieure de la page (aucune portée autour d'elle), qu'elle suive `OmniAppearanceState` ou que son hôte la lie, range à chaque changement d'apparence, une fois la préférence lue, une copie de ce qu'elle a peint (même forme que l'instantané ci-dessous, plus `value`, la préférence pour laquelle elle a été dessinée) dans le membre `Boot` de cette même entrée. Une copie dessinée pour un autre aspect que celui de l'entrée (changé sur un autre poste depuis) est écartée : les attributs viennent alors de la préférence seule, sans les jetons du thème. Au démarrage, la copie peint aussi la portée la plus extérieure dès son insertion (si elle dessine la même moitié). Passation : dans l'appel qui peint ses jetons pour la première fois, ou quand elle range sa copie, la portée appelle `OmniBoot.handOverTheme(true)` ; `OmniBootSplash` appelle `OmniBoot.settleTheme()` en retirant l'écran de démarrage, si bien que la copie part au plus tard avec lui. Aucun jeton n'est en double une fois la portée en place.

Limite honnête : sur un **nouveau poste** (ou un navigateur vidé), rien n'est en local ; la première page s'affiche une fois dans l'apparence par défaut, puis dans celle de l'utilisateur dès que la préférence est lue (de la base pour un utilisateur connecté). Le chargement suivant est juste dès la première image. Sans `localStorage` (données de site bloquées, lecture qui lève), le script ne pose rien et la page démarre sans erreur dans l'apparence par défaut. Quand le navigateur tient les entrées de plusieurs utilisateurs, c'est la dernière dessinée ou changée qui est posée (celui qui se connecte ensuite voit cet aspect au premier affichage, puis le sien). Pour que la première image et la portée concordent, l'application rend sa portée avec les choix enregistrés dès son premier rendu (une portée qui suit l'état le fait d'elle-même ; un hôte qui lie la sienne attend la lecture, comme la mise en page de la vitrine).

**Ancienne forme, toujours honorée : les clés de l'hôte.** La portée qui peint l'application reçoit `SnapshotKey` : à chaque changement d'apparence, elle range dans `localStorage`, sous cette clé, un instantané de ce qu'elle a peint, et le script le rejoue quand il reçoit la même clé (`data-theme-snapshot-key`). Un instantané valide de l'hôte passe avant la copie du paquet ; illisible ou absent, la copie du paquet prend le relais. Les clés simples (`data-appearance-key`, `data-text-size-key`...) s'appliquent d'abord, puis la copie du paquet pose les mêmes attributs par-dessus.

```html
<head>
    <link rel="stylesheet" href="_content/OmniEurope.Blazor/omnieurope.blazor.css" />
    <script src="_content/OmniEurope.Blazor/omni-boot.js"
            data-theme-snapshot-key="mon-site:theme"></script>
</head>
```

```razor
<OmniThemeScope SnapshotKey="mon-site:theme" Appearance="@Appearance" Preset="@Preset"
                Palette="@Palette" Font="@Font" Density="@Density">
    ...
</OmniThemeScope>
```

Contrat de l'instantané (version 1), un objet JSON : `version` (1), `appearance` (`light`, `dark` ou `system`, la valeur de `data-omni-theme`), `density` (`compact`, `comfortable` ou `spacious`), `backdropMotion` (booléen), `light` et `dark` (les jetons des deux moitiés tels que la portée les pose, ou `null` sans thème, palette ni police), et, pour une portée qui suit `OmniAppearanceState` seulement, `textSize` et `controlSize` (niveaux 1 à 10, rejoués en `data-oe-text-size` et `data-oe-control-size` sur la racine). Les deux moitiés sont gardées : en `System`, le script de démarrage choisit celle du réglage du système au moment du chargement. Un instantané d'une autre version, illisible ou mal formé est ignoré ; seules les propriétés `--*` à valeur texte sont posées.

Au démarrage, la racine reçoit les attributs de la portée (`data-omni-theme`, `data-omni-theme-resolved`, `data-omni-density`, `data-omni-backdrop-motion`), les jetons de la moitié résolue et `data-omni-theme-boot`, sur lequel la feuille peint la page comme la portée se peint (fond de page ou surface, fond de thème, texte et police). Dès que Blazor rend la portée (repérée par `data-omni-theme-snapshot`, la même clé), les mêmes jetons y sont posés, si elle dessine la même moitié : sa première image est déjà l'apparence enregistrée. En `System`, la copie suit un changement du réglage du système jusqu'à la passation. Le fond animé de Trou noir (WebGL) ne se dessine qu'une fois la portée active ; son fond CSS de repli s'affiche d'ici là.

Passation : dans l'appel qui la peint pour la première fois, la portée appelle `OmniBoot.handOverTheme()`. La copie quitte aussitôt la portée, puis la racine dès qu'aucun élément ne correspond au sélecteur `data-theme-hold` (par défaut `.omni-boot-splash`, l'écran de démarrage du paquet, peint aux couleurs de la copie jusqu'à son retrait ; une valeur vide libère tout de suite ; un site qui a son propre écran donne son sélecteur, par exemple `data-theme-hold="#app-splash"`). Les jetons de la racine sont retirés, `data-omni-theme-boot` aussi, et chaque attribut posé reprend sa valeur d'avant, sauf si quelque chose d'autre l'a changé entre-temps. `OmniBoot.releaseTheme()` libère tout immédiatement. Aucun jeton n'est donc en double sur la racine une fois la portée en place.

Pour que la première image et la portée concordent, le site rend la portée avec les choix enregistrés dès son premier rendu : une portée rendue d'abord avec les valeurs par défaut prend la main avec celles-ci, et écrit un instantané par défaut jusqu'au chargement des choix. Sans `data-theme-snapshot-key` ni `SnapshotKey`, rien ne change. `omni-boot.js` lit aussi, sur les clés que l'hôte nomme, la taille du texte et la taille des contrôles (`data-text-size-key`, `data-control-size-key`, niveau 1 à 10), posées comme `omni-appearance.js` les pose et laissées en place.

Preuves : `tests/js/boot.test.mjs` (lecture du cache et de l'instantané, valeurs mal formées, plusieurs utilisateurs, passation, stockage qui lève, aucune écriture), `tests/js/preferences.test.mjs` (copie gardée dans l'entrée, jamais rendue à .NET), `ThemeScopeBootSnapshotTests` et `ThemeScopeBootCopyTests` (bUnit : instantané, copie de la portée la plus extérieure, passation, contrat partagé entre les scripts et la feuille), et la partie `boot` de la sonde des scripts (vitrine réelle : chaque image peinte de l'écran de démarrage et de la première page relevée dès la première, voir [testing.md](testing.md)).

### Relief, Givre, Aplat, Épure et Trou noir

Les quatre premiers reprennent l'esprit de quatre styles d'interface (néomorphisme, verre dépoli, design plat, minimalisme), redessinés avec les jetons du paquet ; Trou noir est une page noire qu'éclaire un disque d'accrétion aux couleurs de l'accent.

Relief, Givre et Aplat sont marqués **contraste non garanti** (décision du propriétaire du 2026-09-28) : leur style prime sur les seuils de contraste. La raison est déclarée dans le catalogue (`ThemeDefinition.ContrastWaiver`) et exposée par `OmniThemePreset.ContrastWaiver`, que la vitrine affiche sous l'aperçu. Ces thèmes restent mesurés : `ThemeContrastMatrixTests` écrit leurs écarts dans la sortie du test au lieu d'échouer, et la sonde de contraste les compte sous `acceptedContrastWaiver`. Seul l'anneau de focus n'est jamais couvert : il reste plein et à 3:1 au moins dans tous les thèmes et avec toutes les palettes (`ThemePaletteTests`). Le texte et la bordure d'un contrôle focalisé suivent la dérogation comme les autres états (décision du 2026-09-28). La liste des thèmes marqués est figée dans le test : en marquer un de plus est une modification délibérée, et l'apparence livrée (Essentiel) ne peut pas l'être. Une application qui doit garantir les contrastes choisit un thème non marqué. Épure et Trou noir gardent les garanties complètes.

Ils lisent quatorze crochets de la feuille, neutres pour tout autre thème et remis à zéro sur chaque portée (`[data-omni-theme]`) pour qu'une portée imbriquée ne les hérite pas :

- `--omni-backdrop` : calques d'image peints par la portée derrière tout son contenu, fixés à la fenêtre (`none` par défaut). Givre y pose quatre très grandes taches en dégradés radiaux sans cœur dur, dimensionnées sur la fenêtre pour se recouvrir sous le contenu : `--omni-backdrop-middle` (l'accent), `--omni-backdrop-start` (l'information), `--omni-backdrop-end` (le succès) et la lueur `--omni-backdrop-glow` (l'avertissement en clair, le danger en sombre), sur un fond qui glisse de la page vers l'information. Trou noir y pose, pour un navigateur sans WebGL, l'horizon à la couleur de la page, un anneau de photons fin (`--omni-backdrop-disk`, 9 % du texte) et un halo (`--omni-backdrop-halo`, 2 % du texte), en haut à droite, là où le shader dessine le trou. Les contrôles de contraste mesurent chaque arrêt `--omni-backdrop-*` que le fond nomme ;
- `--omni-scope-motion` : l'animation de ce fond (`none` par défaut), décrite sous « Fond animé » ;
- `--omni-scope-canvas` : un fond qu'un arrière-plan CSS ne sait pas dessiner (`none` par défaut) ; Trou noir y pose `black-hole` (et `white-hole` en clair), Étoiles `pixel-stars`, et la portée rend alors sous son contenu un `canvas` (`omni-theme-scope__canvas`) que dessine `omni-black-hole.js` (WebGL) ou `omni-pixel-stars.js` (canvas 2D), le fond CSS restant visible sans canvas ;
- `--omni-shell-background` : fond de la barre du haut (`.omni-header`) et du menu latéral (`.omni-sidebar__panel`), repli sur la surface de la page. Givre y pose un verre translucide, si bien que le champ de couleur court d'un bord à l'autre ; la barre et le menu portent alors le même dépoli que les cartes (un `::before` en `z-index: -1` qui applique `--omni-card-filter`), et un thème qui pose ce crochet pose donc aussi `--omni-card-filter`. Un menu latéral ouvert en surimpression, hors de ce dépoli, prend le verre dense du dialogue (`--omni-dialog-background`) ;
- `--omni-card-filter` et `--omni-scope-isolation` : le dépoli des cartes, en un seul crochet (`none` et `auto` par défaut). Toute surface peinte du fond de carte (carte, tuile de statistique, tuile de réglage, ligne d'apparence, carte à choisir, fichier d'un envoi) est positionnée et porte un pseudo-élément `::before` étiré sous elle, en `z-index: -1`, qui applique `--omni-card-filter` en `backdrop-filter` ; Givre y pose son givre et fait de la portée un contexte d'empilement (`--omni-scope-isolation: isolate`). Le pseudo-élément floute et sature le fond, et la carte pose par-dessus son remplissage translucide, son liseré et son reflet. Le filtre n'est jamais posé sur la carte, qui deviendrait le bloc conteneur des infobulles, menus et popovers fixes qu'elle contient, et la carte ne crée pas de contexte d'empilement, si bien que ses popovers passent toujours au-dessus des cartes suivantes ;
- `--omni-input-shadow` : ombre des champs (`.omni-input`, `.omni-password`), gardée sous l'anneau de focus ; Relief y creuse ses champs ;
- `--omni-input-border-color` et `--omni-input-background` : bordure et fond des mêmes champs (la bordure et la surface de la palette par défaut) ; Relief efface la bordure, Givre rend le fond translucide ;
- `--omni-grid-background` : fond du cadre d'une grille, repli sur `--omni-card-background` ; Aplat y garde la surface de la page, Givre un verre plus dense que ses cartes, lu ligne à ligne ;
- `--omni-alert-shadow` : ombre d'une alerte pleine, repli sur le relief et la lueur colorée du paquet. Une alerte pleine prend la forme de son thème : Ardoise, Papier, Aplat et Épure, dessinés sans ombre, l'effacent ; Rétro y met son ombre dure décalée et Octet son cadre en escalier. Le rayon suit la même règle par `--omni-alert-radius` (jeton de forme, 2,5 px livré) : tout thème qui arrondit ses cartes d'au moins 0,5 rem, ou qui a des angles vifs, pose le rayon de ses alertes (`ThemeFieldMotionTests`) ;
- `--omni-alert-fill-opacity` : part du remplissage d'une alerte pleine (100 % par défaut) ; Givre la ramène à 82 %, si bien que le fond se devine à travers l'alerte, verre teinté sous un liseré clair ;
- `--omni-scrim-filter` : filtre du voile d'un dialogue (`.omni-overlay`, `none` par défaut) ; le voile couvre toute la fenêtre, un filtre n'y déplace donc aucun descendant fixe ; Givre y floute la page sous un voile clair (`--omni-color-overlay` à 22 % de noir en clair) ;
- `--omni-dialog-background` : fond du dialogue, repli sur `--omni-card-background` ; Givre, dont les cartes sont translucides, lui donne un verre dense posé sur le voile flouté, et Aplat, dont les cartes sont un aplat de couleur, lui rend la surface de la page. Une fenêtre non modale n'a pas de voile sous elle : son fond est posé sur la surface opaque de la page, pour que la page ne se lise pas à travers.

Sans `backdrop-filter`, un calque flottant translucide retombe sur la surface opaque (`@supports not`).

#### Fonds (`OmniThemeBackdrop`)

Le fond dessiné derrière la page est un réglage d'apparence, comme la palette (recette R1-2, décisions du propriétaire du 2026-11-12). `OmniThemeBackdrops.All` est le catalogue : `OmniThemeBackdrops.None` (« Aucun », la page unie) d'abord, puis Givre (les taches pastel en orbite), Trou noir (le disque d'accrétion), Quadrillage, Ricochets, Bokeh, Horizon, Aquarelle, Rayons et Étoiles (voir la liste plus bas), Nénuphar (reflets de l'eau et feuilles à la dérive), Velours (un reflet moiré sur un drapé), Relief (des courbes de niveau qui ondulent), Aplat (des formes pastel façon Memphis qui flottent) et Épure (une trame de points qui pulse doucement). Chaque thème a son fond par défaut, `OmniThemePresets.DefaultBackdropFor` (recette R1-3, validation du propriétaire du 2026-11-12) : Givre, Trou noir, Nénuphar, Velours, Relief, Aplat et Épure le leur, Ardoise Quadrillage, Galet Ricochets, Halo Bokeh, Néon Horizon, Papier Aquarelle, Rétro Rayons et Octet Étoiles ; Essentiel est sur « Aucun ». Tous les thèmes proposent tous les fonds, Essentiel compris (décision du propriétaire du 2026-11-12, qui remplace celle de R1-2 où Essentiel n'en proposait aucun) : `OmniThemePresets.BackdropsFor` rend le catalogue entier, et « Aucun » reste le défaut d'Essentiel, suffixé « (défaut) » dans la liste. Un thème du catalogue porte les jetons de son fond (`OmniThemePreset.Backdrop`), si bien que son rendu par défaut est celui d'avant ; `OmniThemePreset.With(OmniThemeBackdrop)` retire les jetons du fond porté puis pose ceux de l'autre, et `OmniThemeScope.Backdrop` (nul : le fond du thème) le fait pour la portée. Sous « Aucun », le thème garde tout le reste de sa forme (le dépoli de Givre, la page profonde de Trou noir) sur la page unie. Sans thème choisi (`Preset` nul, « Essentiel (défaut) »), la portée dessine quand même le fond choisi : elle n'écrit alors que les jetons de ce fond, si bien que le thème par défaut reste celui de la feuille de styles, avec les surcharges de jetons de l'hôte.

La fenêtre de l'apparence montre la ligne « Fond » quand l'hôte lie `BackdropChanged` (`OmniAppearanceSettings` la transmet) : une liste du catalogue, le fond du thème suffixé « (défaut) » comme les palettes, « Aucun » traduit dans les 24 langues, et le bouton « Défaut ». L'interrupteur « Animation » a sa propre ligne sous celle du fond. Un nouveau thème remet le fond à celui du thème (`null`), comme la palette et la police ; « Tout réinitialiser » aussi. Le choix est gardé par nom dans la préférence (`backdrop`, `OmniAppearanceState.Backdrop`, `SetBackdropAsync`) ; un nom absent ou inconnu garde le fond du thème. L'instantané de démarrage (`SnapshotKey`) rejoue les jetons peints, fond compris.

Les sept fonds de la recette R1-3, chacun le fond par défaut de son thème. Tous se meuvent par le seul mécanisme de la portée (`--omni-scope-motion`), donc l'interrupteur « Animation » et `prefers-reduced-motion` les figent ; tous sont tirés des jetons de la palette et teintés au plus de ce que les seuils de lisibilité admettent (voir plus bas) :

- Quadrillage (Ardoise) : une grille d'architecte, un filet de 1 px tous les 24 px et un plus marqué tous les 96 px, qui glisse en diagonale, un grand carreau en 90 s. CSS seul : quatre dégradés linéaires répétés dont le premier arrêt est décalé par `--omni-scope-sweep`.
- Ricochets (Galet) : trois galets qui ricochent, chacun envoyant des ondes concentriques (l'information, l'accent pour le troisième) qui s'élargissent et s'effacent, un pas d'écart par cycle de 90 s. CSS seul : un dégradé radial par galet, dont les anneaux lisent `--omni-scope-sweep` pour leur rayon et leur force (nulle à la naissance et à la fin, sans à-coup).
- Bokeh (Halo) : huit disques de lumière flous (accent, information, succès, avertissement) qui respirent et dérivent sur de petites orbites, un cycle de 120 s. CSS seul : des dégradés radiaux dont la position et le rayon lisent `--omni-scope-turn` par multiples entiers.
- Horizon (Néon) : une grille synthwave en perspective qui file vers un horizon lumineux, une rangée par seconde, un cycle de 90 s. CSS seul : l'éventail des verticales est un dégradé conique répété qui converge à l'horizon, les quatorze horizontales sont placées en fonction du carré de leur profondeur et glissent avec `--omni-scope-sweep`, une brume de la couleur de la page cache l'éventail au-dessus de l'horizon et fond la grille dedans. Un arrière-plan n'a pas de perspective : celle-ci est dessinée, pas projetée.
- Aquarelle (Papier) : quatre taches d'encre qui s'étalent comme de l'aquarelle, nées petites et pâles, élargies puis effacées, décalées d'un quart de cycle (120 s). CSS seul : des paires d'ellipses de dégradés radiaux dont la taille et la force suivent `--omni-scope-sweep` ramené à leur phase (`mod()`), la force valant sin(pi p).
- Rayons (Rétro) : les rayons d'un soleil des années soixante-dix, vingt-quatre secteurs de l'accent autour d'un disque chaud, qui s'effacent avant les bords et tournent d'un tour en 120 s. CSS seul : un dégradé conique répété dont l'angle de départ est `--omni-scope-turn`.
- Étoiles (Octet) : des étoiles en pixels (carrés de 2 px) qui scintillent par paliers et défilent en trois couches de vitesses différentes, vers le bas et la gauche (parallaxe). Un arrière-plan ne sait pas dessiner des carrés alignés sur une grille ni un scintillement propre à chaque étoile : un canvas 2D (`omni-pixel-stars.js`, 30 images par seconde, en pause quand la page est cachée, une image si le mouvement est coupé) les dessine aux couleurs de deux arrêts du fond CSS (`--omni-backdrop-star`, `--omni-backdrop-spark`) et jamais plus claires ; sans canvas, quelques étoiles fixes en CSS.

Ajouter un fond :

1. un fichier `src/OmniEurope.Blazor/Internal/Theming/Backdrops/<Nom>Backdrop.cs` qui expose un `BackdropDefinition` : le nom (en français, jamais traduit, comme les noms de thème : c'est la clé de la préférence), la clé de ressource de sa description (`BackdropDescription<Nom>`, ajoutée à `AppStrings.resx` et à ses 23 traductions), les jetons des deux modes (`Shape`) et ceux du seul mode sombre (`DarkShape`) ;
2. une ligne dans `BackdropCatalog.All`, puis, pour le thème qui le porte par défaut, `DefaultBackdrop: "<Nom>"` dans `ThemeCatalog`. Rien d'autre : la fenêtre, la préférence, l'instantané et la vitrine le prennent du catalogue ;
3. le dessin : `--omni-backdrop` (calques d'image, fixés à la fenêtre par la portée) et ses arrêts `--omni-backdrop-*`, que les contrôles de contraste mesurent. Les couleurs viennent des jetons de la palette (`var(--omni-color-*)`, `color-mix`), jamais d'une couleur écrite, hors le noir et le blanc neutres. Une règle que les jetons ne savent pas porter (des `@keyframes` propres) va dans une feuille de `src/OmniEurope.Blazor/Styles/` ;
4. le mouvement : `--omni-scope-motion: omni-scope-turn <N>s linear infinite` (jamais moins d'une minute) et `var(--omni-scope-turn)` (un angle, 0 à 360 degrés par cycle) ou `var(--omni-scope-sweep)` (un nombre, 0 à 1 par cycle, pour ce qui glisse ou s'étale) lus dans `--omni-backdrop` (ou, pour des formes posées en tuiles, dans `--omni-scope-backdrop-position`), de façon que le fond de la fin du cycle soit celui du début (multiples entiers de l'angle, décalage d'une période entière, force nulle aux deux bouts). L'interrupteur « Animation » (`data-omni-backdrop-motion="off"`) et `prefers-reduced-motion: reduce` figent alors le fond sans autre code ; un fond immobile ne pose pas `--omni-scope-motion`, et l'interrupteur ne s'affiche pas ;
5. un fond sur un canvas : `--omni-scope-canvas: <genre>` dans les jetons et `CanvasScript` (le chemin interne d'un module de script du paquet) dans la définition. Le module exporte `start(canvas, scope, motion)` (rend `true` s'il dessine), `refresh(canvas)`, `stop(canvas)` et `sweep()`, lit ses couleurs dans les jetons calculés de la portée, ne dessine qu'une image quand `motion` vaut `false` ou que le mouvement est réduit, et ne touche le DOM que par l'API du canvas et le CSSOM (CSP stricte : aucun attribut `style`, aucune feuille injectée, aucun script en ligne). Le fond CSS reste le repli sans canvas (sans WebGL pour Trou noir) ; la portée s'isole tant que le canvas dessine.

Un fond fait de formes ou de trames donne à chaque calque de `--omni-backdrop` sa propre tuile par trois listes à une entrée par calque : `--omni-scope-backdrop-size`, `--omni-scope-backdrop-position` (qui peut lire l'angle, donc enregistrée non héritée comme `--omni-backdrop`) et `--omni-scope-backdrop-repeat`. La portée les lit dans `background-size`, `background-position` et `background-repeat` (`auto`, `0% 0%` et `repeat` sans eux, le dessin de Givre et de Trou noir est inchangé) ; Aplat pose une tuile par forme, sans répétition, qui flotte sur sa propre orbite, Épure la maille de ses deux trames de points.

Chaque couple thème et fond est mesuré par `ThemeContrastMatrixTests.Text_reads_on_every_stop_of_every_backdrop_under_every_theme` : chaque thème, Essentiel compris, sur chaque fond, avec chaque palette, en clair et en sombre. Le texte, le texte atténué et l'accent soutenu doivent y lire à 4,5:1 sur chaque arrêt et sur la carte posée dessus, sauf sous un thème marqué « contraste non garanti » ou pour le fond d'un thème marqué (Givre, Relief, Aplat), dont les arrêts sont le style marqué lui-même ; un fond qui échoue se corrige par un champ plus clair, jamais par un seuil plus bas. C'est ce qui borne la teinte des fonds : au plus 9 % de l'accent en clair et 13 % en sombre, par exemple. Le cadre (la bordure à 1,7:1 au moins sur l'arrêt, le badge neutre plein sur la carte) est mesuré aussi, mais écrit dans la sortie du test comme écart accepté en attendant la décision du propriétaire : les bordures des palettes sont à peine au-dessus du seuil sur la page (palette Essentiel, surface blanche, en clair : 1,71), si bien que toute teinte visible les passe dessous. Seul Trou noir sur son propre fond garde ce contrôle strict.

#### Fond animé

Tous les fonds dessinés bougent (décision du propriétaire du 2026-09-30 pour Givre et Trou noir, étendue aux douze fonds de la recette R1-3 le 2026-11-12, figée dans `ThemeFieldMotionTests` pour les thèmes sur leur propre fond : un thème sans fond ne bouge pas). Le mouvement des fonds CSS est en CSS pur, sans script ; celui d'Étoiles est dessiné par `omni-pixel-stars.js` (canvas 2D, voir sa description) ; celui de Trou noir est dessiné par `omni-black-hole.js` (WebGL, 30 images par seconde, en pause quand la page est cachée, une seule image si `BackdropMotion` est coupé ou si le mouvement est réduit, réglage suivi quand il change ; un WebGL que le navigateur signale lent, rendu en logiciel, garde le fond CSS, et trois images de suite espacées de plus de 100 ms font passer à l'image fixe). Pour le fond CSS :

- la feuille enregistre un angle, `@property --omni-scope-turn` (`<angle>`, non hérité, `0deg`), et un nombre, `@property --omni-scope-sweep` (`<number>`, non hérité, `0`), qu'une même animation `omni-scope-turn` mène à 360 degrés et à 1 ; `--omni-backdrop` est enregistré non hérité lui aussi, pour que ni l'angle, ni le nombre, ni le fond ne soient recalculés sur chaque élément de la portée à chaque image ;
- la portée porte `animation: var(--omni-scope-motion, none)` ; un fond qui bouge pose `--omni-scope-motion: omni-scope-turn <N>s linear infinite` (de 90 à 120 s, jamais moins d'une minute) et lit `var(--omni-scope-turn)` ou `var(--omni-scope-sweep)` dans son `--omni-backdrop` : l'orbite des taches de Givre, le glissement de la grille de Quadrillage ;
- le fond reste immobile, angle à zéro, quand `OmniThemeScope.BackdropMotion` vaut `false` (la portée pose `data-omni-backdrop-motion="off"`) et toujours sous `prefers-reduced-motion: reduce`. Un navigateur sans `@property` garde lui aussi le fond immobile.
- un moteur de rendu trop lent pour le mouvoir le fige aussi : le fond CSS est repeint en entier à chaque image, et sans processeur graphique une image prenait de 130 à 500 ms en 1440 x 900 (Edge sans GPU, 2026-11-24), retenant d'autant les clics et les touches de la page. Comme pour le canvas de Trou noir, trois images de suite espacées de plus de 100 ms et `omni-theme.js` pose `data-omni-backdrop-slow` sur la portée, que la feuille fige pour la vie de la portée ; le temps passé page cachée ne compte pas.

`BackdropMotion` vaut `true` par défaut. `OmniAppearanceWindow` et `OmniAppearanceSettings` exposent `BackdropMotion` et `BackdropMotionChanged` : la ligne « Animation » (un interrupteur, texte dans les 24 langues) est toujours affichée dès que l'hôte lie le changement ; sur un fond qui ne bouge pas (« Aucun » par exemple), l'interrupteur est désactivé et montré à faux, sans toucher à la valeur stockée, qui reparaît sur le prochain fond qui bouge (décision du propriétaire du 2026-11-12, recette R1-4). L'hôte stocke la valeur et la remet à sa portée. Sans liaison, la valeur va dans `OmniAppearanceState`.

```razor
<OmniThemeScope Preset="@_preset" BackdropMotion="@_backdropMotion">
    <OmniAppearanceSettings @bind-Preset="_preset" @bind-BackdropMotion="_backdropMotion" />
</OmniThemeScope>
```

Coût mesuré dans la vitrine le 2026-09-30 (page Personnalisation, 1440 x 900, 180 images) : image médiane à 6,9 ms avec et sans mouvement sous Givre ; recalcul de style de 0,16 s en mouvement contre 0,05 s à l'arrêt sous Givre, 0,125 s contre 0,052 s sous Trou noir.

Les cinq fonds de la recette R1-3 sont dessinés en CSS seul (aucun script, aucun canvas : un dégradé suffit) et mus par l'angle, un tour en 120 s ; toutes leurs couleurs sont des `color-mix` des jetons de la palette, en clair et en sombre :

- Nénuphar : l'eau est un lavis du bleu d'information vers l'accent ; trois familles d'anneaux clairs fins (`repeating-radial-gradient`), centrés sur des points qui errent et dont le pas respire de quelques pixels, se croisent en filet de lumière comme des caustiques ; quatre feuilles de nénuphar (ellipses vertes au liseré pâle) dérivent sur une petite orbite.
- Velours : un drapé de l'accent fait de deux jeux de plis verticaux de largeurs différentes qui se balancent, sous deux réseaux de traits fins (5 et 5,4 px) dont l'angle respire d'un ou deux degrés, leurs battements étant le moiré d'une soie, et un large reflet diagonal qui balaie l'étoffe.
- Relief : une carte topographique, trois collines de courbes de niveau elliptiques (un trait d'index plus ferme tous les cinq pour deux d'entre elles) sur un voile d'accent qui monte vers le sommet ; les sommets errent et le pas des courbes respire, si bien que le relief ondule.
- Aplat : dix formes pastel façon Memphis (disques, anneaux, triangles, un signe plus, un demi-disque, une rangée de tirets, un carré), onze calques (le signe plus en prend deux), chacun dans sa tuile (`--omni-scope-backdrop-size`, sans répétition) qui flotte sur sa propre orbite (`--omni-scope-backdrop-position`), une teinte de la palette par forme.
- Épure : une trame de points très fins en deux mailles (14 et 42 px), dont le rayon enfle et rétrécit de quelques dixièmes de pixel, les deux mailles en opposition de phase, une respiration en vingt secondes ; aucune variation de luminance proche de trois par seconde.

Nénuphar, Velours et Épure ne portent pas de dérogation de contraste : leur fond reste sous les seuils de `ThemeContrastMatrixTests` (le trait `--omni-color-border` à 1,7 sur chaque arrêt, le texte à 4,5). Le liseré de la palette y est déjà au plancher de 1,7 sur une page blanche, aucune teinte de fond n'aurait pu être plus sombre que la page ; ces trois thèmes durcissent donc le liseré (40 % du texte sur la page en clair, 36 % en sombre, comme Trou noir), ce qui laisse aux arrêts de quoi se teinter de 8 à 15 %.

Le parti pris de chacun (sous les seuils pour les trois premiers) :

- Relief : cartes, champs et bouton secondaire ont la couleur de la page et ne se détachent que par une paire d'ombres douces marquées (claire en haut à gauche, sombre en bas à droite, la sombre tirée de la page assombrie) ; les champs n'ont plus de bordure et sont creusés par des ombres intérieures, l'appui passe en creux. En sombre, même logique sur l'anthracite de la palette.
- Givre : verre dépoli aéré. En clair, quatre très grandes taches pastel (lavande, ciel, menthe, pêche) sur un blanc froid, qui se recouvrent sous le contenu au lieu de rester dans les coins ; en sombre, des taches plus profondes sur une nuit bleutée, la lueur chaude prenant la teinte du danger, une aurore. Chaque tache dérive sur une petite orbite, un tour en deux minutes. La barre du haut et le menu latéral sont du même verre. L'accent reste une seule couleur franche et profonde, qui se détache de toutes les teintes du fond. Les cartes sont réellement dépolies : le fond est flouté et saturé sous elles (voir les crochets ci-dessus), puis la carte pose un remplissage laiteux translucide, un liseré clair de 1 px, un reflet en haut et une grande ombre douce ; les champs, le bouton secondaire et les grilles sont du même verre, plus dense pour les grilles. Libéré des seuils, seul l'anneau de focus reste garanti ; le texte atténué est un cran plus clair que le texte et reste lisible à l'œil sur les taches.
- Aplat : les cartes sont un aplat franc de l'accent, le bouton principal une pastille claire de l'accent à l'encre presque noire, le bouton secondaire un aplat de l'information, les grilles et le dialogue restent des panneaux de la page, cernés comme les menus d'un filet plat de 1 px qui les détache d'elle, et les alertes pleines perdent leur lueur ; le texte atténué reste celui de la palette.
- Épure : l'action principale est dessinée à l'encre du texte, son survol prend l'accent fort de la palette, seule touche de couleur avec les liens et l'onglet courant.
- Trou noir : les deux modes (décision du propriétaire du 2026-10-09 ; il était toujours sombre). En sombre, la page est la surface sombre de la palette et rien d'autre (noir pur avec Horizon). En clair, la page est la surface mêlée de blanc (75 % de surface) et le shader dessine le même trou retourné : il reçoit le texte et l'accent inversés et retire sa lumière de la page au lieu de l'ajouter, si bien que l'image est celle du mode sombre inversée, à l'encre sur la page ; les cartes y sont la surface à 78 % d'opacité, le filet 40 % du texte, les arêtes du fond CSS étant plus proches de lui sur une page claire. Les cartes sont un voile de 4 % du texte fermé par un filet fin, si bien que le fond se voit à travers ; grilles et dialogues sont opaques, un cran au-dessus de la page. En haut à droite, un trou noir lentillé : le disque d'accrétion, incliné, passe devant l'horizon et sa face arrière forme un arc au-dessus et un anneau en dessous. Le gaz est blanc au bord intérieur (couleur du texte), puis de la couleur d'accent, puis braise sur le bord ; il s'enroule en filaments striés de poussière sombre, baigne dans un halo, et quelques étoiles pâles se voient autour. Sa lumière s'adoucit sans saturer et reste sous 50 % ; ce calque n'est pas mesuré par les tests de contraste. Le filet est plus ferme que celui de la palette (36 % du texte) pour tenir son plancher sur les arrêts du fond CSS.

### L'apparence livrée

Sans `OmniThemeScope`, ou avec une portée sans thème ni palette, la page a l'aspect du thème Essentiel avec la palette Essentiel. Ces jetons ne sont pas écrits à la main : ils sont générés par la fabrique entre les marqueurs `omni:theme-tokens` de la feuille, pour le clair (`:root`, `[data-omni-theme="light"]`), le sombre et le mode système, et `ShippedThemeTokensTests` refuse toute retouche manuelle. Chaque jeton de couleur a donc sa valeur sombre.

### Jetons de couleur

Chaque sévérité (succès, information, avertissement, danger) et l'accent ont un jeton de texte (`--omni-color-X`, tenu à 4,5 sur la page et sur sa teinte pâle `-subtle`) et un jeton de remplissage (`--omni-color-X-fill`, avec `-fill-hover`, `-fill-active` et son encre `--omni-color-on-X-fill`) : le remplissage ne bouge que jusqu'à 3 contre la page, et c'est l'encre posée dessus qu'on pousse à 4,5, si bien que la couleur de marque reste reconnaissable. Les intentions ont en plus leurs fonds pleins : `--omni-color-info-bright` et `--omni-color-success-bright` avec l'encre `--omni-color-on-bright`, `--omni-color-warning-deep` et `--omni-color-danger-deep` avec `--omni-color-on-deep`, chacun avec son survol et son appui. Le bouton secondaire lit `--omni-color-neutral-fill`. Le badge plein a ses propres jetons, `--omni-badge-solid-fill-<ton>` et `--omni-badge-solid-ink-<ton>` pour `neutral`, `accent`, `info`, `success`, `warning` et `danger` : une encre unique par mode (`#111111` en clair, `#ffffff` en sombre) sur un fond dérivé de la palette pour que cette encre y soit lue à 4,5:1. La règle d'usage est dans [ui-conventions.md](ui-conventions.md). `ThemeContrastMatrixTests` vérifie 64 paires sur chacun des jeux du catalogue (450 le 2026-09-30 ; 4,5 pour un texte, 3 pour un remplissage ou l’accent contre la page, plancher de 1,7 pour une bordure), et, pour un thème qui peint un fond de couleur (Givre, Trou noir), le texte, le texte atténué et l’accent fort sur chaque arrêt de ce fond et sur la carte translucide posée dessus.

Les jetons de relief dépendent du mode, pas de la palette : `--omni-elevation-shadow` et `--omni-elevation-shadow-soft` colorent les ombres du paquet (boutons, en-tête, barre latérale, alertes, colonnes figées de la grille ; 22 % et 12 % de noir en clair, 60 % et 40 % en sombre). `--omni-elevation-highlight` (7 % de blanc en sombre, transparent en clair) est le reflet du bord haut des boutons : la première couche de `--omni-button-shadow` par défaut, et celle du disque d'icône des tuiles. Un reflet sur le bord haut n'est pas une barre à gauche : la règle des liserés ne l'interdit pas.

### Densité

`OmniDensity` a trois valeurs : `Compact`, `Comfortable` (par défaut) et `Spacious`. `OmniThemeScope.Density` règle toute la portée ; `OmniCard`, `OmniAlert`, `OmniTabs`, `OmniPanelMenu`, `OmniProfileMenu`, `OmniContextMenu` et `OmniSettingsTile` ont leur propre `Density`, nulle par défaut pour hériter, qui l'emporte pour le composant et tout ce qu'il contient. `OmniDataGrid.Density` fait de même (nulle par défaut, elle suit la portée de thème). La densité est un attribut `data-omni-density` qui pose des jetons hérités (hauteur de contrôle de 1,5, 1,75 ou 2,125 rem, soit 24, 28 et 34 px, marges, cases du calendrier, taille des cases à cocher, des interrupteurs et des icônes d'alerte, et `--omni-tile-height`, le plancher de hauteur d'une rangée d'`OmniTileGrid` avec `UniformSize` : 8,5, 10 ou 11,5 rem), lus par chaque composant qui a une taille propre. La largeur minimale d'une colonne de ces grilles, `--omni-tile-min-width` (18 rem), ne suit pas la densité : c'est un jeton de l'application sur `:root` (voir [layout-components.md](layout-components.md), « Règle des tuiles »).

### Réglages d'apparence réutilisables

`OmniAppearanceSettings` porte en ligne le mode clair/sombre/système (groupe radio segmenté), puis une
ligne « Thème, palette et tailles » dont le bouton Modifier (`Primary`, l'action principale de la ligne)
ouvre la fenêtre de l'apparence, sans voile et déplaçable. La police ne se règle que dans cette fenêtre,
quand l'hôte lie `FontChanged` (recette, points 84 et 92) ; le mode y est repris. `WindowOpen` et `WindowOpenChanged` suivent
l'ouverture de cette fenêtre, ce qui permet à l'hôte de retirer son éventuel voile de menu.
Cette fenêtre est aussi un composant, `OmniAppearanceWindow`, qu'un hôte ouvre depuis sa propre entrée
de menu (« Thème ») par `Open`/`OpenChanged`. Présentée en « options de jeu vidéo » (recette R1-1) : une colonne
étroite (40rem, jamais plus que l'écran), une ligne par réglage, le libellé court au début et le réglage sur toute la largeur
restante, sous trois sections titrées (un vrai titre `h3` nomme chaque groupe), dans l'ordre de lecture et de tabulation.
Style : le mode (première ligne, trois boutons icônes collés, figés en sombre sous un thème `DarkOnly`), le thème, la palette, le fond,
puis l'animation du fond (interrupteur sur sa propre ligne, libellé « Animation »). Texte : la police et la taille. Disposition : la densité,
les contrôles et la largeur. La structure est la même sur téléphone : la colonne des libellés (9rem au plus) et celle des réglages sont partagées
par sous-grille, et les icônes des libellés cèdent leur place au réglage sous 40rem. Les lignes qui ont une valeur par défaut portent un bouton
icône de remise (nom et infobulle « Défaut ») ; les échelles de taille se règlent par un curseur encadré des boutons moins et plus, le pourcentage dessiné au bout du curseur (75 % à 131 %, 100 % au
niveau 5, les paliers de `data-oe-text-size` et `data-oe-control-size`), puis la remise. Quel que soit le thème, la fenêtre ne défile jamais en largeur : un thème qui élargit ses boutons (Rétro : capitales, graisse 800, ombres décalées) fait passer à la ligne la rangée de contrôles d'un réglage (la liste prend la largeur restante, jusqu'à 8rem, et le bouton de remise garde la sienne), et les deux groupes du pied (Aléatoire et Tout par défaut à gauche, Restaurer et Valider à droite) se partagent la ligne et, quand ils n'y tiennent pas (Octet : capitales espacées, police d'écran), le second passe sous le premier en une deuxième rangée dont chaque bouton s'étire à la largeur de la rangée ; un libellé plus large que sa rangée entière se replie dans son bouton, sans sortir du cadre. Dans le pied de la fenêtre, le bouton « Aléatoire » tire un thème autre que le courant et, si la
palette est liée, une palette autre que celle en vigueur, et de même une police si elle est liée (`PresetChanged`, `PaletteChanged`, puis
`FontChanged` avec `null` pour une police choisie pour l'ancien thème), puis, si `BackdropChanged` est lié, un fond autre que celui en vigueur parmi ceux que le nouveau thème propose, « Aucun » compris (`BackdropChanged` reçoit `null` quand le tirage est le fond du thème) ; jamais le mode, la densité, les tailles ni la largeur ; viennent ensuite « Tout par défaut », puis « Restaurer » (`Secondary`, annuler n'est pas destructif) avant « Valider » (`Primary`). 
Quand l'hôte lie des paramètres d'apparence, chaque ligne n'apparaît que s'il lie son changement
(`AppearanceChanged`, `PresetChanged`, `PaletteChanged`, `FontChanged`, `BackdropChanged`, `TextSizeLevelChanged`, `DensityChanged`,
`ControlSizeLevelChanged`, `FullWidthChanged`, `BackdropMotionChanged`) ; la ligne « Animation » est désactivée et montrée à faux sur un fond
qui ne bouge pas (voir « Fond animé »), et une section n'apparaît que si l'une de ses lignes apparaît. Chaque ligne à liste ou à échelle est un groupe nommé par son libellé ; le curseur d'une échelle porte le même nom et énonce le pourcentage, et les boutons moins et plus
d'une échelle portent des noms distincts.
La ligne « Largeur » (`FullWidth`, `FullWidthChanged`, recette R1-1) choisit entre « Centré »
(`false`, par défaut) et « Pleine largeur » (`true`). Le composant ne fait que lever le choix : l'hôte
garde sa propre colonne centrée et passe `OmniLayoutWidth.FullWidth` à `OmniMain.ContentWidth` quand
`FullWidth` vaut `true`, par exemple
`ContentWidth="@(fullWidth ? OmniLayoutWidth.FullWidth : OmniLayoutWidth.Content)"`. Une application qui ne lie
pas `FullWidthChanged` mais en lie d'autres ne voit pas la ligne et garde sa disposition ; sans aucune liaison, la fenêtre suit `OmniAppearanceState` et la largeur s'applique d'elle-même à l'`OmniMain` le plus externe (voir « Apparence portée par le paquet »). « Tout par défaut » remet
la largeur par défaut de l'application, `DefaultFullWidth` (`false`, « Centré », par défaut ; `true` pour une application en pleine largeur), « Restaurer » la largeur d'ouverture. `OmniAppearanceSettings` transmet ces trois paramètres à
sa fenêtre.
Dans les deux composants, choisir un thème lève `PresetChanged` puis `PaletteChanged` et `FontChanged`
avec `null` pour une palette ou une police choisie pour le thème précédent : le nouveau thème s'affiche
avec les siennes, l'hôte ne fait que stocker ce qu'il reçoit.
En `Compact`, libellés et commandes s'alignent sur deux colonnes et la ligne de l'apparence lit « Thème et
tailles » suivi d'un résumé (« Essentiel · Texte 5 · Confortable », taille des contrôles comprise quand
l'hôte la lie).
Les mesures de la fenêtre sont capturées à l'ouverture (`FreezeScale`) : les commandes restent stables
pendant les changements de taille et de densité, puis prennent la nouvelle échelle à la prochaine
ouverture. Le reste de l'application garde son échelle active. Un nouveau thème, une nouvelle palette
ou une nouvelle police font reprendre ces mesures, à l'échelle du moment : les libellés changent de
police, de casse et d'espacement, et une largeur capturée pour l'ancien thème les rognerait.
Le thème et la palette de référence se nomment « Essentiel » ; les hôtes qui ont stocké l'ancien nom « Défaut »
doivent le traiter comme un alias lors de la restauration de leurs préférences.
La densité est un `OmniDensity` (`Density`/`DensityChanged`), choisi dans un groupe radio segmenté
(Compacte, Confortable, Aérée), que l'hôte passe tel quel à `OmniThemeScope.Density`. La taille du texte
et la taille des contrôles proposent les niveaux 1 à 10, réglés par un curseur (`OmniSlider`, un pas par niveau) que les boutons moins et plus encadrent, avec le pourcentage
dessiné (le niveau 5, par défaut, est 100 % ; chaque niveau ajoute ou retire 6,25 points, de 75 % à 131,25 %) : une ligne tient sur une
seule ligne. Les valeurs enregistrées restent les niveaux 1 à 10, avec le même sens. Le contrôle reçoit les valeurs et émet leurs changements ; l'application conserve
la responsabilité du stockage et les applique à sa portée quand elle lie ces paramètres ; sinon `OmniAppearanceState` les garde et les applique. Les boutons icônes de remise (« Défaut ») restaurent la valeur
initiale de leur ligne, « Tout par défaut » toutes à la fois : il lève chaque changement lié, y compris `PresetChanged` (avec `null`) même si le thème est déjà celui par défaut, pour que l'hôte qui efface ses propres ajouts au changement de thème remette vraiment tout à zéro (décision du propriétaire du 2026-11-12, R1-7), et le bouton reste actif aux valeurs par défaut. Le pied de la fenêtre range à gauche « Aléatoire » et « Tout par défaut »,
à droite « Restaurer » (gris, `Secondary` : annuler n'est pas destructif) puis « Valider » (bleu). Les changements s'appliquent en direct pendant
l'essai ; « Valider », la croix et Échap ferment en gardant l'apparence essayée, seul « Restaurer »
rétablit l'apparence en vigueur à l'ouverture (mode compris) avant de fermer (recette, point 88).
Le réglage Police propose les dix polices d'`OmniThemeFonts.All` : six piles système et quatre polices web
libres (Inter, Lexend, Source Serif 4, JetBrains Mono, OFL 1.1) servies par le paquet depuis `fonts/`, avec repli système ;
celle du thème est marquée « (défaut) » et `OmniThemePresets.DefaultFontFor(preset)` la fournit.
`Font` et `FontChanged` la pilotent, `OmniThemeScope.Font` l'applique au texte et aux titres de la portée.
La palette du thème est nommée dans le sélecteur, par exemple « Océan (défaut) » pour Ardoise ;
`OmniThemePresets.DefaultPaletteFor(preset)` fournit cette valeur. `Compact` réduit le panneau pour
un menu d'en-tête. La taille du texte se pilote par les jetons de police
du site ; le composant ne modifie pas la racine du document à l'insu de son hôte (seul un `OmniThemeScope` qui suit `OmniAppearanceState` la pose, voir ci-dessous). Pour reproduire
l'échelle d'une application cliente sans CSS propre à l'application, l'hôte pose `data-oe-text-size` (1 à 10) sur
`<html>` : la feuille OE applique alors 75 % à 131,25 % à la taille racine, 5 valant 100 %.
Le module `./_content/OmniEurope.Blazor/omni-appearance.js` expose `setTextSizeLevel(level)` et
`clearTextSizeLevel()` pour poser ou retirer cet attribut. La taille des contrôles suit le même
principe : `data-oe-control-size` (1 à 10) sur `<html>` règle `--omni-control-scale` de 0,75 à 1,3125,
que lisent `--omni-control-height`, `--omni-control-font` et `--omni-button-pad-x` dans les trois
densités, sans toucher au texte de la page ; `setControlSizeLevel(level)` et
`clearControlSizeLevel()` le posent ou le retirent. Quand l'hôte lie des paramètres d'apparence, la fenêtre n'affiche ce réglage
que s'il fournit `ControlSizeLevelChanged`, puisque c'est lui qui l'applique ; une fenêtre qui suit `OmniAppearanceState` l'affiche toujours. La démonstration du paquet applique
le niveau choisi et le retire en quittant la page ; un aperçu vivant montre aussi le thème,
la palette et la densité sélectionnés, à côté des exemples de combinaisons fixes.

### Apparence portée par le paquet (`OmniAppearanceState`)

`OmniAppearanceState`, service scoped enregistré par `AddOmniEuropeBlazor`, tient l'apparence de
l'utilisateur (mode, thème, palette, police, densité, fond animé, taille du texte, taille des contrôles,
largeur du contenu) et la garde comme une préférence d'`OmniPreferences`, sous la clé
`OmniAppearanceState.PreferenceKey` (`omni.appearance`) : du JSON versionné, les énumérations et les
entrées du catalogue par leur nom (`{"version":1,"appearance":"Dark","preset":"Givre","palette":null,…,"textSize":5,"controlSize":5,"fullWidth":false}`).
Un nom que le catalogue n'a pas, une valeur d'énumération inconnue ou un niveau hors de 1 à 10 garde le
défaut de ce seul réglage ; une valeur illisible les garde tous. Les défauts sont ceux des paramètres
des composants (système, Essentiel, `Comfortable`, fond animé, niveaux 5, colonne centrée), si bien
qu'une application qui passe au service ne voit rien changer tant que l'utilisateur ne choisit rien.

Membres : dix propriétés en lecture (`Appearance`, `Preset`, `Palette`, `Font`, `Backdrop`, `Density`,
`BackdropMotion`, `TextSizeLevel`, `ControlSizeLevel`, `FullWidth`), `LoadAsync(CancellationToken)` qui
lit la préférence, une méthode d'écriture par réglage (`SetAppearanceAsync` … `SetFullWidthAsync`) et
l'événement `Changed` (`Action`), qui peut être levé hors du fil du rendu (valeur reçue de la base ou
d'un autre onglet) : un composant passe par `InvokeAsync`.

Les composants le suivent sans câblage quand l'hôte ne les contrôle pas ; le choix se fait au premier
rendu, d'après ce que le balisage écrit :

- `OmniThemeScope` qui n'écrit aucun de `Appearance`, `Density`, `Preset`, `Palette`, `Font`, `Backdrop`,
  `BackdropMotion` : il les prend dans l'état, pose la taille du texte et des contrôles sur la racine du
  document (`data-oe-text-size`, `data-oe-control-size` ; le niveau 5 retire l'attribut, le dernier
  scope qui part retire les deux) et les ajoute à son instantané (`SnapshotKey`), qu'`omni-boot.js` pose
  avant le premier affichage. Il ne dessine rien tant que la préférence n'est pas lue.
- `OmniAppearanceWindow` et `OmniAppearanceSettings` qui n'écrivent aucun des dix-huit paramètres
  d'apparence (les neuf valeurs et leurs `…Changed`) : toutes les lignes s'affichent (« Animation » désactivée sur un fond qui ne bouge pas), les valeurs
  viennent de l'état et les changements y sont écrits ; l'hôte n'ouvre que la fenêtre (`Open`).
- `OmniAppMenu` qui n'écrit ni `Appearance`, ni `AppearanceChanged`, ni `Preset` : le mode et le thème
  viennent de l'état, le mode choisi y est écrit ; `OnThemeOpen` ouvre toujours la fenêtre de l'hôte.
- L'`OmniMain` le plus externe (pas imbriqué dans un autre) : « Pleine largeur » le dessine en
  `OmniLayoutWidth.FullWidth` ; « Centré » garde son `ContentWidth`, la colonne de l'hôte. Un élément
  principal laissé à `FullWidth` n'est donc pas changé par ce réglage.

Un hôte qui écrit ces paramètres garde ses composants exactement comme avant, et ils ne lisent ni
n'écrivent l'état. Une préférence reçue de la base (`IOmniPreferenceStore`, autre poste) ou d'un autre
onglet repeint la page sans action. Pendant le prérendu, `OmniPreferences` lit la base directement : un
hôte qui a une base rend les attributs du scope à l'apparence de l'utilisateur dès le premier octet ; les
jetons du thème et les tailles de la racine suivent avec le script, l'instantané couvrant le premier
affichage. La vitrine (Thèmes) en fait la démonstration : son aperçu ne lie rien.

### Jetons d'échelle de la feuille

La feuille déclare sur `:root` quelques échelles que les composants lisent et qu'un hôte peut lire pour ses propres surfaces :

- Couches, de la plus basse à la plus haute : `--omni-z-sticky` (10), `--omni-z-drawer-backdrop` (25), `--omni-z-drawer` et `--omni-z-popover` (30), `--omni-z-progress` (35), `--omni-z-popover-top` (40, surface flottante ouverte depuis une autre), `--omni-z-overlay` (100), `--omni-z-portal` et `--omni-z-toast` (120), `--omni-z-window` (1200), `--omni-z-tooltip` (1300, au-dessus de la fenêtre qui porte son déclencheur), `--omni-z-blocking` (1400, voile de connexion perdue) et `--omni-z-splash` (écran de démarrage). Seules ces valeurs empilent une surface contre le reste de la page ; un petit `z-index` interne (1 à 4) ne range que les parties d'un composant.
- Durées des transitions : `--omni-duration-press` (80 ms, appui d'un bouton), `--omni-duration-fast` (120 ms, survol ou fondu), `--omni-duration-medium` (200 ms, chevron ou remplissage qui bouge) et `--omni-duration-slow` (300 ms, panneau qui glisse). Les transitions et animations respectent `prefers-reduced-motion`.
- Anneaux de focus : `--omni-focus-ring` (un seul anneau pour tous les contrôles), `--omni-focus-ring-danger` (champ invalide) et `--omni-focus-ring-inset` (anneau intérieur, pour un élément qu'un anneau extérieur ferait déborder). Ils nomment des jetons de palette et sont redéclarés sur chaque portée de thème.
- Texte : `--omni-font-size-xs` (0,6875 rem) et `--omni-font-size-label` (0,8125 rem, libellés, légendes, aides et compteurs), autour de `--omni-font-size-sm` et `--omni-font-size-base` ; `--omni-font-family-serif` (Source Serif 4 puis piles système), serif de lecture pour la prose longue comme la feuille de document.
- Les jetons de forme (échelle des titres, épaisseur de bordure, voile, forme des boutons et des titres) sont remis à leur valeur par défaut sur chaque portée `[data-omni-theme]` : une valeur posée par l'hôte sur `:root` n'atteint pas l'intérieur d'une portée de thème ; la poser sur la portée elle-même.

## Largeur du contenu et défilement

`OmniTabs.ScrollablePanels` (désactivé par défaut) fait du panneau sélectionné la zone qui défile :
les onglets prennent toute la hauteur de leur parent, qui doit donc être dimensionné (élément flex
à minimum nul ou hauteur fixe), et la barre d'onglets reste en place pendant que le contenu défile
sous elle. Le défilement s'arrête au bord du panneau au lieu de passer à la page. Un onglet placé
dans un tel panneau ne porte pas de défilement propre.

La coquille occupe toute la largeur ; `OmniMain.ContentWidth` centre le contenu seul, en-tête et barre latérale restant sur toute la largeur. Avec `Scrollable`, l'élément principal devient le conteneur de défilement de la page : il couvre toute la zone laissée par la barre latérale, si bien que sa barre de défilement reste au bord droit de la fenêtre, jamais au bord de la colonne centrée. La colonne se centre par la marge intérieure de l'élément et comprend sa gouttière, `--omni-main-gutter` (l'espacement moyen par défaut). Un enfant à `block-size: 100%` remplit exactement la zone ; un contenu plus haut la fait défiler, marge du bas comprise.

`OmniMain.AutoHideScrollbar` (désactivé par défaut, avec `Scrollable`) garde la place de la barre de défilement mais la laisse transparente : elle n'apparaît que pendant le défilement et s'efface peu après, comme une barre en surimpression.

`OmniWindowControls`, dernier enfant d'un `OmniHeader`, dessine les boutons de légende d'une fenêtre de bureau sans bordure (MAUI, WebView2) : réduire dans la zone de notification (`OnMinimizeToTray`), réduire (`OnMinimize`), agrandir ou restaurer (`OnMaximizeRestore`, `Maximized`) et fermer (`OnClose`). Seuls les boutons dont le rappel est posé sont rendus. Ils sont carrés, prennent toute la hauteur de l'en-tête en traversant sa marge intérieure, se touchent, et fermer occupe le coin supérieur droit, rouge au survol. `Actions` accueille d'autres boutons d'en-tête (une bascule de thème), carrés à la même hauteur, avant les boutons de légende et séparés d'eux par un petit espace. Le groupe est nommé par `Label` ; libellés des boutons localisés par défaut, remplaçables par `MinimizeToTrayLabel`, `MinimizeLabel`, `MaximizeLabel`, `RestoreLabel` et `CloseLabel` (tous `string?`).

La coquille doit avoir une hauteur bornée : une `OmniLayout` dont le corps porte un élément principal défilant devient une colonne, et l'hôte lui donne sa hauteur, par exemple celle de la fenêtre. Les deux plafonds se lisent dans `--omni-layout-wide-width` et `--omni-layout-content-width`, qu'un hôte peut poser sur un ancêtre.

```razor
<OmniLayout Class="app-shell">  @* .app-shell { block-size: 100dvh; } *@
    <OmniHeader>...</OmniHeader>
    <OmniBody>
        <OmniSidebar Open="true" Label="Navigation">...</OmniSidebar>
        <OmniMain Scrollable="true" ContentWidth="OmniLayoutWidth.Content">@Body</OmniMain>
    </OmniBody>
</OmniLayout>
```

## Tailles et durées : `OmniValueFormatter`

`OmniValueFormatter` (service injectable, enregistré par `AddOmniEuropeBlazor`) écrit une taille de fichier ou une durée de la même façon partout, dans la langue et avec le séparateur décimal d'une culture. Un service plutôt qu'une classe statique : les symboles d'unité sont des textes du paquet, lus par le `IStringLocalizer<AppStrings>` injecté, donc `AddOmniEuropeTextOverrides` les remplace comme les autres, et une culture que le paquet ne livre pas retombe sur les symboles français. `culture` vaut `null` par défaut, la culture d'interface courante.

- `FileSize(long bytes, CultureInfo? culture = null)` : base 1024 (1 Ko = 1024 octets, comme l'Explorateur de Windows), unités o, Ko, Mo, Go, To en français et B, KB, MB, GB, TB en anglais (`FormatByte`, `FormatKilobyte`, `FormatMegabyte`, `FormatGigabyte`, `FormatTerabyte`, dans les 24 langues), un chiffre après la virgule quand il y en a un, un espace entre le nombre et l'unité. `FileSize(3_931_000_000)` donne « 3,7 Go » en français et « 3.7 GB » en anglais ; une décimale qui s'arrondirait à 1024 passe à l'unité suivante (« 1 Mo », jamais « 1024 Ko »). Une taille négative lève `ArgumentOutOfRangeException`. `OmniUpload` l'emploie pour ses tailles de fichiers et gagne les Go et les To.
- `Duration(TimeSpan value, CultureInfo? culture = null)` : durée tronquée à la seconde, écrite sans espace avec les deux unités les plus utiles. Moins d'une minute : les secondes (`45s`). Moins d'une heure : les minutes, avec les secondes seulement sous dix minutes et quand il y en a (`9min59s`, `10min`, `42min`). Moins d'un jour : les heures et les minutes, minutes omises quand elles valent zéro (`1h44min`, `2h`). Un jour ou plus : les jours et les heures, heures omises quand elles valent zéro (`1j2h`, `3j`). `Duration(TimeSpan.FromSeconds(2532))` donne `42min`, `6260` secondes `1h44min`, `45` secondes `45s`. Symboles `FormatSecond`, `FormatMinute`, `FormatHour`, `FormatDay` dans les 24 langues (français s, min, h, j ; anglais s, min, h, d). Une durée négative lève `ArgumentOutOfRangeException`.

```razor
@inject OmniValueFormatter Format
<span>@Format.FileSize(Run.OutputBytes)</span> <span>@Format.Duration(Run.Elapsed)</span>
```

## Exemple

```razor
<OmniMain Id="content" AriaLabelledBy="page-title">
    <OmniHeading Id="page-title" Level="OmniHeadingLevel.H1">
        Importation
    </OmniHeading>

    <OmniProgressBar Label="Importation des données"
                     Value="42"
                     ShowValue="true" />
</OmniMain>
```

### Plusieurs valeurs sur un total

`OmniProgressBar.Segments` empile plusieurs valeurs sur un seul total, par exemple les mots d'une leçon découverts, connus et maîtrisés. Chaque `OmniProgressSegment` est un enregistrement `(Value, Label, Tone)` : `Value` (`double`) dans l'unité de `Maximum`, `Label` (`string`, obligatoire et non vide) son nom, et `Tone` (`OmniTone`, `Accent` par défaut) sa couleur, prise parmi les teintes de texte de la palette comme celle d'une barre simple.

```razor
<OmniProgressBar Label="Avancement de la leçon" Maximum="30" ShowLegend="true"
                 Segments="@(new OmniProgressSegment[]
                 {
                     new(12, "Découverts", OmniTone.Info),
                     new(8, "Connus", OmniTone.Accent),
                     new(3, "Maîtrisés", OmniTone.Success)
                 })" />
```

- Les segments se posent bout à bout depuis le début de la piste (le côté de départ de la langue : une page de droite à gauche se remplit par la droite) et ne dépassent jamais `Maximum` : ce qui le dépasserait est coupé, une valeur négative compte pour zéro. `Value` et `Tone` de la barre ne sont pas lus ; une barre `Indeterminate` ne dessine aucun segment, et `Segments` nul ou vide laisse la barre simple inchangée.
- Une barre linéaire arrondit chaque limite au pas de 5 % le plus proche, comme l'indicateur simple (une classe par pas, jamais un style en ligne, pour rester compatible avec une CSP stricte) ; un segment de moins de 2,5 % du total n'est donc pas dessiné, mais reste dans le texte annoncé et la légende. L'anneau dessine chaque arc à sa valeur exacte.
- Sémantique : l'élément garde `role="progressbar"`, `aria-valuemax` est `Maximum` et `aria-valuenow` la somme des segments. `aria-valuetext` est `ValueText` s'il est posé, sinon le résumé « Découverts 12, Connus 8, Maîtrisés 3 » (libellé et quantité de chaque segment, dans l'ordre). Un `ValueText` plus parlant (« 23 mots sur 30 ») est donc le bon réglage pour une phrase complète. `ShowValue` écrit le pourcentage de la somme, ou `ValueText`.
- `ShowLegend` (`bool`, faux par défaut) ajoute sous la barre une liste d'une pastille de couleur, du libellé et de la quantité de chaque segment : la couleur n'est ainsi jamais le seul moyen de les distinguer. Chaque segment porte aussi son libellé en infobulle.
- Un `Label` vide ou une valeur qui n'est pas un nombre fini lève une `ArgumentException` ; aucun texte n'est localisé par le paquet (les libellés sont ceux de l'hôte).

## Bande d'états et écran de démarrage

`OmniStatusStrip` (famille Feedback) aligne des états : les dernières exécutions d'une tâche en points
(`Shape="OmniStatusStripShape.Dot"`, par défaut) ou les tranches d'une fenêtre de disponibilité en
segments qui se partagent la largeur (`Segment`). Les états sont les mots de l'hôte (`success`,
`failed`, `up`...) : `Map` (`OmniStatusMap<string>`) donne le ton de chacun, seul `OmniStatus.Tone` étant lu (`OmniTone.Neutral` pour un état absent, ou pour tous sans `Map`),
`Pulsing` nomme ceux qui pulsent (ce qui est encore en cours ; le mouvement réduit l'arrête). Chaque
`OmniStatusStripItem` porte son `Label`, nom accessible et infobulle, et peut mener quelque part :
`Href` en fait un lien (adresse vérifiée, un schéma dangereux lève), `OnItemClick` fait des autres des
boutons natifs, sinon ce sont des marques `role="img"`. La liste est nommée par `Label` (« Historique des
états ») ; sans élément, `EmptyText` (« Aucun état à afficher »). Un lien ou un bouton garde une cible
de 44 px ; en segments, qui se partagent la largeur, la cible ne garde que ses 44 px de hauteur.

`OmniBootSplash` (famille Layout) retire l'écran de démarrage de la page une fois l'application rendue.
L'écran est écrit par l'hôte dans sa page, hors de l'élément où Blazor rend, pour paraître dès la
première image :

```html
<div id="omni-boot-splash" class="omni-boot-splash" role="status">
    <span class="omni-boot-splash__spinner" aria-hidden="true"></span>
    <span class="omni-visually-hidden">Chargement</span>
</div>
```

La feuille du paquet le dessine par-dessus la page, aux couleurs de l'apparence que `omni-boot.js` a
posée. Placé une fois dans la mise en page, `<OmniBootSplash />` l'efface en fondu puis le supprime après
le premier rendu, `OnHide` recevant vrai s'il y en avait un (`SplashId`, `omni-boot-splash` par
défaut). Le composant ne rend aucun élément : il ne prend ni `Id`, ni `Class`, ni préréglage, et un
attribut qu'on lui passe est refusé au rendu plutôt qu'ignoré. Le retrait ne dépend pas de la fin de la transition : un minuteur de 600 ms le garantit dans un
onglet en arrière-plan, et le mouvement réduit supprime l'écran sans fondu. `omni-boot.js`, script
classique à inclure dans le `head` avant Blazor (aucun script en ligne, donc compatible
`script-src 'self'`), applique avant la première image, sans attribut, l'apparence que le cache
d'`OmniPreferences` tient (voir « Peindre l'apparence avant Blazor »), et, dans l'ancienne forme, l'apparence,
le thème et la langue enregistrés sous les clés que l'hôte nomme (`data-appearance-key`, `data-theme-key`,
`data-text-size-key`, `data-control-size-key`, `data-language-key`) ou l'instantané d'`OmniThemeScope.SnapshotKey`
(`data-theme-snapshot-key`). Il publie `window.OmniBoot` (`culture`, `handOverTheme()`, `settleTheme()`,
`releaseTheme()`). En retirant l'écran, `OmniBootSplash` appelle `settleTheme()`. Il ne retire pas l'écran de
démarrage : seul `OmniBootSplash` le fait, avec ou sans `omni-boot.js`.

Preuves : `StatusStripAndBootSplashTests` (rôles et noms, tons, formes, liens, boutons, textes, appel du
retrait et son résultat).

## Validation

Les tests du lot vérifient le rendu des 15 composants, leur sémantique principale, les classes responsive, les états ARIA, les bornes numériques et l'absence de style inline. Le scanner CSP inspecte l'ensemble des sources Razor, C# et JavaScript de la bibliothèque.

## Classes utilitaires `omni-u-*`

Le paquet livre des classes utilitaires préfixées `omni-u-`, pour mettre en forme le balisage qu'une application écrit autour des composants, pas pour restyler un composant : chaque règle vise une seule classe utilitaire, jamais la classe d'un composant (garde `UtilityClassesTests`). Déclarées en fin de feuille, elles l'emportent sur une règle de composant de même spécificité.

| Famille | Classes |
|---|---|
| Espacement | `omni-u-{m,mt,mb,ms,me,mx,my,p,pt,pb,px,py}-{0,xs,sm,md,lg,xl,2xl}`, `omni-u-mx-auto`. L'échelle est celle des jetons `--omni-space-*` : elle suit la densité. |
| Texte | `omni-u-text-{muted,accent,success,warning,danger}`, `omni-u-text-center`, `omni-u-text-end`, `omni-u-bold`, `omni-u-mono`, `omni-u-truncate`, `omni-u-nowrap`, `omni-u-small` |
| Fond et bordure | `omni-u-bg-muted`, `omni-u-bg-{accent,success,warning,danger}-subtle`, `omni-u-border-accent` (couleur de bordure seule) |
| Mise en page | `omni-u-w-100`, `omni-u-grow`, `omni-u-block`, `omni-u-rounded`, `omni-u-pointer` |
