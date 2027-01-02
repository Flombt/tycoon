[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D05 · Les skieurs se rattrapent au freinage

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire converger l’École, la Bleue et la boucle des Épicéas alors qu’une personne enlève ses skis. Observer les changements de voie et les duos parallèles.

## Cause ou mécanisme

Comparer uniquement la progression sur chaque piste ignore leur partie commune. Le marcheur ayant terminé la piste occupait encore le premier virage.

## Correction dans Snowlift

Comparer la distance restante au raccord, freiner relativement au précédent et borner l’avancée à l’espace disponible. Distinguer les couloirs parallèles et laisser le temps au marcheur de dégager la sortie.

## À reprendre dans un autre jeu

Donner une référence de distance commune aux trajets qui convergent. Vérifier la vitesse relative et la capacité de sortie au-delà de la ligne d’arrivée.

## Critère de vérification

Lancer des vagues avec différentes vitesses et des paires côte à côte. Contrôler les positions à la fin de piste puis l’évacuation après fermeture des arrivées.

## Repères dans le code du ski

**Code concerné**  
`Network.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`SimRunoutTests` · `SimSlopeTests` · `SimHighSaturationTests`

[D04 Un siège passe vide ou prend un client trop tard](../04-remontees-et-pistes/d04-un-siege-passe-vide-ou-prend-un-client-trop-tard.md) · [D06 Deux utilisateurs du fil neige partagent la même prise](../04-remontees-et-pistes/d06-deux-utilisateurs-du-fil-neige-partagent-la-meme-prise.md)
