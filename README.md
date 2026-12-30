# TeamPace

**Comparez votre rythme à celui de vos coéquipiers sur Le Mans Ultimate et Assetto Corsa Rally.**

TeamPace est un plugin [SimHub](https://www.simhubdash.com/) fait pour un petit groupe de pilotes
qui se connaissent : votre équipe, vos amis. Chacun garde ses propres données, les partage via un
simple dossier Google Drive commun, et tout le monde peut se comparer côte à côte : carrière,
records, sessions courues ensemble, tour par tour, télémétrie. Les données servent aussi à préparer
les courses d'endurance : un planificateur calcule les relais à partir de vos propres mesures.

![Carrière face à face](docs/images/01-carriere-comparaison.png)

- [Ce que fait TeamPace](#ce-que-fait-teampace)
- [Installation](#1-installation)
- [Premiers réglages](#2-premiers-réglages)
- [Partager avec ses coéquipiers (Google Drive)](#3-partager-avec-ses-coéquipiers-google-drive)
- [Se comparer](#4-se-comparer)
- [Stratégie d'endurance](#5-stratégie-dendurance)
- [Overlay en course](#6-overlay-en-course)
- [Assetto Corsa Rally](#7-assetto-corsa-rally)
- [Notifications](#8-notifications)
- [Mises à jour](#9-mises-à-jour)
- [Dépannage](#dépannage)
- [Historique des versions](CHANGELOG.md)

## Ce que fait TeamPace

| | |
|---|---|
| **Comparaison entre coéquipiers** | jusqu'à 4 pilotes, une couleur par pilote, leurs résultats sur la même ligne |
| **Carrière face à face** | record de chacun par circuit et catégorie, qui mène et de combien, chiffres clés, activité semaine par semaine |
| **Historique** | une ligne par session, les sessions courues ensemble détectées automatiquement |
| **Progression** | les séances de chaque pilote sur un circuit, et la courbe de son meilleur tour |
| **Analyse tour par tour** | secteurs, écart au coéquipier sur chaque tour, carburant, énergie virtuelle, usure des pneus, arrêts aux stands |
| **Analyse de course** | la course face au plan de l'équipe, arrêt par arrêt, puis toutes les voitures : arrêts, relais, rythme, où le temps est parti |
| **Télémétrie** | n'importe quel tour de chaque pilote superposé : écart cumulé, vitesse, pédales, rapport, volant, régime, trajectoires sur la carte du circuit |
| **Plan de travail** | les trois virages où gagner du temps, avec la phase et la mesure en cause |
| **Stratégie** | planificateur d'endurance : relais, arrêts, énergie, pneus, à partir de vos mesures, modifiable à la souris |
| **Overlay en course** | un bandeau discret au-dessus du jeu, quatre pages au volant : télémétrie et fantôme du tour idéal, coaching virage par virage (avec la voix), stratégie en direct, plan de travail |
| **Assetto Corsa Rally** | records par spéciale et catégorie, bilan, historique et résumé de session, à part de Le Mans Ultimate |
| **Notifications** | records battus, victoires, sessions communes de l'équipe, en pop-up et sous la cloche |
| **Capture en direct** | pendant que vous roulez (SimHub ouvert) : litres par tour, usure par tour, temps dans la voie des stands et à l'arrêt |
| **Automatique** | chaque session terminée dans LMU est importée seule, serveurs privés compris |

TeamPace ne publie rien sur Internet : vos données ne vont que dans le dossier Google Drive
que **vous** partagez avec les personnes de **votre** choix.

## 1. Installation

1. Téléchargez **`User.TeamPace.dll`** depuis la [dernière version](../../releases/latest).
2. **Clic droit sur le fichier → Propriétés → cochez « Débloquer » → OK.**
   Windows bloque par sécurité les fichiers venus d'Internet ; sans cette étape, SimHub peut
   refuser de charger le plugin.
3. **Fermez SimHub**, puis copiez la DLL dans le dossier d'installation de SimHub
   (par défaut `C:\Program Files (x86)\SimHub\`).
4. Lancez SimHub et acceptez l'activation du nouveau plugin.
   **TeamPace** apparaît dans le menu de gauche.

C'est la seule installation manuelle : les versions suivantes s'installent depuis le plugin
([Mises à jour](#9-mises-à-jour)).

## 2. Premiers réglages

![Premiers réglages](docs/images/02-premiers-reglages.png)

1. **⚙ Réglages** : ouvre ou replie ce panneau. Il est ouvert d'office au premier lancement, puis
   se replie pour laisser la place à vos données.
2. **Joueur LMU** : votre nom exactement comme dans Le Mans Ultimate.
3. **Dossier résultats** : le dossier des résultats LMU. Il est détecté automatiquement dans la
   plupart des cas (`…\Le Mans Ultimate\UserData\Log\Results`).
4. **⟳ Tout mettre à jour** (en haut à droite) : récupère toutes vos sessions passées, extrait la
   télémétrie enregistrée par LMU et synchronise l'équipe. La première fois, comptez une
   trentaine de secondes.

Ensuite, plus rien à faire : chaque session que vous terminez dans LMU est ajoutée toute seule,
télémétrie comprise.

## 3. Partager avec ses coéquipiers (Google Drive)

Le principe : un dossier Google Drive commun à l'équipe. Le plugin de chaque pilote y dépose
son fichier de données et y lit ceux des autres. Pas de serveur, pas de compte supplémentaire.

### 3.1 Installer Google Drive pour ordinateur (chaque pilote)

Téléchargez **Google Drive pour ordinateur** sur
[google.com/drive/download](https://www.google.com/drive/download/), installez-le et connectez-vous
avec votre compte Google. Votre Drive apparaît alors comme un **lecteur** dans l'Explorateur Windows.

![Google Drive devient un lecteur Windows](docs/images/drive-1-installer.svg)

### 3.2 Créer et partager le dossier d'équipe (le capitaine, une seule fois)

Sur [drive.google.com](https://drive.google.com) : **Nouveau → Nouveau dossier**, nommez-le par
exemple `LMU Équipe`, puis partagez-le avec chaque coéquipier **en tant qu'Éditeur**.

![Créer et partager le dossier d'équipe](docs/images/drive-2-partager.svg)

> « Éditeur » est indispensable : chaque pilote doit pouvoir déposer son propre fichier.
> Aide Google : [Partager des dossiers dans Google Drive](https://support.google.com/drive/answer/7166529).

### 3.3 Ajouter le dossier à son Drive (chaque coéquipier)

Un dossier partagé avec vous n'apparaît **pas** sur votre ordinateur tant que vous ne l'avez pas
ajouté à votre Drive. Sur [drive.google.com](https://drive.google.com) :
**Partagés avec moi → clic droit sur le dossier → Organiser → Ajouter un raccourci → Mon Drive**.

![Ajouter un raccourci vers le dossier partagé](docs/images/drive-3-raccourci.svg)

> Aide Google : [Raccourcis Google Drive](https://support.google.com/drive/answer/9700156).

### 3.4 Indiquer le dossier dans TeamPace (chaque pilote)

Dans TeamPace, cliquez sur **Choisir…** et sélectionnez le dossier d'équipe dans le lecteur
Google Drive :

![Choisir le dossier d'équipe](docs/images/drive-4-choisir-dossier.svg)

La synchronisation démarre aussitôt. Le dossier choisi s'affiche dans les **⚙ Réglages** :

![Réglages d'équipe dans TeamPace](docs/images/04-dossier-equipe.png)

1. **Dossier équipe** : le dossier partagé sélectionné.
2. **Choisir…** : pour le changer.
3. **⟳ Tout mettre à jour**, en haut à droite : force l'échange tout de suite. Sinon, c'est
   automatique (au démarrage de SimHub, à la fin de chaque session et à la fermeture).
4. **Pilotes affichés** : vous et les coéquipiers ajoutés (voir ci-dessous).

## 4. Se comparer

### Se déplacer dans TeamPace

Quatre onglets en haut : **Carrière** (point de départ), **Historique** (toutes les sessions),
**Stratégie** (préparer une course d'endurance et la comparer à ce qui s'est passé) et **Overlay**. En dessous :

- un double-clic sur un circuit de la Carrière ouvre sa **page circuit** : *Progression*,
  *Télémétrie* et *Plan de travail* ;
- un double-clic sur une session ouvre son **analyse** : *Résumé*, *Tour par tour* et, pour une
  course, *Course*.

Chaque écran a le même plan : un menu à gauche, une seule page à droite. Les circuits portent leur
nom usuel et leur drapeau (*Le Mans*, *Spa*, *Bahreïn · Outer*) ; le nom complet de LMU se lit au
survol.

**Arrêtez la souris sur un nom de circuit** (tableau, liste ou titre) pour voir son tracé. En jaune, ce
que seule cette version possède ; en gris, les autres versions du même circuit ; le trait blanc est la
ligne de départ.

![Les trois versions de Bahreïn au survol](docs/images/27-traces.png)

Pour remonter : le bouton **←**, le **fil d'Ariane** au-dessus du titre (chaque niveau est
cliquable), le bouton « précédent » de la souris ou **Alt + ←**. Les écrans n'ont pas de texte
d'aide : le bouton **?** en haut à droite déplie l'aide de l'écran en cours, et les info-bulles
donnent le détail.

### Ajouter un coéquipier à l'écran

![Ajouter un pilote](docs/images/05-ajouter-un-pilote.png)

**+ Ajouter un pilote…** liste les coéquipiers dont le fichier est arrivé dans le dossier d'équipe,
jusqu'à 4 pilotes affichés. Le **✕** sur son nom le retire. Leurs données sont en lecture seule :
vous ne pouvez rien modifier chez eux, et eux rien chez vous.

### Carrière, face à face

![Carrière face à face](docs/images/01-carriere-comparaison.png)

Un menu à gauche, deux pages :

- **Records** : **une ligne par circuit et catégorie**, avec le record de chaque pilote, sa voiture et
  son temps de roulage. Le plus rapide est en vert (★), l'écart des autres en rouge. À côté de chaque
  nom, le nombre de records détenus. Les étiquettes de catégorie, dans le menu, filtrent le tableau.
  Un **double-clic** ouvre la page du circuit. La date du record se lit au survol du chrono.
- **Bilan et activité** : les chiffres clés, une ligne par pilote, puis les heures de roulage semaine
  après semaine.

À trois ou quatre pilotes, ou dans une fenêtre étroite, le tableau se resserre : le roulage disparaît
en premier, puis la voiture. Les chronos et les écarts restent toujours visibles.

![Trois pilotes](docs/images/09-carriere-focus.png)

**L'activité** : une couleur par circuit. Un clic sur une barre, ou la liste en haut à droite, fait
ressortir un circuit chez tous les pilotes ; un clic sur une ligne des Records aussi. Sous le dernier
graphique, deux poignées bornent la période affichée : tirez celle de gauche vers la droite pour ne
garder que les derniers mois, faites glisser la barre entre les deux pour décaler la période,
double-cliquez dessus pour revoir tout l'historique. Tous les pilotes suivent la même période, avec
une échelle commune qui s'adapte à elle.

![Bilan et activité](docs/images/19-activite-periode.png)

### Page circuit : progression

![Progression sur un circuit](docs/images/03-progression.png)

En haut, la **courbe** du meilleur tour de chaque session : une couleur par pilote, **plus c'est bas,
plus c'est rapide** (★ = record, anneau doré = session commune).

Dessous, **une ligne par session**, la plus récente en haut. Le record de chaque pilote est en vert
(★) ; à côté des autres chronos, l'écart à son propre record. En tête de colonne, ses tours et son
temps de roulage sur ce circuit. Un clic fait ressortir la session sur la courbe ; un double-clic
ouvre son analyse.

### Historique

![Historique, une ligne par session](docs/images/06-historique-sessions-communes.png)

Une ligne par session, groupées par jour. Une session courue par plusieurs pilotes affichés n'occupe
qu'**une ligne** (fond doré), avec le résultat de chacun : le plus rapide en vert (★), l'écart des
autres en rouge. **Équipage** signale une voiture partagée. Double-clic : l'analyse.

Les filtres sont dans le menu de gauche : circuit, **type** (courses, qualifs, essais), **mode** (*en
ligne* seul dans la voiture, *équipage*, *hors ligne*) et catégorie, puis trois interrupteurs :
sessions communes, simulation complète, et sessions vides (sans aucun tour chronométré, masquées
d'office). **Effacer les filtres** remet tout.

### Analyse d'une session : résumé et tour par tour

![Résumé d'une course commune](docs/images/07-analyse-cote-a-cote.png)

**Résumé** : un tableau, une colonne par pilote qui a participé. Arrivée et départ, meilleur tour et
tour théorique, rythme moyen, régularité, énergie virtuelle et essence par tour, usure de chaque pneu,
cardio, arrêts, tours et incidents. Le meilleur est en vert (★), l'écart des autres en rouge. Une
ligne sans donnée n'apparaît pas ; le détail est au survol.

![Tour par tour](docs/images/25-tour-par-tour.png)

**Tour par tour** : une ligne par tour. En vert, le meilleur tour de chaque pilote ; en violet, ses
meilleurs secteurs ; en course, l'écart au plus rapide sur ce même tour. Les **tours cochés**
comptent dans les moyennes : *Rythme* coche les tours représentatifs, *Tous* et *Aucun* font le reste.
Un double-clic sur un tour ouvre sa télémétrie ; **Télémétrie →** superpose ceux de la session.

Quand la place manque, l'usure, le cardio, l'essence, l'énergie puis les secteurs se masquent, dans
cet ordre. Une étiquette signale les tours particuliers (« +1 » quand il y a autre chose ; le détail,
donné par la direction de course de LMU, est au survol) :

| Repère | Signification |
|---|---|
| **Stand** | tour où vous êtes entré dans la voie des stands |
| **Sortie** | tour de sortie du garage ou des stands |
| **Pneus** | changement de gomme |
| **Invalidé** | tour invalidé par une coupure ou une sortie de piste |
| **Contact** | contact (mur, autre voiture) |
| **Pénalité** | pénalité reçue pendant ce tour |

Les tours de stand et de sortie ne sont **pas** comptés comme invalides. LMU ne donne pas de chrono
pour les tours sans temps officiel : TeamPace le reconstitue à partir du départ du tour suivant et
l'affiche **entre parenthèses**, sans jamais le compter dans les statistiques. Un retour au garage
(Échap) n'est pas pris pour un arrêt aux stands.

**Voiture partagée (endurance avec relais)** : LMU n'écrit qu'un résultat par voiture, au nom du
pilote à l'arrivée, et un nouveau fichier à chaque fois qu'on rejoint la course (après un relais
ou une déconnexion). TeamPace rassemble ces fichiers, garde la course une seule fois et donne à
chacun **ses propres tours** (meilleur tour, rythme, arrêts), avec le résultat de la voiture. Dans
**Tour par tour**, tous les tours de la voiture se suivent dans une seule liste, avec qui conduisait.

![Une course en relais](docs/images/26-relais.png)

Chaque session en équipage (essais, qualif ou course : chaque tour avec son pilote, le résultat, et
pour une course toutes les voitures) est aussi écrite dans le dossier d'équipe, sous-dossier
`races` : chaque membre de l'équipage la retrouve avec ses propres tours, même si son TeamPace ne
l'a pas importée. Quand un pilote a rejoint la session plus tard que l'autre, c'est la version de
celui qui l'a vue depuis le plus tôt qui compte. Dans l'**Historique**, ces sessions portent le
repère **Équipage**, et le filtre **Mode** les isole.

### Analyse d'une session : course

La page **Course** se lit en trois parties, les mêmes que dans
[Stratégie › Analyse de course](#analyse-de-course) :

- **Bilan** : la course face au plan de l'équipe pour ce circuit, quand il y en a un : chiffres
  clés, les deux frises sur la même échelle de temps, et ce qui explique l'écart ;
- **Arrêt par arrêt** : le prévu, le réel et le constat de chaque arrêt ;
- **Toutes les voitures**, avec **où le temps est parti** face au vainqueur de la catégorie (ou à la
  voiture choisie d'un clic sur sa ligne), et **ce qui a marché, ce qui est à revoir** face aux cinq premiers ;
- dans le tableau de cette page : tours, rythme, arrêts, temps aux stands, relais et le déroulé de la
  course de chacune (légende au-dessus du tableau). Les cases à cocher choisissent les voitures de la
  courbe **d'écart au premier, tour par tour** ; *Toutes*, *Autour de nous* (les trois voitures
  devant et derrière) ou *Aucune* en un clic. Survoler le nom d'une équipe à droite de la courbe
  la met en évidence ; un clic la garde en évidence (●), un nouveau clic la relâche.

![Toutes les voitures de la catégorie](docs/images/16-analyse-de-course.png)

LMU écrit les temps au tour, les positions et les changements de pilote de toutes les voitures,
mais pas leur carburant, leur énergie ni leurs pneus. Les arrêts des autres sont donc repérés au
temps perdu : au moins 40 s (ou moins quand LMU signale un passage aux stands ou un changement de
pilote). Une pénalité de type stop and go compte comme un arrêt.

### Page circuit : télémétrie

![Télémétrie de deux tours dans un virage](docs/images/10-telemetrie.png)

LMU enregistre toute la télémétrie de chacun de vos relais (dossier `UserData\Telemetry`).
TeamPace en extrait chaque tour, le partage avec l'équipe par le dossier Google Drive et le
superpose à ceux des autres pilotes. Elle s'ouvre depuis le menu **Télémétrie** de la page circuit,
le bouton **Télémétrie →** d'une analyse, ou un **double-clic sur un tour**.

1. **Un tour par ligne**, jusqu'à 4 : un clic sur le nom ouvre le choix du pilote, de la session (ou
   *Toutes les sessions* pour choisir parmi les meilleurs tours du circuit) et du tour. Le premier
   sert de **référence**. Sur la même ligne, les valeurs **sous le curseur** : écart, vitesse, rapport,
   accélérateur, frein, volant, régime et placement.
2. **Courbes**, dans le menu de gauche : affichez celles que vous voulez. L'**écart** montre, mètre
   par mètre, le temps gagné ou perdu sur la référence : une courbe qui monte, c'est du temps perdu.
3. Molette pour zoomer, glisser pour se déplacer, double-clic pour revoir le tour entier. Les **noms
   des virages** s'affichent au-dessus des courbes.
4. **La carte** suit le zoom des courbes : piste avec ses bords, ligne de chaque tour, **début de
   freinage** (anneau rouge) et **remise des gaz** (anneau vert) de chaque pilote. Un clic sur un
   virage zoome dessus ; **⤢ Agrandir** la passe en grand.
5. **Virages** : le temps gagné ou perdu sur la référence dans chacun (leur somme fait l'écart au
   tour). Un clic zoome dessus.

![Carte agrandie sur un virage](docs/images/11-carte-virage.png)

Les trajectoires sont reconstruites à partir du placement latéral enregistré par LMU, précis au
centimètre, sur un tracé moyen calculé automatiquement avec les meilleurs tours de toute l'équipe :
chaque circuit roulé par l'un d'entre vous a son tracé, sans rien à configurer. La télémétrie est
extraite automatiquement à la fin de chaque session, et à la demande avec **⟳ Tout mettre à jour**
(environ 16 Ko par tour).

### Page circuit : plan de travail

![Plan de travail](docs/images/12-plan-de-travail.png)

La référence est le **tour idéal de l'équipe** : le meilleur passage de n'importe quel pilote dans
chaque virage, mis bout à bout. Il est le même pour tout le monde. Le **passage habituel** du pilote
choisi (son temps médian dans chaque virage) y est comparé, et il en sort **les trois virages où
travailler**, classés par temps à gagner. Chaque virage est découpé en trois phases (freinage, corde, sortie) ; la phase qui coûte le
plus est expliquée par la mesure qui diffère le plus : point de freinage, vitesse à la corde, remise
des gaz, vitesse de sortie, trajectoire, force G latérale, déclenchements de l'ABS et de
l'antipatinage. Les étiquettes rouges montrent ce qui coûte ; **Mesures** affiche toutes les mesures du virage.

- **Pilote**, dans le menu : celui dont on voit les priorités. Chacun a les siennes, face au même
  tour idéal ; chaque priorité dit à qui appartient le meilleur passage du virage.
- En haut : le tour idéal de l'équipe, le record de l'équipe, celui du pilote, et le temps à
  gagner sur les trois priorités.
- **Tous les virages** déplie le tableau complet.
- Sont pris en compte les 40 tours propres les plus récents de chaque pilote et ses 10 plus
  rapides (un record de qualif compte même après une longue course). Un virage dont le temps varie
  beaucoup d'un tour à l'autre devient une priorité de **régularité**.
- **Télémétrie →** ouvre les deux tours superposés, zoomés sur ce virage.

## 5. Stratégie d'endurance

À gauche, le **plan** de l'équipe et un menu : **Course**, **Déroulé**, **Données mesurées** et
**Analyse de course**. À droite, un seul panneau à la fois. Les « ? » donnent le détail au survol.

![Stratégie d'endurance](docs/images/13-strategie.png)

### Le plan

La liste en haut à gauche contient les plans de l'équipe. **Enregistrer** écrit le plan dans le
dossier d'équipe (sous-dossier `strategy`) : chaque coéquipier le retrouve dans sa liste. Dessous,
TeamPace indique qui l'a enregistré et quand, ou signale des **modifications non enregistrées**. Un
plan modifié puis enregistré par un coéquipier passe à son nom. **Nouveau** repart d'un plan vide.

### Course

- **Plan** : son nom (sous un autre nom, *Enregistrer* crée un nouveau plan et garde l'ancien), et
  **Supprimer**, qui le retire pour toute l'équipe après confirmation ;
- **Course** : circuit et catégorie, durée, heure de départ, **qualif** (minutes en piste) ;
- **Voiture et règles** : réservoir, pneus disponibles pour la qualif et la course (ceux du départ
  compris : 20 = 5 trains), relais maximum, temps de conduite minimum par pilote ;
- **Pilotes** : ceux qui participent à la course.

### Déroulé

En haut, l'essentiel : tours, arrêts, temps aux stands, pneus utilisés.

- **Relais** : une frise à l'échelle du temps, une couleur par pilote, avec les tours, la durée et
  l'état des pneus de chacun. L'énergie passe d'abord : chaque relais dure ce que permettent le
  réservoir et l'énergie virtuelle, on remet le plein à chaque arrêt et seulement le complément au
  dernier ; les pneus tiennent le plus longtemps possible et ne sont changés que quand le train
  arrive en fin de vie.
  - **Glisser un arrêt** (le carré jaune numéroté) le déplace à un autre tour ; la suite du plan se
    recalcule. Un relais qui dépasse l'autonomie est signalé.
  - **Glisser un pilote** (en haut à droite, avec son temps de conduite) sur un relais pour qu'il
    le prenne, ou cliquer sur le relais pour choisir dans la liste.
  - **Avec une qualif**, la frise commence avant la course : l'**arrêt 0** monte les pneus de la
    qualif, la barre de qualif (son pilote se choisit comme pour un relais) les use, puis
    l'**arrêt 1** monte les pneus du départ de la course. En automatique on garde ceux de la
    qualif s'ils tiennent le premier relais : leur usure est reportée sur la course. Les arrêts
    de course sont alors numérotés à partir de 2.
- **L'arrêt choisi** (clic sur la frise ou dans le tableau) se règle juste dessous. Une valeur
  choisie à la main a un lien « auto » pour revenir au calcul :
  - **Tour** de l'arrêt ;
  - **Énergie en sortie** : le niveau demandé dans le menu des stands de LMU (par exemple 100 %, ou
    40 % au dernier arrêt), et à côté ce qui est remis. L'essence suit (litres par % mesurés pour
    chaque pilote). Sur une voiture sans énergie virtuelle, la même case se règle en litres ;
  - **Pilote suivant** ;
  - **Pneus** : la voiture vue de dessus, chaque pneu avec ce qu'il lui reste à l'arrivée au
    stand. **Cliquer sur un pneu** le change (bleu = neuf) ou le garde. En automatique, un essieu
    est changé quand un de ses pneus dépasserait 60 % d'usure dans le relais suivant, d'après
    l'usure mesurée de chaque pneu sur ce circuit.
- **Tous les arrêts** : un tableau, une ligne par arrêt, avec le temps perdu.

### Données mesurées

Mesurées sur vos sessions sur ce circuit et dans cette catégorie. **Par pilote** : rythme,
dégradation, consommation, énergie virtuelle, usure des pneus. **Aux stands** : arrêt complet en
course (le temps perdu à vos arrêts réels, voie, service et relais compris : le plan s'y cale), voie
des stands, débit d'essence, changement des pneus, durée d'un train. Le « ? » de chaque ligne dit
d'où vient la valeur. Tapez une autre valeur pour la remplacer (elle passe en jaune), effacez-la
pour revenir à la mesure.

### Analyse de course

Choisissez une course courue sur ce circuit : les mêmes pages que l'onglet **Course** de son analyse
([voir plus haut](#analyse-dune-session--course)), face au plan ouvert.

## 6. Overlay en course

Un seul bandeau, discret (760 × 150 points à 100 %), au-dessus du jeu : par exemple à la place
du rétroviseur central. Il a quatre pages, qu'on fait défiler avec les boutons du volant. Les
repères du bord gauche disent où vous en êtes ; à chaque changement, le nom de la page et l'effet
du bouton B s'affichent deux secondes. **Vert** : devant ou acquis. **Jaune** : à surveiller.
**Rouge** : en retard.

![Les quatre pages de l'overlay](docs/images/17-overlay.png)

1. **Télémétrie** : votre accélérateur et votre frein des dernières secondes, le rapport et la
   vitesse, rien d'autre. Avec le **fantôme** (bouton B), les pédales, le rapport et la vitesse de
   la référence au même endroit de la piste s'affichent en pointillés, avec l'écart au tour et
   l'écart sur le virage en cours. Les chiffres sont lissés et rafraîchis 4 fois par seconde, comme
   sur un dashboard.
2. **Coaching** : les virages du Plan de travail (trois au plus). Avant chacun, la consigne
   (« Freine 15 m plus tard ») et un compte à rebours jusqu'au point de freinage de la
   référence, avec un trait blanc sur votre freinage précédent ; après, le bilan du passage
   (temps gagné ou perdu, point de freinage, vitesse mini) et vos derniers passages. En option,
   la consigne est **lue à voix haute** dans la ligne droite d'avant.
3. **Course** : le plan de stratégie **recalculé à chaque fin de tour** : tours avant le prochain
   arrêt, essence et marge (l'**énergie virtuelle** restante et sa marge pour les voitures qui en
   ont), écart avec le plan, et à l'arrêt le pilote qui prend le relais, le niveau et les pneus. Le recalcul repart de la course telle qu'elle est (temps restant, essence,
   arrêts faits, temps déjà roulé dans le relais, énergie restante) avec le rythme, la consommation
   et l'énergie par tour mesurés depuis le départ (médiane des 10 derniers tours, sans les passages
   au stand) ; un arrêt fixé à la main
   que le réservoir ne permet plus d'atteindre avance. Quand un arrêt a bougé, le tour prévu au
   départ s'affiche à côté.
4. **Plan de travail** : la séance en cours, virage par virage (votre écart au premier passage,
   puis au dernier), et votre meilleur tour face à la référence.

**Réglages** : dans l'onglet **Overlay**, le menu de gauche liste les trois overlays (**Bandeau**,
**Pitwall**, **Cœur**) avec leur état, et les **Boutons du volant**. Chaque panneau se lit de haut en
bas : l'interrupteur, l'aperçu, les réglages. Les « ? » donnent le détail au survol.

![Les réglages de l'overlay](docs/images/24-overlay-reglages.png)

Pour le bandeau, choisissez une page au-dessus de l'aperçu : il la montre, et ses réglages
s'affichent juste dessous.

- **Afficher en** : les sessions où la page est présente (essais, qualif, course). Par défaut : en
  essais la télémétrie, le coaching et le plan de travail ; en qualif la télémétrie ; en course la
  télémétrie et la stratégie. Les boutons ne font défiler que les pages de la session en cours ;
- **propre à la page** : la durée des courbes et le fantôme (Télémétrie) ; le nombre de virages, la
  distance de la consigne et la voix (Coaching) ; le plan de stratégie suivi, sinon le dernier de
  l'équipe pour ce circuit (Course) ;
- **Tour de référence** : l'idéal de l'équipe (le meilleur passage de chaque virage, mis bout à
  bout), mon meilleur tour, le meilleur tour de l'équipe ou celui d'un coéquipier ; et le circuit,
  qui est sinon celui où vous roulez ;
- **Position et taille** : **Placer à l'écran** montre l'overlay pour le glisser où vous voulez, la
  molette change sa taille.

**Boutons du volant** : dans le menu *Boutons du volant* de l'onglet Overlay, cliquez sur le lien
d'une ligne puis appuyez sur le bouton à associer, comme partout dans SimHub :

| Bouton | Effet |
|---|---|
| A | page suivante |
| B | selon la page : fantôme, voix, arrêt suivant, référence |
| C | page précédente |
| D | masquer ou afficher le bandeau |
| P | masquer ou afficher le pitwall |
| ♥ | masquer ou afficher le cœur |

(Ce sont les actions `TeamPacePlugin.*` de SimHub › *Contrôles et événements*.)

### Pitwall

Pour le coéquipier qui suit la course dans la session pendant qu'un autre roule : sur **son**
PC, son SimHub lit la voiture qu'il regarde et toutes les autres, sans lien entre les ordinateurs.
Le pitwall est une fenêtre au-dessus du jeu (à activer dans le menu *Pitwall* de l'onglet
Overlay), qui se déplace par son bandeau et se redimensionne par son coin :

- **en haut**, le **prochain arrêt recalculé**, **ce qu'il faut régler dans le menu des stands**
  (pilote, niveau d'énergie, pneus), l'essence et sa marge, qui est au volant ; puis les deux arrêts
  suivants et les derniers tours, en couleur face au rythme prévu ;
- **en dessous, l'analyse de course de l'onglet Course, en direct** : où le temps est parti face au
  premier de la catégorie (rythme, arrêts, hors arrêts), ce qui marche et ce qui est à revoir,
  toutes les voitures avec leurs arrêts, et l'**écart au premier tour par tour** (survol ou clic
  sur un nom pour suivre une voiture). Elle se met à jour à chaque tour du premier.

![Le pitwall](docs/images/18-pitwall.png)

**D'où viennent les données** : de la mémoire partagée de LMU, telle que Studio 397 la documente
dans son kit officiel (`Support\SharedMemoryInterface` dans le dossier du jeu), au volant comme en
spectateur ; SimHub n'est utilisé que si elle est indisponible. TeamPace la copie d'un bloc sous le
verrou de LMU, sans faire attendre le jeu. On y lit le type de session et le temps restant, et pour
chaque voiture les tours et l'heure de départ de chacun, la position, l'équipe, les arrêts et
l'état au stand (la voiture est-elle à l'arrêt dans son box). Pour la voiture conduite sur ce PC,
LMU publie aussi l'essence, l'énergie virtuelle, l'usure de chaque pneu, les pédales du pilote et le
signal de tour invalide.

**En spectateur** (SimHub ne reçoit alors rien de LMU), votre voiture est reconnue à son équipe et
à sa voiture telles que LMU les nomme, sinon au nom du pilote au volant (un pilote de l'équipe).
Tours, temps restant, arrêts, pilote au volant, pédales et vitesse sont lus en direct, de même que
toutes les voitures pour l'analyse. LMU ne publie pas l'essence d'une voiture qu'on regarde
seulement : elle est **estimée** d'après le plan (plein à chaque arrêt, consommation prévue), et
reste inconnue tant qu'on n'a pas vu le départ ou un arrêt. Rejoint en cours de course, les tours
d'avant votre arrivée sont placés sur la courbe d'écarts mais ne comptent ni dans le rythme ni
dans les arrêts.

Le jeu doit être en fenêtré ou en plein écran fenêtré (comme pour les overlays de SimHub). La
référence se calcule à partir de la télémétrie de l'équipe : il faut des tours propres extraits
sur ce circuit (« ⟳ Tout mettre à jour »). Pendant que vous roulez, l'overlay ne lit rien sur
le disque et ne crée rien à chaque image : il reste léger.

### Cardio (montre Da Fit)

Avec le plugin SimHub **Montre Da Fit** (fréquence cardiaque d'une montre en Bluetooth), TeamPace
enregistre votre cardio avec chaque tour, quand vous roulez (rien en spectateur). Sans ce plugin,
ou montre éteinte, TeamPace fonctionne exactement comme avant.

- **Le petit cœur** : un overlay discret, un cœur qui bat à votre rythme, le BPM et votre zone
  d'effort dessous (de un à cinq traits), sur un fond sombre pour rester lisible. Il se place dans un coin (en haut à droite par défaut) avec
  **Placer à l'écran**, se masque et s'affiche avec un bouton du volant (action
  `TeamPacePlugin.Cardio.Afficher`). Gris avec « — » tant que la montre n'a pas de mesure valide.

  ![Le petit cœur](docs/images/20-cardio-overlay.png)

- **Par tour** : BPM moyen (pondéré par le temps, sur les seules mesures valides), mini, maxi, part
  du tour mesurée, chaque secteur, le temps dans chaque zone, et le BPM **tous les 50 m**. Les
  mesures aberrantes (capteur secoué par le volant) sont écartées, jamais comptées comme 0.
- **Analyse d'une session** : une colonne **Cardio** dans le tour par tour (le détail au survol), et
  une ligne **Cardio** dans le résumé : moyenne de la session, pic au départ (première minute après le
  drapeau vert, ou après la sortie des stands), maximum et temps dans chaque zone. Un coéquipier
  sans montre n'a simplement pas de chiffres.

  ![Le cardio dans l'analyse](docs/images/22-cardio-analyse.png)

- **Télémétrie** : une courbe **Cardio** sous les autres pour le tour choisi, et l'interrupteur
  **Cardio sur la carte** colore le tracé du vert (calme) au rouge (tendu) pour voir où vous montez.

  ![La courbe cardio](docs/images/21-cardio-telemetrie.png)

  ![Le cardio sur la carte](docs/images/23-cardio-carte.png)

Le cardio est **partagé avec l'équipe** comme le reste de vos données ; l'interrupteur
*Partager avec l'équipe* (onglet Overlay, menu Cœur) permet de le garder sur votre PC.

## 7. Assetto Corsa Rally

![Records par spéciale](docs/images/28-rallye-records.png)

Le jeu se choisit par son logo, **en haut à gauche** ; TeamPace passe aussi tout seul sur celui que vous lancez. Les
données des deux jeux ne se mélangent jamais. Le choix n'apparaît que si Assetto Corsa Rally est sur
votre PC ou chez un coéquipier.

- **Records** : une ligne par spéciale et catégorie, avec le temps (pénalités comprises), la voiture et le
  nombre de passages de chacun. Le plus rapide en vert (★), l'écart des autres en rouge.
- **Bilan et activité** : les chiffres clés et les heures par semaine.
- **Historique** : une ligne par session, avec les filtres spéciale, catégorie et surface.
- Un double-clic ouvre la **session** : son meilleur passage secteur par secteur, face au record des autres
  dans la même catégorie, puis tous les passages terminés.

![Une session de rallye](docs/images/29-rallye-session.png)

**Spéciales maison** : elles sont en tête des records. Pour se comparer entre pilotes, leur nom dans le jeu
doit finir par une version officielle : *Col du Loup V1*, puis *V2*, *V3*… Chaque version a ses propres
records. Sans version, ou en *V0.2*, la spéciale est un **essai** : chacun voit ses temps, sans écart.

TeamPace lit la sauvegarde du jeu à chaque arrivée et ne la modifie jamais. Elle ne garde que les 10
dernières sessions, et ne donne pas le nom des spéciales maison : **laissez SimHub ouvert pendant que vous
roulez**. Les abandons et le mode de jeu n'y sont pas.

## 8. Notifications

![Nouveautés de l'équipe](docs/images/14-notifications.png)

TeamPace surveille ce que font vos coéquipiers : un record battu, un record amélioré, une course
gagnée ou un podium, une nouvelle session commune, de la télémétrie reçue. Chaque nouveauté
s'affiche en **pop-up** en haut à droite (fermez-la avec ✕), et s'ajoute sous la **cloche** :
le chiffre rouge compte celles que vous n'avez pas encore lues.

![La cloche](docs/images/15-cloche.png)

Les nouveautés s'accumulent tant que vous ne les avez pas vues, même SimHub fermé ou le plugin pas
ouvert. Un clic ouvre ce dont il s'agit (la session, le circuit) ; **✕** supprime ;
**Tout marquer comme lu** vide le compteur. Pendant que SimHub tourne, l'équipe est consultée toutes
les 5 minutes.

## 9. Mises à jour


![Bandeau de mise à jour](docs/images/08-mise-a-jour.png)

Au démarrage de SimHub, TeamPace vérifie s'il existe une nouvelle version. Si oui, un bandeau
affiche les nouveautés :

1. **Installer** : le fichier est téléchargé depuis ce dépôt et vérifié (empreinte SHA-256, nom et
   version) avant d'être mis en place. **Redémarrez SimHub** pour activer la nouvelle version.

Si SimHub est installé dans `C:\Program Files…`, Windows peut demander une autorisation
administrateur. Le lien **Vérifier les mises à jour**, en bas à droite du plugin, relance la recherche.

## Dépannage

| Problème | Solution |
|---|---|
| TeamPace n'apparaît pas dans SimHub | Vérifiez l'étape « Débloquer » de l'installation, puis relancez SimHub. |
| Aucune session après l'import | Le **nom de joueur** doit être exactement celui de LMU ; vérifiez le **dossier résultats**. |
| Un coéquipier n'apparaît pas dans « + Ajouter un pilote… » | Il doit avoir choisi le même dossier d'équipe et lancé SimHub au moins une fois. Cliquez ensuite sur **⟳ Tout mettre à jour**. |
| Le dossier d'équipe est introuvable dans « Choisir… » | Le coéquipier doit d'abord l'**ajouter à son Drive** (étape 3.3). |
| Pas de télémétrie pour un pilote | Il doit avoir TeamPace 2.6 ou plus et cliquer une fois sur **⟳ Tout mettre à jour**. La télémétrie de LMU doit être active (dossier `UserData\Telemetry` non vide). |
| Rien n'arrive chez les coéquipiers (base, télémétrie, plans) | Google Drive a peut-être changé de lettre de lecteur (par exemple J: → I:) : TeamPace retrouve le dossier tout seul s'il existe sur une autre lettre. S'il reste introuvable, un ⚠ s'affiche en haut et dans les réglages : lancez Google Drive, ou choisissez de nouveau le dossier avec **Choisir…**. |
| Une session en équipe n'apparaît que chez un pilote, ou avec les tours de l'autre | Mettez TeamPace à jour (4.0.1 ou plus) : chaque session en équipage est partagée dans le dossier d'équipe (`races`) et chacun y retrouve ses tours. Cliquez sur **⟳ Tout mettre à jour** chez les deux. |
| Un coéquipier manque en rallye | Il doit avoir TeamPace 5.0 ou plus et le même dossier d'équipe. |
| Une spéciale maison n'a pas d'écart | Son nom dans le jeu doit finir par *V1*, *V2*… chez les deux pilotes, et SimHub doit tourner pendant le passage pour lire ce nom. |
| Colonnes carburant / pneus vides | Ces valeurs sont capturées en direct : roulez avec SimHub ouvert. En ligne, LMU ne les écrit pas dans ses fichiers de résultats. |

## Pour le développeur

L'interface suit le [guide de design](docs/GUIDE-DESIGN.md), réutilisable pour d'autres plugins SimHub.

Prérequis : Windows, SimHub installé, .NET Framework 4.8,
[GitHub CLI](https://cli.github.com/) connecté (`gh auth login`).

```powershell
# Compiler et installer dans SimHub (SimHub fermé)
$env:SIMHUB_INSTALL_PATH = "F:\Program Files (x86)\SimHub\"
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" User.TeamPace.csproj /p:Configuration=Release

# Publier une nouvelle version (bandeau de mise à jour chez tous les pilotes)
.\release.ps1 -Version 2.4.0 -NotesFile notes.md -Deploy
```

Le projet référence les DLL de SimHub via `SIMHUB_INSTALL_PATH` : elles ne sont pas incluses dans ce
dépôt. La lecture de LMU (`LmuMemory.cs`) suit le kit officiel livré avec le jeu
(`Support\SharedMemoryInterface`), qui n'est pas redistribué ici. Les données des pilotes (`PluginsData\Common\TeamPace\`) ne sont jamais publiées ici.
Les captures de cette page utilisent des données de démonstration anonymisées.
