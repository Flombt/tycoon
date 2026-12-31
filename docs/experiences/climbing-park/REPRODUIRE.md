# Refaire Climbing Park Tycoon

Sources prévues pour la base `fdbacaab8fdbccb3f485084d4f1f2ced41218232` et les fichiers de cette expérience. Utiliser une copie Windows courte et privée. Le projet Unity, les exécutables et les profils ne sont pas publiés. Python 3.14, NumPy, Pillow 13, Blender 5.3.1, SDK .NET 10 et Unity 6000.2.13f1 licencié ont servi aux essais.

## Parc complet

Depuis IDLE_GAME_FACTORY dans une copie neuve de cette branche. Les scripts du jeu retrouvent leur racine depuis leur emplacement. Ils ciblent uniquement Futurs_jeux/climbing-park. Utiliser des dossiers temporaires privés. Ne pas lancer deux productions sur ce même jeu.

```powershell
$exp = '../docs/experiences/climbing-park'
$jeu = '../Futurs_jeux/climbing-park'
rtk proxy python -B -m usine poste
rtk proxy python -B -m usine demarrer -- "Crée Climbing Park Tycoon, un tycoon sur un parc d’escalade."
rtk proxy python -B -m usine nouveau climbing-park "Crée Climbing Park Tycoon, un tycoon sur un parc d’escalade."
rtk proxy python -B "$exp/installer.py"
rtk proxy python -B -m usine previsualiser climbing-park
rtk proxy python -B -m usine produire climbing-park --jusque epreuves
rtk proxy python -B "$exp/propositions/raccords.py" "$jeu/Fabrique/fiches"
rtk proxy python -B -m usine.qa3d analyser $jeu tous
```

Le parcours a été exécuté par étapes. L’installateur a été rejoué sur répertoire temporaire puis en comparaison avec les trois sources utilisées. Deux exécutions successives de l’adaptateur sur une copie de travail neuve ont reproduit à l’octet près les deux fichiers C# du jeu. L’installateur refuse de remplacer un concept ou un modèle divergent. Pour OptiX, voir [le lanceur testé](propositions/README.md). Les rendus et contrôles doivent être refaits sur les nouvelles empreintes. Examiner chaque niveau et renseigner les avis des dossiers actifs selon le [protocole 3D](../../../IDLE_GAME_FACTORY/validation/qa3d/README.md). La synthèse jointe sert de comparaison, elle ne valide pas un nouveau rendu.

```powershell
rtk proxy python -B -m usine.qa3d conclure $jeu tous
rtk proxy python -B -m usine.qa3d verifier $jeu tous
rtk proxy python -B "$exp/adapter.py"
rtk proxy python -B -m usine produire climbing-park --jusque compilation
rtk proxy python -B -m usine comparer climbing-park --jouer
rtk proxy python -B "$exp/essai.py"
rtk proxy python -B -m usine produire climbing-park
rtk proxy python -B -m usine.preuves $jeu
rtk proxy python -B "$exp/lecteur.py"
```

Arrêter à la première erreur. L’adaptation de la posture s’applique au paquet embarqué. Les contrôles de clic et de capacité sont conditionnés par PARK_REVIEW. En cas de renouvellement du paquet, réappliquer l’adaptation avant compilation. La recette ouvre une fenêtre et utilise le verrou de revue du kit. Le dernier test démarre et ferme deux fois le lecteur Windows sur le même profil temporaire. Pour jouer, ouvrir `Jouer.cmd` à la racine du jeu.

## Témoin préalable

Le catalogue de première minute n’a pas de circuit d’escalade. Dans une scène de test privée Unity 6000.2.13f1 avec le rendu intégré, placer [Grimpe.cs](temoin/Grimpe.cs) dans Assets et [Construire.cs](temoin/Construire.cs) dans Assets/Editor. Utiliser un produit témoin distinct. Lancer l’éditeur en mode batch avec `-buildTarget Win64 -executeMethod Construire.Temoin -quit`, puis le lecteur Builds/Grimpe.exe avec `-noaudio -screen-fullscreen 0 -screen-width 486 -screen-height 864 -preuve` suivi du chemin absolu d’un dossier d’essai neuf. La [trace](preuves/cycle.csv) concerne ce prototype accéléré. Les tarifs et l’instant de vente du jeu complet relèvent du moteur Mobile Tycoon.
