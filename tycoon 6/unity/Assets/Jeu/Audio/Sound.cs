// Port de js/audio/sound.js : musique de marimba et effets entièrement calculés, aucun fichier son.
using UnityEngine;

namespace Trone
{
    public sealed class Sound : MonoBehaviour
    {
        public Prefs prefs; Synth synthe; Partition partition; float horloge; bool enPause; AudioSource source;
        public float Niveau { get; private set; }      // plus fort échantillon récent, pour les essais
        // Comme sur le web, le son ne démarre qu'au premier geste.
        public void Eveiller()
        {
            if (synthe != null) return; synthe = new Synth(AudioSettings.outputSampleRate); partition = new Partition(synthe); Volumes();
            source = gameObject.AddComponent<AudioSource>(); source.clip = AudioClip.Create("Silence", 4096, 1, AudioSettings.outputSampleRate, false); source.loop = true; source.spatialBlend = 0; source.Play();
        }
        // Casque branché ou débranché : Unity arrête la source et vide le clip. On refait les deux, au nouveau débit.
        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Rebrancher;
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Rebrancher;
        public int Rebranchements { get; private set; }
        void Rebrancher(bool appareil)
        {
            if (synthe == null) return; Rebranchements++; Niveau = 0; var vieille = source; source = null; synthe = null; vieille.Stop(); Destroy(vieille.clip); Destroy(vieille); bool p = enPause; Eveiller(); if (p) Pause(true);
        }
        public void Pause(bool oui) { enPause = oui; if (synthe == null) return; synthe.Marche = !oui; if (!oui) { partition.Attendre(); if (!source.isPlaying) source.Play(); } }
        public void Volumes() => synthe?.Volumes(prefs.musique / 100.0 * 0.5, prefs.effets / 100.0 * 0.8);
        public void Jouer(string quoi) { if (synthe != null && !enPause && prefs.effets > 0) partition.Jouer(quoi); }
        void Update() { if (synthe == null || (horloge += Time.unscaledDeltaTime) < 0.18f) return; horloge = 0; if (prefs.musique == 0 || enPause) partition.Attendre(); else partition.Composer(); }
        void OnAudioFilterRead(float[] data, int canaux) { var s = synthe; if (s == null) return; s.Remplir(data, canaux); float m = 0; foreach (float x in data) if (Mathf.Abs(x) > m) m = Mathf.Abs(x); Niveau = Mathf.Max(m, Niveau * 0.98f); }
    }
}
