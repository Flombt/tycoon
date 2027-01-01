# Snowlift Valley 1.3.0 — accueil et circulation à droite

Correctif ciblé de l'édition Windows. La carrière neuve (y compris une réinitialisation volontaire de la carrière) s'ouvre au tick zéro avec 100 € de monnaie de jeu, 0 voiture, 0 visiteur. Le profil normal devient le choix par défaut lorsque les deux profils sont absents. Une sauvegarde existante conserve le profil choisi, son solde et ses acteurs; le mode Essai et l'économie du renouvellement de saison sont inchangés.

La voie d'arrivée était déjà décalée de 1,08 m vers la droite. Les sorties de surface A/B sont désormais décalées de 0,98 m à droite de leur direction de marche. Le raccord de marche arrière conserve la position et le cap, le décalage se fait progressivement; les extensions conservent leur préfixe. La priorité au passage piéton protège l'enveloppe réelle de la voiture plutôt que l'axe du tracé. Les voies de garage déjà distinctes et signalées restent intactes. Les départs déjà engagés des archives anciennes finissent leur trajet historique. Le format de station passe de 17 à 18 pour empêcher l'ancien lecteur d'ouvrir une sauvegarde au tracé nouveau. Garder la version corrigée pour poursuivre cette sauvegarde.

## Reproduire sur une nouvelle copie du projet historique

Disposer des trois dossiers `Assets`, `Packages`, `ProjectSettings` de Snowlift Valley 1.3.0 et de Python. La somme SHA-256 est calculée sur le texte UTF-8 normalisé en LF, pour chaque source avant et après correction. Le correctif refuse les autres révisions et ne modifie pas la source historique.

```powershell
python -B Integrations/Snowlift/Circulation/appliquer.py PROJET_1.3.0 --verify-only
python -B Integrations/Snowlift/Circulation/appliquer.py PROJET_1.3.0 NOUVELLE_COPIE
python -B Integrations/Snowlift/Circulation/Verifier-Sources.py --project NOUVELLE_COPIE --managed DOSSIER_MANAGED_DU_LECTEUR_1.3.0 --unity-data DOSSIER_EDITOR_DATA_6000.2.13f1 --compiler CHEMIN_CSC_DLL --out NOUVEAU_DOSSIER_CONTROLES
```

La compilation Roslyn/Mono fournit un `Snowlift.dll` Windows et les contrôles C# ciblés. Compiler normalement dans Unity 6000.2.13f1 lorsque la licence est disponible. Pour le lecteur Windows local vérifié, seule la bibliothèque gérée `Snowlift.dll` a été remplacée dans une **copie** du lecteur 1.3.0; la scène, le moteur, maillages et autres ressources ont été conservés à l'identique. Aucun APK/AAB ni nouvelle compilation de scène Unity n'a été exécuté. Le candidat Android 1.3.0 est distinct et doit recevoir une adaptation propre de ses fichiers de profil, puis passer ses contrôles avant livraison.

## Contrôles

- 18 deltas exacts vérifiés et reproduits dans une copie intégrale des sources.
- 10 contrôles gérés réussis, exécutés sur les sources reproduites : ouverture à 100 €, première arrivée au tick 11, reprise sans reset, migration V17→18, essai maintenu, côté droit des 32 places A/B, restauration des trajets anciens/nouveaux, raccords, passages piétons E10, manœuvres E10. 0 conflit dans le banc de manœuvres; marge minimale positive globale 0,076675 m (garage).
- Lecteur Windows réel en portrait 486 × 864 sur une banque de recette isolée : tick 0, solde 100, parking et visiteurs vides observés; départ naturel au tick 3360 avec x=8,098 et z=-13,980, soit 0,98 m à droite de la médiane; captures examinées par un agent indépendant. Les preuves sont uniquement des observations du jeu local, pas un test appareil Android.
- Banc de capture facultatif : `-snowlift-banc BANQUE_NEUVE -snowlift-capture DOSSIER_NEUF -snowlift-local-log oui`; produit `ouverture-tick-zero.png` et `sortie-voie-droite.png`. Utiliser une banque distincte des profils du joueur.

- Reprise réelle du lecteur Windows dans la même banque isolée : fermeture au tick 344 (100 €), puis nouvelle ouverture au tick 344 (100 €), fermeture au tick 419. Aucune sauvegarde personnelle utilisée pour les contrôles.
