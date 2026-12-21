# Sélecteurs et entrées avancées

Ce lot fournit des contrôles typés reliés à `EditContext`, avec sémantique native et styles exclusivement statiques.

## Options et sélections

`LyraRating` lie une valeur entière nullable par `Value`/`ValueChanged`/`ValueExpression`.
`Maximum` vaut cinq et doit être positif ; cliquer une étoile choisit son rang et remplit les
étoiles précédentes. La notation est un groupe radio natif (`role="radiogroup"`, un `input type="radio"`
masqué derrière chaque étoile) : un seul arrêt de tabulation, les flèches déplacent et cochent sans
script, `aria-invalid` suit la validation. `ReadOnly` rend une seule image (`role="img"`) qui annonce la
valeur (« Note : 3 sur 5 »), hors de l'ordre de tabulation, et dessine ses étoiles sans les estomper ;
`Disabled` garde les boutons radio, désactivés et estompés, et l'emporte sur `ReadOnly`. `Label`
(`string?`) nomme le groupe, « Note » localisé par défaut, ou le libellé d'un `LyraFormField` englobant
(`aria-labelledby`). L'édition participe à `EditContext`.

`ReadOnly` (faux par défaut) existe sur chaque composant de saisie de la famille : `LyraDropDown`, `LyraAutocomplete`, `LyraMultiSelect`, `LyraListBox`, `LyraCheckBoxList`, `LyraRadioButtonList`, `LyraSelectBar`, `LyraSelectableCard` et `LyraSelectableCardGroup`, `LyraSlider`, `LyraColorPicker` et `LyraUpload`. Le contrôle garde son aspect, sa sélection et le focus, et aucun clic, aucune touche ni aucun fichier déposé ne change la valeur ni ne lève `ValueChanged`. Un `select` natif ne sait pas être en lecture seule : `LyraDropDown` montre alors le texte choisi dans un champ en lecture seule, `LyraListBox` dessine ses lignes comme les options d'une liste (`role="listbox"`, `aria-readonly`) et `LyraUpload` liste ses fichiers sans sélecteur ni bouton de retrait.

`LyraUpload` lève `OnFilesSelect` quand le navigateur remet des fichiers et `OnFileRemove` quand l'un est retiré ; `Files` / `FilesChanged` est la liste des fichiers tenus.

`LyraOption<TValue>` porte la valeur, le texte, l'état désactivé et le groupe éventuel. Ce modèle alimente :

- `LyraDropDown<TValue>` (seule source des choix, par `Options` ; `Filterable` ajoute une recherche, avec le chevron des listes au bout du champ (`LyraAutocomplete.ShowToggle`) qui ouvre la liste complète et la referme, tout comme un clic ou le focus du champ, un clic sur son libellé compris, `Label` le nomme, rendu en `aria-label` seulement s'il est posé ; avec `Filterable`, `Size` s'applique au champ, la recherche ignore casse et accents et `AllowEmpty` place le choix vide en tête de la liste complète ; sans `Filterable` c'est un `<select>` natif, que le clic sur son libellé ouvre (`showPicker()`, appelé par le module de focus sur le clic même), et dont la liste ouverte est habillée comme un menu du paquet là où le navigateur le permet, `appearance: base-select`, Chromium 135 et suivants, et dessinée par le système ailleurs) et `LyraMultiSelect<TValue>` ;
- `LyraDropDown.AllowEmpty` (faux par défaut) ajoute une première option vide qui remet la valeur à `default` (`null` pour un `TValue` nullable) ;
- `LyraCheckBoxList.Columns` (`int?`, de 1 à 6) range les cases en colonnes équilibrées, lues de haut en bas, de 5rem au moins chacune : une liste étroite en dessine moins. La ligne d'erreur reste sous toutes les colonnes.
- `LyraListBox<TValue, TSelection>`, et `LyraCheckBoxList<TValue>`, dont `Error` marque la liste `aria-invalid` et la fait décrire par l'erreur ;
- `LyraRadioButtonList<TValue>`, qui dessine lui-même chaque bouton radio ; `Error` (facultatif) dessine sous les choix, dans le `fieldset`, la ligne d'erreur d'`LyraFormField` (glyphe décoratif, dans une région live polie, identifiant `{Id}-error`, ou `{Name}-error` sans identifiant), marque le groupe `aria-invalid="true"` (aussi quand l'`EditContext` porte une erreur), le fait décrire par cette ligne après `AriaDescribedBy` et borde chaque bouton radio de la couleur de danger ; les options désactivées sont marquées comme telles ;
- `LyraSelectBar<TValue>`, qui dessine lui-même chaque option ; `IconTemplate` (`RenderFragment<TValue>`) dessine une icône avant le texte de chacune, d'après sa valeur. Trop étroite pour ses options, la barre défile et amène l'option choisie en vue, hors des chevrons, à l'affichage puis à chaque changement de choix ; ni la page ni le focus ne bougent.

`LyraListBox` est une liste native toujours ouverte (`select` à `size`) dont la hauteur est donnée
par `VisibleRows`. Elle choisit une option ; avec `Multiple="true"`, elle devient un `select multiple`
et en choisit plusieurs (Ctrl ou Maj avec un clic). `TSelection` est déduit de `@bind-Value` : une
valeur (`TValue`, ou sa forme nullable) pour une seule option, une collection (`IReadOnlyList<TValue>`,
un tableau) avec `Multiple` ; une liaison qui ne correspond pas au mode lève `InvalidOperationException`.
Les options désactivées ne sont jamais retenues.

`LyraMultiSelect<TValue>` tient sur une seule ligne, ouvre sa liste de cases à cocher à la demande et
résume la sélection : `Placeholder` quand rien n'est choisi, le texte de l'option quand il n'y en a
qu'une, le décompte au-delà. Les libellés de repli et le bouton de désélection proviennent des
ressources `MultiSelectEmpty`, `MultiSelectSelected` et `MultiSelectClear`. `Label` nomme le contrôle (le résumé seul,
un décompte ou le texte choisi, ne dit pas de quel champ il s'agit) ; sans lui, le libellé d'un `LyraFormField` dont
`For` est l'`Id` le nomme, et le panneau garde le résumé pour nom en dernier recours. La recherche ignore la casse et
les accents, comme la mise en évidence des correspondances d'`LyraAutocomplete`.

Il accepte en plus une recherche et deux templates. `Filterable` ajoute un champ qui réduit la liste
aux options dont le texte contient la saisie ; `FilterText` se lie dans les deux sens pour que la
page sache ce qui a été tapé, et la remise à `null` vide le champ ; `FilterPlaceholder` remplace le
libellé et le texte indicatif du champ de recherche. `FilterTextChanged` est levé avec le nouveau texte à chaque saisie. `OptionTemplate` dessine
une option à côté de sa case à cocher, `FooterContent` occupe le bas du panneau, hors de la zone
défilante : ensemble, ils donnent le sélecteur d'étiquettes qui propose de créer celle que la recherche
n'a pas trouvée. Le filtre porte toujours sur le texte de l'option, quoi que dessine le template, et
`MultiSelectNoMatch` est affiché lorsque la recherche ne laisse rien, un panneau vide se lisant comme
un contrôle qui n'a pas chargé ses options.

Le panneau se ferme sur Échap (le focus revient au résumé, la touche ne remonte pas : un dialogue qui contient le contrôle reste ouvert, et le texte tapé dans le champ de recherche reste, le navigateur ne le vide pas) et, tant que `CloseOnOutsideClick`
reste à `true`, sa valeur par défaut, sur un appui ailleurs dans la page. Un appui dans un élément
marqué `data-lyra-keep-open` ne compte jamais comme extérieur : une colonne de réglages qui modifie le
champ ouvert porte cet attribut et ne le referme pas. La fermeture passe par `lyra-focus.js`, le seul
à voir un appui hors du composant ; l'écouteur de document n'existe que pendant que le panneau est
ouvert. Désactivé (`Disabled`), le résumé ne s'ouvre plus et sort de l'ordre de tabulation.

Une option désactivée (`LyraOption.Disabled`) se lit comme telle avant qu'on essaie de la choisir :
atténuée avec un curseur interdit dans les listes de choix, la sélection multiple et les suggestions,
hachurée dans `LyraSelectBar`. Une barre entièrement désactivée porte `.lyra-select-bar--disabled` et
`aria-disabled`, et garde son option choisie d'un accent pâli. Trop large pour sa place, la barre
défile sous un chevron de chaque côté qui cache encore des options, comme les onglets, sans barre de
défilement ; les chevrons sont hors de l'ordre de tabulation. Groupe radio, la barre est un seul arrêt de
tabulation (l'option choisie, sinon la première qu'on peut choisir) : les flèches passent à l'option voisine
et la choisissent, Début et Fin à la première et à la dernière, les options désactivées étant sautées.

```razor
<LyraMultiSelect TValue="Guid" Options="tags" @bind-Value="selectedTagIds"
                 Filterable="true" @bind-FilterText="search">
    <OptionTemplate Context="tag">
        <svg class="tag-swatch" viewBox="0 0 10 10" aria-hidden="true" focusable="false">
            <circle cx="5" cy="5" r="5" fill="@ColorOf(tag.Value)" />
        </svg>
        <span>@tag.Text</span>
    </OptionTemplate>
    <FooterContent>
        @if (CanCreate)
        {
            <LyraButton Variant="LyraButtonVariant.Ghost" OnClick="CreateAsync">+ @search</LyraButton>
        }
    </FooterContent>
</LyraMultiSelect>
```

`LyraAutocomplete<TValue>` reçoit une fonction asynchrone annulable, applique un délai (`Debounce`, un `TimeSpan`, 250 ms par défaut) et annonce le nombre de résultats dans une région live. Une option n'est engagée dans le modèle qu'après sélection explicite (sauf avec `AllowFreeText`, voir plus bas). Le clavier est celui d'une liste déroulante combinée : flèches, Début et Fin parcourent les suggestions (`aria-activedescendant`, options en `li role="option"`), Entrée choisit, Échap ferme la liste ouverte (et ne vide jamais le champ : le champ natif de recherche se vide de lui-même à Échap dans les navigateurs Chromium, `lyra-focus.js` annule ce vidage, liste fermée comprise). Dans un `LyraDialog`, le premier Échap ferme la liste ouverte et le dialogue reste ouvert (la liste arrête la touche tant qu'elle est ouverte), le second ferme le dialogue ; la liste fermée, la touche continue d'atteindre la page. Il en va de même de `LyraDropDown` avec `Filterable` (qui est un `LyraAutocomplete`) et du combo de filtre de `LyraDataGrid`. Un échec de recherche lève `OnSearchError` avec l'exception et affiche `SearchErrorMessage` (texte localisé par défaut).

`MinimumLength` (`int`, 1 par défaut) est le nombre de caractères à taper avant qu'une recherche parte ; 0 cherche aussi dans un champ vide.

```razor
<LyraAutocomplete TValue="Guid"
                  Search="SearchPeopleAsync"
                  Debounce="TimeSpan.FromMilliseconds(300)"
                  @bind-Value="personId" />
```

`HighlightMatches`, vrai par défaut, marque dans chaque suggestion les lettres qui correspondent à la
saisie (`mark.lyra-autocomplete__match`), sans tenir compte de la casse ni des accents dans la culture
courante : « liege » marque « Liège ». Le texte lu par un lecteur d'écran reste celui de l'option.

`OptionIconTemplate` dessine, avant le texte de chaque suggestion, une icône ou un drapeau qui dit ce qu'est
l'entrée ; il est décoratif (`aria-hidden`), le texte et son surlignage nommant toujours l'option.

`AllowFreeText` (`bool`, `false`) prend le texte tapé pour valeur, pour un champ dont les suggestions aident
sans fermer le choix (une liste connue plus tout nom qu'elle ignore). Le texte est pris à la sortie du
champ, et à Entrée quand aucune suggestion n'est en surbrillance ; une suggestion en surbrillance reste
choisie par Entrée, et une suggestion dont le texte est celui tapé, casse ignorée, donne sa propre valeur.
Un champ vidé (ou laissé en espaces) donne la valeur par défaut ; un texte inchangé ne relève rien.
`ParseFreeText` (`Func<string, TValue>?`) convertit le texte, obligatoire sauf pour `string` (sinon
`InvalidOperationException` au rendu) ; une `FormatException`, `OverflowException` ou `ArgumentException`
qu'il lève laisse la valeur inchangée et marque le champ invalide dans son formulaire, avec le message
localisé de valeur invalide.

```razor
<LyraAutocomplete TValue="string" @bind-Value="modele" Search="ChercherModelesAsync"
                  MinimumLength="0" ShowToggle="true" AllowFreeText="true" />
```

`ReplaceTextOnType` (`bool`, `false`) fait remplacer le texte du champ par ce qu'on tape, comme la liste déroulante
combinée d'un traitement de texte : entrer dans le champ en sélectionne le texte (le relâchement de la souris ne
défait pas cette sélection), et une fois une suggestion choisie (clic dessus, ou Entrée sur celle en surbrillance) le
premier texte inséré, frappé, collé, dicté ou composé, remplace le texte choisi au lieu de s'y ajouter. Une flèche
gauche ou droite, Début, Fin, un appui dans le champ ou sa sortie mettent fin à cet état : le texte tapé ensuite
s'ajoute au texte. Faux par défaut, car la sélection à l'entrée change le comportement des champs existants ; le
comportement vient du script du champ (`lyra-focus.js`) et n'a pas d'effet sans lui. Démonstration : page
Autocomplete de la vitrine, « Remplacer en tapant » ; preuve en navigateur : partie `combo` de la sonde des scripts.

```razor
<LyraAutocomplete TValue="string" @bind-Value="modele" Search="ChercherModelesAsync"
                  MinimumLength="0" ShowToggle="true" AllowFreeText="true" ReplaceTextOnType="true" />
```

## Menus : profil et contextuel

Tous les menus du paquet prennent les mêmes entrées, `LyraMenuItem` (`Icon`, `Href`, `Disabled`, `Tone`, `OnClick` en `EventCallback<MouseEventArgs>`, contenu enfant obligatoire), et le même moteur (`lyra-focus.js`, voir [accessibility-contract.md](contracts/accessibility-contract.md)) : rendus dans le portail d'`LyraComponentsHost`, flèches, Début et Fin, Échap qui rend le focus au déclencheur, Tab qui ferme. Une entrée destructrice prend `Tone="LyraTone.Danger"`. Un menu à déclencheur (`LyraOverflowMenu`, `LyraSplitButton`, `LyraProfileMenu`) se pilote par `Open` (`bool?`, `null` = état propre) et `OpenChanged` ; `Label` nomme le déclencheur, `MenuLabel` la liste.

`LyraProfileMenu` est un bouton (`lyra-profile-menu__trigger`, qui porte `Id`) qui ouvre son menu dans le portail. Il se ferme sur Échap, une fois une entrée
choisie et, avec `CloseOnOutsideClick` (vrai par défaut), sur un appui ailleurs dans la page, avec la
même exception `data-lyra-keep-open` que la sélection multiple. `Disabled` désactive le bouton.

Sans `SummaryContent`, le déclencheur est l'avatar : un disque du gris de la palette qui porte `Initials` (quelques lettres, dans le texte de la page) ou, sans elles, le glyphe d'utilisateur. Il est décoratif, le déclencheur est nommé par `Label`, qui doit donc nommer le compte ; sa cible atteint 44 px par une zone transparente autour du disque, et le focus y dessine l'anneau sur le cercle. `HeaderContent` (facultatif) place l'identité en haut du menu ouvert, à côté d'un grand avatar : son premier élément se lit comme le nom, les suivants en détails atténués (rôle, organisation, lien vers le profil). L'en-tête est rendu hors de la liste `role="menu"`, qui ne contient que des entrées ; le panneau `lyra-profile-menu__popup--header` porte alors la surface flottante. Chaque entrée est un `LyraMenuItem` ; une ligne secondaire va dans son contenu enfant.

`LyraContextMenu` s'ouvre au pointeur sur un clic droit (lié ou non : `Open` est un `bool?`, `null` laissant le menu tenir son état ; `Disabled` le désactive), sous son déclencheur à la touche Menu ou à
Maj+F10, et un second clic droit le déplace. `lyra-focus.js` pose sa position par le CSSOM
(`--lyra-menu-x`, `--lyra-menu-y`, attribut `data-lyra-placed`) et le ramène dans la fenêtre près
d'un bord. Rendu par le portail d'`LyraComponentsHost`, le menu est retrouvé par son identifiant
(`{Id}-menu`) et non par une référence d'élément ; chaque entrée du portail est indexée par son
propriétaire et suit les entrées du menu quand elles changent pendant qu'il est ouvert. Flèches,
Début et Fin parcourent les entrées `role="menuitem"`, Échap ferme et rend le focus au déclencheur ;
un appui ailleurs ferme le menu et laisse le focus là où il a été posé.

`LyraOverflowMenu` est le menu « ⋮ » d'une ligne, d'une carte ou d'un en-tête : trois points seuls, sans
cadre (bouton `Ghost`, nommé par `Label`, « Plus d'actions » par défaut), qui ouvrent une liste verticale
d'`LyraMenuItem` (`Icon` dans une colonne fixe, puis le libellé ; `Disabled`, `Tone`), nommée par
`MenuLabel`. `Id` est posé sur le déclencheur. Le
déclencheur ouvre et ferme le menu sur son propre clic (`aria-haspopup="menu"`, `aria-expanded`) ; un
appui sur lui ne compte pas comme un appui extérieur, qui rouvrait le menu. Le menu est rendu par le
portail d'`LyraComponentsHost` (aucune zone défilante ni `container-type` de la page ne le coupe ou ne
devient le bloc contenant de sa position fixe), posé sous le déclencheur, bord de fin contre bord de fin,
et ramené dans la fenêtre : décalé sur le côté près d'un bord, ouvert au-dessus faute de place en bas,
recalé au défilement et au redimensionnement. Flèches, Début et Fin parcourent les entrées ; Échap
ferme et rend le focus au déclencheur ; Tab ferme et continue depuis le déclencheur ; flèche bas ou haut
sur le déclencheur ouvre sur la première ou la dernière entrée. Une entrée choisie ferme d'abord le menu,
le focus rendu au déclencheur, puis lance son action : un dialogue ouvert par l'action le trouve là et
l'y rend à sa fermeture. Dans une ligne de grille, le déclencheur prend la hauteur des badges comme les
autres boutons à icône seule ; les entrées ne sont pas des boutons et gardent leur géométrie de menu.

## Cartes à choisir : `LyraSelectableCard` et `LyraSelectableCardGroup`

`LyraSelectableCard` est un choix qui mérite plus qu'un bouton radio : `Icon`, `Title` (obligatoire),
`Description` en ligne atténuée, `ChildContent` en texte complémentaire (du texte et des badges, rien
d'interactif : la carte est un bouton). `Multiple="false"` (par défaut) en fait un choix parmi plusieurs
(`role="radio"`) ; seule, elle se lie par `Value`/`ValueChanged` (`bool`), et `ValueChanged` reçoit toujours
`true`, même sur la carte déjà choisie, pour que l'hôte puisse enchaîner (passer à l'étape suivante).
`Multiple="true"` en fait une option (`role="checkbox"`) qui bascule. Le choix se lit à l'encadré et à la
teinte d'accent : le cadre garde 2 px dans tous les états, le texte ne bouge jamais. Une carte à cocher
dessine en plus une vraie case visible avant son contenu, cochée quand la carte est choisie (demande d'une
application cliente, R2-4) ; la case est décorative (`aria-hidden`, ni `input` ni `tabindex`, jamais un second
contrôle) : l'unique contrôle reste la carte, avec son `role="checkbox"` et son `aria-checked`, annoncés une
seule fois, et un clic sur la case est un clic sur la carte. Elle garde sa taille cochée ou non, donc le texte ne
bouge pas. `ShowCheckBox="false"` (sur la carte ou sur le groupe) ne garde que le cadre et la teinte ; une carte
radio ne dessine jamais de case. Le survol penche le cadre et le fond vers l'accent, en clair comme en sombre.
Mise en page, la même pour toute carte et sans paramètre : une grille d'une colonne. La première ligne est
l'en-tête (`lyra-selectable-card__head`), qui réunit la case (carte à cocher), l'icône (si elle existe) et le
titre, centrés sur une ligne ; la `Description` et le `ChildContent` (`lyra-selectable-card__extra`) viennent
dessous, à partir du bord de début de la carte (sous la case) et sur toute la largeur de son contenu, jamais
dans une colonne étroite à côté de la case et de l'icône. Le bouton reste unique et ne contient que des `span` ;
le nom accessible reste le titre puis la description. `Disabled` garde l'état
(une option imposée par une autre), laisse la carte focalisable et l'annonce indisponible
(`aria-disabled`).

`LyraSelectableCard.Tone` (`LyraTone?`, `null` par défaut) distingue les cartes d'un groupe par la couleur : l'icône se pose sur un carré teinté, comme sur `LyraNavTile`, et le survol, le cadre, la teinte et la case de la carte choisie prennent le ton. Le ton ne porte jamais seul le choix : le cadre, la case et `aria-checked` restent.

`LyraSelectableCardGroup<TValue, TSelection>` lie la sélection de plusieurs cartes par `@bind-Value` : les cartes viennent d'`Options` (le texte devient le titre), ou sont écrites dans le groupe avec leur `Choice`, ou les deux (options d'abord). Choix unique par défaut (`role="radiogroup"`, `TSelection` étant une valeur) : une seule carte est dans l'ordre de tabulation (la choisie, sinon la première disponible) et les flèches, Début et Fin déplacent le choix et le focus, comme un groupe radio natif. Dans une page `dir="rtl"`, les flèches gauche et droite suivent le sens de lecture (la flèche gauche va à la carte suivante) : le groupe porte `data-lyra-mirror-arrows`, que le module de focus lit pour échanger les deux touches avant qu'elles n'atteignent .NET, et il le charge au premier focus du groupe. `Multiple="true"` en fait un groupe de cases (`role="group"`, `TSelection` une collection). `Label` nomme le groupe (à défaut, le libellé d'un `LyraFormField` englobant par `aria-labelledby`) ; `Disabled` désactive toutes les cartes. Dans un groupe, `Value`, `ValueChanged`, `Multiple` et `ShowCheckBox` de chaque carte sont ceux du groupe. `Columns` (de 1 à 6, nul par défaut : les cartes s'empilent) range les cartes comme une `LyraTileGrid` : colonnes de même largeur, une seule hauteur, `DoubleWidth` d'une carte sur deux colonnes (règle des tuiles de [layout-components.md](layout-components.md), mode par défaut : le groupe n'a ni `MinColumnWidth` ni `UniformSize`).

## Entrées spécialisées

- `LyraDatePicker` (`DateOnly?`), `LyraTimePicker` (`TimeOnly?`) et `LyraDateTimePicker` (`DateTime?`, heure locale) sont un champ texte et un bouton qui ouvre un panneau maison sur le calque des surfaces flottantes (jetons `--lyra-overlay-*`), sous le champ. Le panneau est fixé à la fenêtre et placé par `lyra-focus.js` (au-dessus du champ faute de place en dessous, toujours entier dans la fenêtre, replacé à chaque défilement) : dans un dialogue, une carte ou une grille, il s'ouvre par-dessus et n'y crée pas de barre de défilement. Le contrôle natif de date dessinait sa fenêtre lui-même, sans style possible ; il n'est plus utilisé. Dans la grille des jours, les flèches gauche et droite suivent le sens de lecture : dans une page `dir="rtl"`, la flèche gauche va au jour suivant (la grille porte `data-lyra-mirror-arrows`, lu par le module de focus).
- Saisie : la date suit l'ordre et les séparateurs de la date courte de la culture, sur deux chiffres (`21/09/2026` en français, `09/21/2026` en anglais américain) ; l'heure est toujours sur 24 heures (`HH:mm` ; `HH:mm:ss` avec `ShowSeconds`, que seul `LyraDateTimePicker` propose). La lecture accepte aussi la forme ISO (`yyyy-MM-dd`, `yyyy-MM-ddTHH:mm`) et ce que l'analyseur de la culture comprend. Le texte indicatif vient du motif (`jj/mm/aaaa`, `hh:mm`), remplaçable par `Placeholder`.
- `Culture` (`CultureInfo?`, nulle par défaut : la culture de la page) sur `LyraDatePicker` écrit et lit la date dans cette culture, et le calendrier en prend les noms de mois, les noms de jours et le premier jour de la semaine. Les textes localisés du paquet (bouton, « Aujourd'hui », « Effacer ») gardent la langue de la page. `LyraTimePicker` n'a pas de culture (24 heures fixes) ; `LyraDateTimePicker` suit la culture de la page.
- Calendrier : semaine commençant au premier jour de la culture (lundi en français), mois nommés dans sa langue, six semaines toujours, aujourd'hui entouré (`aria-current="date"`), jour choisi plein à l'accent (`aria-selected`), mois précédent et suivant. `role="grid"` nommé par le titre du mois, rangées `role="row"`, en-têtes `columnheader` au nom complet du jour. Un seul jour est dans l'ordre de tabulation ; les flèches déplacent d'un jour ou d'une semaine, Page précédente et suivante d'un mois (d'un an avec Maj), Début et Fin vont au début et à la fin de la semaine, Entrée et Espace choisissent. Pied : Aujourd'hui et Effacer ; choisir un jour, Aujourd'hui ou Effacer ferme le panneau et rend le focus au bouton.
- Heure : deux colonnes qui défilent (`listbox`), heures de 00 à 23 et minutes par `Step` (un `TimeSpan` de minutes entières, 5 minutes par défaut, de 1 à 30), et une troisième colonne de secondes pour un `LyraDateTimePicker` à `ShowSeconds` ; un choix s'applique aussitôt, les flèches, Début et Fin parcourent une colonne, Tab passe à la suivante. Pied : Maintenant (l'heure du `TimeProvider` enregistré par l'hôte, l'horloge système sinon, arrondie au pas inférieur ; `TimeZone`, vide par défaut, lit « aujourd'hui » et « maintenant » dans un autre fuseau que celui de l'horloge) et Valider, qui ferme et rend le focus au bouton. La date et heure met le calendrier et les colonnes côte à côte : un jour garde l'heure (minuit s'il n'y en a pas), une heure garde le jour (aujourd'hui s'il n'y en a pas).
- Premier et dernier jour : le calendrier s'ouvre sur le 1er janvier de l'an 1 comme sur le 31 décembre 9999 ; les boutons de mois et les touches s'arrêtent au premier et au dernier jour qui existent, et les cases au-delà restent vides (`aria-hidden`).
- Bornes : `Minimum` et `Maximum` désactivent les jours, heures et minutes hors bornes et arrêtent le clavier à la borne ; une saisie hors bornes est refusée et marque le champ invalide, sans être ramenée à la borne. Dans la date et heure, un choix du panneau qui sortirait des bornes (un jour dont l'heure gardée dépasse) est ramené à la borne la plus proche.
- Fermeture : un appui hors du sélecteur ferme le panneau et laisse le focus où il a été posé ; Échap le ferme, rend le focus au bouton et ne remonte pas (un dialogue qui contient le sélecteur reste ouvert). Un seul panneau de sélecteur est ouvert à la fois dans la page. Ce câblage est dans `lyra-focus.js` (`attachPicker`, `detachPicker`, `focusPickerItem`) ; il n'écrit aucun style, seul `scrollTop` des colonnes est posé pour centrer la valeur choisie.
- Densité : les cases du calendrier mesurent `--lyra-cal-cell`, la marge du panneau `--lyra-pop-pad`, le champ et son bouton suivent `--lyra-control-height`, les éléments des colonnes `--lyra-item-pad-y`. Les cases et les éléments des colonnes restent sous 44 px en densité compacte et confortable, comme la maquette les dessine ; le bouton du champ atteint 44 px de cible par une zone invisible.
- Écart assumé avec la maquette : dans la date seule, choisir un jour ferme le panneau (la maquette le laissait ouvert, faute de bouton Valider dans ce pied).
- `LyraSlider` expose `Orientation` (`LyraOrientation` : `Horizontal` par défaut, `Vertical`), `Minimum`, `Maximum`, `Step`, valeur ARIA et `aria-invalid`. `SelectableMinimum` (nul par défaut) place le plus petit
  choix au-dessus de `Minimum` : la piste part de `Minimum`, donc le curseur est à sa vraie proportion (5 sur une échelle de 0 à 10 est au milieu),
  mais un glissement ou une touche sous cette valeur est ramené à elle (`ValueChanged` et `OnValueCommit` ne la dépassent jamais vers le bas) et
  `aria-valuemin` annonce la valeur qui peut être choisie. Une valeur hors des bornes (sous `SelectableMinimum` ou `Minimum`, au-dessus de
  `Maximum`, ou qui n’est pas un nombre) se dessine et s’annonce à la borne la plus proche, comme `LyraProgressBar`, et le modèle garde sa valeur tant que
  l’utilisateur ne bouge pas le curseur. Une configuration fausse (`Maximum` sous `Minimum`, `Step` nul ou négatif, `SelectableMinimum` hors de
  `Minimum` et `Maximum`) lève toujours `ArgumentOutOfRangeException`. La fenêtre d’apparence s’en sert pour ses curseurs de taille (échelle 0 à 10, niveaux 1 à 10). `ValueChanged` suit chaque pas du
  glissement ; `OnValueCommit` est levé une seule fois au relâchement, avec la valeur finale (recherche
  d'une position dans un média), et sans lui aucun gestionnaire `change` n'est posé.
- `LyraColorPicker` accepte exclusivement le format hexadécimal `#RRGGBB` sans générer de style inline.
- `LyraUpload` valide nombre, taille et types MIME avant d'appeler le délégué applicatif ; `Id` est posé sur le champ fichier. Nom accessible du champ fichier : `Label` (`string?`) quand il est donné ; sinon l'`aria-label` passé au composant, posé sur le champ fichier et plus sur la racine ; sinon, avec un `Id`, le libellé qui pointe sur cet `Id` (`LyraFormField` `For` ou `LyraLabel` `For`, à fournir) ; sans `Id`, aucun libellé ne pouvant le viser, le texte qu'il montre (« Parcourir » en `Display="Field"`, l'invite de dépôt pour la zone). En `ReadOnly`, où aucun champ fichier n'est dessiné, le groupe focalisable qui liste les fichiers prend ce nom : `Label`, sinon l'`aria-label` passé au composant, sinon « Fichiers joints » (un `<label for>` ne nomme pas un groupe). En `Display="Field"`, le champ et le bouton « Parcourir » (bleu, action principale du champ) forment un seul contrôle : bordure partagée, champ jamais plus étroit que `min(12rem, 40%)` (le bouton, long dans une langue longue sous un thème en capitales espacées, garde son texte entier et le champ cède la place plutôt que la page ne défile de côté).

## Téléversement

Les propriétés `MaximumFiles`, `MaximumFileSize` et `AllowedContentTypes` filtrent l'interface à partir de métadonnées fournies par le client. Elles ne constituent jamais une validation de sécurité du contenu reçu.

`Accept` fixe l'attribut `accept` du champ fichier (`.csv,text/csv`) : il ne filtre que la fenêtre de sélection du système, les fichiers restant contrôlés par `AllowedContentTypes`. Sans lui, l'attribut est tiré de `AllowedContentTypes`, comme avant. Une famille s'écrit avec un sous-type joker (`image/*`), comme dans l'attribut `accept`. Une fenêtre fermée sans choix ne déclenche rien.

Le champ est une zone de dépôt : le contrôle natif la couvre, invisible, si bien qu'un clic ouvre le sélecteur et qu'un fichier déposé n'importe où sur la zone y arrive sans script. La zone annonce ses limites (types, taille par fichier, nombre) et les relie au champ par `aria-describedby`.

Lié par `@bind-Files`, le champ tient une liste d'`LyraUploadFile` (nom, taille, type) : les fichiers que l'application a déjà, puis ceux que l'utilisateur ajoute. Chaque ligne a son icône, sa taille et un bouton de retrait qui lève `OnFileRemove` avec l'entrée, puis `FilesChanged` avec la liste sans elle. Une sélection acceptée s'ajoute à la liste avec `Multiple`, la remplace sinon, et seulement après la réussite d'`Upload` quand ce délégué est fourni ; `MaximumFiles` compte alors la liste entière. Non lié, le champ montre la dernière sélection, sans retrait.

`ReducedList` (faux par défaut) garde une longue liste courte : seuls les trois fichiers les plus récents sont montrés, et sous la liste figurent toujours le décompte, quand il y a plus de fichiers un bouton pour tout afficher ou réduire, et un bouton pour tout retirer. `UploadErrorMessage` (`string?`) est le message montré quand `Upload` lève ; nul, le texte localisé par défaut.

```razor
<LyraUpload Multiple="true" MaximumFiles="5" @bind-Files="attachments" OnFileRemove="DeleteAsync" />

@code {
    private IReadOnlyList<LyraUploadFile> attachments = [new("rapport.pdf", 1_258_291, "application/pdf")];

    private Task DeleteAsync(LyraUploadFile file) => storage.DeleteAsync(file.Name);
}
```

Le délégué `Upload` reçoit un `LyraUploadRequest`. L'hôte y ouvre chaque fichier avec `request.OpenReadStream(file)`, contrôle sa signature réelle, son format, sa taille effectivement lue et les règles métier, et refuse le lot par `request.Reject("message public")` : le champ affiche alors ce message comme erreur, sans proposer de nouvel essai ni ajouter les fichiers à sa liste. `OpenReadStream` applique la limite configurée et le jeton d'annulation ; la même requête porte `CancellationToken` et `ReportProgress`. Le composant n'envoie rien seul et la validation doit être répétée à la frontière serveur qui persiste le contenu.

```razor
<LyraUpload Multiple="true"
            MaximumFiles="5"
            MaximumFileSize="10485760"
            AllowedContentTypes="allowedTypes"
            Upload="UploadAsync" />

@code {
    private readonly string[] allowedTypes = ["image/png", "image/jpeg"];

    private async Task UploadAsync(LyraUploadRequest request)
    {
        if (request.Files.Any(file => file.Size == 0))
        {
            request.Reject("Un fichier est vide.");
            return;
        }

        for (var index = 0; index < request.Files.Count; index++)
        {
            await using var stream = request.OpenReadStream(request.Files[index]);
            await using var destination = File.Create(GetDestinationPath());
            await stream.CopyToAsync(destination, request.CancellationToken);
            request.ReportProgress((index + 1d) / request.Files.Count * 100d);
        }
    }

    private static string GetDestinationPath() =>
        Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
}
```

L'exemple utilise un nom temporaire généré ; une application choisit son propre stockage durable. `IBrowserFile.ContentType` provient du client et ne remplace jamais une validation serveur du contenu réel, notamment par signature de fichier. Le nom fourni par le client ne doit pas être utilisé directement comme chemin de destination.
