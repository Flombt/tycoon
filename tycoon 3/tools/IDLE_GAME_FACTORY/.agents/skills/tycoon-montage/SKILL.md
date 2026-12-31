---
name: tycoon-montage
description: Assembler des rushes vidéo en bande-annonce ou en montage MP4 à la demande de Flo, avec des coupes et des titres.
---

# Montage vidéo avec MoviePy

Dès qu’une demande porte sur le montage de vidéos, utilise les rushes fournis ou repérés dans le projet. Traduis le brief en un plan JSON et lance l’export dans le même tour. Garde le plan à côté du MP4 pour pouvoir retoucher les coupes et les titres.

L’intégration utilise [MoviePy 2.2.1 sous licence MIT](https://github.com/Zulko/moviepy/releases/tag/v2.2.1) comme [dépendance Python](../../../../Integrations/Montage/requirements.txt). Le kit la charge uniquement pour les demandes de montage.

## Préparer Windows au premier montage

Depuis la racine du dépôt, réutilise cet environnement s’il existe. Installe la dépendance à la première utilisation ou si la version du fichier a changé.

```powershell
$venvMontage = Join-Path $env:LOCALAPPDATA 'Tycoon/Montage/venv'
$pythonMontage = Join-Path $venvMontage 'Scripts/python.exe'
if (!(Test-Path -LiteralPath $pythonMontage)) { python -m venv $venvMontage }
& $pythonMontage -m pip install -r Integrations/Montage/requirements.txt
```

## Décrire les coupes et exporter

Exemple de demande « Fais un montage vertical de ces deux rushes. Ouvre sur l’arrivée, puis montre la première attraction. Ajoute le titre Arrivée sur le premier plan. »

```json
{
  "taille": [486, 864],
  "fps": 30,
  "audio": true,
  "plans": [
    {"fichier": "rushes/arrivee.mp4", "debut": 1, "fin": 4, "titre": "Arrivée"},
    {"fichier": "rushes/attraction.mp4", "debut": 3, "fin": 7}
  ]
}
```

Les chemins des rushes partent du dossier du plan. Indique les coupes en secondes. Par défaut, le montage conserve le cadrage et le son des rushes. Utilise `audio: false` pour un export silencieux.

```powershell
& $pythonMontage -B Integrations/Montage/montage.py plan.json montage.mp4
```

Vérifie que le MP4 s’ouvre et respecte la durée, l’ordre des plans et les titres demandés. Le plan reste la source à modifier lors d’une retouche. Chaque export prend un nouveau chemin.
