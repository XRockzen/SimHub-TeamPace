# Guide de design des plugins SimHub

Ce guide décrit comment est conçue l'interface de **TeamPace**, le plugin de référence, pour que
d'autres plugins SimHub aient le même visage. Il s'adresse à la personne ou à l'agent IA qui
dessine un écran. Il se suffit à lui-même : les valeurs exactes sont dans les tableaux, le code
WPF prêt à copier est en annexe.

**Comment s'en servir**

1. Lire les chapitres 1 à 3 avant de dessiner quoi que ce soit : ils disent quoi montrer.
2. Copier l'annexe A (styles) et l'annexe B (composants) dans le plugin, en changeant l'espace de noms.
3. Construire les écrans avec ces composants, sans écrire de couleur ni de taille ailleurs.
4. Relire chaque écran avec la liste de contrôle du chapitre 12.

Les règles valent pour tous les plugins. Ce qui dépend du sujet (couleurs de catégories, de
sessions, de pilotes) est signalé **« selon le sujet »** : à reprendre si votre plugin parle de la
même chose, à remplacer sinon.

| | |
|---|---|
| ![Une page de tableau](https://raw.githubusercontent.com/XRockzen/SimHub-TeamPace/main/docs/images/01-carriere-comparaison.png) | ![Une page de réglage](https://raw.githubusercontent.com/XRockzen/SimHub-TeamPace/main/docs/images/13-strategie.png) |
| Une page de consultation : menu, titre, tableau | Une page d'édition : menu, synthèse, frise, réglage, tableau |
| ![Un résumé](https://raw.githubusercontent.com/XRockzen/SimHub-TeamPace/main/docs/images/07-analyse-cote-a-cote.png) | ![Les overlays](https://raw.githubusercontent.com/XRockzen/SimHub-TeamPace/main/docs/images/17-overlay.png) |
| Un résumé : une question par ligne | En jeu : très peu, très gros |

---

## 1. L'idée

Un pilote ouvre le plugin entre deux relais. Il cherche **une réponse**, pas un tableau de bord. Il
doit la trouver en quelques secondes, sans lire de mode d'emploi.

Sept principes, dans l'ordre où ils tranchent un désaccord :

1. **Un sujet à la fois.** Un menu à gauche, une page à droite. Deux sujets font deux pages, jamais
   une page plus longue.
2. **La réponse d'abord.** Le chiffre qui répond à la question est le plus gros et le plus haut. Le
   détail vient dessous, ou au clic, ou au survol.
3. **Enlever plutôt qu'ajouter.** Chaque élément doit justifier sa place : « si je l'enlève, à
   quelle question ne peut-on plus répondre ? ». Pas de réponse, pas d'élément.
4. **Laisser respirer.** Le vide sépare mieux qu'un cadre. Une page à moitié vide est une page
   réussie, pas une page à remplir.
5. **La couleur veut dire quelque chose.** Elle n'est jamais là pour décorer. Le même sens a la même
   couleur partout.
6. **Pas d'explication à l'écran.** Si une phrase est nécessaire pour comprendre, c'est l'écran
   qu'il faut revoir. Ce qui reste à expliquer va dans un « ? » au survol.
7. **Rester chez SimHub.** Le plugin vit dans la fenêtre de SimHub, avec son fond et ses contrôles.
   Il n'installe pas sa propre identité par-dessus.

---

## 2. Quelle information donner

### Ce qu'on montre

- **Ce qui aide à décider ou à progresser** : un écart, un classement, une tendance, un reste.
- **La comparaison plutôt que la valeur brute.** « 1:53.712 » n'apprend rien seul ; « +0.634 »
  derrière un coéquipier apprend tout.
- **Le résultat, avec son unité.** Trois chiffres bien choisis valent mieux que douze.
- **L'état, quand il change ce qu'on peut faire** : modifications non enregistrées, montre absente.

### Ce qu'on ne montre pas

- **Ce qui est évident** : « Cliquez sur une ligne pour l'ouvrir », « Voici vos sessions ».
- **Ce qui ne sert à aucune décision** : identifiants, chemins de fichiers, valeurs internes,
  horodatages à la seconde.
- **Ce qui est nul ou normal.** « 0 contact », « aucune pénalité » ne s'affichent pas : seule
  l'exception s'affiche.
- **Ce qui est déjà dit ailleurs sur l'écran.** Le circuit du titre n'est pas répété à chaque ligne.
- **Un sous-titre qui explique le titre.** Un sous-titre porte un fait (« Portimão · GT3 · 4 h »)
  ou n'existe pas.

### Les quatre étages

| Étage | Ce qu'on y met | Comment |
|---|---|---|
| 1. Visible | La réponse | Le titre, les chiffres clés, le tableau |
| 2. Au survol | La précision sur ce qu'on regarde | Infobulle : la valeur complète, d'où elle vient |
| 3. Au clic | Le détail | La ligne ouvre sa page, un bouton déplie un tableau |
| 4. À la demande | Le mode d'emploi | Le « ? » à côté d'un mot, le bouton « ? » de la page |

Une information descend d'un étage dès qu'elle ne sert pas à tout le monde, à chaque visite.

### Honnêteté des chiffres

- Une valeur **mesurée**, une valeur **par défaut** et une valeur **modifiée à la main** ne se
  ressemblent pas : texte normal, texte atténué, texte et bordure ambre.
- Une estimation porte « ≈ ». Une valeur absente s'écrit « — », jamais « 0 », « N/A » ou « --:-- ».
- La précision affichée est celle qu'on a vraiment : 1 000e pour un chrono, une décimale pour une
  estimation en tours.

---

## 3. Le vocabulaire

### La voix

- **Français simple**, celui qu'on emploie dans les stands. Une phrase courte plutôt que deux.
- **« Vous »** dans toute l'interface, les messages et les notifications.
- **« Tu »** uniquement quand un coach parle de pilotage : « Freine 15 m plus tard ». Une phrase de
  coaching commence par un verbe et contient une valeur.
- **Pas d'enthousiasme, pas d'excuse.** Ni « Super ! », ni « Oups ». Pas de point d'exclamation.

### Les mots

- **Un mot par chose, le même partout** : relais, arrêt, tour, session, qualif, essais, rythme,
  écart, record. On ne passe pas de « relais » à « stint ».
- Les termes du jeu et du milieu restent quand le joueur les connaît ainsi : pitwall, overlay,
  coaching, GT3. Le jargon informatique jamais : pas de « parser », « cache », « DNF » (→ *Abandon*).
- **Un bouton dit ce qu'il fait** avec un verbe à l'infinitif ou un nom sans ambiguïté :
  « Enregistrer », « Ajouter un tour », « Tous les virages ». Jamais « OK », « Valider », « Go ».
- Un bouton qui mène ailleurs finit par « → » : « Télémétrie → ».

### L'écriture

| Règle | Oui | Non |
|---|---|---|
| Majuscule à la première lettre seulement | Tours par pilote | TOURS PAR PILOTE, Tours Par Pilote |
| Vrai pluriel | 1 tour, 3 tours | 3 tour(s) |
| Point final aux phrases, pas aux titres ni aux étiquettes | Aucune session avec ces filtres. | Bilan. |
| Pas d'italique (sauf un chrono invalidé, entre parenthèses) | Réglage manuel | *Réglage manuel* |
| Point médian entre deux faits | Course · 4 h · GT3 | Course - 4 h / GT3 |
| « — » pour une absence | — | N/A, 0, vide inexpliqué |
| Espace avant « : », « ? », « % » et les unités | 88 %, 12 km | 88%, 12km |

### Les nombres

Une règle à retenir : **un temps s'écrit comme sur un écran de chronométrage, tout le reste
s'écrit en français.**

| Quoi | Format | Exemple |
|---|---|---|
| Chrono | m:ss.mmm | 1:53.712 |
| Écart | signe, point, 3 décimales (2 en jeu) | +0.634, −0.14 |
| Durée en secondes | point, avec l'unité | 0.41 s, 38 s |
| Durée longue | heures et minutes | 47 min, 4 h, 2 h 07 |
| Autre quantité | virgule | 3,05 L, 5,38 km, 0,7 tour |
| Date | courte dans une ligne, en toutes lettres en titre | 02/11/26 20:50, Lundi 21 décembre 2026 |
| Il y a peu | relatif | à l'instant, il y a 3 h |
| Position | P + rang | P6 |

- Le signe moins est le vrai « − » (U+2212), pas le trait d'union.
- Un écart garde toujours son signe. Un écart nul n'en a pas.
- L'écart vient après la valeur, plus petit et coloré : **1:53.712** +0.634.
- Un champ de saisie accepte la virgule **et** le point.
- Afficher en décimales françaises se demande explicitement (`fr-FR`), un chrono en culture
  invariante : ne jamais dépendre de la langue de Windows.

---

## 4. La mise en page

### Le gabarit

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ Onglet 1  Onglet 2  Onglet 3 │ contexte (pilotes…)   Cloche  Action  Réglages │  barre
├──────────────────────────────────────────────────────────────────────────────┤
│ ←   Fil › d'Ariane                                                           │
│     Titre de la page  [badge]  un fait                    Action →       ?   │  en-tête
│                                                                              │
│ ┌ Menu ─────────┐      Titre du panneau ?                         [bouton]   │
│ │▌ Choisi  état │      un fait                                               │
│ │  Autre        │      ┌──────────────────────────────────────────────────┐  │
│ │  ───────      │      │  Carte, tableau ou graphique                      │  │
│ │  Filtres      │      └──────────────────────────────────────────────────┘  │
│ └───────────────┘      ┌──────────────────────────────────────────────────┐  │
│      216 px        24  │                                                   │  │
│                        └──────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────────────────────────────┘
```

- **Barre du haut** : 3 à 5 onglets, les grands sujets. À droite, les actions globales (nouveautés,
  mise à jour, réglages). Jamais de réglage d'écran ici.
- **En-tête de page** : le titre dit où l'on est. Retour et fil d'Ariane seulement si l'on est
  descendu dans un détail.
- **Menu de gauche** : 216 px, puis 24 px de vide, puis la page. Il porte les pages du sujet, puis
  sous un filet les filtres ou interrupteurs qui agissent sur la page. Il peut afficher un état
  court à droite de chaque entrée (« Activé », « 4 arrêts »).
- **La page de droite** : un titre, puis au plus trois blocs. Le quatrième bloc est une autre page.
- **Largeur** : un tableau prend toute la place ; un formulaire s'arrête à 860 px, un texte à 700 px.

### Les espaces

Multiples de 4, et toujours les mêmes aux mêmes endroits.

| Où | Valeur |
|---|---|
| Marge de la fenêtre du plugin | 10 |
| Menu → page | 24 |
| Titre du panneau → contenu | 14 |
| Entre deux cartes | 12 |
| Intérieur d'une carte | 16 horizontal, 12 vertical |
| Hauteur d'une ligne de réglage | 34 |
| Hauteur d'une ligne de tableau | 31 |
| Marge à gauche d'une cellule | 12 |
| Entre deux boutons | 6 à 8 |

### Les arrondis

| Rayon | Pour |
|---|---|
| 3 | badge, petite jauge |
| 4 | bouton, entrée de menu, onglet de page, champ, ligne |
| 8 | carte, tableau, fenêtre surgissante, bandeau |
| moitié de la hauteur | pastille, puce, interrupteur, numéro rond |

Pas d'ombre, sauf sous ce qui flotte (notification). Pas de dégradé.

### Quand la place manque

- Un tableau **retire des colonnes** dans un ordre décidé à l'avance, de la moins utile à la plus
  utile. Il ne réduit pas le texte et ne défile pas de côté.
- Un nom trop long finit par « … » avec le nom complet dans l'infobulle. Un chrono n'est **jamais**
  coupé.
- Tester à 1100, 1500 et 1900 px de large, et avec le nombre maximal d'éléments comparés.

---

## 5. Les couleurs

### Le fond

Le plugin n'a **pas de couleur de fond** : il laisse voir celle de SimHub (autour de `#222328`). Les
surfaces sont du **blanc très transparent** posé dessus. Le plugin suit ainsi le thème de SimHub sans
rien faire, et les surfaces restent accordées entre elles.

| Nom | Valeur | Rôle |
|---|---|---|
| `Panel` | blanc 14/255 | carte, tableau, barre |
| `HeaderBg` | blanc 22/255 | en-tête de tableau, survol d'un bouton, filet de menu |
| `Hover` | blanc 20/255 | ligne ou entrée survolée |
| `Track` | blanc 40/255 | partie vide d'une jauge |
| `Line` | blanc 18/255 | filet entre deux lignes |
| `GridLine` | blanc 26/255 | grille d'un graphique |
| `Axis` | blanc 80/255 | axe, zéro |
| `Edge` | blanc 68/255 | bordure d'un contrôle |
| `Field` | noir 60/255 | fond d'un champ de saisie |
| `Selected` | ambre 34/255 | ligne choisie dans un tableau |
| `Popup` / `PopupEdge` | `#2C2D33` / `#4A4C55` | ce qui flotte : opaque, sinon le texte dessous se lit |
| `Well` | `#1B1C21` | creux, plus sombre que la page |

### Le texte : trois niveaux, pas plus

| Nom | Valeur | Pour | Contraste sur une carte |
|---|---|---|---|
| `Text` | `#E8E9EC` | ce qu'on vient lire | 11,0 |
| `Muted` | blanc 166/255 | étiquettes, en-têtes de colonnes, notes | 6,6 |
| `Faint` | blanc 128/255 | unités, absences, répétitions | 4,6 |

Rien n'est écrit plus pâle que `Faint`. Le blanc pur est réservé au texte posé sur une couleur
pleine et au titre de page.

### Le sens

| Nom | Valeur | Veut dire | Ne veut jamais dire |
|---|---|---|---|
| `Accent` | `#2196F3` | ce qui est choisi ou actionnable : onglet, entrée de menu, interrupteur, action principale | une donnée |
| `AccentSoft` | accent 38/255 | le fond de ce qui est choisi | |
| `Link` | `#7FB6F0` | un texte cliquable | |
| `Green` | `#66BB6A` | le meilleur, un gain, tout va bien, un état en marche écrit en toutes lettres (« Activé ») | un contrôle allumé (c'est l'accent) |
| `Red` | `#EF9A9A` | un retard, une perte : **en texte** | |
| `Alert` | `#EF5350` | la même chose **en forme** : barre, point, compteur | un texte courant |
| `Amber` | `#FFC857` | nous, l'élément choisi dans les données, modifié à la main, à surveiller | une erreur |
| `Purple` | `#CE93D8` | meilleur secteur, amélioration personnelle (usage du chronométrage) | |
| `Info` | `#5AA9F0` | une donnée neutre dans un graphique | un lien |

Trois règles qui évitent les erreurs :

- **Rouge et vert disent « mauvais » et « bon » pour l'utilisateur**, pas « plus » et « moins ».
  Un écart de −0.20 est vert si l'on est devant, rouge si c'est un adversaire qui va plus vite.
- **Le rouge existe en deux forces.** `#EF5350` en petit texte sur fond sombre fatigue et manque de
  contraste : le texte prend `Red`, la forme prend `Alert`.
- **La couleur n'est jamais seule** à porter le sens : un signe, une étoile ★, un mot ou une position
  dit la même chose. L'interface reste lisible en noir et blanc.

### Une couleur, trois formes

Les mêmes teintes reviennent (le bleu peut être l'accent, un pilote ou une catégorie). C'est la
**forme** qui lève le doute :

| Forme | Porte |
|---|---|
| **Badge plein**, texte blanc gras | une catégorie, un type |
| **Trait, point ou nom coloré** | une personne |
| **Bordure ou barre à gauche**, fond très léger | une sélection, une action |

### L'échelle du bon au mauvais

Pour une usure ou une perte continue : `#4CAF7D` → `#F2B13C` → `#EF6C5A`, interpolée. Une seule
fonction (`Ui.Scale`), utilisée partout. La valeur est toujours écrite à côté.

### Les séries sans signification

Pour distinguer des circuits ou des voitures, douze teintes dans un ordre fixe (`Ui.Series`). Au-delà
de quatre ou cinq courbes, on ne compte plus sur la couleur : on nomme au survol, on met en avant
celle qu'on regarde et on atténue les autres.

### Selon le sujet

À reprendre à l'identique dans un plugin qui parle de la même chose.

| Sujet | Valeurs |
|---|---|
| Pilotes comparés, dans l'ordre | `#378ADD`, `#D85A30`, `#1D9E75`, `#9F8FEF` (4 au plus) |
| Le nom d'un pilote en texte | sa couleur mêlée à 25 % de blanc |
| Catégories, en badge | Hyper `#B71C1C` · LMP2 `#1565B0` · LMP3 `#6A1E8E` · GT3 `#2E7D32` · GTE `#E65100` · autre `#424242`, à 80 % |
| Type de session, en badge | Course `#1565B0` · Qualif `#6A1E8E` · Essais `#2E7D32`, à 80 % |
| Mode, en badge | En ligne `#1F6FB5` · Équipage `#5E4B8B` · Hors ligne `#55585F` |
| Fréquence cardiaque | du vert (calme) au rouge (tendu) |

---

## 6. La typographie

La police est celle de SimHub (Segoe UI) : on ne la change pas dans la fenêtre. Sept tailles, et
aucune autre :

| Taille | Graisse | Pour |
|---|---|---|
| **22** | demi-gras | le titre de la page |
| **18** | demi-gras | le titre du panneau, les chiffres clés |
| **16** | demi-gras | un chiffre mis en avant dans une carte |
| **14** | demi-gras ou normal | titre de carte, entrée de menu, onglet principal |
| **13** | normal | tout le reste : le corps du plugin |
| **12** | normal | étiquette, en-tête de colonne, écart, note, petit bouton |
| **11** | gras (badge) ou normal (axe) | badge, graduation, texte à l'étroit |

- **Rien sous 11.** Si le texte ne tient pas, il y en a trop.
- La hiérarchie se fait par la **taille et la clarté**, pas par le gras : une page a rarement plus de
  trois choses en gras. Un tableau n'a en gras que le meilleur chrono et l'élément choisi.
- Ni majuscules, ni soulignement, ni italique pour insister.

---

## 7. Les composants

### Entrée de menu (`SideMenuItem`)

Texte 14, barre d'accent de 3 px à gauche et fond `AccentSoft` quand elle est choisie. À droite, un
état facultatif en 12. Les entrées sont des noms courts, pas des verbes.

### Titre de panneau (`Ui.PanelTitle`)

Titre 18, un « ? » facultatif, un fait facultatif dessous, et à droite ce qui agit sur **toute** la
page (un interrupteur, une liste, des chiffres clés).

### Carte (`Ui.Card`, `Ui.Section`)

Fond `Panel`, rayon 8, sans bordure. Un titre 14 si la page a plusieurs cartes, aucun si elle est
seule. **Pas de carte dans une carte.** Une barre ambre de 3 px à gauche signale la carte qui règle
l'élément choisi ailleurs dans la page.

### Ligne de réglage (`Ui.Row`)

Nom à gauche (190 px), contrôle au milieu (440 px au plus), valeur ou bouton à droite. Les mêmes
colonnes sur toutes les cartes : l'œil descend tout droit. L'unité est à côté du nom, en `Faint`.

### Boutons

| Bouton | Quand |
|---|---|
| Contour (`NavBtn`) | par défaut |
| Petit contour (`SmallBtn`) | dans une carte ou un titre |
| Allumé (`Ui.SetOn`) : bordure d'accent, fond léger | l'action utile maintenant (« Enregistrer ») |
| Plein accent | une seule fois par écran, pour une proposition du plugin (« Installer ») |
| Lien | une action secondaire dans une phrase (« auto », « Vérifier les mises à jour ») |

Un bouton impossible est à 40 % d'opacité, avec la raison dans l'infobulle. Une suppression demande
une confirmation qui nomme ce qui va disparaître, et pour qui.

### Choisir

| Contrôle | Pour |
|---|---|
| Interrupteur (`SwitchToggle`) | oui ou non, effet immédiat |
| Puces (`ChipToggle`) | plusieurs choix à la fois, peu nombreux |
| Onglets de page (`PageTab`) | 2 à 4 vues du même sujet |
| Badges cliquables (`Ui.MenuTags`) | filtrer par catégorie ; aucun allumé = tout |
| Liste déroulante | plus de 4 choix |
| Curseur | une valeur qu'on règle à l'œil, avec la valeur écrite à droite |

Les listes, curseurs, cases et champs restent **ceux de SimHub** : on ne les redessine pas.

### Badge (`Ui.Badge`)

Rayon 3, texte 11 gras blanc sur couleur pleine. Un ou deux mots. Au plus deux badges par ligne ;
au-delà, « +1 » avec le détail au survol.

### « ? » (`Ui.HelpMark`)

Un petit rond à côté du mot à expliquer, l'explication au survol en 100 ms. Une à trois phrases. Il
dit **ce que le nom ne dit pas** : comment c'est calculé, ce que l'action change ailleurs. Une page où
chaque ligne a son « ? » est une page dont les noms sont à revoir.

### Notification

Rond coloré, une phrase, un détail dessous avec l'heure. Trois au plus à l'écran, la dernière résume
les autres. Elle disparaît seule en 12 s et reste dans la liste de la cloche. Cliquer dessus ouvre ce
dont elle parle.

### Pictogrammes

Uniquement monochromes, dans la couleur du texte : ⟳ ⚙ ⚠ ★ ♥ ← → ✕ ↗. **Pas d'emoji en
couleur.** Un pictogramme accompagne un mot ; il n'est seul que s'il est universel (cloche, croix,
retour), et alors avec une infobulle.

---

## 8. Les tableaux

- **Une ligne = une chose** (une session, un circuit), pas une ligne par pilote : comparer se fait
  de gauche à droite sur la même ligne.
- **En-tête** en 12 `Muted` sur `HeaderBg`, fixe au défilement. Au-dessus de chaque groupe de
  colonnes, le nom de la personne et un trait de sa couleur.
- **Séparation** par un filet `Line`. Pas de lignes alternées, pas de grille.
- **La colonne clé en `Text`**, les autres en `Muted`. Ce qui se répète d'une ligne à l'autre passe en
  `Faint`.
- **Le meilleur** : vert, gras, ★. **Les autres** : leur valeur, puis l'écart en `Red`. Pas de ★ quand
  il n'y a personne à battre.
- **Alignement** : texte à gauche, chrono à gauche (ils ont tous la même largeur), quantité à
  comparer à droite. L'en-tête suit sa colonne.
- **Absence** : « — » si on attendait une valeur, vide si la question ne se pose pas.
- **Souris** : la ligne entière réagit. Survol `Hover`, clic = choisir (`Selected`, ambre léger),
  double-clic = ouvrir. Si un seul des deux existe, c'est le simple clic qui ouvre.
- **Regrouper** par date en toutes lettres plutôt que répéter la date.
- Au-delà de quelques centaines de lignes, on en charge une partie et un bouton charge la suite.

---

## 9. Les graphiques

- **Un graphique répond à une question**, écrite dans son titre : « Meilleur tour par session ».
- Graduation en 11, `Muted`. **Deux textes ne se touchent jamais** : on en retire, on ne les réduit
  pas.
- Trois à cinq lignes de grille, à des valeurs rondes. L'axe des quantités part de 0 ; celui des
  chronos est cadré sur les données.
- **Plusieurs personnes : la même échelle**, sinon la comparaison est fausse.
- **La légende est sur la courbe ou dans le titre**, pas dans un cadre à part. On légende seulement ce
  qui n'est pas évident.
- Au survol, la valeur exacte de tous sous le curseur, dans une zone fixe plutôt que dans une bulle
  qui cache la courbe.
- Couleur d'une personne = sa couleur de pilote, dans tous les graphiques.
- Épaisseur : 1,5 à 2 px ; 2,5 pour celle qui compte ; les autres à moitié transparentes.
- Pas de 3D, de camembert ni d'aire empilée quand des barres suffisent.

---

## 10. En jeu : les overlays

Ce qu'on lit en pilotant n'a rien à voir avec une fenêtre. On regarde l'écran **un quart de seconde**.

- **Une question par page.** « Suis-je plus rapide ? », « Quand est-ce que je m'arrête ? ». Au plus
  cinq informations.
- **Le chiffre principal fait 40 à 80 px de haut** à l'échelle 100 %. Rien sous 13.
- **Police** : Bahnschrift semi-condensée, plus lisible en gros chiffres serrés.
- **Couleurs plus vives** que dans la fenêtre, car le décor derrière bouge : vert `#4CD07D`, rouge
  `#FF6B5E`, ambre `#FFC857`, bleu `#42A5F5`, sur un panneau `#14161B` à 88 % (réglable), rayon 12.
- **Position fixe** : chaque information reste au même endroit d'un tour à l'autre. Rien ne se
  décale quand une valeur manque, elle devient « — ».
- **La jauge avant le chiffre** quand il s'agit de « assez » ou « pas assez », avec un repère blanc à
  la valeur nécessaire.
- **Le même vocabulaire de formes** partout : carré numéroté = virage ou arrêt, voiture vue de dessus
  = pneus, barre = marge.
- **Une phrase de coaching à la fois**, donnée assez tôt pour agir : verbe et valeur.
- Pas d'animation, sauf si elle porte l'information (un cœur qui bat au rythme du pouls).
- Placement à la souris directement à l'écran, taille à la molette. Un bouton du volant pour chaque
  action, associé avec le **contrôle natif de SimHub**.
- Un écran de réglage montre l'overlay **en vrai**, avec des données inventées, au-dessus des
  réglages.

---

## 11. Les états et le comportement

| Situation | Ce qu'on fait |
|---|---|
| Rien à montrer | Une phrase `Muted` : ce qui manque, puis quoi faire. « Aucune session avec ces filtres. » Pas d'illustration. |
| Chargement | « Chargement de la course… », à la place du contenu. Rien si c'est instantané (moins de 0,3 s). |
| Modifié, pas enregistré | Une ligne ambre près du bouton, et la conséquence s'il y en a une. |
| Problème | ⚠ ambre, ce qui se passe, et quoi faire. Jamais de code d'erreur seul ni de fenêtre bloquante. |
| Réussite | Rien, ou un mot discret. Le résultat à l'écran suffit. |
| Fonction indisponible | Elle disparaît si elle ne sera jamais utile ici ; elle dit pourquoi si l'utilisateur peut y remédier. |

- **Effet immédiat** : un réglage s'applique en le changeant, sans bouton « Appliquer ». On
  n'enregistre explicitement que ce qui est partagé avec d'autres.
- **Revenir en arrière est facile** : une valeur modifiée à la main a son lien « auto ».
- **On retrouve l'écran comme on l'a laissé** : page, filtres, défilement, au retour d'un détail.
- **Retour partout pareil** : flèche, bouton précédent de la souris, Alt + ←.
- **Jamais de gel** : tout ce qui dépasse 50 ms se calcule hors du fil d'interface.
- Le survol **ajoute** une précision ; il ne cache jamais une information nécessaire.

---

## 12. Liste de contrôle

À passer sur chaque écran, en regardant une vraie capture, pas le code.

**Le fond**
- [ ] Je peux dire en une phrase à quelle question répond cette page.
- [ ] La réponse est ce que je vois en premier.
- [ ] J'ai essayé d'enlever chaque élément ; ceux qui restent manqueraient.
- [ ] Aucune phrase n'explique l'interface. Aucun sous-titre ne paraphrase son titre.

**La forme**
- [ ] Menu à gauche, une page à droite, trois blocs au plus.
- [ ] Aucune couleur ni taille en dehors des tableaux de ce guide.
- [ ] L'accent bleu ne marque que des choses choisies ou cliquables.
- [ ] Rouge et vert veulent dire mauvais et bon pour l'utilisateur, et un signe le dit aussi.
- [ ] Rien n'est sous 11, ni plus pâle que `Faint`.

**Les mots**
- [ ] « Vous », vrais pluriels, majuscule initiale seulement, ni italique ni emoji.
- [ ] Point dans les temps, virgule ailleurs, « − » et « — » corrects.
- [ ] Le même mot que sur les autres écrans pour la même chose.

**La solidité**
- [ ] Testé vide, avec une seule donnée, et avec beaucoup.
- [ ] Testé étroit et large : aucun chrono coupé, aucun texte qui se touche.
- [ ] Testé avec un nom très long et avec un nom absent.
- [ ] Aucune donnée personnelle dans le code, les captures ou les exemples.

---

## 13. Erreurs déjà commises, à ne pas refaire

| On avait | On a fait |
|---|---|
| Une page Carrière avec filtres, tableau, chiffres et graphique | Un menu : *Records* ; *Bilan et activité* |
| « Cliquez sur une ligne pour voir le détail » | Rien : la ligne réagit au survol |
| Une phrase sous chaque titre de réglage | Un « ? » à côté des titres qui en ont besoin |
| Une vingtaine de gris presque identiques | Dix surfaces nommées |
| Seize tailles de texte, de 8 à 22 | Sept |
| « 3 tour(s) », « DNF », « TOURS PAR PILOTE » | « 3 tours », « Abandon », « Tours par pilote » |
| Des mois qui se chevauchent sous un graphique | Un mois sur deux |
| « tu » dans les notifications, « vous » à l'écran | « Vous », sauf le coaching de pilotage |
| 3.05 L ici, 3,05 L là | Virgule partout, sauf les temps |
| Une couleur par bouton | Des contours ; le bleu pour ce qui est choisi |

---

## Contraintes techniques

- WPF, .NET Framework 4.8, hébergé dans SimHub. Le code de l'annexe est en **C# 5** : ni `?.`, ni
  `$""`, ni initialiseur de propriété automatique.
- Les pinceaux sont **figés** (`Freeze`) : plus rapides et utilisables depuis tous les fils.
- Les styles de l'annexe A vont dans un dictionnaire fusionné dans les ressources du contrôle
  principal. Les vues en code les prennent par `SetResourceReference`.
- Dessiner les overlays et les graphiques denses dans `OnRender` plutôt qu'avec des centaines
  d'éléments.
- Un petit script qui cherche dans les sources les couleurs écrites en dur, les tailles hors échelle,
  « (s) » et l'italique suffit à tenir la cohérence dans le temps.

# Annexe A : `Styles.xaml`

À fusionner dans les ressources du contrôle principal :

```xml
<UserControl.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="Styles.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</UserControl.Resources>
```

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- The palette: same names and values as Ui (UiKit.cs) -->
    <SolidColorBrush x:Key="Text"       Color="#E8E9EC"/>
    <SolidColorBrush x:Key="Muted"      Color="#A6FFFFFF"/>
    <SolidColorBrush x:Key="Faint"      Color="#80FFFFFF"/>
    <SolidColorBrush x:Key="Panel"      Color="#0EFFFFFF"/>
    <SolidColorBrush x:Key="HeaderBg"   Color="#16FFFFFF"/>
    <SolidColorBrush x:Key="Hover"      Color="#14FFFFFF"/>
    <SolidColorBrush x:Key="Edge"       Color="#44FFFFFF"/>
    <SolidColorBrush x:Key="Axis"       Color="#50FFFFFF"/>
    <SolidColorBrush x:Key="Popup"      Color="#2C2D33"/>
    <SolidColorBrush x:Key="PopupEdge"  Color="#4A4C55"/>
    <SolidColorBrush x:Key="Accent"     Color="#2196F3"/>
    <SolidColorBrush x:Key="AccentSoft" Color="#262196F3"/>
    <SolidColorBrush x:Key="Link"       Color="#7FB6F0"/>
    <SolidColorBrush x:Key="Alert"      Color="#EF5350"/>

    <!-- Own template: the Windows default hover (light blue) clashes with the dark theme -->
    <Style x:Key="NavBtn" TargetType="Button">
        <Setter Property="Background"      Value="Transparent"/>
        <Setter Property="BorderBrush"     Value="{StaticResource Edge}"/>
        <Setter Property="BorderThickness" Value="1"/>
        <Setter Property="Foreground"      Value="{StaticResource Text}"/>
        <Setter Property="Padding"         Value="10,4"/>
        <Setter Property="Cursor"          Value="Hand"/>
        <Setter Property="FontSize"        Value="13"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="Bd" Background="{TemplateBinding Background}"
                            BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}"
                            CornerRadius="4" Padding="{TemplateBinding Padding}" SnapsToDevicePixels="True">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="{StaticResource HeaderBg}"/>
                        </Trigger>
                        <Trigger Property="IsPressed" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="{StaticResource Edge}"/>
                        </Trigger>
                        <Trigger Property="IsEnabled" Value="False">
                            <Setter Property="Opacity" Value="0.4"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style x:Key="SmallBtn" TargetType="Button" BasedOn="{StaticResource NavBtn}">
        <Setter Property="FontSize" Value="12"/>
        <Setter Property="Padding"  Value="8,3"/>
        <Setter Property="Margin"   Value="0,0,4,0"/>
    </Style>

    <!-- Overlay settings: menu on the left, page tabs, session chips, on/off switch -->
    <Style x:Key="SideMenuItem" TargetType="RadioButton">
        <Setter Property="Foreground" Value="{StaticResource Text}"/>
        <Setter Property="Cursor"     Value="Hand"/>
        <Setter Property="Padding"    Value="11,10,12,10"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="RadioButton">
                    <Border x:Name="Bd" Background="Transparent" BorderBrush="Transparent" BorderThickness="3,0,0,0" CornerRadius="4" SnapsToDevicePixels="True" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Stretch" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="{StaticResource Hover}"/>
                        </Trigger>
                        <Trigger Property="IsChecked" Value="True">
                            <Setter TargetName="Bd" Property="Background"  Value="{StaticResource AccentSoft}"/>
                            <Setter TargetName="Bd" Property="BorderBrush" Value="{StaticResource Accent}"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="PageTab" TargetType="RadioButton">
        <Setter Property="Foreground" Value="{StaticResource Text}"/>
        <Setter Property="Cursor"     Value="Hand"/>
        <Setter Property="Padding"    Value="8,7,8,8"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="RadioButton">
                    <Border x:Name="Bd" Background="{StaticResource Panel}" BorderBrush="Transparent" BorderThickness="1" CornerRadius="4" SnapsToDevicePixels="True" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="{StaticResource Hover}"/>
                        </Trigger>
                        <Trigger Property="IsChecked" Value="True">
                            <Setter TargetName="Bd" Property="Background"  Value="{StaticResource AccentSoft}"/>
                            <Setter TargetName="Bd" Property="BorderBrush" Value="{StaticResource Accent}"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="ChipToggle" TargetType="ToggleButton">
        <Setter Property="Cursor"     Value="Hand"/>
        <Setter Property="Padding"    Value="14,4,14,5"/>
        <Setter Property="FontSize"   Value="12"/>
        <Setter Property="Foreground" Value="{StaticResource Muted}"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ToggleButton">
                    <Border x:Name="Bd" Background="Transparent" BorderBrush="{StaticResource Edge}" BorderThickness="1" CornerRadius="13" SnapsToDevicePixels="True" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="{StaticResource Hover}"/>
                        </Trigger>
                        <Trigger Property="IsChecked" Value="True">
                            <Setter TargetName="Bd" Property="Background"  Value="{StaticResource AccentSoft}"/>
                            <Setter TargetName="Bd" Property="BorderBrush" Value="{StaticResource Accent}"/>
                            <Setter Property="Foreground" Value="White"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="SwitchToggle" TargetType="ToggleButton">
        <Setter Property="Cursor" Value="Hand"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ToggleButton">
                    <Border x:Name="Track" Width="40" Height="22" CornerRadius="11" Background="{StaticResource Edge}">
                        <Ellipse x:Name="Knob" Width="16" Height="16" Margin="3,0,3,0" Fill="{StaticResource Text}" HorizontalAlignment="Left" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Track" Property="Background" Value="{StaticResource Axis}"/>
                        </Trigger>
                        <Trigger Property="IsChecked" Value="True">
                            <Setter TargetName="Track" Property="Background" Value="{StaticResource Accent}"/>
                            <Setter TargetName="Knob" Property="HorizontalAlignment" Value="Right"/>
                            <Setter TargetName="Knob" Property="Fill" Value="White"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Main tabs: the active one gets a coloured underline (set from code) -->
    <Style x:Key="TabBtn" TargetType="Button">
        <Setter Property="Background"      Value="Transparent"/>
        <Setter Property="BorderBrush"     Value="Transparent"/>
        <Setter Property="BorderThickness" Value="0,0,0,3"/>
        <Setter Property="Foreground"      Value="{StaticResource Muted}"/>
        <Setter Property="Padding"         Value="14,6,14,5"/>
        <Setter Property="Margin"          Value="0,0,2,0"/>
        <Setter Property="Cursor"          Value="Hand"/>
        <Setter Property="FontSize"        Value="14"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="Bd" Background="{TemplateBinding Background}"
                            BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}"
                            CornerRadius="4,4,0,0" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="{StaticResource Hover}"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Clickable breadcrumb segment -->
    <Style x:Key="CrumbLink" TargetType="TextBlock">
        <Setter Property="FontSize"   Value="13"/>
        <Setter Property="Foreground" Value="{StaticResource Link}"/>
        <Setter Property="Cursor"     Value="Hand"/>
        <Style.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
                <Setter Property="TextDecorations" Value="Underline"/>
            </Trigger>
        </Style.Triggers>
    </Style>

</ResourceDictionary>
```

# Annexe B : `UiKit.cs`

La palette et les composants. Une page type :

```csharp
var menu = new StackPanel();
var records = Ui.MenuItem("Records", "Pages", null);
menu.Children.Add(records);

var page = new StackPanel();
page.Children.Add(Ui.PanelTitle("Bandeau", null, null, "S'affiche au-dessus du jeu pendant que vous roulez."));
var card = Ui.Section(page, "Position et taille", null);
Ui.Row(card, "Position", null, Ui.SmallButton("Placer à l'écran"), null);

// Un formulaire occupe la place, 860 au plus
var bounded = new Grid();
bounded.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 860 });
bounded.Children.Add(page);
Content = Ui.SideMenu(menu, bounded);
```

```csharp
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace User.VotrePlugin
{
    /// <summary>Small shared helpers for the views built in code (one look everywhere).</summary>
    internal static class Ui
    {
        // Every colour of the window is one of these. Nothing else is written in the views.

        // Text, from the most to the least important
        public static readonly SolidColorBrush Text      = Rgb(0xE8, 0xE9, 0xEC);
        public static readonly SolidColorBrush Muted     = White(166);
        public static readonly SolidColorBrush Faint     = White(128);
        public static readonly SolidColorBrush Ink       = Rgb(0x22, 0x23, 0x28);   // on a light or yellow fill

        // Surfaces and lines: white over SimHub's own background, so they follow its theme
        public static readonly SolidColorBrush Panel     = White(14);
        public static readonly SolidColorBrush HeaderBg  = White(22);
        public static readonly SolidColorBrush Hover     = White(20);
        public static readonly SolidColorBrush Track     = White(40);    // the empty part of a gauge or a slider
        public static readonly SolidColorBrush Line      = White(18);    // between two rows
        public static readonly SolidColorBrush GridLine  = White(26);    // in a chart
        public static readonly SolidColorBrush Axis      = White(80);    // zero, bounds
        public static readonly SolidColorBrush Edge      = White(68);    // around a control
        public static readonly SolidColorBrush Field     = Frozen(Color.FromArgb(60, 0, 0, 0));
        public static readonly SolidColorBrush Popup     = Rgb(0x2C, 0x2D, 0x33);
        public static readonly SolidColorBrush PopupEdge = Rgb(0x4A, 0x4C, 0x55);
        public static readonly SolidColorBrush Well      = Rgb(0x1B, 0x1C, 0x21);   // darker than the page

        public static readonly SolidColorBrush Scene     = Rgb(0x3A, 0x46, 0x54);   // behind the preview of an overlay, in place of the game

        // What can be used
        public static readonly SolidColorBrush Accent     = Rgb(0x21, 0x96, 0xF3);
        public static readonly SolidColorBrush AccentSoft = Tint(Accent, 38);
        public static readonly SolidColorBrush Link       = Rgb(0x7F, 0xB6, 0xF0);

        // What it means
        public static readonly SolidColorBrush Green     = Rgb(0x66, 0xBB, 0x6A);   // the best, a gain, all right
        public static readonly SolidColorBrush Red       = Rgb(0xEF, 0x9A, 0x9A);   // a gap, a loss: text
        public static readonly SolidColorBrush Alert     = Rgb(0xEF, 0x53, 0x50);   // the same, as a shape
        public static readonly SolidColorBrush Amber     = Rgb(0xFF, 0xC8, 0x57);   // us, the chosen one, changed by hand, to watch
        public static readonly SolidColorBrush Purple    = Rgb(0xCE, 0x93, 0xD8);   // best sector
        public static readonly SolidColorBrush Info      = Rgb(0x5A, 0xA9, 0xF0);   // neutral data
        public static readonly SolidColorBrush Selected  = Tint(Amber, 34);
        public static readonly SolidColorBrush Shared    = Tint(Amber, 14);         // a session run together
        public static readonly SolidColorBrush AlertSoft = Tint(Alert, 26);
        public static readonly SolidColorBrush GreenSoft = Tint(Green, 36);

        /// <summary>Series without a meaning of their own (circuits, cars), in this order.</summary>
        public static readonly Color[] Series =
        {
            Color.FromRgb(0x5A, 0xA9, 0xF0), Color.FromRgb(0x66, 0xBB, 0x6A), Color.FromRgb(0xF2, 0xA0, 0x4C), Color.FromRgb(0xBA, 0x68, 0xC8),
            Color.FromRgb(0xF2, 0xD0, 0x4C), Color.FromRgb(0xEF, 0x6C, 0x5A), Color.FromRgb(0x4D, 0xD0, 0xC4), Color.FromRgb(0xF4, 0x8F, 0xB1),
            Color.FromRgb(0xB4, 0xD0, 0x5A), Color.FromRgb(0x9F, 0x8F, 0xEF), Color.FromRgb(0xA1, 0x88, 0x7F), Color.FromRgb(0x9E, 0xA3, 0xAD),
        };

        /// <summary>From good (0) to bad (1): wear, losses. Green, then amber, then coral.</summary>
        public static Color Scale(double bad)
        {
            Color good = Color.FromRgb(0x4C, 0xAF, 0x7D), mid = Color.FromRgb(0xF2, 0xB1, 0x3C), worst = Color.FromRgb(0xEF, 0x6C, 0x5A);
            bad = Math.Max(0, Math.Min(1, bad));
            return bad < 0.5 ? Mix(good, mid, bad * 2) : Mix(mid, worst, bad * 2 - 1);
        }

        private static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        private static SolidColorBrush Rgb(byte r, byte g, byte b) { return Frozen(Color.FromRgb(r, g, b)); }
        private static SolidColorBrush White(byte alpha) { return Frozen(Color.FromArgb(alpha, 255, 255, 255)); }
        public static Pen Pen(Color c, double width)
        {
            var p = new Pen(Frozen(c), width) { LineJoin = PenLineJoin.Round };
            p.Freeze();
            return p;
        }

        public static SolidColorBrush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public static SolidColorBrush Tint(SolidColorBrush b, byte alpha)
        {
            return Frozen(Color.FromArgb(alpha, b.Color.R, b.Color.G, b.Color.B));
        }

        /// <summary>Lighter version of a driver colour, readable as text on the dark background.</summary>
        public static SolidColorBrush Light(SolidColorBrush b)
        {
            var c = b.Color;
            return Frozen(Color.FromRgb((byte)(c.R + (255 - c.R) * 0.25), (byte)(c.G + (255 - c.G) * 0.25), (byte)(c.B + (255 - c.B) * 0.25)));
        }

        public static TextBlock T(string text, double size = 13, Brush fg = null, FontWeight? weight = null)
        {
            return new TextBlock
            {
                Text = text ?? "", FontSize = size, Foreground = fg ?? Text,
                FontWeight = weight ?? FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
        }

        public static Border Badge(string text, string bgHex, double size = 11)
        {
            return new Border
            {
                Background = Frozen((Color)ColorConverter.ConvertFromString(bgHex)),
                CornerRadius = new CornerRadius(3), Padding = new Thickness(6, 1, 6, 1),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = text, FontSize = size, FontWeight = FontWeights.Bold, Foreground = Brushes.White },
            };
        }

        public static Border Card(UIElement child, Thickness? padding = null)
        {
            return new Border { Background = Panel, CornerRadius = new CornerRadius(8), Padding = padding ?? new Thickness(12, 9, 12, 9), Child = child };
        }

        public static Button Button(string text, string tooltip = null)
        {
            var b = new Button { Content = text, ToolTip = tooltip, VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(FrameworkElement.StyleProperty, "NavBtn");
            return b;
        }

        public static Button SmallButton(string text, string tooltip = null)
        {
            var b = new Button { Content = text, ToolTip = tooltip, VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(FrameworkElement.StyleProperty, "SmallBtn");
            return b;
        }

        public static void SetOn(Button b, bool on)
        {
            b.BorderBrush = on ? Accent : Edge;
            b.Background  = on ? AccentSoft : Brushes.Transparent;
        }

        // ─── A menu on the left, one panel on the right ───────────────────────

        public static Grid SideMenu(UIElement menu, UIElement content)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(216) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(menu);
            Grid.SetColumn(content, 2);
            g.Children.Add(content);
            return g;
        }

        public static RadioButton MenuItem(string title, string group, TextBlock state)
        {
            var line = new DockPanel();
            if (state != null) { DockPanel.SetDock(state, Dock.Right); line.Children.Add(state); }
            line.Children.Add(T(title, 14, Text));
            var b = new RadioButton { Content = line, GroupName = group, Margin = new Thickness(0, 0, 0, 4) };
            b.SetResourceReference(FrameworkElement.StyleProperty, "SideMenuItem");
            return b;
        }

        public static UIElement MenuLine() { return new Border { Height = 1, Background = HeaderBg, Margin = new Thickness(12, 8, 12, 8) }; }

        public static TextBlock MenuLabel(string text)
        {
            var t = T(text, 12, Muted);
            t.Margin = new Thickness(12, 4, 0, 6);
            return t;
        }

        /// <summary>Clickable tags of the menu: { key, text, colour, tooltip }. None lit = everything is shown.</summary>
        public static void MenuTags(Panel menu, IEnumerable<string[]> tags, HashSet<string> chosen, Action changed)
        {
            var wrap = new WrapPanel { Margin = new Thickness(12, 0, 0, 8) };
            Action refresh = () =>
            {
                foreach (Border b in wrap.Children) b.Opacity = chosen.Count == 0 || chosen.Contains((string)b.Tag) ? 1 : 0.3;
            };
            foreach (var tag in tags)
            {
                var key = tag[0];
                var b = Badge(tag[1], tag[2], 12);
                b.Tag = key;
                b.Padding = new Thickness(9, 3, 9, 3);
                b.Margin = new Thickness(0, 0, 5, 5);
                b.Cursor = Cursors.Hand;
                b.ToolTip = tag[3];
                b.MouseLeftButtonDown += (s, e) => { if (!chosen.Remove(key)) chosen.Add(key); refresh(); changed(); };
                wrap.Children.Add(b);
            }
            refresh();
            menu.Children.Add(wrap);
        }

        /// <summary>An on/off switch of the menu.</summary>
        public static void MenuSwitch(Panel menu, string text, string tip, bool on, Action<bool> set)
        {
            var line = new DockPanel { Margin = new Thickness(12, 4, 4, 4), ToolTip = tip, Background = Brushes.Transparent };
            var sw = new System.Windows.Controls.Primitives.ToggleButton { IsChecked = on, VerticalAlignment = VerticalAlignment.Center };
            sw.SetResourceReference(FrameworkElement.StyleProperty, "SwitchToggle");
            sw.Click += (s, e) => set(sw.IsChecked == true);
            DockPanel.SetDock(sw, Dock.Right);
            line.Children.Add(sw);
            line.Children.Add(T(text, 13));
            menu.Children.Add(line);
        }

        /// <summary>The title of a panel, a fact about it (never an explanation: that is the help's), and what goes at its right end.</summary>
        public static UIElement PanelTitle(string title, string subtitle, UIElement end, string help = null)
        {
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            if (end != null) { DockPanel.SetDock(end, Dock.Right); line.Children.Add(end); }
            var text = new StackPanel();
            var name = new StackPanel { Orientation = Orientation.Horizontal };
            name.Children.Add(T(title, 18, Text, FontWeights.SemiBold));
            if (help != null) name.Children.Add(HelpMark(help));
            text.Children.Add(name);
            if (!string.IsNullOrEmpty(subtitle)) text.Children.Add(new TextBlock { Text = subtitle, FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            line.Children.Add(text);
            return line;
        }

        /// <summary>What a page says when it has nothing to show: what is missing, then what to do.</summary>
        public static TextBlock Empty(string text)
        {
            return new TextBlock { Text = text, FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, MaxWidth = 700, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(12, 20, 12, 20) };
        }

        /// <summary>A titled card added to a panel; returns where its rows go.</summary>
        public static StackPanel Section(Panel host, string title, string help)
        {
            var rows = new StackPanel();
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            head.Children.Add(T(title, 14, Text, FontWeights.SemiBold));
            if (help != null) head.Children.Add(HelpMark(help));
            rows.Children.Add(head);
            var c = Card(rows, new Thickness(16, 12, 16, 12));
            c.Margin = new Thickness(0, 0, 0, 12);
            host.Children.Add(c);
            return rows;
        }

        /// <summary>A setting: its name, its control, and what goes at the right end. Same columns everywhere.</summary>
        public static void Row(Panel card, string label, string help, UIElement control, UIElement end)
        {
            var g = new Grid { MinHeight = 34 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 440 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(T(label, 13, Text));
            if (help != null) name.Children.Add(HelpMark(help));
            g.Children.Add(name);
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            if (end != null) { Grid.SetColumn(end, 2); g.Children.Add(end); }
            card.Children.Add(g);
        }

        public static FrameworkElement HelpMark(string text)
        {
            var mark = new Border
            {
                Width = 16, Height = 16, CornerRadius = new CornerRadius(8), BorderBrush = Faint, BorderThickness = new Thickness(1), Background = Brushes.Transparent,
                Margin = new Thickness(7, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Help,
                Child = new TextBlock { Text = "?", FontSize = 11, Foreground = Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ToolTip = new ToolTip { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 320, FontSize = 12 } },
            };
            ToolTipService.SetInitialShowDelay(mark, 100);
            ToolTipService.SetShowDuration(mark, 30000);
            return mark;
        }
    }

    /// <summary>Fill of the labels which are not a category: always under white bold text.</summary>
    internal static class Tags
    {
        public const string Race = "#CC1565B0", Quali = "#CC6A1E8E", Practice = "#CC2E7D32";
        public const string Online = "#FF1F6FB5", Crew = "#FF5E4B8B", Offline = "#FF55585F";
        public const string Tarmac = "#FF55585F", Gravel = "#CC8D5524", Snow = "#FF3F7FA8";   // rally
        public const string Pit = Race, Penalty = Quali, Tyres = Practice, Invalid = "#CCB71C1C", Contact = "#CC5D4037", Unknown = "#CC424242";
    }
}
```
