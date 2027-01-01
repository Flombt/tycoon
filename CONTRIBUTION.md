# Contributions de la branche `mistral-result`

Cette branche conserve le projet **Canopée des Aigles** (`Futurs_jeux/canopie`), un parc d’accrobranche fabriqué avec l’usine du dépôt.

- **Mistral Vibe** a réalisé la conception, les premiers modèles 3D, l’équilibrage économique, la circulation, l’interface et le paysage.
- **Claude** a repris la fin de production : boutons du bas recentrés, toits et emblèmes propres à chaque service, sous-bois du Parcours des Chênes, bacs et marquage du parking, contrôles 3D et revue Windows.

Co-auteurs : Mistral Vibe <vibe@mistral.ai>, Claude <noreply@anthropic.com>.

## État

Jouable. Économie, simulation, contrôles 3D et revue Windows passent sans défaut. Le regard extérieur bloque encore la livraison officielle (`Jouer.cmd`) sur trois finitions, détaillées dans `Futurs_jeux/canopie/Fabrique/regard/verdict.json` : passage du parking au niveau 2, silhouettes proches des services et abris du parking, visiteurs trop semblables sur le parcours.

## Jouer

L’exécutable Windows n’est pas dans Git. `Assets/Jeu/Scene/Maillages.asset` non plus : il dépasse la limite de 100 Mio de GitHub, et la compilation le recrée. Le reconstruire et l’ouvrir depuis `IDLE_GAME_FACTORY` :

```powershell
python -B -m usine produire canopie --jusque revue
..\Futurs_jeux\canopie\Builds\Revue\Tycoon.exe -screen-fullscreen 0 -screen-width 486 -screen-height 864
```
