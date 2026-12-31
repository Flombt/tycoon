using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon
{
    [CreateAssetMenu(menuName = "Mobile Tycoon/Identité visuelle")]
    public sealed class VisualTheme : ScriptableObject
    {
        public GameObject environmentPrefab, genericBuilding, constructionPrefab, serviceEffect;
        public BuildingSkin[] buildings;
        public VisitorVisual[] visitors;
        public Material plinth, surface, paving, marking;
        public VisualTreeAsset interfaceTree;
        public StyleSheet interfaceStyle;
        public Texture2D interfaceIcon;
        public Color sky = new(.78f, .86f, .82f);
        public Color ambient = new(.61f, .65f, .57f);
        public Color sunlight = new(1f, .90f, .76f);
        public Vector3 sunRotation = new(52, -30, 0);
        public float lightIntensity = 1.15f;
        public float pitch = 46, yaw = -24;
        public bool drawPaths = true;

        public BuildingSkin Skin(string id)
        {
            if (buildings != null)
                foreach (var skin in buildings)
                    if (skin != null && skin.id == id) return skin;
            return null;
        }
    }

    [Serializable]
    public sealed class BuildingSkin
    {
        public string id;
        public GameObject prefab;
        public GameObject[] levels;
        public Bounds selection = new(new Vector3(0, 1, 0), new Vector3(4, 2.7f, 3.2f));

        public GameObject Model(int level)
        {
            if (levels != null && level > 0 && level <= levels.Length && levels[level - 1])
                return levels[level - 1];
            return prefab;
        }
    }
}
