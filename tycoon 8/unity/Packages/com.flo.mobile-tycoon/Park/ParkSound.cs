using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Two music/ambience beds, three local loops that follow the camera, a few short effects.
    // Every clip, volume, cooldown and voice count comes from the catalogue.
    public sealed class ParkSound
    {
        sealed class Local { public AudioSource source; public string key; public float level; }

        readonly Dictionary<string, SoundEntry> table = new Dictionary<string, SoundEntry>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly List<(AudioSource source, string key)> voices = new List<(AudioSource, string)>();
        readonly AudioSource music, air;
        readonly Local[] locals = new Local[3];
        readonly Dictionary<string, float> wanted = new Dictionary<string, float>();
        readonly ParkSpec spec;
        float effects;

        public int Played { get; private set; }

        public ParkSound(GameObject owner, ParkCatalog catalog, ParkSpec spec)
        {
            this.spec = spec;
            foreach (var s in catalog.sounds) if (s.clip) table[s.key] = s;
            AudioSource Make(bool loop) { var a = owner.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = loop; a.spatialBlend = 0; a.volume = 0; return a; }
            music = Make(true);
            air = Make(true);
            for (int i = 0; i < locals.Length; i++) locals[i] = new Local { source = Make(true) };
            for (int i = 0; i < 6; i++) voices.Add((Make(false), null));
            Bed(music, "musique");
            Bed(air, "ambiance");
        }

        void Bed(AudioSource source, string key) { if (table.TryGetValue(key, out var s)) { source.clip = s.clip; source.Play(); } }
        float Level(string key) => table.TryGetValue(key, out var s) ? s.volume : 0;

        public void Play(string key)
        {
            if (effects <= 0 || !table.TryGetValue(key, out var s)) return;
            float now = Time.unscaledTime;
            if (last.TryGetValue(key, out float then) && now - then < s.cooldown) return;
            int same = 0, free = -1;
            for (int i = 0; i < voices.Count; i++)
            {
                if (!voices[i].source.isPlaying) { if (free < 0) free = i; }
                else if (voices[i].key == key) same++;
            }
            if (free < 0 || same >= s.voices) return;
            last[key] = now;
            var a = voices[free].source;
            voices[free] = (a, key);
            a.clip = s.clip;
            a.pitch = Random.Range(.965f, 1.035f);      // never twice exactly the same
            a.volume = s.volume * effects * Random.Range(.9f, 1);
            a.Play();
            Played++;
        }

        public void Update(ParkPreferences p, ParkSession game, Vector3 centre, float width, float delta)
        {
            effects = p.effects ? p.effectsVolume : 0;
            if (effects <= 0) foreach (var v in voices) if (v.source.isPlaying) v.source.Stop();
            Slide(music, (p.music ? p.musicVolume : 0) * Level("musique"), delta);
            Slide(air, effects * Level("ambiance"), delta);
            wanted.Clear();
            for (int i = 0; i < spec.facilities.Length; i++)
            {
                var f = spec.facilities[i];
                string key = "lieu-" + f.sound;
                if (game.State.facilities[i].level == 0 || !table.ContainsKey(key)) continue;
                float d = new Vector2(f.x - centre.x, f.z - centre.z).magnitude;
                float near = Mathf.Clamp01(1.25f - d / Mathf.Max(12, width * .75f)) * Mathf.Clamp01(26 / width);
                if (game.Active(i) == 0) near *= .35f;
                if (!wanted.TryGetValue(key, out float best) || near > best) wanted[key] = near;
            }
            foreach (var l in locals)
            {
                if (l.key != null && wanted.TryGetValue(l.key, out float keep)) { l.level = keep; wanted.Remove(l.key); }
                else l.level = 0;
                Slide(l.source, l.level * effects * (l.key == null ? 0 : Level(l.key)), delta);
                if (l.level == 0 && l.source.volume < .001f && l.key != null) { l.source.Stop(); l.key = null; }
            }
            foreach (var pair in wanted)
            {
                if (pair.Value < .08f) continue;
                foreach (var l in locals)
                    if (l.key == null) { l.key = pair.Key; l.source.clip = table[pair.Key].clip; l.source.time = Random.value * l.source.clip.length * .9f; l.source.Play(); break; }
            }
        }

        static void Slide(AudioSource a, float to, float delta) => a.volume = Mathf.MoveTowards(a.volume, to, delta * .8f);
    }
}
