# Interface épurée et car récompensé de 30 visiteurs

Correction Snowlift Valley compatible avec les projets Windows et Android après `HorsLigne` puis `OffresPremium`.

- Capacité : « Place » au-dessus du chiffre seul ; ni « En ligne », ni « pl. », ni phrase de modèle/niveau redondante.
- Boutons : « Améliorer », sans « +1 » ni montant manquant. Prix conservé quand l’achat est indisponible.
- Aucun bouton de réglages ou d’aide pour appeler 200 visiteurs ; les anciennes fonctions de simulation internes ne constituent pas une commande du joueur.
- Car vidéo : 30 visiteurs, arrêt acheté et ouvert et baie disponible avant affichage, clic et récompense. La vidéo ne débloque pas d’infrastructure. Préserver les groupes en cours déjà sauvegardés ; navette normale inchangée.
- Les délais de 5 min, la partie hors ligne et la sauvegarde automatique restent en vigueur.

Le [raccord Office/pistes](../RaccordOffice/README.md) est appliqué automatiquement après les sources de cette correction : continuité du chemin vers l’office et neige de service sous le dallage.

## Reproduire

```sh
python -B Integrations/Snowlift/Interface30/appliquer.py SOURCE DESTINATION --platform Windows
python -B Integrations/Snowlift/Interface30/appliquer.py SOURCE DESTINATION --platform Android
```

SOURCE est une copie déjà corrigée par OffresPremium. Le manifeste contrôle chaque empreinte avant écriture ; DESTINATION doit être une nouvelle copie. `--verify-installed` vérifie le projet déjà corrigé sans rien modifier. Le framework commun et les skills de création prennent ces règles par défaut.

## Contrôles

Compiler les deux projets, tester l’arrivée verrouillée, en travaux et après achat, une récompense valide ou tardive, la reprise d’une ancienne excursion et la capacité 30. Vérifier également les fiches et boutons à plusieurs tailles, au prix abordable ou non, et l’absence de la commande de 200 visiteurs. Une compilation ne vaut pas revue sur téléphone.

## Fenêtre de recette neuve à chaque mise à jour

Lancer `Lancer-Version-Test.ps1 -Jeu CHEMIN_DU_LECTEUR` après installation du DLL validé. L’empreinte du DLL choisit une nouvelle sauvegarde de recette, à partir de zéro lors d’un changement. La même version reprend sa propre partie automatiquement. Les sauvegardes publiques et les anciennes recettes ne sont pas supprimées.
