"""Tracés originaux sur grilles de 256 et 24 unités."""

INK = "#17354A"
SNOW = "#F5FAFF"
CREAM = "#FFF9EC"
BLUE = "#1958C5"
NIGHT = "#10284F"
ORANGE = "#FF794D"
GEM = "#32DFDE"
GOLD = "#FFBB23"

LAYOUTS = {
    "A-Signal": {
        "background": "#EDF7FF", "dark": "#142F48",
        "silhouette": """<path d="M56 77l144-28M128 63v38M72 181v-52a28 28 0 0 1 28-28h56a28 28 0 0 1 28 28v52M72 170h112M72 191h112" fill="none" stroke="$mark" stroke-width="13" stroke-linecap="round"/>
<path d="M92 159v-18q0-11 11-11h6q11 0 11 11v18Zm44 0v-18q0-11 11-11h6q11 0 11 11v18Z" fill="$mark"/>""",
        "foreground": """<path id="cable" d="M56 77l144-28M128 63v44" fill="none" stroke="$mark" stroke-width="14" stroke-linecap="round"/>
<path id="armature" d="M72 183v-54a28 28 0 0 1 28-28h56a28 28 0 0 1 28 28v54M72 170h112" fill="none" stroke="$mark" stroke-width="13" stroke-linecap="round"/>
<path id="dossiers" d="M92 159v-18q0-11 11-11h6q11 0 11 11v18Zm44 0v-18q0-11 11-11h6q11 0 11 11v18Z" fill="$mark"/>
<path id="assise" d="M72 191h112" stroke="$accent" stroke-width="17" stroke-linecap="round"/>""",
    },
    "B-Fauteuil": {"background": "#BFE5FA", "dark": "#17354A"},
    "C-Crete": {
        "background": BLUE, "dark": NIGHT,
        "silhouette": """<path d="M48 76l160-30M122 62v18q0 12-10 18l-7 6" fill="none" stroke="$mark" stroke-width="13" stroke-linecap="round" stroke-linejoin="round"/>
<path fill="$mark" fill-rule="evenodd" d="M68 144c0-25 16-43 42-46l56-7c19-2 29 10 29 27v45c0 21-14 40-35 45l-62 7c-23 3-37-11-37-32v-20q0-12 7-19Zm20-3c3-13 12-22 26-24l48-6c8-1 13 3 13 12v13l-87 11Zm-5 24 94-12v9c0 11-8 22-18 25l-60 8c-10 1-16-5-16-15Z"/>""",
        "foreground": """<path id="cable" d="M48 76l160-30M122 62v18q0 12-10 18l-7 6" fill="none" stroke="$mark" stroke-width="13" stroke-linecap="round" stroke-linejoin="round"/>
<path id="profondeur" d="M77 147c0-23 13-38 38-42l53-7c23-3 35 9 35 30v39c0 23-19 42-42 46l-62 8c-22 2-38-11-38-31v-15q0-18 16-28Z" fill="#0B347C"/>
<path id="arceau" d="M72 146c0-24 13-42 37-45l54-7c20-3 32 7 32 25v40c0 20-12 38-32 44l-63 7c-22 3-36-8-36-28v-17q0-12 8-19Zm16-1 90-12v-13q0-11-12-10l-55 7q-20 2-23 28Zm-6 28v8q0 13 17 11l62-8q17-5 17-22v-4Z" fill="$mark" fill-rule="evenodd"/>
<path id="dossiers" d="M94 150v-12q0-9 9-10l20-3q10-1 10 8v12Zm44-6v-13q0-9 9-10l17-2q8-1 8 7v13Z" fill="#75A9ED"/>
<path id="assise-cote" d="M64 184l131-18v6c0 16-12 27-31 31l-64 8q-36 4-36-20Z" fill="$shade"/>
<path id="assise" d="M64 180q0-9 10-10l112-15q9-1 9 7v7q0 10-10 12l-110 15q-11 1-11-8Z" fill="$accent"/>
<path id="barre" d="m75 155 108-14" stroke="$mark" stroke-width="8" stroke-linecap="round"/>""",
    },
}

# Sans contour externe ajouté. Les couleurs signalent seulement les devises.
GLYPHS = {
    "piece": '<circle cx="12" cy="12" r="8" fill="#FFBB23"/><path d="m12 8 3.2 4-3.2 4-3.2-4Z"/>',
    "joyau": '<path d="M4 9 8 5h8l4 4-8 11Z" fill="#32DFDE"/><path d="M4 9h16M8 5l2 4 2 11"/>',
    "visiteur": '<circle cx="12" cy="7.5" r="3.3"/><path d="M5 20v-1.6a5.4 5.4 0 0 1 5.4-5.4h3.2a5.4 5.4 0 0 1 5.4 5.4V20"/>',
    "groupe": '<circle cx="9" cy="8" r="3"/><path d="M3 19v-1.5A4.5 4.5 0 0 1 7.5 13h3a4.5 4.5 0 0 1 4.5 4.5V19m1-14a3 3 0 0 1 0 6m2 3a4 4 0 0 1 3 4v1"/>',
    "chalet": '<path d="m3 11 9-7 9 7m-2-1v10H5V10m5 10v-6h4v6"/>',
    "restaurant": '<path d="M6 4v5a3 3 0 0 0 6 0V4M9 4v16m10 0V4c-3 2-4 5-4 9h4"/>',
    "piste": '<path d="M4 19c4-5 13-3 13-7 0-3-7-2-7-5 0-2 4-2 10-2m-5 15 4-1 1-3"/>',
    "parking": '<rect x="4" y="4" width="16" height="16" rx="3"/><path d="M10 16V8h3a2.3 2.3 0 0 1 0 4.6h-3"/>',
    "construction": '<path d="M4 20h15M7 20V4m-3 4h16m-3 0v5m-2 2a2 2 0 0 0 4 0v-2m-9-5-3 4"/>',
    "amelioration": '<path d="m5 11 7-7 7 7m-7-7v12m-5 4h10"/>',
    "telesiege": '<path d="m4 6 16-3M12 5v5m-6 4v3a3 3 0 0 0 3 3h6a3 3 0 0 0 3-3v-3M6 15h12m-9-3v-1.5a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1V12"/>',
    "voiture": '<path d="m5 11 2-5h10l2 5m-14 6H4v-4a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v4h-1M5 17v2m14-2v2m-14-2h14M7 14h1m8 0h1"/>',
    "navette": '<rect x="5" y="4" width="14" height="14" rx="3"/><path d="M5 11h14M7 18v2m10-2v2M8 15h1m6 0h1"/>',
    "statistiques": '<path d="M4 4v16h16M8 16v-4m5 4V9m5 7V5"/>',
    "revenus": '<path d="m4 17 6-6 4 2 6-8m-5 0h5v5"/>',
    "duree": '<circle cx="12" cy="13" r="6.8"/><path d="M9 3h6m-3 10V9m5.3-2.7L19 5"/>',
    "reglages": '<path d="M4 6h3m4 0h9M4 12h10m4 0h2M4 18h5m4 0h7M9 4v4m7 2v4m-5 2v4"/>',
    "son": '<path d="M4 10h4l4-4v12l-4-4H4Zm11-1a4 4 0 0 1 0 6m2-8a7 7 0 0 1 0 10"/>',
    "retour": '<path d="m10 6-6 6 6 6m-6-6h16"/>',
    "fermer": '<path d="m6 6 12 12M18 6 6 18"/>',
    "valider": '<path d="m5 12 4 4L19 6"/>',
    "infos": '<circle cx="12" cy="12" r="8"/><path d="M12 11v5m0-8h.01"/>',
    "recentrer": '<circle cx="12" cy="12" r="5"/><path d="M12 3v3m0 12v3M3 12h3m12 0h3"/>',
    "carnet": '<path d="M7 4h12v16H7a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2Zm1 0v16m3-11h5m-5 4h4"/>',
}
