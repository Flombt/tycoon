using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    internal static class HudPass
    {
        public static void Paint(MeshGenerationContext ctx, VisualElement element)
        {
            float w = element.layout.width, h = element.layout.height;
            if (!(w > 60 && h > 90)) return;
            Color start = HudIcon.RGB(0x153ebf);
            Color finish = HudIcon.RGB(0x2883ef);
            const int steps = 8;
            const float radius = 21;
            var mesh = ctx.Allocate(2 * (steps + 2), 6 * (steps + 1));
            void Point(float x, float y)
            {
                mesh.SetNextVertex(new Vertex
                {
                    position = new Vector3(x, y, Vertex.nearZ),
                    tint = Color.Lerp(start, finish, y / h)
                });
            }
            for (int i = 0; i <= steps + 1; i++)
            {
                float a = i * Mathf.PI / (2 * steps);
                float x = i < steps ? radius * (1 - Mathf.Sin(a)) : 0;
                float y = i <= steps ? radius * (1 - Mathf.Cos(a)) : h;
                Point(x, y);
                Point(w - x, y);
                if (i == 0) continue;
                ushort left = (ushort)(2 * (i - 1));
                mesh.SetNextIndex(left);
                mesh.SetNextIndex((ushort)(left + 1));
                mesh.SetNextIndex((ushort)(left + 2));
                mesh.SetNextIndex((ushort)(left + 2));
                mesh.SetNextIndex((ushort)(left + 1));
                mesh.SetNextIndex((ushort)(left + 3));
            }
            var p = ctx.painter2D;
            Color motif = HudIcon.RGB(0xffffff, 36);
            // Garder le dégradé seul derrière « Maintiens +1 » et « Relâche ».
            int firstRow = element.ClassListContains("seat-service") ? 1 : 0;
            for (int j = firstRow; j * 40 + 15 < h - 4; j++)
            for (int i = 0; i * 58 + 12 < w - 4; i++)
            {
                var center = new Vector2(i * 58 + (j % 2 == 0 ? 16 : 39), j * 40 + 21);
                if (center.x > w - 10 || center.y > h - 7) continue;
                HudTheme.Paint(p, center, (i + j) % 3 == 0 ? 3.5f : 6.5f, motif);
            }
        }
    }

    /// La jauge de chaque ligne reste à gauche du bouton, hors de la zone du pouce.
    internal sealed class HudGauge : VisualElement
    {
        readonly VisualElement fill, glint, sparkles, badge;
        float previous = -1;
        double flash = -1, pulse = -1, phase, last = -1;
        bool opening;

        public HudGauge(VisualElement badge)
        {
            this.badge = badge;
            pickingMode = PickingMode.Ignore;
            name = "progression";
            AddToClassList("gauge");
            AddToClassList("lift-gauge");
            VisualElement Part(VisualElement parent, string css)
            {
                var v = new VisualElement { pickingMode = PickingMode.Ignore };
                v.AddToClassList(css);
                parent.Add(v);
                return v;
            }

            fill = Part(this, "fill");
            Part(fill, "gloss");
            glint = Part(fill, "glint");
            glint.style.width = 8;
            var edge = Part(glint, "glint-edge");
            edge.style.width = 2;
            edge.style.left = 11;
            Part(fill, "tip");
            for (int i = 1; i < 10; i++)
                Part(this, "division").style.left = Length.Percent(10 * i);

            // La rangée de cristaux se tient sur la lèvre basse, en deçà du bouton.
            sparkles = new VisualElement { name = "centaine", pickingMode = PickingMode.Ignore };
            sparkles.style.position = Position.Absolute;
            sparkles.style.right = 0;
            sparkles.style.bottom = -5;
            sparkles.style.width = 40;
            sparkles.style.height = 12;
            sparkles.style.opacity = 0;
            sparkles.generateVisualContent += Crystals;
            Add(sparkles);
        }

        static void Crystals(MeshGenerationContext ctx)
        {
            var pen = ctx.painter2D;
            pen.fillColor = Color.white;
            pen.strokeColor = HudIcon.RGB(0x206595);
            pen.lineWidth = 1.15f;
            pen.lineJoin = LineJoin.Round;
            void Star(float x, float y, float r)
            {
                float d = r * .34f;
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, y - r));
                pen.LineTo(new Vector2(x + d, y - d));
                pen.LineTo(new Vector2(x + r, y));
                pen.LineTo(new Vector2(x + d, y + d));
                pen.LineTo(new Vector2(x, y + r));
                pen.LineTo(new Vector2(x - d, y + d));
                pen.LineTo(new Vector2(x - r, y));
                pen.LineTo(new Vector2(x - d, y - d));
                pen.ClosePath();
                pen.Fill();
                pen.Stroke();
            }
            Star(7, 7, 3.5f);
            Star(19, 6, 5);
            Star(31, 7, 3);
        }

        public void Pulse(double now, bool extension = false)
        {
            pulse = now;
            opening = extension;
        }

        public void Rest()
        {
            pulse = flash = last = -1;
            phase = 0;
            badge.style.scale = new Scale(Vector3.one);
            sparkles.style.opacity = glint.style.opacity = 0;
            EnableInClassList("full", previous == 1);
        }

        public void Reset()
        {
            previous = -1;
            flash = -1;
            last = -1;
            phase = 0;
            sparkles.style.opacity = glint.style.opacity = 0;
            RemoveFromClassList("full");
        }

        public void Set(float fraction, double now)
        {
            float t = Mathf.Clamp01(fraction);
            if (t == previous) return;
            fill.style.width = Length.Percent(100 * t);
            bool milestone = previous >= 0 && t == 1;
            if (flash >= 0) sparkles.style.opacity = 0;
            flash = milestone ? now : -1;
            EnableInClassList("full", milestone || t == 1);
            EnableInClassList("tiny", t < .06f);
            if (t < previous) phase = 0;
            previous = t;
        }

        public void Works(float value, double now, Label percent)
        {
            if (value == previous) return;
            Set(value, now);
            percent.text = (int)(100 * value) + " %";
        }

        public void Animate(double now, bool repeating, bool reduced, bool particles)
        {
            if (pulse >= 0)
            {
                float u = reduced ? 1 : Mathf.Clamp01((float)((now - pulse) / (opening ? .30 : .18)));
                float gain = u == 1 ? 0 : Mathf.Sin(u * Mathf.PI) * (opening ? .12f : .08f);
                badge.style.scale = new Scale(new Vector3(1 + gain, 1 + gain, 1));
                if (u == 1) pulse = -1;
            }
            if (repeating && !reduced && previous < 1 && layout.width > 0)
            {
                // Largeur de ce cran payé. Le layout de la piste remplie est encore
                // celui de l'image précédente lorsque l'interface reçoit un achat.
                if (last >= 0) phase += Mathf.Clamp((float)(now - last), 0, .06f) / (.24 + 3.3 * .16);
                phase -= System.Math.Floor(phase);
                float x = (float)phase * (layout.width * previous + 32) - 22;
                glint.style.translate = new Translate(x, 0);
                glint.style.opacity = 1;
                last = now;
            }
            else if (last >= 0)
            {
                last = -1;
                phase = 0;
                glint.style.opacity = 0;
            }
            if (flash < 0) return;
            float t = Mathf.Clamp01((float)((now - flash) / (previous==1 ? .30 : .20)));
            if (t >= 1)
            {
                flash = -1;
                sparkles.style.opacity = 0;
                EnableInClassList("full", previous == 1);
            }
            else if (previous == 1)
            {
                if (reduced || !particles)
                {
                    flash = -1;
                    sparkles.style.opacity = 0;
                    return;
                }
                sparkles.style.opacity = Mathf.Min(1, Mathf.Min(.6f + t * 3, (1 - t) * 3));
                sparkles.style.translate = new Translate(-4 * (1 - t) * (1 - t), 0);
            }
        }
    }
}
