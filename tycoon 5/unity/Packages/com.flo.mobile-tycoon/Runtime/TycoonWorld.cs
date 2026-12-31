using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MobileTycoon
{
    public sealed class TycoonWorld
    {
        readonly VisualTheme theme;
        readonly SiteDefinition site;
        readonly Transform root;
        readonly GameObject[] stages;
        readonly int[] stageLevels;
        readonly Bounds[] targets;
        readonly Dictionary<int, VisitorVisual> actors = new();
        readonly Stack<VisitorVisual>[] pools;
        readonly HashSet<int> visible = new();
        readonly List<int> retired = new();
        readonly ParticleSystem[] effects;
        readonly Vector3[] highlights;
        int nextEffect;

        public Bounds Extent { get; }

        public TycoonWorld(SiteDefinition site, VisualTheme theme, Transform root, Camera camera)
        {
            this.site = site;
            this.theme = theme;
            this.root = root;
            var count = site.facilities.Length;
            stages = new GameObject[count];
            stageLevels = new int[count];
            targets = new Bounds[count];
            highlights = new Vector3[count];
            pools = new Stack<VisitorVisual>[theme.visitors?.Length ?? 0];
            for (int i = 0; i < pools.Length; i++) pools[i] = new Stack<VisitorVisual>();

            var extent = new Bounds(site.facilities[0].Counter, Vector3.zero);
            for (int i = 0; i < count; i++)
            {
                var f = site.facilities[i];
                extent.Encapsulate(f.Position + Vector3.forward * 2);
                extent.Encapsulate(f.Entry);
                extent.Encapsulate(f.Exit);
                var target = theme.Skin(f.id)?.selection ?? new Bounds(new Vector3(0, 1, 0), new Vector3(3.9f, 2.6f, 3.4f));
                target.center += f.Position;
                targets[i] = target;
                highlights[i] = f.Counter + Vector3.up * 1.35f;
                stageLevels[i] = int.MinValue;
            }
            extent.Expand(new Vector3(3.2f, 0, 3.2f));
            Extent = extent;
            Lighting(camera);
            if (theme.environmentPrefab) Object.Instantiate(theme.environmentPrefab, root);
            else
            {
                Tile("Socle", extent.center - Vector3.up * .74f, new Vector3(extent.size.x + .7f, .8f, extent.size.z + .7f), theme.plinth);
                Tile("Sol", extent.center - Vector3.up * .18f, new Vector3(extent.size.x, .36f, extent.size.z), theme.surface);
            }

            effects = new ParticleSystem[theme.serviceEffect ? 6 : 0];
            for (int i = 0; i < effects.Length; i++)
            {
                var effect = Object.Instantiate(theme.serviceEffect, root);
                effects[i] = effect.GetComponent<ParticleSystem>();
                if (effects[i]) effects[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        void Lighting(Camera lens)
        {
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = theme.sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = theme.ambient;
            var sun = new GameObject("Soleil").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(theme.sunRotation);
            sun.type = LightType.Directional;
            sun.color = theme.sunlight;
            sun.intensity = theme.lightIntensity;
            sun.shadows = LightShadows.Soft;
            QualitySettings.shadowDistance = 165;
        }

        // Drawn with the building it serves: an unbuilt facility leaves the ground untouched.
        void Paths(FacilitySpec f)
        {
            var middle = (f.QueuePoint(8) + f.Counter) * .5f;
            Tile("Parvis " + f.id, middle, new Vector3(5, .035f, 7.3f), theme.paving);
            for (int n = 0; n < f.QueueSlots(f.maxLevel); n++)
                Tile("Repère", f.QueuePoint(n) + Vector3.up * .026f, new Vector3(.54f, .014f, .075f), theme.marking);
        }

        void Tile(string label, Vector3 position, Vector3 dimensions, Material material)
        {
            var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = label;
            tile.transform.SetParent(root, false);
            tile.transform.position = position;
            tile.transform.localScale = dimensions;
            tile.GetComponent<Collider>().enabled = false;
            tile.GetComponent<Renderer>().sharedMaterial = material;
        }

        public int Pick(Ray ray)
        {
            float nearest = float.PositiveInfinity;
            int index = -1;
            for (int i = 0; i < targets.Length; i++)
                if (stageLevels[i] != 0 && targets[i].IntersectRay(ray, out float distance) && distance < nearest)
                {
                    nearest = distance;
                    index = i;
                }
            return index;
        }

        public void Draw(TycoonSession game, float interpolation, bool paused)
        {
            for (int i = 0; i < stages.Length; i++)
            {
                int level = game.Level(i, UpgradeKind.Capacity);
                int view = game.Building(i) && level == 0 ? -1 : level;
                if (view == stageLevels[i]) continue;
                bool first = stageLevels[i] == int.MinValue || stageLevels[i] == 0;
                stageLevels[i] = view;
                if (stages[i]) Object.Destroy(stages[i]);
                stages[i] = null;
                if (view == 0) continue;
                var f = site.facilities[i];
                if (first && theme.drawPaths) Paths(f);
                var prefab = view < 0 ? theme.constructionPrefab :
                    theme.Skin(f.id)?.Model(level) ?? theme.genericBuilding;
                if (prefab)
                {
                    stages[i] = Object.Instantiate(prefab, f.Position, Quaternion.identity, root);
                    stages[i].name = f.label;
                }
            }

            if (pools.Length == 0) return;
            visible.Clear();
            foreach (var v in game.Visitors) visible.Add(v.id);
            retired.Clear();
            foreach (var pair in actors)
                if (!visible.Contains(pair.Key)) retired.Add(pair.Key);
            foreach (int id in retired)
            {
                var visual = actors[id];
                actors.Remove(id);
                visual.gameObject.SetActive(false);
                pools[id % pools.Length].Push(visual);
            }
            foreach (var v in game.Visitors)
            {
                int index = v.id % pools.Length;
                if (!theme.visitors[index]) continue;
                if (!actors.TryGetValue(v.id, out var actor))
                {
                    var pool = pools[index];
                    actor = pool.Count > 0 ? pool.Pop() : Object.Instantiate(theme.visitors[index], root);
                    actor.gameObject.SetActive(true);
                    actors.Add(v.id, actor);
                }
                actor.Pose(v, interpolation, game.ReducedMotion, paused);
            }
        }

        public void Receipt(int facility)
        {
            if (effects.Length == 0) return;
            var effect = effects[nextEffect++ % effects.Length];
            if (!effect) return;
            effect.transform.position = highlights[facility];
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.Play();
        }
    }
}
