"""Couleurs des modèles, lisibles par les maquettes sans importer Blender.

Conserver l’ordre des teintes. Leurs indices déterminent les UV des maillages.
"""
# ---------------------------------------------------------------- couleurs (les 26 premières viennent de Snowlift Valley)
COUL=dict(bois='AD6F3C',clair='DE9D55',sombre='683A23',rouge='C94E40',turquoise='1A9A9F',teal='18686A',jaune='F2BD45',nuit='203854',acier='6D7F94',argent='BDCFD9',
 caoutchouc='252D36',ivoire='F4F6EC',framboise='CE4C7E',vert='77B74B',bleu='287AC0',sapin='24534D',sapin2='3C7063',filet='E36A49',vitre='6D9BB2',chaud='FFD795',roche='78939F',
 cobalt='4D90DA',or_='F4B83A',creme='FFF6E3',ardoise='4A6076',lueur='FFE2A0',neige='E2EFF6',
 corail='F26B4A',corail2='D4523A',orange='FF9233',violet='8D55C9',rose='F58BA8',menthe='7FD1AE',citron='FFD93B',anthracite='3A4652',beton='CFD0CA',beton2='B3B8B6',beton3='979FA1',
 panneau='F0CF9B',panneau2='E3B87C',panneau3='F8E2BC',herbe='8CC152',herbe2='79B046',herbe3='A3D160',mousse='5E9148',feuille='6DB24A',feuille2='519542',feuille3='8BC95A',
 pin='2F7355',pin2='3F8A63',pin3='56A06F',tronc='8F5E38',tronc2='74482A',terre='BC8A5B',terre2='A27146',sable='EBD3A0',gravier='DCD2BC',gravier2='C9BDA3',
 ocre='DB945C',ocre2='C77D49',ocre3='EAB07A',ocre4='AE683E',calcaire='C3CACF',calcaire2='AAB4BD',calcaire3='DDE2E3',calcaire4='8E9BA8',
 corde='F6E7C6',tapis='2C6DB2',tapis2='3F88D2',vitre2='A9CBD8',nuage='FAFCFF',
 peau='F3C39B',peau2='B9794F',peau3='E2A37C',brun='5B3522',noir='1E242B',
 onde1='8AE8E6',onde2='5CD6E2',onde3='25AECB',ecume='F3FDFF',gazon='639B45',gazon2='74AE50',mouille='9A6A45',
 eau='2EC4D6',eau2='5FDCE6',verre='BFEAF2')
# Tons voisins de chaque couleur du thème, calculés pour chaque jeu par themes.nuances : `_c` au soleil, `_f` à l'ombre.
ROLES_NUANCES=('a','b','c','toit','toitj','bo','bm','bs','paille','pave')
for _r in ROLES_NUANCES:COUL[_r+'_c'],COUL[_r+'_f']='D8A06A','8A5A35'
