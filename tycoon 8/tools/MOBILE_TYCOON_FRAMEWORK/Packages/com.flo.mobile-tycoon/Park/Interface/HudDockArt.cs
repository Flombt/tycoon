using UnityEngine;
using UnityEngine.UIElements;
using static MobileTycoon.Park.HudIcon;

namespace MobileTycoon.Park
{
    public enum HudLayout { Forfait, Panneaux }

    /// Les contours appartiennent au relief du bouton. La cible tactile
    /// comprend toujours le rectangle entier, y compris les encoches.
    internal static class HudDockArt
    {
        internal enum Kind { Journal, Trails, Bonus }
        internal const float Stub = 37;      // the ticket is perforated here: its icon stays left, its text right

        public static void Draw(MeshGenerationContext ctx, VisualElement face, HudLayout layout,
            Kind kind, bool active = false)
        {
            float w = face.layout.width, h = face.layout.height;
            if (!(w > 36 && h > 32)) return;
            bool arrow = layout == HudLayout.Panneaux;
            bool gold = kind == Kind.Bonus;
            bool cream = !arrow && kind == Kind.Journal;
            Color front = gold ? RGB(active ? 0x7ef1d4 : 0xffce52) :
                cream ? RGB(0xfffcf4) : RGB(kind == Kind.Journal ? 0x143c65 : 0x087576);
            Color edge = gold ? RGB(active ? 0x16897d : 0xbe7021) :
                cream ? RGB(0xa6b8ca) : RGB(0x0d334b);
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            float mid = (h - 3) * .5f;
            float cut = gold ? Stub : w * .5f;
            void Shape(float offset, Color color, bool line)
            {
                Vector2 P(float x, float y) => new Vector2(x, y + offset);
                float bottom = h - 4;
                p.BeginPath();
                if (arrow)
                {
                    p.MoveTo(P(6,1));
                    p.LineTo(P(w-13,1));
                    p.LineTo(P(w-1,mid));
                    p.LineTo(P(w-13,bottom));
                    p.LineTo(P(6,bottom));
                    p.QuadraticCurveTo(P(1,bottom),P(1,bottom-5));
                    p.LineTo(P(1,6));
                    p.QuadraticCurveTo(P(1,1),P(5,1));
                }
                else
                {
                    p.MoveTo(P(12,1));
                    if (gold)
                    {
                        p.LineTo(P(cut-5,1));
                        p.BezierCurveTo(P(cut-5,8),P(cut+5,8),P(cut+5,1));
                    }
                    p.LineTo(P(w-12,1));
                    p.QuadraticCurveTo(P(w-1,1),P(w-1,12));
                    if (!gold)
                    {
                        p.LineTo(P(w-1,mid-4));
                        p.BezierCurveTo(P(w-7,mid-4),P(w-7,mid+4),P(w-1,mid+4));
                    }
                    p.LineTo(P(w-1,bottom-11));
                    p.QuadraticCurveTo(P(w-1,bottom),P(w-12,bottom));
                    if (gold)
                    {
                        p.LineTo(P(cut+5,bottom));
                        p.BezierCurveTo(P(cut+5,bottom-7),P(cut-5,bottom-7),P(cut-5,bottom));
                    }
                    p.LineTo(P(12,bottom));
                    p.QuadraticCurveTo(P(1,bottom),P(1,bottom-11));
                    if (!gold)
                    {
                        p.LineTo(P(1,mid+4));
                        p.BezierCurveTo(P(7,mid+4),P(7,mid-4),P(1,mid-4));
                    }
                    p.LineTo(P(1,12));
                    p.QuadraticCurveTo(P(1,1),P(11,1));
                }
                p.ClosePath();
                p.fillColor = color;
                p.Fill();
                if (!line) return;
                p.lineWidth = 1.4f;
                p.strokeColor = gold ? RGB(0xfff0ac) : RGB(0xffffff, 210);
                p.Stroke();
            }

            Shape(3, edge, false);
            Shape(0, front, true);
            p.lineWidth = 1.5f;
            if (gold && !arrow)
            {
                p.strokeColor = RGB(active ? 0x16897d : 0xad6d13, 184);
                p.BeginPath();
                for (float y = 9; y < h - 12; y += 6)
                {
                    p.MoveTo(new Vector2(cut,y));
                    p.LineTo(new Vector2(cut,y+2.6f));
                }
                p.Stroke();
            }
            if (arrow)
            {
                p.strokeColor = RGB(gold ? 0x284568 : 0xffee9e, 192);
                p.BeginPath();
                p.MoveTo(new Vector2(w-14,mid-5));
                p.LineTo(new Vector2(w-10,mid));
                p.LineTo(new Vector2(w-14,mid+5));
                p.Stroke();
            }
        }
    }
}
