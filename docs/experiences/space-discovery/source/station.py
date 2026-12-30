"""Adaptations de Space Discovery. Exécuter depuis IDLE_GAME_FACTORY."""
import sys
import hashlib
import json
import wave
from pathlib import Path
sys.path.insert(0,str(Path.cwd()))
from usine import chaine, economie, modeles, unity
from usine.commun import ecrire, lire, Refus
from usine.chaine import Production

F=Path(__file__).resolve().parent
JEU=F.parent
if JEU.name!='space-discovery' or JEU.parent.resolve()!=Path('../Futurs_jeux').resolve():
    raise RuntimeError("Installer station.py sous Futurs_jeux/space-discovery/Fabrique")
lire_places=modeles.places

def places(dossier):
    fiches=lire_places(dossier)
    for lot in fiches['orbite'].values():
        # Au fond de l'anneau, les deux demi-tours les plus longs partent en premier.
        # Conserver voies et courbes entières et le même ordre après rechargement.
        k=len(lot)
        assert sorted(q['lane'] for q in lot)==list(range(k))
        lot.sort(key=lambda p: min(p['lane'],k-1-p['lane']), reverse=True)
    return fiches

def essai(p):
    d=F/'BancOrdre'
    d.mkdir(exist_ok=True)
    print(economie.equilibrer(p.concept,lire(F/'carte.json'),d,places(JEU)),flush=True)
    print(economie.eprouver(d))

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def bande_son():
    # Une piste Sound originale peut être déposée à côté du script, jamais dans le kit.
    # Sinon conserver le générateur audio local du projet.
    import subprocess
    import numpy as np
    from usine import audio
    wav=F/'Aster.wav'
    if not wav.exists():
        return 'kit'
    def boucle(settings,seed):
        data=subprocess.check_output(['ffmpeg','-v','error','-i',str(wav),'-ac','2',
            '-ar',str(audio.HZ),'-f','f32le','pipe:1'])
        y=np.frombuffer(data,dtype='<f4').reshape(-1,2).copy()
        n=audio.HZ//5
        if len(y)<10*n:
            raise ValueError('Piste trop courte')
        weight=np.sin(np.linspace(0,np.pi/2,n))[:,None]**2
        y[-n:]=y[-n:]*(1-weight)+y[:n]*weight
        return y[n:]
    audio.musique=boucle
    return digest(wav)

def code_jeu():
    source=Path('../MOBILE_TYCOON_FRAMEWORK')/unity.PAQUET/'Park/ParkWorld.cs'
    code=source.read_text(encoding='utf-8-sig')
    marker='        static float Progress('
    clock='                switch (m.sorte)'
    if code.count(marker)!=1 or code.count(clock)!=1:
        raise ValueError('Vérifier la révision du kit et le contrat de rotation')
    code=code.replace(marker,(F/'AsterLift.cs.inc').read_text(encoding='utf-8')+'\n\n'+marker)
    call='''                if (f.id == "aster" && m.nom == "lanceur")
                    Launch(part, rest, run, state.level, reduced);
'''
    # Les deux provenances du décor lointain passent par cette fabrique.
    wild = '                string key = m + "/" + wild;'
    stage = '            b.born = grow ? now : -10;'
    if code.count(wild)!=1 or code.count(stage)!=1:
        raise ValueError('Contrat de décor différent du kit de référence')
    code=code.replace(wild,'                if (wild && Orbital) m = "rocher";\n'+wild)
    code=code.replace(stage,stage+'\n            if (f.id == "orbite" && b.model) PaintDial(b.model.transform);')
    return code.replace(clock,call+clock)

def moteur(p):
    # Le banc et le lecteur doivent consommer exactement le même moteur.
    private=JEU/unity.PAQUET/'Core'
    path=private/'ParkSession.cs'
    source=Path('../MOBILE_TYCOON_FRAMEWORK')/unity.PAQUET/'Core/ParkSession.cs'
    avant='active[i] < Slots(i) && !f.draining && Tick - f.boardAt < BoardingTicks(i, f.speed)'
    apres='active[i] < Slots(i) && (IsCyclicRide(i) || !f.draining) && Tick - f.boardAt < BoardingTicks(i, f.speed)'
    brut=source.read_text(encoding='utf-8-sig')
    if brut.count(avant)!=1:
        raise ValueError('Contrat de départ différent de la base commune')
    corrige=brut.replace(avant,apres)
    if path.read_text(encoding='utf-8-sig')==brut:
        path.write_text(corrige,encoding='utf-8')
    if path.read_text(encoding='utf-8-sig')!=corrige:
        raise ValueError('Écart inattendu dans le moteur local')
    compiler=economie.compiler
    economie.compiler=lambda:compiler(private)
    return path


def exploration():
    source=Path('../MOBILE_TYCOON_FRAMEWORK')/unity.PAQUET/'Park/ParkReview.cs'
    cible=JEU/unity.PAQUET/'Park/ParkReview.cs'
    brut=source.read_text(encoding='utf-8-sig')
    marker='            game.ToggleMaximum();\n        }\n\n        // Every way to touch'
    if brut.count(marker)!=1:
        raise ValueError('Contrat de revue différent du kit de référence')
    code=brut.replace(marker,(F/'Exploration.cs.inc').read_text(encoding='utf-8')+'\n'+marker)
    # Le répertoire se referme sur 120 ms avant de rendre la barre de navigation.
    achat='                yield return FirstMinute();'
    if code.count(achat)!=1:
        raise ValueError('Revoir la transition vers le premier achat')
    code=code.replace(achat, """                float limit = Time.realtimeSinceStartup + 1f;
                while (Find("facilities") == null && Time.realtimeSinceStartup < limit)
                    yield return null;
"""+achat)
    contenu=cible.read_text(encoding='utf-8-sig')
    if contenu==brut:
        cible.write_text(code,encoding='utf-8')
    elif contenu!=code:
        raise ValueError('Conserver la revue locale différente')

def panoramas():
    exe=JEU/'Builds/Revue/Tycoon.exe'
    with unity._tour_de_revue():
        rapport=unity._jouer(exe,F/'exploration',180,('-park-exploration-only',))
    print(rapport)
    if rapport['defauts'] or not rapport['termine']:
        raise SystemExit(1)

def cadrage():
    source=Path('../MOBILE_TYCOON_FRAMEWORK')/unity.PAQUET/'Park/ParkGame.cs'
    cible=JEU/unity.PAQUET/'Park/ParkGame.cs'
    brut=source.read_text(encoding='utf-8-sig')
    a=brut.index('            float width = Mathf.Clamp(to - from + 2, 31, 42)')
    b=brut.index('            if (to > from)',a)
    # Centre du quai et de la partie visible du dôme. Inclure la profondeur du bras.
    code=brut[:a]+"""            from = Mathf.Min(from, mid - reach + lot.South * right.z);
            float width = Mathf.Max(to - from + 3, 37.5f);
            var home = new Vector3(gate.x, 0, spec.parking.z + 15);
"""+brut[b:]
    contenu=cible.read_text(encoding='utf-8-sig')
    if contenu==brut:
        cible.write_text(code,encoding='utf-8')
    elif contenu!=code:
        raise ValueError('Conserver la caméra locale différente')

def installer(p):
    # La copie privée reçoit le seul écart visuel. Refus de remplacer un travail local.
    source=Path('../MOBILE_TYCOON_FRAMEWORK')/unity.PAQUET/'Park/ParkWorld.cs'
    cible=JEU/unity.PAQUET/'Park/ParkWorld.cs'
    code=code_jeu()
    if cible.exists() and cible.read_text(encoding='utf-8-sig') not in (code,source.read_text(encoding='utf-8-sig')):
        raise RuntimeError('ParkWorld local différent, examiner les deux sources')
    unity.preparer(p.concept,JEU)
    if cible.read_text(encoding='utf-8-sig')!=code:
        cible.write_text(code,encoding='utf-8')
    moteur(p)
    exploration()
    cadrage()
    return cible

def controler():
    site=lire(F/'Site.json')
    orbite=next(q for q in site['facilities'] if q['id']=='orbite')
    fiches=places(JEU)['orbite']
    for n,stage in enumerate(orbite['levels'],1):
        attendu=fiches[str(n)]
        assert stage['slots']==2*n+2 and stage['seconds']==18
        assert stage['places']==[dict(q,laps=1) for q in attendu]
    assert (JEU/unity.PAQUET/'Park/ParkWorld.cs').read_text(encoding='utf-8-sig')==code_jeu()

def produire(p,etape):
    # Aucun retour des métadonnées Unity vers le dépôt partagé.
    unity.rendre_identifiants=lambda dossier: None
    modeles.places=places
    empreinte={'adaptateur':digest(Path(__file__)), 'vol':digest(F/'AsterLift.cs.inc'), 'musique':bande_son()}
    cache=F/'sources-station.json'
    empreinte['exploration']=digest(F/'Exploration.cs.inc')
    if cache.exists() and lire(cache)!=empreinte:
        raise RuntimeError('Sources locales modifiées. Refaire le lot concerné sur une copie neuve.')
    ecrire(cache,empreinte)
    installer(p)
    p.produire(etape)
    if etape in ('compilation','revue','livraison'):
        controler()

if __name__=='__main__':
    try:
        p=Production(JEU)
        action=sys.argv[1]
        if action=='explorer':
            panoramas()
        elif action=='essai':
            installer(p)
            essai(p)
        elif action=='verifier':
            controler()
        elif action=='preparer':
            print(installer(p))
        elif action in chaine.ETAPES:
            produire(p,action)
        else:
            raise SystemExit('Indiquer une étape de la fabrique ou verifier')
    except Refus as err:
        print(err.titre,err.defauts[:12])
        sys.exit(1)
