# Historique des versions

Chaque version est publiée dans les [releases](../../releases) et proposée automatiquement dans
TeamPace par le bandeau de mise à jour.

## 5.0.1

- **Le choix du jeu se fait par les logos**, en haut à gauche, à la place de la liste. Ce sont les icônes
  des jeux installés sur votre PC ; sans le jeu, ses initiales.
- **Fenêtre étroite** : « Tout mettre à jour » et « Réglages » se réduisent à leur symbole quand la place
  manque, pour ne plus cacher le dernier pilote.

## 5.0.0

- **Assetto Corsa Rally arrive dans TeamPace.** Le choix du jeu est en haut à gauche, et suit le jeu que
  vous lancez. Les données des deux jeux restent séparées, chez vous comme dans le dossier d'équipe.
  - **Records** : le meilleur temps de chacun par spéciale et par catégorie, avec la voiture, l'écart et
    le nombre de passages. Filtres par catégorie et par surface.
  - **Bilan et activité** : passages, spéciales, kilomètres, temps de roulage, passages sans pénalité, et
    les heures par semaine.
  - **Historique** : une ligne par session. Double-clic : le résumé, secteur par secteur, face aux autres
    pilotes, et tous les passages terminés.
  - **Spéciales maison** : elles apparaissent dans les records. Elles se comparent entre pilotes quand
    leur nom finit par une version officielle (V1, V2…) ; chaque version a ses propres records.
  - Tout est lu dans la sauvegarde du jeu, sans jamais la modifier, à chaque arrivée. Elle ne garde que
    les 10 dernières sessions : laissez SimHub ouvert pendant que vous roulez pour ne rien perdre.
  - Les records battus par l'équipe arrivent sous la cloche, comme pour Le Mans Ultimate.
- **Rien ne change pour Le Mans Ultimate.** Sans Assetto Corsa Rally sur le PC ni dans l'équipe, le choix
  du jeu n'apparaît pas.
- Pour se comparer en rallye, chaque pilote doit avoir la version 5.0.0.

## 4.14.0

- **Tout le plugin suit désormais la même charte** : mêmes couleurs pour les mêmes sens, sept tailles de
  texte au lieu de seize, textes et en-têtes les plus pâles rendus plus lisibles.
- **Les nombres s'écrivent partout pareil** : un temps avec un point (1:53.712, +0.634), le reste avec une
  virgule (3,05 L, 5,38 km). Les overlays suivent la même règle.
- **Bilan et activité** : les mois ne se chevauchent plus sous le graphique, l'échelle part de 0 et va
  jusqu'à une heure ronde.
- **Carte du circuit** : les noms de virages ne se chevauchent plus et évitent le tracé.
- **Textes plus simples** : vrais pluriels, « Abandon » au lieu de « DNF », « vous » dans les
  notifications. Les explications sous les titres sont passées dans les « ? ».
- **Guide de design** du plugin : [docs/GUIDE-DESIGN.md](docs/GUIDE-DESIGN.md).

## 4.13.0

- **Le tracé d'un circuit au survol** : arrêtez la souris sur un nom de circuit, dans un tableau, dans une
  liste ou en titre de page, et son dessin apparaît avec sa longueur.
  - **Les versions se comparent d'un coup d'œil** (Bahreïn, COTA, Paul Ricard, Le Mans, Monza…) : en
    jaune, ce que seule cette version possède ; en gris, le reste du site ; le trait blanc est la ligne
    de départ.
  - 31 tracés sont fournis. Un circuit qui n'en a pas encore l'obtient après un premier tour dessus.

## 4.12.0

- **Page circuit réorganisée** : un menu à gauche (Progression, Télémétrie, Plan de travail), une seule
  page à droite.
  - **Progression** : la courbe des meilleurs tours, puis un seul tableau pour tous les pilotes, avec
    l'écart de chaque session à leur record.
  - **Télémétrie** : une ligne par tour, avec ses valeurs sous le curseur. Un clic sur le nom ouvre le
    choix du tour ; les courbes s'activent dans le menu.
  - **Plan de travail** : les trois priorités d'abord ; les mesures et la liste des virages s'ouvrent
    à la demande.
- **Écran d'une session refait**, en trois pages : **Résumé** (un tableau, une colonne par pilote),
  **Tour par tour** (une ligne par tour, tous les pilotes côte à côte) et **Course**.
- **Course en relais** : les tours de la voiture se suivent dans une seule liste, avec qui conduisait.
- **Circuits plus faciles à trouver** : leur nom usuel (Le Mans, Spa, Bahreïn · Outer) et un petit
  drapeau, dans les tableaux comme dans les listes. Le nom complet de LMU se lit au survol.
- **Moins de texte** : les phrases d'explication sous les titres de la Carrière ont disparu.

## 4.11.0

- **Carrière réorganisée**, dans le même style que Stratégie et Overlay : un menu à gauche, une seule
  page à droite.
  - **Records** : le tableau va à l'essentiel. La date et la colonne « Écart », qui répétait l'écart
    déjà écrit à côté du chrono, ont disparu ; la date se lit au survol du chrono.
  - **Bilan et activité** : les chiffres clés dans un tableau, une ligne par pilote, puis les heures
    par semaine, avec une liste pour faire ressortir un circuit.
- **Prêt pour trois ou quatre pilotes** : quand la place manque, le tableau masque d'abord les
  informations secondaires ; les chronos et les écarts restent toujours visibles.
- **Historique dans le même style** : tous les filtres sont rangés dans le menu de gauche, avec un
  bouton pour les effacer. On peut choisir plusieurs catégories à la fois.
- **Noms de circuits plus courts** dans ces tableaux : « Bahrain International Circuit · Outer » au
  lieu de répéter deux fois le nom.
- **Barre du haut** : la liste « Ajouter un pilote » disparaît quand toute l'équipe est affichée, et
  les messages de mise à jour ne poussent plus les pilotes.
- **Corrigé** : dans l'Historique, l'en-tête du tableau était décalé par rapport aux lignes.

## 4.10.0

- **Overlays redessinés.** Tout se lit d'un coup d'œil : un grand chiffre par page, plus aucun petit
  texte gris, et les mêmes couleurs partout (vert : devant ou acquis, jaune : à surveiller, rouge :
  en retard).
  - **Télémétrie** : l'écart au tour en grand avec sa barre, l'écart du virage dessous.
  - **Coaching** : le numéro du virage, une seule consigne, la distance ; puis le bilan du passage.
  - **Course** : tours avant l'arrêt, jauge d'énergie ou d'essence avec sa marge, écart au plan,
    et ce qui se passe à l'arrêt.
  - **Plan de travail** : une barre de progression par virage.
  - **Pitwall** : le prochain arrêt et ce qu'il faut préparer passent en premier.
  - **Cœur** : la zone d'effort sous le BPM.
  - Quand vous changez de page ou de réglage au volant, l'overlay l'affiche deux secondes.
  - Vos positions et vos tailles sont conservées.
- **Onglet Stratégie réorganisé**, comme l'onglet Overlay : un menu à gauche, un seul panneau à
  droite.
  - **Course** : le circuit, la durée, les règles et les pilotes.
  - **Déroulé** : la frise des relais, l'arrêt choisi se règle juste dessous, puis tous les arrêts
    dans un tableau. Le tour d'un arrêt et le pilote suivant se choisissent aussi au clavier.
  - **Données mesurées** : par pilote, puis aux stands.
  - **Analyse de course** en trois pages : Bilan, Arrêt par arrêt, Toutes les voitures.
  - Le plan reste visible en haut à gauche, et TeamPace signale les **modifications non
    enregistrées**. Supprimer un plan demande une confirmation.
  - Vos plans sont conservés, et restent lisibles par un coéquipier qui n'a pas mis à jour.
- **Corrigé** : une heure de départ tapée « 14 » au lieu de « 14:00 » donnait de fausses heures
  d'arrêt.

## 4.9.0

- **Onglet Overlay entièrement réorganisé.** Un menu à gauche (Bandeau, Pitwall, Cœur, Boutons du
  volant) avec l'état de chacun, et un seul panneau à droite, toujours dans le même ordre :
  interrupteur, aperçu, réglages.
  - **Bandeau** : choisissez une page au-dessus de l'aperçu, il la montre et ses réglages
    s'affichent dessous, avec les sessions où elle apparaît.
  - **Boutons du volant** : les six actions sont réunies au même endroit.
  - Le **pitwall** a son aperçu.
  - Les explications sont passées dans des « ? » à survoler.
  - Les curseurs suivent les changements faits à la molette ou au volant.
  - Vos réglages et vos boutons sont conservés.

## 4.8.1

- **Compatible avec la nouvelle version de SimHub.** La mise à jour de SimHub de décembre 2026
  empêchait TeamPace de démarrer (erreur « Could not load file or assembly LiteDB 4.1.4 »).
  TeamPace embarque maintenant sa propre copie de cette bibliothèque : il fonctionne avec la
  nouvelle version de SimHub comme avec l'ancienne, et vos données ne changent pas de format.
  Rien à faire de votre côté, que votre SimHub soit à jour ou non.

## 4.8.0

- **Cardio avec la montre Da Fit.** Avec le plugin SimHub Montre Da Fit, TeamPace enregistre votre
  fréquence cardiaque avec chaque tour quand vous roulez : moyenne, mini, maxi, chaque secteur,
  temps dans chaque zone, BPM tous les 50 m, et le pic de la première minute de la session. Les
  mesures invalides ou aberrantes sont écartées. Sans la montre, rien ne change.
  - **Petit overlay** : un cœur qui bat à votre rythme et le BPM dessous, à placer dans un coin,
    à masquer avec un bouton du volant.
  - **Analyse d'une session** : colonnes ♥ moy et ♥ max, et un bloc Cardio (moyenne, départ,
    maximum, temps par zone).
  - **Télémétrie** : une courbe Cardio pour le tour choisi, et le tracé de la carte coloré du calme
    au tendu.
  - Partagé avec l'équipe par défaut, une case le garde sur votre PC.

## 4.7.1

- **Activité : les poignées de période sont bien là** sur l'écran Carrière, sous le graphique du
  dernier pilote. Tous les pilotes suivent la période en direct, avec la même échelle.

## 4.7.0

- **Les vraies données de LMU, plus de déductions.** TeamPace lit maintenant la mémoire partagée de
  LMU telle que Studio 397 la documente dans son kit officiel, au volant comme en spectateur, et ne
  passe plus par SimHub que si elle est indisponible. La lecture se fait d'un bloc sous le verrou
  de LMU (plus de valeurs à moitié écrites), sans jamais faire attendre le jeu.
  - **Énergie virtuelle** lue en direct : le recalcul de la stratégie utilise votre vraie
    consommation d'énergie par tour au lieu de la déduire de l'essence, et la page Course de
    l'overlay montre l'énergie restante et sa marge.
  - **Arrêts** : un arrêt compte quand LMU dit que la voiture est à l'arrêt dans son stand (un
    passage par la voie des stands sans arrêt, comme un drive-through, n'en est plus un) ; le
    temps arrêté vient de LMU.
  - **Pneus** : usure par roue telle que LMU la donne ; un changement de pneus se voit à l'usure
    revenue à neuf.
  - **Pédales** : celles du pilote, avant l'antipatinage, comme dans la télémétrie de référence
    (les coupures de l'antipatinage ne passent plus pour un lever de pied).
  - **Type de session** (essais, qualif, course) et temps restant officiels.
  - **Tour invalide** : le signal de LMU, en plus de l'absence de chrono.
  - **Votre voiture en spectateur** : reconnue à son équipe et à sa voiture telles que LMU les
    nomme, plus seulement au nom du pilote au volant.
  - Le dossier de LMU est pris là où LMU l'indique quand il tourne.
- **Activité : choisir la période.** Deux poignées sous le graphique d'activité de la Carrière : on
  les tire pour ne garder que les derniers mois (ou n'importe quelle période), on fait glisser la
  période entière, un double-clic sur la barre revient à tout l'historique. L'échelle s'adapte à la
  période et la même période vaut pour tous les pilotes affichés.
- **Hypercar en rouge** : l'étiquette de catégorie était grise, LMU écrivant « Hyper ».

## 4.6.0

- **Overlay et pitwall en spectateur.** Quand on regarde un coéquipier rouler, SimHub ne reçoit
  rien de LMU : TeamPace lit maintenant directement la mémoire partagée de LMU. Votre voiture est
  reconnue au pilote au volant ; tours, temps restant, arrêts (compteur de LMU), pilote, pédales
  et vitesse sont lus en direct. L'essence, que LMU ne publie pas pour une voiture qu'on regarde,
  est estimée d'après le plan et signalée comme telle (inconnue tant qu'on n'a pas vu un arrêt).
- **Analyse de toutes les voitures** : les heures de départ de chaque tour viennent de LMU, au
  centième, aussi quand on roule soi-même. Rejoint en cours de course, les tours d'avant
  l'arrivée sont placés sur la courbe sans fausser le rythme ni les arrêts.
- Le prochain arrêt suit les arrêts réellement faits.

## 4.5.1

- **Overlay, télémétrie** : fantôme masqué, plus aucune comparaison (pédales, rapport, vitesse
  seulement). Les chiffres sont lissés et rafraîchis 4 fois par seconde au lieu de 30 : ils ne
  scintillent plus. L'écart sur le virage est plus gros, l'écart au tour au centième.

## 4.5.0

- **Overlay : pages par type de session.** Un tableau (essais, qualif, course × pages) dit quelles
  pages chaque session montre. Par défaut : en essais la télémétrie, le coaching et le plan de
  travail ; en qualif la télémétrie ; en course la télémétrie et la stratégie. Le type de session
  est détecté tout seul, et les boutons ne font défiler que ses pages.
- **Pitwall : l'analyse de course en direct.** Sous le bandeau, tout l'écran « Toutes les voitures »
  de l'onglet Course, construit pendant la course à partir de ce que SimHub lit de chaque voiture :
  où le temps est parti face au premier, voitures et arrêts, écart au premier tour par tour. Il se
  met à jour à chaque tour du premier. La fenêtre se déplace, se redimensionne et se manipule à la
  souris.

## 4.4.0

- **Stratégie en direct** : en course, le plan est recalculé à chaque fin de tour à partir de la
  course telle qu'elle est (temps restant, essence, arrêts faits, relais en cours) et du rythme et
  de la consommation mesurés depuis le départ. Un arrêt fixé à la main que le réservoir ne permet
  plus d'atteindre avance. La page Course de l'overlay suit ce plan recalculé et rappelle le plan
  d'origine.
- **Pitwall** : une seconde fenêtre pour le coéquipier qui suit la course dans la session : relais
  en cours, essence et marge, prochain arrêt recalculé et ce qu'il faut régler dans le menu des
  stands (pilote, énergie, pneus), arrêts suivants, derniers tours. Rien à relier entre les PC :
  son SimHub lit la voiture qu'il regarde. Section *Pitwall* de l'onglet Overlay.

## 4.3.1

- **Overlay** : les boutons du volant s'associent directement dans l'onglet Overlay, avec le
  « Cliquer pour configurer » habituel de SimHub (plus besoin de passer par Contrôles et
  événements).

## 4.3.0

**Overlay en course (première version).**

- Un bandeau discret au-dessus du jeu, à placer où vous voulez, avec quatre pages qu'on fait
  défiler aux boutons du volant :
  - **Télémétrie** : vos pédales des dernières secondes, rapport, vitesse, écart en direct avec la
    référence ; le **fantôme** ajoute celles de la référence au même endroit de la piste ;
  - **Coaching** : les virages du Plan de travail, la consigne avant chacun avec un compte à
    rebours jusqu'au freinage de la référence, le bilan après, la voix en option ;
  - **Course** : le plan de stratégie en direct (tours avant l'arrêt, essence et marge, écart au
    plan, relais et pneus de l'arrêt) ;
  - **Plan de travail** : la progression de la séance virage par virage.
- Nouvel onglet **Overlay** : aperçu, taille, fond, pages, durée des courbes, référence (idéal de
  l'équipe, mon meilleur tour, meilleur tour de l'équipe ou d'un coéquipier), circuit, voix,
  virages travaillés, plan suivi.
- La référence « idéal de l'équipe » est un vrai tour : le meilleur passage de chaque virage, mis
  bout à bout avec ses pédales et sa vitesse.

## 4.2.0

**Stratégie : la qualif et le choix pneu par pneu.**

- **Qualif roulée (min)** dans l'en-tête de la préparation. La frise commence alors avant la
  course : **arrêt 0** (les pneus de la qualif), la barre de qualif avec son pilote et ses tours,
  **arrêt 1** (les pneus du départ de la course), puis les arrêts de course numérotés à partir
  de 2. L'usure de la qualif est reportée sur la course quand on part avec ces pneus, et ils
  comptent dans les pneus disponibles.
- **Choix des pneus sur une voiture vue de dessus** : chaque pneu montre ce qu'il lui reste en
  arrivant au stand ; un clic le change ou le garde (avant, arrière, un côté, les 4, aucun).
- L'usure est suivie **pneu par pneu**, d'après celle mesurée sur le circuit ; en automatique un
  essieu est changé quand un de ses pneus arriverait en fin de vie.
- **Télémétrie** : l'écart de chaque tour sur la référence dit « plus rapide » ou « plus lent ».

## 4.1.0

Audit technique : justesse des calculs et charge de la machine.

**Calculs corrigés**

- **Stratégie, temps aux stands** : il est maintenant calé sur vos **courses réelles**
  (« Arrêt complet en course » : médiane du temps perdu à vos arrêts, voie, service et relais
  compris). Un arrêt complet coûte ce temps, un arrêt plus léger moins. Avant, un bug mélangeait
  sur une voiture partagée le tour d'entrée d'un arrêt et le tour de sortie d'un autre.
- Ce que SimHub capte à un arrêt avec changement de pilote est coupé (le pilote qui descend ne voit
  plus la voiture) : ces arrêts ne servent plus à mesurer le débit d'essence ni le temps des pneus.
  L'essence et les pneus sont faits en même temps à l'arrêt.
- **Énergie virtuelle par tour** : moyenne robuste au lieu de la médiane. LMU l'écrit par paliers
  (3,1 / 3,5 %) et la médiane la surestimait d'environ 4 % (relais trop courts d'un tour).
- **Roulage** : sur une course partagée, chacun ne compte plus que sa part (avant : la durée de toute
  la course pour chaque pilote).
- **Arrêts d'une voiture partagée** (onglet Tours) : les mêmes que dans l'onglet Course, avec le temps
  perdu complet, chez le pilote qui est rentré au stand.
- Les notifications voient les sessions en équipage comme les écrans (pas de faux record).

**Moins de charge pendant que vous roulez**

- L'extraction de la télémétrie tourne en priorité basse et sur 2 cœurs au plus.
- L'enregistrement d'un tour invalide ne se fait plus dans la boucle de jeu ; plus d'allocation à
  chaque image.
- Un fichier de résultats n'est plus importé deux fois en parallèle.
- La surveillance de l'équipe (toutes les 5 minutes) ne relit les données que si un fichier a changé.
- Les sessions et les courses d'équipe ne sont relues que quand elles changent ; l'onglet *Course*
  se calcule en arrière-plan.

**Écran**

- **Consommation** : énergie virtuelle mise en avant, avec une jauge d'un plein découpée en tours,
  et l'essence à côté.

## 4.0.2

- **Usure des pneus** : la voiture vue de dessus, quatre pneus fins colorés selon l'usure par tour
  (du vert au corail) et la valeur à côté de chacun.
- **Tableau tour par tour** : il montre tous les tours, sans défilement interne ; c'est la page qui
  défile (molette comprise au-dessus du tableau).
- **Historique** : le type (courses, qualifs, essais) et le mode (hors ligne, en ligne, équipage)
  se filtrent par étiquettes cliquables, comme les catégories de la Carrière.

## 4.0.1

- **Toutes les sessions en équipage sont partagées** (essais, qualif, course), plus seulement les
  courses : chacun retrouve ses propres tours. Une qualif où un coéquipier a fait le chrono ne
  vous attribue plus son temps.
- Quand les pilotes d'un équipage n'ont pas vu la même chose (l'un a rejoint la session plus tard),
  la version du pilote dont les journaux LMU commencent le plus tôt l'emporte : un pilote arrivé en
  cours de course ne se voit plus attribuer les tours de son coéquipier.
- **Trois modes de session** : *hors ligne*, *en ligne* (seul dans la voiture) et *équipage* (en
  ligne, voiture partagée). Un repère sur chaque ligne de l'historique et dans l'analyse, et un
  filtre **Mode** dans l'historique.
- Deux pilotes sur la même séance d'essais en ligne sont reconnus ensemble (même fin de séance),
  même quand LMU ne dit pas clairement quand la séance a commencé.
- **Courbe d'écarts** : survoler le nom d'une équipe à droite met sa courbe en évidence, un clic la
  garde (● ; nouveau clic pour relâcher). Notre voiture reste à demi visible pour comparer.
- Toutes les sessions sont relues au premier démarrage.

## 4.0.0

Version de nettoyage : chaque écran a été repris pour être plus clair, plus visuel et sans texte
inutile, et les outils s'enchaînent d'une seule façon.

- **Navigation** : l'analyse d'une course a deux onglets, **Tours** et **Course**. *Course* réunit
  le prévu / réel face au plan de l'équipe et toutes les voitures sur une seule page : plus de
  passage par la stratégie ni de sous-écran « Toutes les voitures ». La stratégie montre le même
  bloc dans son onglet *Analyse de course*.
- **Analyse d'une session** :
  - en-tête sur une ligne (voiture · équipe), l'équipage et la capture directe au survol ;
    vitesse max retirée ;
  - statistiques épurées : carburant en litres par tour, énergie « 100 % = N tours », **usure des
    4 pneus en schéma coloré**, **arrêts sur une frise** (détail au survol) ;
  - **▾ Statistiques** et **▾ Tour par tour** se replient, chez tous les pilotes à la fois ;
  - sur une voiture partagée, le nombre d'arrêts est celui du pilote.
- **Page circuit** : record, roulage, sessions et tours par pilote, rien de plus ; plus de menu de
  circuits ni de bouton « Préparer une course » ; la courbe s'affiche avec **Courbe** à côté des
  onglets.
- **Toutes les voitures** : une case par voiture pour la courbe d'écarts (toutes par défaut,
  *Autour de nous*, *Aucune*), et une légende visible du déroulé de la course.
- **Plan de travail** : seules les mesures qui coûtent du temps sont affichées (le reste derrière
  « détail ») ; l'explication du calcul est passée dans l'aide.
- **Moins de texte partout** : sous-titres de la Carrière, de l'Historique et de la Stratégie,
  aides sous les titres, consignes de la télémétrie : tout est dans le bouton **?** et les
  info-bulles, réécrits pour chaque écran.
- **Historique** : le filtre « simulation complète » passe dans le menu **⋯**.

## 3.7.1

- **Stratégie, l'énergie d'abord** : chaque relais dure ce que permet l'énergie (ou le réservoir),
  le plein est remis à chaque arrêt et seulement le complément au dernier ; les pneus tiennent le
  plus longtemps possible. Les relais ne sont plus raccourcis pour être « équilibrés ».
- **Énergie de chaque arrêt** : on saisit le niveau voulu à la sortie des stands (100 %, 40 %…),
  comme dans le menu des stands de LMU, et non plus une quantité ajoutée. La saisie à la main
  fonctionne (elle ne faisait rien avant) ; « auto » revient au calcul.
- **Pneus pour la course** : un nombre de pneus (20 = 5 trains) au lieu d'un nombre de jeux.
- Retrait des « Variantes calculées » et de la liste des courses dans la préparation, des textes
  d'aide sous les titres, et du bouton « Page du circuit » de l'analyse d'une course.
- **Nouvelle icône** dans le menu de SimHub : un chronomètre aux aiguilles bleue et orange.

## 3.7.0

- **Stratégie refaite**, en trois onglets :
  - *Préparation* : le plan sur une frise des relais à l'échelle du temps. On **glisse un arrêt**
    pour le déplacer à un autre tour, on **glisse un pilote** sur un relais (ou clic sur le relais).
    Une carte par arrêt règle l'énergie, les pneus (auto, 0, 2, 4) et montre le relais, le temps
    arrêté et le temps perdu. Variantes calculées (4 pneus à chaque arrêt, sans pneus, le plein à
    chaque arrêt) et courses courues sur le circuit.
  - *Analyse de course* : une course réelle face au plan, prévu / réel sur la même échelle de
    temps, arrêt par arrêt avec le constat (conforme, trop long, imprévu…), le bilan, et la
    comparaison avec les autres équipes (l'écran « toutes les voitures » y est rattaché).
  - *Données mesurées* : les mesures de l'équipe, modifiables comme avant.
- **Courses en équipe partagées dans le dossier d'équipe** (`races`) : la course entière, chaque tour
  avec son pilote, le résultat et toutes les voitures. Chaque membre de l'équipage la voit avec ses
  propres tours, même si son coéquipier n'a pas encore mis à jour TeamPace (l'ancienne version
  prenait toute la voiture pour lui). Les deux résultats sont reconnus comme la même course.
- **Historique** : repère **ÉQUIPAGE** sur les courses en équipe et filtre « Courses en équipe ».
- Correction : le temps d'un tour sans chrono au moment d'un relais était faux (calculé jusqu'au
  relais suivant du même pilote) ; il est maintenant pris jusqu'au tour suivant de la voiture.
- Le bouton « Analyse de course » d'une course ouvre son analyse dans la stratégie.

## 3.6.0

- **Plan de travail** : la référence est maintenant le **tour idéal de l'équipe**, le meilleur
  passage de n'importe quel pilote dans chaque virage. Il est le même pour tous ; « Plan de travail
  de » choisit le pilote dont on voit les priorités. En haut : tour idéal, record de l'équipe (et qui
  le détient), record du pilote et son écart au tour idéal. Le record d'une qualif compte même
  après une longue course.
- **Télémétrie** : les valeurs sous le curseur (écart, vitesse, rapport, pédales, volant, régime,
  placement) s'affichent en gros au-dessus des courbes, une ligne par tour ; la carte et les virages
  restent visibles à droite.
- **Carrière** : le roulage s'affiche en heures entières (« 97 h »), et l'en-tête du tableau reste
  aligné avec les lignes quand la barre de défilement apparaît.
- **Progression** : la courbe est masquée par défaut (bouton « 📈 Graphique »).
- **Analyse** : chaque colonne défile, le tableau tour par tour reste accessible sous les blocs ;
  le temps au limiteur n'est plus affiché dans les arrêts (le temps dans la voie suffit).
- Une course rejointe en cours de route (relais) s'affiche à son heure de départ, la même pour tous
  les pilotes de la voiture. Les courses sont relues au premier démarrage.

## 3.5.0

- **Analyse de course** (bouton sur l'analyse d'une course) : toutes les voitures de la course,
  catégorie par catégorie, avec leurs arrêts, leurs relais, leur rythme et le temps perdu en piste.
  - *Où le temps est parti* : l'écart avec le vainqueur (ou la voiture choisie) découpé en rythme,
    arrêts et temps perdu en piste.
  - *Ce qui a marché, ce qui est à revoir* : comparaison avec les cinq premiers de la catégorie
    (nombre d'arrêts, arrêts trop longs, relais, rythme, sorties et contacts).
  - Déroulé de la course de chaque voiture (un arrêt = une barre aussi large que le temps perdu,
    orange quand le pilote change) et courbe d'écart au premier, tour par tour.
- Les arrêts des autres voitures sont repérés au temps perdu : LMU n'écrit pas leur carburant,
  leur énergie ni leurs pneus.
- Les courses déjà importées sont relues automatiquement au premier démarrage.

## 3.4.0

- **Correction importante, courses en équipe** : quand une voiture était partagée (relais entre
  pilotes), toute la course (tours et résultat) n'apparaissait que chez le pilote de l'arrivée. LMU
  n'écrit en effet qu'un résultat par voiture, au nom du dernier pilote. TeamPace retrouve
  maintenant qui a conduit chaque tour (relais et passages sur la ligne enregistrés par LMU) :
  chacun garde **ses tours**, avec le résultat de la voiture, et la carte de session montre
  l'équipage (« équipage : Alex 75 · Sam 51 tours »).
- LMU écrit un nouveau fichier de résultats à chaque fois qu'on rejoint une course en cours (après
  un relais, une déconnexion) : ces fichiers sont rassemblés et la course n'est gardée qu'une fois,
  dans sa version la plus complète.
- Correction : l'heure de départ d'une séance rejointe en cours de route était celle de l'arrivée
  dans la séance ; c'est maintenant le vrai départ, commun à tous les pilotes.
- Toutes les courses sont relues automatiquement au premier démarrage de cette version.

## 3.3.0

- **Stratégie** : le ravitaillement se règle en **énergie virtuelle**, comme dans LMU (auto, plein à
  100 % ou un pourcentage) ; l'essence suit, avec les litres par % mesurés pour chaque pilote, et
  le temps d'arrêt en découle. Les voitures sans énergie virtuelle restent en litres.
- Correction : le temps de ravitaillement était surestimé sur les voitures à énergie virtuelle
  (100 % d'énergie était compté comme un réservoir plein d'essence).

## 3.2.0

- **Stratégie** : carburant au choix à chaque arrêt (auto, plein ou litres tapés à la main). Le temps
  d'arrêt et la longueur du relais suivant suivent ; un plein permet de pousser un relais complet,
  carburant et pneus.
- Documentation et capture de la stratégie mises à jour.

## 3.1.0

- **Correction importante** : quand Google Drive change de lettre de lecteur (J: → I: après un
  redémarrage), TeamPace ne partageait plus rien sans prévenir (base, télémétrie). Il retrouve
  maintenant le dossier d'équipe sur sa nouvelle lettre, et affiche un ⚠ s'il reste introuvable.
- **Stratégie** : nombre de pneus changés au choix à chaque arrêt (auto, aucun, 1 à 4), avec le temps
  d'arrêt qui suit ; temps de changement de 2 pneus mesuré ou réglable.
- **Stratégie** : les plans enregistrés sont partagés avec l'équipe par le dossier d'équipe
  (« Plans de l'équipe », avec l'auteur et la date) ; les pilotes d'un plan sont repérés par leur nom,
  pour qu'un plan s'ouvre chez chacun.
- Les pop-ups de notification ne cachent plus les boutons de l'en-tête.

## 3.0.0

- **Nouvelle navigation** : trois onglets (Carrière, Historique, Stratégie) et une **page circuit**
  avec trois onglets (Progression, Télémétrie, Plan de travail) ; deux niveaux au plus. Un menu
  change de circuit sans revenir en arrière.
- **Carrière face à face** : une ligne par circuit et catégorie, le record de chaque pilote sur la
  même ligne dans un bloc à sa couleur, qui mène et de combien ; chiffres clés comparés ;
  « records détenus ».
- **Activité** : la légende disparaît ; un clic sur une barre sélectionne la ligne du circuit, un
  clic sur une ligne fait ressortir ses barres chez chaque pilote.
- **Historique** : une ligne par session, groupée par jour, le résultat de chaque pilote sur la même
  ligne ; filtres par catégorie et par circuit ; sessions vides masquées.
- **Plan de travail** (nouveau) : les trois virages où gagner du temps, face à ton meilleur passage,
  un coéquipier ou le meilleur de l'équipe ; la phase en cause (freinage, corde, sortie) et la mesure
  qui l'explique ; ton tour idéal.
- **Stratégie** (nouveau) : planificateur d'endurance. Rythme, dégradation, consommation, énergie
  virtuelle, usure et temps d'arrêt mesurés sur vos sessions (modifiables) ; relais équilibrés,
  arrêts détaillés, choix du pilote de chaque relais, plans enregistrés.
- **Notifications** (nouveau) : record battu ou amélioré, victoire, podium, session commune,
  télémétrie reçue ; pop-up à l'arrivée et cloche avec le nombre de nouveautés non lues.
- **Télémétrie** : force G, ABS et antipatinage ajoutés à l'extraction (relue automatiquement au
  premier « ⟳ Tout mettre à jour ») ; noms des virages au-dessus des courbes.
- Les lignes d'aide permanentes sont remplacées par des info-bulles et un bouton **?** qui déplie
  l'aide de chaque écran (avec la légende de l'analyse).
- Textes agrandis d'un cran, boutons harmonisés, temps de secteur au même format que le reste
  (« 28.569 »).
- Documentation et captures mises à jour.

## 2.7.1

- Le tracé des circuits (bords de piste, virages) utilise les tours de toute l'équipe, même des
  pilotes non affichés : un circuit roulé par un seul coéquipier a quand même son tracé.
- La courbe « Trajectoire » est retirée : la carte montre les trajectoires plus clairement.
- Les commandes de la carte (« ⤢ Agrandir », clic, molette) sont regroupées en haut de la carte.

## 2.7.0

- **Trajectoires** : la carte suit le zoom des courbes et montre la piste avec ses bords, la ligne
  de chaque tour, le début de freinage et la remise des gaz de chaque pilote. Précision au
  centimètre grâce au placement latéral enregistré par LMU.
- **Carte agrandie** : bouton « ⤢ Agrandir la carte » pour comparer les trajectoires en grand,
  les courbes principales restant affichées dessous.
- Nouvelle courbe **Trajectoire** : placement sur la largeur de la piste, mètre par mètre.
- **Virages** détectés automatiquement, avec le temps gagné ou perdu sur la référence dans chacun ;
  un clic zoome dessus (sur les courbes et la carte).
- Clic et molette sur la carte pour zoomer, survol de la carte pour lire les valeurs.
- La télémétrie déjà extraite est relue automatiquement au premier « ⟳ Tout mettre à jour » pour
  y ajouter le placement sur la piste.

## 2.6.0

- **Télémétrie** : superposez jusqu'à 4 tours (vous, vos coéquipiers, n'importe quelle séance sur le
  circuit) : écart cumulé, vitesse, accélérateur, frein, rapport, volant et régime, avec le tracé du
  circuit. Zoom à la molette, valeurs au survol. TeamPace reprend la télémétrie que LMU enregistre
  déjà, historique compris, et la partage avec l'équipe par le dossier Google Drive.
- Un seul bouton **⟳ Tout mettre à jour** : import des résultats, télémétrie et synchronisation de
  l'équipe.
- Arrêts aux stands : un retour au garage (Échap) suivi d'une sortie n'est plus pris pour un arrêt.
  Le vrai arrêt du même tour s'affiche avec son temps et son carburant.
- Temps perdu aux stands : un tour de sortie écourté (retour au garage) n'est plus compté.
- Nombre de pneus changés (2 ou 4) détecté pendant l'arrêt.
- Documentation : section Télémétrie et captures d'écran mises à jour (bouton « Tout mettre à jour »).

## 2.5.0

- Tours invalides : seuls les tours invalidés par une coupure ou une sortie de piste sont comptés.
  Les tours de stand et de sortie du garage ne le sont plus.
- Nouveaux repères tour par tour, tirés du journal de LMU : SORTIE, AVERT (avertissement limites),
  LIM (limites sans conséquence), CHOC (contact), PÉN (pénalité), avec le détail au survol.
- Temps théorique : les meilleurs secteurs s'affichent au survol (une ligne gagnée).
- Arrêts aux stands : bloc sur deux largeurs, sans barre de défilement ; temps perdu calculé aussi
  pour les tours de stand sans chrono officiel.
- Correction : le tour qui commence dans les stands (sortie) n'est plus pris pour un passage au stand.
- Les fichiers LMU sont relus automatiquement au premier démarrage pour extraire ces informations.

## 2.4.0

- **Correction** : les données capturées en direct (carburant, usure des pneus, arrêts aux stands)
  pouvaient ne pas s'afficher dans l'analyse alors qu'elles étaient bien enregistrées. LMU écrit une
  heure de début de session décalée de quelques minutes, différente pour chaque pilote ; le
  rattachement se fait désormais par numéro de tour. Les sessions déjà roulées sont corrigées
  automatiquement.
- Temps théorique détaillé : les trois meilleurs secteurs et le tour d'où vient chacun.
- Tours invalides : chrono reconstitué (entre parenthèses, hors statistiques) et compteur
  « Invalides » dans la carte de session.

## 2.3.0

- Progression : la courbe se lit maintenant de façon naturelle, plus bas = plus rapide.
  Une courbe qui descend, c'est un pilote qui progresse.
- Carrière : un clic sur un circuit le met en évidence chez tous les pilotes et grise le reste
  (re-clic pour annuler). Les graphiques d'activité suivent.
- Documentation mise à jour.

## 2.2.0

- Navigation repensée : barre unique avec onglets, pilotes et bouton Réglages repliable.
- Titre de page et fil d'Ariane cliquable ; retour avec le bouton « précédent » de la souris ou Alt + ←.
- Progression d'un circuit : courbe commune à tous les pilotes et chiffres clés (record, écart
  équipe, progression, dernière séance, temps roulé).

## 2.1.0

- Analyse de session plus lisible : carte de session avec chiffres clés, blocs d'analyse alignés
  entre pilotes, sélection des tours au-dessus du tableau et légende en dessous.
- Nouveau : régularité (écart-type des tours sélectionnés).

## 2.0.0

- Best Lap Records devient **TeamPace**. Les données existantes sont reprises automatiquement.
- Guide d'installation illustré, avec le partage Google Drive pas à pas.

## 1.0.0

- Première version publique (sous le nom Best Lap Records) : carrière, historique, analyse tour par
  tour, capture en direct, comparaison jusqu'à 4 pilotes, partage d'équipe par Google Drive et
  mises à jour automatiques.
