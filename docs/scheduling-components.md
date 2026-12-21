# Planification (famille Scheduling)

La famille Scheduling réunit ce qui place des éléments dans le temps : l'agenda (`LyraScheduler`, qui
dessine lui-même ses trois vues jour, semaine et mois), la frise `LyraTimeline`, le diagramme de Gantt `LyraGantt`, le déroulement d'étapes
`LyraStepTimeline` et l'éditeur d'expression cron `LyraCronEditor`. Tout est dessiné en HTML et en SVG ; aucune position n'est posée par un attribut
`style` ni par un script : la frise se place par des classes, le Gantt et le déroulement par des
attributs géométriques SVG.

## Agenda : `LyraScheduler`

```razor
<LyraScheduler Items="Rendezvous" @bind-Date="Jour" @bind-View="Vue"
               DayStart="new TimeOnly(6, 0)" DayEnd="new TimeOnly(22, 0)"
               OnAppointmentClick="Ouvrir" OnAppointmentMove="Deplacer" />
```

Un rendez-vous est un `LyraSchedulerAppointment` : `Id`, `Title`, `Start`, `End` (`DateTimeOffset`),
`Description` (sous le titre, dans la liste du jour) et `Class` (classes ajoutées à son élément,
pour qu'un hôte en distingue certains, par exemple les heures facturables).

| Paramètre | Rôle |
| --- | --- |
| `Items` ou `Load` | Les rendez-vous, donnés en liste ou chargés pour la période visible (annulable, chargement et échec affichés, bouton Réessayer). `LoadingContent` et `ErrorContent` (`RenderFragment<Exception>`) remplacent l'indicateur et le message d'échec ; `OnLoadError` reçoit l'exception. |
| `Date` / `DateChanged`, `View` / `ViewChanged` | Le jour affiché et la vue (`LyraCalendarView` : `Day`, `Week`, `Month`, défaut `Month`) ; les boutons de l'en-tête les changent. L'agenda tient son propre état, recopié depuis ces paramètres quand l'hôte les change : sans liaison, la navigation fonctionne quand même. Les boutons précédent et suivant avancent d'un jour, de sept jours ou d'un mois du calendrier dans `TimeZone` (l'heure murale est conservée), jamais de 24 heures : un jour de changement d'heure en compte 23 ou 25. |
| `ShowViewPicker` | Le choix jour, semaine, mois de l'en-tête (`true` par défaut, même paramètre que `LyraGantt`). `false` le retire, garde les boutons précédent, aujourd'hui et suivant, et laisse `View` à l'hôte qui a sa propre barre. |
| `TimeZone`, `Culture` | Le fuseau où les rendez-vous sont dessinés, et la culture (`CultureInfo?`) des dates, du premier jour de la semaine et des textes ; nulle, la culture courante. |
| `DayStart`, `DayEnd`, `SlotDuration` | Avec les deux bornes, les vues jour et semaine deviennent une grille horaire de créneaux de `SlotDuration` (`TimeSpan`, une heure par défaut). Un `DayEnd` antérieur à `DayStart` traverse minuit ; deux bornes égales ne dessinent pas de grille. |
| `OnAppointmentClick` | Fait de chaque rendez-vous un bouton ; reçoit le rendez-vous tel que l'hôte l'a donné. |
| `OnAppointmentMove` | Rend les rendez-vous déplaçables ; reçoit un `LyraSchedulerAppointmentMove` (le rendez-vous d'origine, son nouveau début et sa nouvelle fin). |
| `OnSlotClick` | Fait de la partie libre de chaque créneau (grille horaire) ou de chaque jour (semaine en liste, mois, jour en liste) un bouton ; reçoit un `LyraSchedulerSlot` (`Start`, `End`, `Duration`), pour que l'hôte ouvre son dialogue de création. Non posé par défaut : aucun créneau n'est un bouton. |
| `MarkPastSlots` | Hachure ce qui est déjà passé et atténue sa date : un créneau de la grille dès que sa fin est passée, un jour (semaine en liste, mois, jour en liste) dès qu'il précède aujourd'hui. `false` par défaut. |
| `SlotHeight` | La hauteur d’un créneau de la grille horaire (`LyraSchedulerSlotHeight` : `Standard`, défaut, ou `Compact`, la moitié, pour voir une longue journée sur un grand écran). Une classe de la racine pose `--lyra-scheduler-slot-height`, que lisent les cellules ; les rendez-vous se dessinent en pourcentage de leur cellule de départ, donc suivent sans autre réglage. En `Compact`, un bloc garde l’aspect qu’il a à la même hauteur en pixels : son titre seul sous deux créneaux, son heure et une ligne de titre sous quatre (son heure reste alors lue par les technologies d’assistance et dans le `title` du bloc), sans marge verticale. |
| `Orientation` | Le sens de l’axe du temps de la grille horaire des vues jour et semaine (`LyraOrientation` : `Vertical`, défaut, le temps de haut en bas et une colonne par jour ; `Horizontal`, le temps le long de la ligne, les heures des créneaux en têtes de colonnes et une ligne par jour, chaque rendez-vous dessiné de son début à sa fin le long de sa ligne). La racine porte alors la classe `lyra-scheduler--horizontal`. Une ligne a la hauteur de sa chaîne de rendez-vous la plus chargée (une voie par rendez-vous simultané, huit au plus) ; `SlotHeight` règle alors la largeur d’un créneau, et une grille plus large que son écran défile dans sa boîte, les jours restant en vue, jamais la page. La vue mois et les listes sans grille horaire ne changent pas. Le glissé et le déplacement par bouton visent les mêmes cellules dans les deux sens : un dépôt lit le jour et le créneau de la cellule sous le pointeur, donc `OnAppointmentMove` reçoit le même début. Le planificateur n’a pas de déplacement aux flèches : l’ordre de tabulation suit la ligne (jour après jour, créneau après créneau). |
| `DayHeaderFormat` | Le format .NET (`string?`, par exemple `"dddd d MMM"`) de l’en-tête de chaque jour de la grille horaire et de chaque jour de la semaine en liste, appliqué avec `Culture`. Nul par défaut : jour abrégé et numéro (`ddd d`), comme avant. Les colonnes du mois et la date de la liste du jour ne changent pas. |
| `ShowPeriodTitle` | Écrit dans l’en-tête, entre la navigation et le choix de vue, la période affichée dans les formats de `Culture` : la date longue d’un jour (« mardi 3 novembre 2026 »), le premier et le dernier jour d’une semaine (« 2 au 8 novembre 2026 » ; le début perd l’année qu’il partage avec la fin, et le mois dans les langues qui l’écrivent après le jour), le mois (« novembre 2026 »). Le titre est annoncé (`aria-live="polite"`) à chaque navigation. Faux par défaut : l’en-tête ne change pas. |

Les boutons précédent et suivant de l’en-tête portent un `title` qui nomme la période où ils mènent selon la vue (jour, semaine ou mois précédent ou suivant), dans la culture de l’agenda ; leur `aria-label` reste « Période précédente » et « Période suivante ».

La grille horaire est un tableau : une ligne par créneau, une colonne par jour. Un rendez-vous reste
dans la cellule où il commence et s'y dessine sur sa durée, à la minute près, en descendant sur les
lignes suivantes (la position est calculée sur l'heure murale, alignée sur les heures des lignes). Il
est coupé aux bords de la grille ; celui qui en sort entièrement garde un bloc court dans le premier ou
le dernier créneau, et celui qui court sur un jour suivant affiché reprend en haut de cette colonne (avec
`Load`, l'hôte renvoie donc aussi ceux qui commencent avant la plage demandée et s'y prolongent), rien
n'est caché. Un bloc mesure au moins un demi-créneau pour rester lisible, et
aucune ligne n'y est coupée en hauteur : sous un créneau il n'affiche que son titre sur une ligne, sous
deux créneaux son heure et une ligne de titre, avec points de suspension. L'heure reste lue par les
technologies d'assistance, et le `title` du bloc donne l'horaire et le titre complet. Le
jour courant est teinté et porte `aria-current="date"` dans toutes les vues.

Sous la CSP stricte, aucun attribut `style` : la position et la hauteur sont écrites chiffre par
chiffre en centièmes de créneau par des classes (`lyra-scheduler__at-*`, `lyra-scheduler__len-*`),
un ensemble fini que la feuille additionne. Les rendez-vous qui partagent du temps se placent côte à
côte (`lyra-scheduler__lanes-*`, `lyra-scheduler__lane-*`, huit colonnes au plus, la dernière étant
partagée au-delà). Un bloc très court qui ne chevauche rien mais occuperait la même hauteur qu'un
voisin prend aussi une colonne, sans la marque de chevauchement.

Un rendez-vous qui en chevauche un autre porte `lyra-scheduler__appointment--overlapping` (un contour
tireté d'alerte) et un texte masqué qui nomme les autres, entendu par les technologies
d'assistance. L'hôte obtient les mêmes paires avec `LyraSchedulerOverlap.Find(appointments)`, qui
compare des instants : deux rendez-vous qui se touchent ne se chevauchent pas. Ce calcul est pur et ne
dépend pas du rendu ; l'hôte l'appelle sur ses données, et `Class` lui permet de marquer lui-même un
rendez-vous selon sa propre règle. Aucun événement n'est levé pendant un glissé : le déplacement n'est
rapporté qu'au dépôt, et un chevauchement se constate après que l'hôte l'a appliqué.

`ShowOverlaps="false"` retire cette marque et ce texte (les colonnes côte à côte restent), pour un
hôte dont la règle du chevauchement diffère, par exemple une capacité d'exécuteurs. L'hôte qui
calcule ses chevauchements renseigne `LyraSchedulerAppointment.OverlapText` : ce texte remplace celui
du planificateur et marque le rendez-vous, quel que soit `ShowOverlaps` (nul ou blanc : marque du
planificateur).

Pendant un glissé ou un déplacement au clavier, les blocs laissent passer le pointeur : un dépôt vise
la cellule sous le pointeur, même couverte par un bloc.

Avec `DayEnd` antérieur à `DayStart`, par exemple de 20:00 à 08:00, la colonne d'un jour porte sa
soirée et le matin suivant : un rendez-vous de 01:00 le mardi est dans la colonne du lundi, et la
premier créneau de la nouvelle date est précédé d'un filet plus marqué (le trait du haut de sa ligne, ou le trait de fin du créneau qui le précède en `Horizontal`). Le matin du premier jour affiché
appartient à la colonne précédente, qui n'est pas affichée. `Load` reçoit une fin de plage prolongée
jusqu'à `DayEnd` le lendemain du dernier jour, `OnSlotClick` et `OnAppointmentMove` rapportent la
vraie date. Le jour de la vue reste le jour calendaire : à 02:00, « Aujourd'hui » va à la nuit qui
commence le soir même, pas à celle en cours.

Avec `OnSlotClick`, chaque créneau porte, sous ses rendez-vous, un bouton transparent qui couvre sa
cellule : un clic sur un rendez-vous reste le sien, un clic ailleurs dans la cellule (la date
comprise) active le créneau. Le bouton est un vrai `<button>`, atteint par Tab et activé par Entrée
ou Espace, nommé par la date et l'heure (« Nouveau rendez-vous : mardi 9 juin 2026 09:00 », la date
seule pour un jour entier) ; survolé ou focalisé, il se teinte et montre une marque +. Un créneau de
la grille va de son début à son début plus `SlotDuration`, le dernier s'arrêtant à `DayEnd` ; un jour
entier va de minuit à minuit. Les bornes portent le décalage du fuseau de l'agenda ce jour-là, comme
un déplacement. Les boutons disparaissent pendant qu'un rendez-vous est saisi pour être déplacé, et
reviennent ensuite. Chaque créneau étant un arrêt de tabulation, une semaine de 8 h à 18 h en compte
70 : il n'y a pas de navigation par flèches entre créneaux.

Avec `MarkPastSlots`, le passé porte la classe `lyra-scheduler__past` : des hachures diagonales,
un motif et non une couleur seule, lisibles par une personne qui ne distingue pas les teintes, posées
par-dessus la teinte du jour courant ou d'une cible de dépôt. L'instant présent est lu sur le
`TimeProvider` de l'hôte (l'horloge système sinon), dans le fuseau de l'agenda : un test fixe
l'heure en enregistrant son propre `TimeProvider`. Le créneau en cours n'est pas marqué. Le marquage
est visuel : les boutons de créneau restent actifs dans le passé, l'hôte décide s'il accepte une
création à une date passée.

L'agenda ne modifie jamais `Items` : un déplacement est rapporté et l'hôte l'applique (et
l'enregistre), le rendez-vous restant à sa place sinon. Il se fait de deux façons :

- **Glisser-déposer** sur un créneau de la grille, ou sur un jour de la semaine en liste ou du mois.
- **Sans glisser**, au clavier, au doigt ou à la souris : le bouton ⇄ du rendez-vous (« Déplacer
  Revue ») le saisit, chaque créneau ou jour affiche alors un bouton « Placer ici » (nommé « Placer
  ici : Revue, mercredi 10 juin 2026 10:00 ») qui l'y dépose ; Échap ou « Annuler le déplacement » le remet. La saisie reste active quand on change de
  période, si bien qu'un rendez-vous peut changer de semaine. Chaque étape est annoncée par une
  région live.

Un créneau donne le nouveau début ; un jour garde l'heure du rendez-vous. La durée ne change jamais,
et un dépôt à l'endroit où il commence déjà ne rapporte rien. La vue jour sans grille n'offre pas de
destination. `lyra-scheduler.js` n'est chargé que si `OnAppointmentMove` est posé, et ne fait que
donner au glisser les données que certains navigateurs exigent pour le commencer, puis marquer la
racine de `data-lyra-scheduler-carrying` à la tâche qui suit le `dragstart`, jusqu'au `dragend` ou au
dépôt ; il n'écrit aucun style. Les blocs ne laissent passer le pointeur vers les cellules que sous
cette marque : un bloc devenu transparent au pointeur pendant son `dragstart` voit son glisser
abandonné par certains Chromium (celui de Playwright 1.63), et un bloc d'une heure ne pourrait alors
pas être posé sur sa propre demi-heure.

Dans la grille horaire (vues jour et semaine, les deux orientations), la cellule visée par un glissé porte le
tireté habituel (`lyra-scheduler__drop`) et, quand le dépôt y déplacerait vraiment le rendez-vous, une ligne
d'atterrissage : un élément à part (`lyra-scheduler__drop-line`, posé en absolu dans la cellule, sans bordure d'un
seul côté ni attribut `style`), à l'heure de début du créneau, sur toute la largeur de la colonne du jour (sur toute
la hauteur de la ligne du jour en `Horizontal`), avec l'heure à côté (`lyra-scheduler__drop-time`, formatée comme
les en-têtes de créneaux, avec `Culture`). Elle suit le pointeur créneau par créneau, avec le même arrondi que le
dépôt, et disparaît au dépôt et quand le glissé s'arrête sans dépôt (Échap, dépôt hors des cellules). Un créneau où le
dépôt ne changerait rien (celui où le rendez-vous commence déjà) ne montre pas de ligne, comme il n'offre pas de
bouton « Placer ici » ; la région live dit alors que le rendez-vous reste à sa place. La couleur lit les jetons
`--lyra-color-accent-fill` et `--lyra-color-on-accent-fill`, claire comme sombre. Quand le glissé sort du planificateur,
`lyra-scheduler.js` pose `data-lyra-scheduler-outside` sur la racine (retirée au prochain `dragover` dedans ou à la fin
du glissé) et la feuille de style masque la ligne : la dernière cellule entrée reste la cible tant que le glissé dure.
Un navigateur qui ne donne pas la destination d'un `dragleave` fait aussi clignoter la ligne entre deux cellules,
jusqu'au `dragover` qui suit. À chaque nouveau créneau, la région live annonce « Relâchez pour déplacer Revue au mardi 9
juin 2026 11:00 » (texte `SchedulerDropAt`, dans les 24 langues), ou que le rendez-vous reste à sa place ; un glissé
interrompu l'annonce aussi. Aucun paramètre public : la ligne est toujours là. Les vues sans grille horaire (liste, mois)
gardent le seul tireté.

## Frise : `LyraTimeline`

| Paramètre | Rôle |
| --- | --- |
| `Layout` | `End` (défaut) : la ligne court sur le bord de début, les entrées après elle. `Start` : la ligne sur le bord de fin, les entrées avant elle, alignées contre elle. `AlternateEnd` : la ligne au milieu, les entrées de part et d'autre, chacune son tour, la première du côté de fin. `AlternateStart` : de même, la première du côté de début. |
| `Label` | Nom accessible de la frise (`string?`, texte localisé par défaut). |

Chaque entrée est un `LyraTimelineItem` : un titre (`Title`, `string?`, niveau de titre réglable par `Level`), une date, ou un texte de date à sa place, et un contenu libre.

`ChildContent` d'`LyraTimeline` reçoit les `LyraTimelineItem` ; celui d'`LyraTimelineItem` est le corps de l'entrée. `DateText` (`string?`) est la date telle que l'hôte la dit (« hier »), montrée à la place de la `Date` mise en forme.

Les côtés suivent le sens de lecture : `Start` est à gauche en français, à droite dans une langue lue
de droite à gauche. L'alternance est tirée du rang de l'entrée dans la liste par la feuille de style,
si bien qu'une entrée insérée au milieu décale les suivantes sans rendu supplémentaire. La frise
alternée est son propre conteneur (`container-type: inline-size`) : plus étroite que 30rem, elle
empile ses entrées après la ligne, quelle que soit la largeur de la fenêtre.

## Gantt : `LyraGantt`

```razor
<LyraGantt Tasks="Taches" @bind-View="Vue" @bind-Value="Choisie" OnTaskClick="Ouvrir" />
```

Une tâche est un `LyraGanttTask` : `Id`, `Title`, `Start` et `End` (`DateOnly`, le dernier jour
inclus), `Progress` (0 à 1), `Group`, `DependsOn` (identifiants des tâches à finir avant elle) et
`ColorIndex` (rang dans la palette des graphiques).

| Paramètre | Rôle |
| --- | --- |
| `Tasks` | Les tâches, dans l'ordre des lignes. |
| `View` / `ViewChanged` | Zoom (`LyraCalendarView`, comme `LyraScheduler.View`) : `Day` (une colonne par jour, fins de semaine grisées), `Week` (défaut, semaines ISO, du lundi) ou `Month`. |
| `ShowViewPicker` | Le choix jour, semaine, mois au-dessus du graphique ; sans liaison, le graphique garde le zoom choisi. |
| `ShowGroups` | Range les tâches sous leur groupe, chacun avec une barre qui couvre ses tâches ; les tâches sans groupe viennent d'abord. |
| `ShowDependencies` | Une flèche de la fin de chaque tâche attendue au début de la tâche qui l'attend ; quand la seconde commence trop tôt, la flèche revient par l'intervalle entre les deux lignes. Un identifiant inconnu est ignoré. |
| `ShowToday` | Un trait pointillé au milieu de la colonne du jour, lu sur le `TimeProvider` de l'hôte (l'horloge système sinon) et converti dans `TimeZone`. |
| `TimeZone` | Le fuseau qui décide quel jour est aujourd'hui (`TimeZoneInfo`, le fuseau local du processus par défaut, donc celui du serveur en rendu serveur : à renseigner avec celui du lecteur, comme `LyraScheduler.TimeZone`). Jamais nul. |
| `Value` / `ValueChanged` | L'identifiant (`string?`) de la tâche choisie : sa barre est contournée et `aria-pressed`. Un clic, Entrée ou Espace sur une autre tâche la choisit et lève `ValueChanged` ; sans liaison, le graphique garde la tâche cliquée. |
| `OnTaskClick` | La tâche activée par clic, Entrée ou Espace, qu'elle soit déjà choisie ou non. |
| `Label`, `Culture` | Nom accessible (`string?`, « Diagramme de Gantt » par défaut) et culture (`CultureInfo?`) des mois, numéros et en-têtes de semaine et dates. |

Le graphique refuse, par une `ArgumentException` dont le message nomme le défaut, ce qu'il ne saurait
dessiner : deux tâches de même `Id` (l’identifiant désigne une tâche pour `Value` et `DependsOn`) et un intervalle de plus de 36 500 jours entre la
première et la dernière date (une date de remplacement `0001-01-01` à côté de dates réelles en est la
cause habituelle : son en-tête compterait des millions de cellules). Des dates proches des bornes du calendrier
(`0001-01-01`, `9999-12-31`) se dessinent : l’axe et ses marges s’arrêtent au premier et au dernier jour, et une barre
qui touche le dernier jour finit au bord du graphique.

L'axe couvre les tâches avec une marge : deux jours avant et deux après au zoom jour, une semaine
entière de part et d'autre au zoom semaine, les mois entiers au zoom mois. Un jour mesure 32, 14 ou
4 pixels selon le zoom : le graphique s'élargit et défile en largeur dans son cadre, la colonne des
noms restant en place. Les deux colonnes partagent une hauteur de ligne fixe en pixels (36, en-tête
44), reprise dans la feuille de style. Un libellé tient dans sa barre quand il y entre, sinon il suit
la barre ; un halo de la couleur de surface le garde lisible sur la partie remplie comme sur la grille.

Accessibilité : chaque barre porte un vrai `<button>` placé par un `foreignObject`, atteint par Tab,
activé nativement par Entrée et Espace, nommé par son titre, ses dates, son avancement et ce qu'il
attend (« Serveur, du 14 septembre 2026 au 30 septembre 2026, 20 % fait, après Entretiens
utilisateurs »). Le dessin lui-même est masqué aux technologies d'assistance.

## Déroulement : `LyraStepTimeline`

Le déroulement d'une exécution, sur le modèle de celui des pipelines d'une application cliente : une ligne par étape,
son nom à gauche, une piste grise sur toute la durée de l'exécution, une barre colorée à l'endroit et
sur la durée où l'étape a tourné, la durée à droite, et sous les barres la liste des étapes jamais
démarrées (« Jamais démarrées : Confirm, Record release »), nommées plutôt que dessinées puisqu'elles
n'ont occupé aucun temps. L'en-tête porte `0s` et la durée totale (`20m15`).

`Steps` (`IReadOnlyList<LyraStepTimelineStep>`) liste les étapes, dans l'ordre où les lignes les montrent.

Une étape est un `LyraStepTimelineStep(Name, StartedAt, CompletedAt, Status, Secondary)` :
`StartedAt` nul la range parmi les jamais démarrées, `CompletedAt` nul avec le statut `Running` la fait
courir jusqu'à l'instant présent (le `TimeProvider` de l'hôte, l'horloge système sinon), `Secondary` met son nom en italique et en gris
(préparation, nettoyage). `LyraStepTimelineStatus` donne la couleur : `Success` succès, `Failed`
danger, `Running` accent, `Skipped` et
`Cancelled` bordure.

`Columns` ajoute à droite des durées des colonnes de valeurs alignées d'une ligne à l'autre
(`LyraStepTimelineColumn(Title, Value)`, avec `Description` en infobulle de l'en-tête) : la durée
habituelle d'une étape, sa dernière durée, ce qu'elle a consommé. Une cellule sans valeur reste vide à sa
place ; une colonne qu'aucune étape ne remplit n'est pas dessinée. L'en-tête étant masqué aux
technologies d'assistance, chaque valeur est lue avec son titre (« Habituelle : 1m40 »).
`LyraStepTimelineStep.ExpectedDuration` fait remplir la barre d'une étape en cours jusqu'à sa durée
habituelle, puis une seconde couche repartant de la gauche mesure le dépassement, pleine au double ; la
proportion est lue (« 50 % de la durée habituelle écoulés », « au-delà de la durée habituelle »). Une
étape terminée n'a pas de remplissage.

L'axe va du premier début à la dernière fin. Une étape trop brève garde 0,6 % de largeur pour rester
visible, une fin antérieure à son début (horloges en désaccord) est ramenée à une durée nulle, et une
exécution sans durée donne à chaque barre toute la largeur. Les durées s'écrivent comme dans un
journal : `42s`, `3m05`, `1h20`. Chaque ligne annonce son statut et son départ par un texte réservé
aux lecteurs d'écran (« en échec, démarrée à 1m00, durée 2m00 »).

## Expression cron : `LyraCronEditor`

```razor
<LyraCronEditor @bind-Value="Planification" Format="LyraCronFormat.WithSeconds" TimeZoneLabel="UTC" />
```

Un éditeur d'expression cron lié à un `string` (`Value`/`ValueChanged`/`ValueExpression`, donc dans un `EditForm`
comme les autres champs). Il sert à planifier un redémarrage de serveur ou des pipelines de nuit
(`0 30 1 * * 1,5`, six champs avec secondes, en UTC) : on règle une planification sans connaître la syntaxe,
et la syntaxe reste disponible.

| Paramètre | Rôle |
| --- | --- |
| `Value` / `ValueChanged` | L'expression. Nulle ou vide : aucune planification, aucun choix n'est sélectionné, l'éditeur montre « Aucune planification définie » et la valeur ne change pas tant qu'un choix n'est pas fait ; « Tous les jours » écrit alors minuit (`0 0 * * *`). L'éditeur montre ce que l'hôte détient : voir « Refuser une valeur » ci-dessous. |
| `Format` | `LyraCronFormat.Standard` (défaut) : cinq champs (minute, heure, jour du mois, mois, jour de la semaine). `LyraCronFormat.WithSeconds` : six champs, les secondes d'abord. Un changement de format montre aussitôt la dernière valeur passée par l'hôte, lue dans le nouveau format, même pendant un enregistrement ou à la place d'un texte inachevé ; une expression de l'autre format est une erreur affichée, jamais réécrite. |
| `TimeZone` | Le fuseau (`TimeZoneInfo?`, UTC si nul) dans lequel les champs sont lus, donc celui des prochaines exécutions. |
| `TimeZoneLabel` | Le nom du fuseau écrit sous le sens de la planification (`string?`) ; l'identifiant de `TimeZone` (`UTC` par défaut) si nul. |
| `Label` | Nomme le groupe ; nul, le libellé de l'`LyraFormField` englobant (par `aria-labelledby`), sinon « Planification ». |
| `Disabled`, `ReadOnly` | Désactive tous les champs ; ou montre la planification, son sens et ses exécutions sans laisser l'expression changer. |

`Id`, `Class`, `Size` et `PresetName` sont ceux de `LyraInputBase` ([public-api-conventions.md](public-api-conventions.md)).

- **Choix simples** (une barre de sélection) : tous les jours à HH:MM ; des jours de la semaine choisis (sept boutons
  à bascule, dans l'ordre de la culture, au moins un reste choisi) à HH:MM ; toutes les N heures à la minute voulue ; un jour
  du mois (1 à 31) à HH:MM. Chacun n'affiche que ses réglages et écrit son expression dès qu'il est choisi (`30 1 * * 1,5`,
  `0 */6 * * *`) ; avec `WithSeconds` le champ des secondes vaut 0. N vaut 1, 2, 3, 4, 6, 8 ou 12, les diviseurs de 24 :
  `*/7` tourne à 0, 7, 14 et 21 h puis à minuit, trois heures après, ce n'est pas « toutes les 7 heures ». Un nombre
  hors bornes est ramené à la borne et le champ montre le nombre retenu.
- **Parcourir les choix ne perd rien** : les flèches du clavier sélectionnent chaque choix au passage, comme dans tout
  groupe de boutons radio, et chacun écrit son expression. Tant qu'aucun réglage n'est modifié, l'expression de départ est
  gardée : revenir sur « Avancé », ou sur le choix dont elle venait, la remet telle qu'elle était écrite. Modifier un réglage
  (une heure, un jour) ou taper une expression valide en fait la nouvelle expression de départ ; un nombre ramené à celui qui
  était déjà retenu ne modifie rien.
- **Avancé** : le champ de l'expression brute, avec les noms des champs dans l'ordre. Chaque frappe est relue ;
  tant que le texte n'est pas une expression valide du format, l'erreur s'affiche sous le champ (`role="alert"`, relié
  par `aria-describedby`, champ marqué `aria-invalid`) et **la valeur liée n'est pas modifiée**. L'`EditContext` du formulaire porte
  alors l'erreur : `EditForm` ne soumet pas l'ancienne valeur à la place du texte affiché. Une valeur liée invalide est
  montrée telle quelle, avec son erreur, conservée, et retient aussi le formulaire ; un éditeur désactivé ou en lecture
  seule ne le retient pas. Un choix simple fait après une frappe part des réglages de la dernière expression valide tapée, ou de
  la valeur que l'hôte a passée depuis (il a refusé l'expression, ou changé la valeur pendant qu'un texte restait inachevé).
- **Ce qui est montré est ce que l'hôte détient** : quand aucun enregistrement ne court et que l'hôte s'est rendu, le choix, ses
  réglages, l'expression, son sens et les prochaines exécutions décrivent tous la valeur de l'hôte ; seul un texte inachevé fait
  exception : il est montré sans sens ni exécutions et retient le formulaire. Prendre un choix écrit donc toujours
  l'expression des réglages montrés (ou celle de départ, d'où ils viennent), et la passe à l'hôte si elle diffère de la sienne.
- **Refuser une valeur** : l'hôte ne l'affecte pas, ou son `ValueChanged` échoue. Quand le dernier `ValueChanged` en cours a fini,
  l'éditeur montre la dernière valeur que l'hôte lui a passée depuis le choix ou la frappe : l'ancienne s'il a refusé, une autre s'il
  l'a normalisée. Un hôte qui ne s'est pas rendu depuis n'a rien refusé : son prochain rendu décide, ou l'échec de son gestionnaire.
  Rien n'est écrit à l'écran pour dire pourquoi : le message est à l'hôte.
  - Un hôte asynchrone **rend sa tâche** (`async Task`). Tant qu'un enregistrement court, l'éditeur garde ce qui est choisi ou tapé,
    quelle que soit la valeur que l'hôte passe (au même `Format`) : l'ancienne, celle d'un enregistrement précédent
    (normalisée, ou remise après un échec), ou une valeur venue d'ailleurs, qui n'est donc montrée qu'à la fin, si l'hôte la détient encore. La fin du dernier
    enregistrement décide, dans quelque ordre qu'ils finissent.
  - Un hôte optimiste (il affecte, enregistre, puis remet l'ancienne valeur en cas d'échec) ne remet l'ancienne que si sa valeur est encore
    celle de l'enregistrement qui échoue, ou réaffecte la sienne quand le suivant réussit : l'éditeur montre à la fin ce que l'hôte détient.
  - Sans la tâche (`async void`, ou une tâche lancée sans être attendue), `ValueChanged` finit aussitôt : la valeur pas encore affectée
    passe pour un refus et l'ancienne revient. Affectée plus tard, elle est montrée comme une valeur venue d'ailleurs : si un choix simple
    l'écrit (`0 4 * * *`), l'éditeur **quitte « Avancé » pour ce choix** et le champ où l'on tapait disparaît.
  - Une exception du gestionnaire, immédiate ou tardive, va à l'`ErrorBoundary` englobant, sinon au moteur de rendu (sur Blazor Server, elle
    ferme alors le circuit, comme celle d'un clic) : un hôte qui veut garder la page l'attrape et affiche son message.
- **Un texte inachevé n'est jamais coupé par une valeur de l'hôte** : un texte tapé qui n'est pas encore une expression reste dans son
  champ et retient le formulaire, que l'hôte repasse la même valeur ou une autre, pendant un enregistrement ou non. Choisir un choix
  simple en sort. Un éditeur verrouillé (`Disabled` ou `ReadOnly`), où personne ne peut le finir, montre à sa place la valeur
  de l'hôte (pendant un enregistrement, l'expression en cours d'enregistrement) ; le texte ne revient pas au déverrouillage. Un
  changement de `Format` remplace aussi le texte par la valeur de l'hôte. Sans texte inachevé ni enregistrement en cours, une
  valeur changée par l'hôte est montrée aussitôt.
- **Remettre la valeur de l'hôte** à la place d'un texte inachevé : l'hôte appelle `EditContext.MarkAsUnmodified()` (ou
  `MarkAsUnmodified(champ)`) et se rend ; l'éditeur reprend la valeur et libère le formulaire. Sans `EditContext`, ou pour passer à un autre
  enregistrement, il change la `@key` de l'éditeur.
  - Appelé **pendant un enregistrement**, `MarkAsUnmodified` ne remplace pas le texte inachevé : un gestionnaire qui vient d'enregistrer
    l'appelle aussi, et rien ne distingue les deux. À la fin du dernier enregistrement l'éditeur garde le texte et marque de nouveau son
    champ comme modifié (`OnFieldChanged` est donc levé) ; un `MarkAsUnmodified` appelé ensuite est suivi. Pour annuler sans
    attendre, l'hôte change la `@key`. Sans texte inachevé, le champ reste non modifié.
- **Lecture d'une expression existante** : une expression qu'un choix simple écrirait (aux équivalences près :
  `*/6`, `0,6,12,18` ou `0-23/6` sont « toutes les 6 h »), est montrée avec ce choix et ses réglages ; toute autre expression
  sélectionne « Avancé ». Rien n'est réécrit à la lecture.
- **Pas pour un crontab Linux** : l'éditeur suit Cronos, où un jour doit convenir **aux deux** champs de jours. Le cron d'Unix
  se contente de l'un des deux : `0 0 13 * 5` y tourne tous les 13 **et** tous les vendredis, alors que l'éditeur annonce les seuls
  vendredis 13. Ne pas s'en servir pour écrire ou relire un crontab : le sens et les prochaines exécutions affichés y seraient faux.
- **Syntaxe lue**, celle de Cronos (comparée à Cronos 0.13.0) : `*` et son synonyme `?`, seuls ou avec un pas (`*/n`), dans tous
  les champs ; valeurs, plages `a-b`, listes, pas (`a-b/n`, `a/n`) ; une plage à l'envers fait le tour (`22-2`, `FRI-MON`,
  `NOV-FEB`) ; noms anglais à trois lettres des mois et des jours, `7` pour dimanche. Une étoile ne se mélange pas à une liste
  (`*,5` est refusé). Les champs sont séparés par des espaces ou des tabulations ; une espace insécable tapée ou collée est
  remplacée par une espace ordinaire. Quand les deux champs de jours sont restreints, un jour doit convenir **aux deux** :
  `0 0 13 * 5` est le vendredi 13, `0 3 1-7 * 0` le premier dimanche du mois. La lecture champ par champ le rappelle en toutes lettres.
- **Syntaxe non lue** : `L`, `L-3`, `LW`, `15W` (jour du mois), `5L`, `5#2` (jour de la semaine) et les macros
  (`@every_second`, `@every_minute`, `@hourly`, `@daily`, `@midnight`, `@weekly`, `@monthly`, `@yearly`, `@annually`). Cronos les
  comprend : l'éditeur ne dit donc pas qu'elles sont fausses, il dit que l'aperçu est indisponible. Déjà liée, une telle
  expression est conservée et le formulaire se soumet ; tapée, elle n'est pas écrite dans la valeur et retient le
  formulaire. Le `H` de Cronos (répartition), qui exige une graine, est une erreur.
- **Sens et prochaines exécutions** : une phrase dans la langue de l'interface (une phrase complète pour les quatre choix,
  une lecture champ par champ pour une expression libre) et les cinq prochaines exécutions (`<time datetime>`), calculées par
  l'éditeur sans dépendance (un lecteur interne, aucun paquet ajouté) à partir de l'horloge de l'hôte (`TimeProvider`),
  dans `TimeZone`. La recherche porte sur environ neuf ans : une planification plus rare en montre moins de cinq (deux pour
  `0 0 29 2 *`), ou aucune. Les changements d'heure suivent Cronos. Une heure locale qui n'existe pas (à Paris, le dernier
  dimanche de mars) a lieu au premier instant après le saut. Dans l'heure répétée (le dernier dimanche d'octobre), une heure fixe
  (`30 2 * * *`) n'a lieu qu'une fois, à son premier instant, et un intervalle (une étoile, une plage ou un pas dans les
  secondes, les minutes ou les heures : `30 * * * *`, `0 */2 * * *`) a lieu aux deux passages. Les dates et les noms
  de jours suivent `CurrentCulture`, les textes `CurrentUICulture` (les 24 langues du paquet).
- **Accessibilité** : un groupe nommé, la barre de sélection et celle des N heures en `radiogroup`, des champs numériques nommés (« Heures »,
  « Minutes »), des boutons de jour à `aria-pressed` et au nom complet du jour, une phrase en `role="status"`.
  Aucun style en ligne ; la mise en page passe à la ligne dans un conteneur étroit.

## Preuves et limites

- Tests bUnit : `TimelineLayoutTests`, `GanttComponentTests` (plage, lignes et groupes, barres,
  flèches, en-têtes, ligne du jour, boutons nommés, zoom non lié), `StepTimelineComponentTests`
  (placement, largeur minimale, cas dégénérés, formats, rendu), `StepTimelineColumnsTests` (colonnes,
  remplissage et dépassement, statuts).
- Rendus vérifiés dans Chromium sans serveur, sur des pages statiques produites par bUnit avec la
  feuille réelle : les quatre dispositions de la frise (et leur repli sous 30rem), le Gantt au zoom
  semaine en clair et en sombre, le déroulement réussi.
- Le Gantt ne fait pas défiler son cadre jusqu'à aujourd'hui à l'ouverture, faute de script ; ses
  libellés sont placés sur une largeur de caractère estimée, pas mesurée.
