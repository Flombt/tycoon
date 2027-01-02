using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    // Everything the scene needs, filled by ParkAuthoring from the exported files.
    public sealed class ParkCatalog : ScriptableObject
    {
        public TextAsset site, sheet, landscape;                     // landscape: only games that compose their own
        public Material palette, crowd, ground, marks, water, glass, scenery;
        public PanelSettings panel;
        public StyleSheet style;
        public ModelEntry[] models;
        public LandscapeModel[] scenics;
        public OutfitEntry[] outfits;
        public SoundEntry[] sounds;

        Dictionary<string, ModelEntry> index;
        public ModelEntry Model(string key)
        {
            if (index == null)
            {
                index = new Dictionary<string, ModelEntry>();
                foreach (var m in models) index[m.key] = m;
            }
            return key != null && index.TryGetValue(key, out var found) ? found : null;
        }
    }

    [Serializable] public sealed class ModelEntry { public string key; public Mesh near, far, water, glass; public MobileEntry[] mobiles; }
    [Serializable] public sealed class MobileEntry { public string name; public Mesh mesh; public Vector3 pivot; }
    [Serializable] public sealed class OutfitEntry { public string key; public Mesh mesh; }
    [Serializable] public sealed class SoundEntry { public string key; public AudioClip clip; public float volume = 1, cooldown = .2f; public int voices = 2; }

    // Vue.json: what only the picture needs. The rules never read it.
    [Serializable]
    public sealed class ParkSheet
    {
        public string sign, emblem, star;
        public ColorSpec colors;
        public DecorSpec[] decor;
        public string[] trees;
        public StageSpec[] stages;
        public JointSpec[] articulations;
        public PoseSpec[] poses;
        public FacilityLook[] looks;
        public PivotSpec[] pivots;
    }

    [Serializable] public sealed class ColorSpec { public string sol, bord, chemin, bordure, route, eau, ciel, soleil, ombre, lisiere, dalle; }
    [Serializable] public sealed class DecorSpec { public string m; public float x, z, r, s, rayon; public int zone; }
    [Serializable] public sealed class StageSpec { public string id; public int level; public bool counterSign; public float[] boite; public EmployeeSpec[] employes, publics; public MobileSpec[] mobiles; }
    [Serializable] public sealed class EmployeeSpec { public float[] at; public float cap; public string pose; }
    [Serializable] public sealed class MobileSpec { public string nom, sorte; public float vitesse; public float[] volume; }
    [Serializable] public sealed class JointSpec { public string nom; public int parent; public float x, y, z; }
    [Serializable] public sealed class PoseSpec { public string nom; public float[] rotations; }
    [Serializable] public sealed class PivotSpec { public string modele, nom; public float x, y, z; }
    [Serializable] public sealed class FacilityLook { public string id, icon; }

    public static class ParkTools
    {
        public static Vector3 V(this P3 p) => new Vector3(p.x, p.y, p.z);
        public static Color Hex(string s) => ColorUtility.TryParseHtmlString("#" + s?.TrimStart('#'), out var c) ? c : Color.magenta;
    }
}
