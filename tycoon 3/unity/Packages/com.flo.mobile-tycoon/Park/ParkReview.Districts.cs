#if UNITY_EDITOR || PARK_REVIEW
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    public sealed partial class ParkReview
    {
        // Use the built level, not the one used for the opening screen. The
        // footprint includes the forecourt. A lift must fit even at the top.
        static Bounds DistrictBuilding(FacilitySpec f, StageSpec stage)
        {
            var origin = f.Origin.V();
            var volume = new Bounds(origin, new Vector3(f.width, 0, f.depth));
            void Include(float[] box, float lift)
            {
                volume.Encapsulate(origin + new Vector3(box[0], box[1] + lift, box[2]));
                volume.Encapsulate(origin + new Vector3(box[3], box[4] + lift, box[5]));
            }
            if (stage?.boite != null && stage.boite.Length >= 6) Include(stage.boite, 0);
            else volume.Encapsulate(origin + Vector3.up * f.height);
            if (stage?.mobiles != null)
                foreach (var part in stage.mobiles)
                    if (part.sorte == "elevation" && part.volume != null && part.volume.Length >= 6)
                        Include(part.volume, part.vitesse);
            return volume;
        }

        Rect DistrictEnvelope(List<Bounds> buildings)
        {
            Rect area = OnScreen(buildings[0]);
            for (int i = 1; i < buildings.Count; ++i)
            {
                Rect other = OnScreen(buildings[i]);
                area.min = Vector2.Min(area.min, other.min);
                area.max = Vector2.Max(area.max, other.max);
            }
            return area;
        }

        void AimDistrict(List<Bounds> buildings, Rect frame)
        {
            var view = game.View;
            // Keep the padding used in MakeView. Pan uses the actual pitch,
            // yaw and current limits, including land at the very back.
            Vector2 size = DistrictEnvelope(buildings).size * (view.Width / Screen.width) + Vector2.one * 1.6f;
            float width = Screen.width * Mathf.Max(size.x / frame.width, size.y / frame.height);
            view.Aim(view.Center, width, true);
            view.Pan(frame.center - DistrictEnvelope(buildings).center);

            // A clamped centre may prevent the exact pan. Zoom out around the
            // attainable centre, keeping the limits and the player's zoom cap.
            var bounds = DistrictEnvelope(buildings);
            var pivot = game.lens.pixelRect.center;
            float factor = Mathf.Max((pivot.x - bounds.xMin) / (pivot.x - frame.xMin),
                                     (bounds.xMax - pivot.x) / (frame.xMax - pivot.x),
                                     (pivot.y - bounds.yMin) / (pivot.y - frame.yMin),
                                     (bounds.yMax - pivot.y) / (frame.yMax - pivot.y));
            if (factor > 1) view.Aim(view.Center, view.Width * factor + 1.6f, true);
        }

        void FrameDistrict(List<Bounds> buildings, Rect frame)
        {
            AimDistrict(buildings, frame);
            var chip = Hud.Screen_.Q<Button>("escale");
            if (chip == null || !Shown(chip)) return;
            Rect root = chip.panel.visualTree.worldBound;
            var size = new Vector2(chip.worldBound.width / root.width * Screen.width,
                                   chip.worldBound.height / root.height * Screen.height);
            var offer = new Rect(Center(chip) - size * .5f, size);
            if (!buildings.Exists(b => offer.Overlaps(OnScreen(b)))) return;

            // Reserve the side strip only when the actual offer overlaps a
            // building. Do not trade a whole facade for space beside the offer.
            var inset = frame;
            if (offer.xMax < frame.center.x) inset.xMin = offer.xMax;
            else if (offer.xMin > frame.center.x) inset.xMax = offer.xMin;
            else return;
            var previous = game.View.Center;
            float width = game.View.Width;
            AimDistrict(buildings, inset);
            if (buildings.Exists(b => offer.Overlaps(OnScreen(b)) || DistrictMargin(OnScreen(b), frame) < 0))
                game.View.Aim(previous, width, true);
        }

        static float DistrictMargin(Rect box, Rect frame) =>
            Mathf.Min(box.xMin - frame.xMin, frame.xMax - box.xMax, box.yMin - frame.yMin, frame.yMax - box.yMax);

        IEnumerator ReviewDistricts()
        {
            var view = game.View;
            var original = view.Center;
            float width = view.Width, speed = game.Speed;
            var sim = game.Session;
            var site = sim.Site;
            var stages = JsonUtility.FromJson<ParkSheet>(game.catalog.sheet.text).stages;
            // Match FirstView's bottom bar and top counters. A projected
            // envelope cannot establish whether the artwork is recognisable.
            var frame = Rect.MinMaxRect(0, .12f * Screen.height, Screen.width, .91f * Screen.height);
            try
            {
                game.Speed = 0;
                for (int z = 0; z < site.zones.Length; ++z)
                {
                    var buildings = new List<Bounds>();
                    for (int i = 0; i < site.facilities.Length; ++i)
                    {
                        var f = site.facilities[i];
                        if (f.zone != z) continue;
                        int level = sim.State.facilities[i].level;
                        if (level != f.levels.Length) Fault("Quartier incomplet · " + f.label);
                        var stage = Array.Find(stages, s => s.id == f.id && s.level == level);
                        buildings.Add(DistrictBuilding(f, stage));
                    }
                    if (buildings.Count == 0) { Fault("Quartier vide · " + site.zones[z].label); continue; }
                    FrameDistrict(buildings, frame);
                    yield return Settle();
                    int inside = 0, blocked = 0;
                    float gap = float.PositiveInfinity;
                    foreach (var building in buildings)
                    {
                        var rect = OnScreen(building);
                        float margin = DistrictMargin(rect, frame);
                        gap = Mathf.Min(gap, margin);
                        if (margin < 0) continue;
                        inside++;
                        if (Hud.BlocksWorld(rect.center)) blocked++;
                    }
                    string key = $"quartier_{z + 1}_";
                    Value(key + "batiments", buildings.Count);
                    Value(key + "cadres", inside);
                    Value(key + "masques", blocked);
                    Value(key + "largeur", view.Width);
                    Value(key + "marge_px", Mathf.Max(0, gap));
                    Value(key + "debord_px", Mathf.Max(0, -gap));
                    yield return Shot($"4-quartier-{z + 1}");
                }
            }
            finally
            {
                view.Aim(original, width, true);
                game.Speed = speed;
            }
        }
    }
}
#endif
