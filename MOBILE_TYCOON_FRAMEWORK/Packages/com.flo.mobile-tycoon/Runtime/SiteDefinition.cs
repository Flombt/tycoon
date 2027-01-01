using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon
{
    [Serializable]
    public sealed class SiteDefinition
    {
        public int schema = 1;
        public string id;
        public string title;
        public string theme;
        public string artDirection;
        public string environment;
        public long startingCents = 10000;
        public int offlineLimitSeconds = 7200;
        public FacilitySpec[] facilities;
        public Milestone[] milestones;
        public string[] mechanics;

        public static SiteDefinition Read(string json)
        {
            var site = JsonUtility.FromJson<SiteDefinition>(json);
            if (site == null || site.schema != 1 || !ValidId(site.id) || !Caption(site.title) ||
                site.startingCents < 0 || site.startingCents > 1000000000 ||
                site.offlineLimitSeconds < 0 || site.offlineLimitSeconds > 86400 ||
                site.facilities == null || site.facilities.Length == 0 || site.facilities.Length > 12)
                throw new FormatException("Paramètres du site invalides (schéma 1).");

            var ids = new HashSet<string>();
            bool open = false;
            foreach (var f in site.facilities)
            {
                if (f == null || !ValidId(f.id) || !ids.Add(f.id) || !Caption(f.label) || !Caption(f.activity) ||
                    !float.IsFinite(f.x) || !float.IsFinite(f.z) || Mathf.Abs(f.x) > 160 || Mathf.Abs(f.z) > 160 ||
                    f.initialLevel < 0 || f.initialLevel > f.maxLevel || f.maxLevel < 1 || f.maxLevel > 20 ||
                    f.queueSlots < 1 || f.queueSlots > 8 || f.unlockAfterServed < 0 ||
                    f.fareCents < 1 || f.fareCents > 1000000 || f.buildCents < 0 || f.buildCents > 100000000 ||
                    f.upgradeCents < 1 || f.upgradeCents > 100000000 ||
                    !Seconds(f.arrivalSeconds, .3f, 600) || !Seconds(f.serviceSeconds, .3f, 600) ||
                    !Seconds(f.workSeconds, .1f, 120))
                    throw new FormatException("Bâtiment invalide ou identifiant en double.");
                open |= f.initialLevel > 0;
            }
            if (!open) throw new FormatException("Un bâtiment doit être ouvert au départ.");
            site.milestones ??= Array.Empty<Milestone>();
            int previous = 0;
            foreach (var step in site.milestones)
            {
                if (step == null || !Caption(step.label) || step.served <= previous)
                    throw new FormatException("Les objectifs doivent avoir des seuils strictement croissants.");
                previous = step.served;
            }
            return site;
        }

        static bool Caption(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 80;
        static bool ValidId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 48 || value[0] < 'a' || value[0] > 'z') return false;
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-') return false;
            return true;
        }

        static bool Seconds(float value, float min, float max) => float.IsFinite(value) && value >= min && value <= max;
    }

    [Serializable]
    public sealed class FacilitySpec
    {
        public string id, label, activity;
        public float x, z;
        public int initialLevel = 1, maxLevel = 4, queueSlots = 3, unlockAfterServed;
        public int fareCents = 600, buildCents = 2400, upgradeCents = 1200;
        public float arrivalSeconds = 2.8f, serviceSeconds = 2.2f, workSeconds = 1.5f;

        public Vector3 Position => new Vector3(x, 0, z);
        public Vector3 Counter => Position + Vector3.back * 1.75f;
        public int QueueSlots(int level) => Mathf.Min(8, queueSlots + Mathf.Max(0, level - 1));
        public Vector3 QueuePoint(int rank) => Counter + Vector3.back * (.5f + rank * .72f);
        public Vector3 Entry => QueuePoint(8) + Vector3.left * 2.3f;
        public Vector3 Exit => QueuePoint(8) + Vector3.right * 2.3f;
    }

    [Serializable]
    public sealed class Milestone
    {
        public string label;
        public int served;
    }
}
