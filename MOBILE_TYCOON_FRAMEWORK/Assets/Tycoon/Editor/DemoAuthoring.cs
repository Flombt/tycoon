using System;
using System.IO;
using MobileTycoon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

// Authoring tool for the supplied neutral scene. Saved Unity assets are the editable output.
public static class DemoAuthoring
{
    const string Root = "Assets/Tycoon";
    const string Art = Root + "/DemoArt";
    const string ScenePath = Root + "/Scenes/Starter.unity";

    [MenuItem("Mobile Tycoon/Créer la scène témoin vierge")]
    public static void Create()
    {
        if (File.Exists(ScenePath) || Directory.Exists(Art))
            throw new InvalidOperationException("La scène et son art existent déjà.");

        Directory.CreateDirectory(Art);
        Directory.CreateDirectory(Root + "/Scenes");
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var theme = ScriptableObject.CreateInstance<VisualTheme>();
        theme.plinth = Material("Socle argile", 0x948671);
        theme.surface = Material("Sol sauge", 0xA7B884);
        theme.paving = Material("Parvis grès", 0xCFB493);
        theme.marking = Material("Repères ivoire", 0xFFF0CB);
        var cream = Material("Façade", 0xF5E3B6);
        var petrol = Material("Couverture verte", 0x3B6A61);
        var clay = Material("Couverture terre cuite", 0xB96047);
        var amber = Material("Toile jaune", 0xF3BE5E);
        var window = Material("Fenêtre", 0x426265);
        var baseStone = Material("Fondation", 0xE2CCAA);
        var leaves = Material("Feuillage", 0x64815D);
        var foliage = Material("Feuillage clair", 0x8FA468);
        var wood = Material("Bois", 0x88664C);
        var roofTrim = Material("Lattis", 0xD39C70);
        theme.interfaceTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/UI/Hud.uxml");
        theme.interfaceStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(Root + "/UI/Hud.uss");
        theme.genericBuilding = Building("Pavillon simple", false, petrol, cream, window, baseStone, amber, roofTrim, 1);
        var pavilion2 = Building("Pavillon agrandi", false, petrol, cream, window, baseStone, amber, roofTrim, 2);
        var atelier = Building("Atelier simple", true, clay, cream, window, baseStone, amber, roofTrim, 1);
        var atelier2 = Building("Atelier agrandi", true, clay, cream, window, baseStone, amber, roofTrim, 2);
        theme.buildings = new[]
        {
            new BuildingSkin { id = "pavillon", prefab = pavilion2, levels = new[] { theme.genericBuilding } },
            new BuildingSkin { id = "atelier", prefab = atelier2, levels = new[] { atelier } }
        };
        var plot = new GameObject("Chantier");
        Part(plot, "Dalle", new Vector3(0, .08f, 0), new Vector3(3.8f, .16f, 3.05f), baseStone);
        for (int i = 0; i < 4; i++)
            Part(plot, "Bordure", new Vector3(-1.5f + i, .23f, 1.1f), new Vector3(.42f, .23f, .22f), roofTrim);
        Part(plot, "Plot", new Vector3(0, .4f, -.7f), new Vector3(.1f, .7f, .1f), wood);
        Part(plot, "Panneau de travaux", new Vector3(0, .78f, -.7f), new Vector3(.7f, .32f, .14f), amber);
        theme.constructionPrefab = SavePrefab(plot);
        theme.visitors = new[]
        {
            Person("Visiteur sauge", petrol, cream, window),
            Person("Visiteur corail", clay, cream, window),
            Person("Visiteur ocre", amber, cream, window)
        };
        theme.serviceEffect = Receipt();
        AssetDatabase.CreateAsset(theme, Art + "/Theme.asset");

        var decor = new GameObject("Décor éditable");
        Tree(decor, new Vector3(-5.65f, 0, 5.9f), 1.15f, leaves, foliage, wood);
        Tree(decor, new Vector3(-.2f, 0, 6.05f), .83f, foliage, leaves, wood);
        Tree(decor, new Vector3(4.2f, 0, 4.65f), 1.4f, leaves, foliage, wood);
        Tree(decor, new Vector3(5.65f, 0, 3.8f), .92f, foliage, leaves, wood);
        Tree(decor, new Vector3(-5.5f, 0, -4.8f), .87f, foliage, leaves, wood);
        Tree(decor, new Vector3(5.85f, 0, -6.8f), .9f, foliage, leaves, wood);
        for (int i = 0; i < 4; i++)
        {
            float x = -4.6f + i * .38f;
            Part(decor, "Jardin", new Vector3(x, .12f, -.45f), new Vector3(.33f, .32f, .36f), foliage, PrimitiveType.Sphere);
        }
        var decorPrefab = SavePrefab(decor);
        PrefabUtility.InstantiatePrefab(decorPrefab, scene);

        var lens = new GameObject("Vue portrait").AddComponent<Camera>();
        lens.orthographic = true;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = theme.sky;
        lens.transform.SetPositionAndRotation(new Vector3(24, 44, -50), Quaternion.Euler(46, -24, 0));
        lens.orthographicSize = 14;
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(390, 844);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = 0;
        var defaultTheme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss");
        if (!defaultTheme)
        {
            File.WriteAllText(Root + "/UI/RuntimeTheme.tss", "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(Root + "/UI/RuntimeTheme.tss", ImportAssetOptions.ForceSynchronousImport);
            defaultTheme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/UI/RuntimeTheme.tss");
        }
        panel.themeStyleSheet = defaultTheme;
        AssetDatabase.CreateAsset(panel, Root + "/UI/Panel.asset");
        var ui = new GameObject("Interface").AddComponent<UIDocument>();
        ui.panelSettings = panel;

        var game = new GameObject("Mobile Tycoon").AddComponent<TycoonGame>();
        var refs = new SerializedObject(game);
        refs.FindProperty("definition").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Config/Site.json");
        refs.FindProperty("theme").objectReferenceValue = theme;
        refs.FindProperty("lens").objectReferenceValue = lens;
        refs.FindProperty("document").objectReferenceValue = ui;
        refs.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    static Material Material(string label, uint rgb)
    {
        var material = new Material(Shader.Find("Standard"))
        {
            color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
            enableInstancing = true
        };
        material.SetFloat("_Glossiness", .13f);
        AssetDatabase.CreateAsset(material, Art + "/" + label + ".mat");
        return material;
    }

    static GameObject Part(GameObject parent, string label, Vector3 p, Vector3 size, Material material,
        PrimitiveType shape = PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = label;
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = p;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        return part;
    }

    static GameObject Building(string name, bool studio, Material roof, Material walls, Material glass,
        Material stone, Material cloth, Material trim, int level)
    {
        var go = new GameObject(name);
        Part(go, "Socle", new Vector3(0, .12f, 0), new Vector3(3.8f, .24f, 3.05f), stone);
        Part(go, "Volume", new Vector3(0, .96f, .12f), new Vector3(3.23f, 1.7f, 2.45f), walls);
        Part(go, "Couronnement", new Vector3(0, 1.94f, .12f),
            new Vector3(studio ? 3.7f : 1.97f, .18f, studio ? 2.87f : 1.97f),
            roof, studio ? PrimitiveType.Cube : PrimitiveType.Cylinder);
        if (!studio)
            Part(go, "Lanterneau", new Vector3(0, 2.21f, .12f), new Vector3(1.48f, .21f, 1.48f), roof, PrimitiveType.Cylinder);
        else
            Part(go, "Ventilation", new Vector3(.98f, 2.18f, .56f), new Vector3(.57f, .36f, .68f), stone);
        Part(go, "Façade vitrée", new Vector3(0, 1, -1.12f), new Vector3(2.72f, .68f, .06f), glass);
        Part(go, "Baie latérale", new Vector3(1.63f, 1.17f, .32f), new Vector3(.05f, .58f, 1.31f), glass);
        for (int i = -2; i <= 2; i++)
            Part(go, "Meneau", new Vector3(i * .49f, .99f, -1.16f), new Vector3(.065f, .73f, .09f), trim);
        Part(go, "Comptoir", new Vector3(0, .61f, -1.27f), new Vector3(2.88f, .13f, .36f), trim);
        Part(go, "Auvent", new Vector3(0, 1.48f, -1.36f), new Vector3(3.2f, .13f, .6f), cloth);
        for (int i = -2; i <= 2; i++)
            Part(go, "Motif d’auvent", new Vector3(i * .58f, 1.55f, -1.36f), new Vector3(.27f, .035f, .6f), walls);
        if (level > 1)
        {
            Part(go, "Extension", new Vector3(1.38f, 1.19f, .58f), new Vector3(1.04f, 1.85f, 1.5f), walls);
            Part(go, "Toit extension", new Vector3(1.38f, 2.22f, .58f), new Vector3(1.24f, .23f, 1.66f), roof);
            Part(go, "Baie extension", new Vector3(1.92f, 1.58f, .64f), new Vector3(.095f, .55f, 1.03f), glass);
        }
        return SavePrefab(go);
    }

    static VisitorVisual Person(string name, Material jacket, Material skin, Material shoes)
    {
        var go = new GameObject(name);
        var visual = go.AddComponent<VisitorVisual>();
        var torso = new GameObject("Buste");
        torso.transform.SetParent(go.transform, false);
        visual.torso = torso.transform;
        Part(torso, "Veste", new Vector3(0, .68f, 0), new Vector3(.38f, .48f, .27f), jacket, PrimitiveType.Capsule);
        Part(torso, "Tête", new Vector3(0, 1f, .025f), new Vector3(.26f, .26f, .26f), skin, PrimitiveType.Sphere);
        Part(torso, "Casquette", new Vector3(0, 1.11f, .027f), new Vector3(.32f, .095f, .34f), jacket, PrimitiveType.Sphere);
        visual.leftArm = Limb(torso, "Bras gauche", -.198f, .84f, .33f, jacket, false);
        visual.rightArm = Limb(torso, "Bras droit", .198f, .84f, .33f, jacket, false);
        visual.leftLeg = Limb(go, "Jambe gauche", -.096f, .45f, .39f, shoes, true);
        visual.rightLeg = Limb(go, "Jambe droite", .096f, .45f, .39f, shoes, true);
        return SavePrefab(go).GetComponent<VisitorVisual>();
    }

    static Transform Limb(GameObject parent, string name, float x, float y, float length, Material material, bool foot)
    {
        var pivot = new GameObject(name);
        pivot.transform.SetParent(parent.transform, false);
        pivot.transform.localPosition = new Vector3(x, y, 0);
        Part(pivot, "Volume", Vector3.down * length * .5f, new Vector3(.118f, length * .5f, .125f), material, PrimitiveType.Capsule);
        if (foot)
            Part(pivot, "Chaussure", new Vector3(0, -length, .038f), new Vector3(.14f, .095f, .22f), material, PrimitiveType.Sphere);
        return pivot.transform;
    }

    static void Tree(GameObject parent, Vector3 position, float scale, Material leaves, Material foliage, Material wood)
    {
        var tree = new GameObject("Arbre");
        tree.transform.SetParent(parent.transform, false);
        tree.transform.localPosition = position;
        tree.transform.localScale = Vector3.one * scale;
        Part(tree, "Tronc", new Vector3(0, .69f, 0), new Vector3(.2f, .68f, .2f), wood, PrimitiveType.Cylinder);
        Part(tree, "Couronne", new Vector3(0, 1.51f, 0), new Vector3(1.1f, 1.35f, 1.05f), leaves, PrimitiveType.Sphere);
        Part(tree, "Rejet", new Vector3(.41f, 1.38f, .14f), new Vector3(.77f, .85f, .7f), foliage, PrimitiveType.Sphere);
    }

    static GameObject Receipt()
    {
        var go = new GameObject("Recette");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = .55f;
        main.startLifetime = .45f;
        main.startSize = .15f;
        main.startSpeed = .9f;
        main.startColor = new Color(1, .77f, .25f);
        main.maxParticles = 12;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)7) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .2f;
        var material = new Material(Shader.Find("Particles/Standard Unlit"));
        AssetDatabase.CreateAsset(material, Art + "/Recette.mat");
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        return SavePrefab(go);
    }

    static GameObject SavePrefab(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Art + "/" + go.name + ".prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }
}
