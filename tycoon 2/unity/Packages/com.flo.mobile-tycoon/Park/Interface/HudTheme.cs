using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    // The one motif of a game: coin, sheet background, notebook and hats follow it.
    // It comes from the palette of the concept, so no screen keeps the snow of the ski game.
    internal static class HudTheme
    {
        internal static string Emblem = "etoile";
        internal static bool Snow => Emblem == "flocon";
        internal static bool Straw => Emblem == "epi" || Emblem == "soleil";

        // Drawn around a centre, in a circle of the given radius, already in panel units.
        internal static void Paint(Painter2D p, Vector2 at, float r, Color ink)
        {
            Vector2 V(float x, float y) => at + new Vector2(x, y) * r;
            p.strokeColor = ink;
            p.fillColor = ink;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.lineWidth = r * .24f;
            switch (Emblem)
            {
                case "flocon":
                    p.lineWidth = r * .2f;
                    p.BeginPath();
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (k + .5f) * Mathf.PI / 3;
                        var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        p.MoveTo(at - v);
                        p.LineTo(at + v);
                    }
                    p.Stroke();
                    break;
                case "nuage":
                    foreach (var (x, y, q) in new[] { (-.52f, .18f, .4f), (-.02f, -.2f, .56f), (.52f, .16f, .42f) })
                    {
                        p.BeginPath();
                        p.Arc(V(x, y), r * q, 0, 360);
                        p.Fill();
                    }
                    p.BeginPath();
                    p.MoveTo(V(-.52f, .1f));
                    p.LineTo(V(.52f, .1f));
                    p.LineTo(V(.52f, .58f));
                    p.LineTo(V(-.52f, .58f));
                    p.ClosePath();
                    p.Fill();
                    break;
                case "vague":
                    for (int k = 0; k < 2; k++)
                    {
                        float y = -.32f + .62f * k;
                        p.BeginPath();
                        p.MoveTo(V(-.95f, y + .12f));
                        p.BezierCurveTo(V(-.6f, y - .5f), V(-.3f, y - .4f), V(0, y));
                        p.BezierCurveTo(V(.3f, y + .4f), V(.6f, y + .4f), V(.95f, y - .14f));
                        p.Stroke();
                    }
                    break;
                case "feuille":
                    p.BeginPath();
                    p.MoveTo(V(-.7f, .7f));
                    p.BezierCurveTo(V(-1.05f, -.35f), V(-.1f, -.95f), V(.9f, -.85f));
                    p.BezierCurveTo(V(.95f, .2f), V(.35f, 1f), V(-.7f, .7f));
                    p.ClosePath();
                    p.Fill();
                    p.BeginPath();
                    p.MoveTo(V(-.7f, .7f));
                    p.LineTo(V(-1f, 1f));
                    p.Stroke();
                    break;
                case "epi":
                    p.lineWidth = r * .16f;
                    p.BeginPath();
                    p.MoveTo(V(0, 1));
                    p.LineTo(V(0, -.5f));
                    p.Stroke();
                    for (int k = 0; k < 3; k++)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            float y = -.35f + .42f * k;
                            p.BeginPath();
                            p.MoveTo(V(0, y + .3f));
                            p.BezierCurveTo(V(side * .62f, y + .2f), V(side * .6f, y - .2f), V(side * .5f, y - .4f));
                            p.BezierCurveTo(V(side * .1f, y - .2f), V(0, y), V(0, y + .3f));
                            p.ClosePath();
                            p.Fill();
                        }
                    p.BeginPath();
                    p.Arc(V(0, -.72f), r * .22f, 0, 360);
                    p.Fill();
                    break;
                case "soleil":
                    p.BeginPath();
                    p.Arc(at, r * .46f, 0, 360);
                    p.Fill();
                    p.lineWidth = r * .18f;
                    p.BeginPath();
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4;
                        var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        p.MoveTo(at + v * .72f);
                        p.LineTo(at + v);
                    }
                    p.Stroke();
                    break;
                default:
                    p.BeginPath();
                    for (int k = 0; k < 10; k++)
                    {
                        float a = Mathf.PI * (.2f * k - .5f), q = k % 2 == 0 ? r : r * .47f;
                        var v = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * q;
                        if (k == 0) p.MoveTo(v); else p.LineTo(v);
                    }
                    p.ClosePath();
                    p.Fill();
                    break;
            }
        }
    }
}
