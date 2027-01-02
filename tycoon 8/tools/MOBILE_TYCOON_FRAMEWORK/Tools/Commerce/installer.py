"""Prépare le pont optionnel de paiement et de publicité. N'ouvre pas Unity et ne produit aucun binaire."""
import argparse
import json
from pathlib import Path
import re
from urllib.parse import urlparse

ROOT = Path(__file__).resolve().parent
REGISTRY = "https://package.openupm.com"
VERSIONS = {"com.unity.purchasing":"5.6.2", "com.google.ads.mobile":"11.8.0",
            "com.unity.modules.unitywebrequest":"1.0.0"}


def read(path):
    return path.read_text(encoding="utf-8-sig")


def save(path, text):
    if path.exists() and read(path) == text:
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_name(path.name+".tmp")
    tmp.write_text(text, encoding="utf-8", newline="\n")
    tmp.replace(path)


def equip(project, settings=None):
    project = Path(project).resolve()
    mp = project / "Packages/manifest.json"
    if not mp.is_file() or not (project/"Assets").is_dir():
        raise ValueError("Projet Unity introuvable")
    res = project / "Assets/TycoonPlay/Resources/TycoonPlay.json"
    cs = project / "Assets/TycoonPlay/PlayCommerce.cs"
    if settings is None and res.exists():
        settings = json.loads(read(res))
    if settings is None:
        save(cs,read(ROOT/"PlayCommerce.cs"))
        return False

    if not isinstance(settings, dict) or not all(isinstance(value, str) for value in settings.values()):
        raise ValueError("Les paramètres publics doivent être des chaînes de caractères dans un objet JSON")
    endpoint = settings.get("verificationUrl","")
    ad = settings.get("rewardedUnit","")
    app = settings.get("appId","")
    if set(settings) - {"verificationUrl","rewardedUnit","appId"}:
        raise ValueError("Seuls les trois paramètres publics sont admis")
    url = urlparse(endpoint)
    if endpoint and (url.scheme!="https" or not url.hostname or url.username is not None or url.password is not None
                     or url.query or url.fragment or url.port == 0 or any(c.isspace() for c in endpoint)):
        raise ValueError("Indiquer une URL HTTPS publique sans identifiants")
    if not (re.fullmatch(r"ca-app-pub-\d{16}~\d{10}",app) and re.fullmatch(r"ca-app-pub-\d{16}/\d{10}",ad)):
        raise ValueError("Vérifier l’identifiant public de l’application et celui de l’annonce récompensée")
    if app.split("~")[0]!=ad.split("/")[0]:
        raise ValueError("Les deux identifiants AdMob doivent provenir du même compte")
    manifest = json.loads(read(mp))
    deps = manifest.setdefault("dependencies",{})
    for k,v in VERSIONS.items():
        if k in deps and deps[k]!=v:
            raise ValueError("Version existante à vérifier avant migration · "+k+" "+deps[k])
        deps[k]=v
    registries = manifest.setdefault("scopedRegistries",[])
    for reg in registries:
        if reg["url"].rstrip("/")!=REGISTRY and any(s in reg["scopes"] for s in ("com.google","com.google.ads","com.google.ads.mobile")):
            raise ValueError("Un autre registre dessert déjà Google Ads")
    reg = next((r for r in registries if r["url"].rstrip("/")==REGISTRY),None)
    if not reg:
        reg=dict(name="OpenUPM",url=REGISTRY,scopes=[])
        registries.append(reg)
    if not set(reg["scopes"]) & {"com.google","com.google.ads","com.google.ads.mobile"}:
        reg["scopes"].append("com.google.ads.mobile")
    asset = project / "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"
    if asset.exists():
        text = read(asset)
        match = re.search(r"^  adMobAndroidAppId:[ \t]*(.*)$",text,re.M)
        if not match or match[1].strip().strip('"') not in ("",app):
            raise ValueError("Réglages AdMob existants à vérifier, fichier conservé")
        text = text[:match.start(1)] + app + text[match.end(1):]
    else:
        text = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_Script: {fileID: 11500000, guid: a187246822bbb47529482707f3e0eff8, type: 3}
  m_Name: GoogleMobileAdsSettings
  adMobAndroidAppId: """ + app + """
  adMobIOSAppId:
  enableKotlinXCoroutinesPackagingOption: 1
  enableGradleBuildPreProcessor: 1
  enableExternalDependencyManager: 1
"""
    save(asset,text)
    save(mp,json.dumps(manifest,ensure_ascii=False,indent=2)+"\n")
    save(res,json.dumps(settings,ensure_ascii=False,indent=2)+"\n")
    save(cs,"#define TYCOON_PLAY\n"+read(ROOT/"PlayCommerce.cs"))
    return True


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("project",type=Path)
    cli.add_argument("--config",type=Path,help="JSON public sans clé, jeton ni secret")
    args=cli.parse_args()
    enabled=equip(args.project,json.loads(read(args.config)) if args.config else None)
    print("Adaptateur configuré." if enabled else "Adaptateur inactif. Aperçu local Windows.")
