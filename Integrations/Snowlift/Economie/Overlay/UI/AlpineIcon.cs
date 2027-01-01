using UnityEngine;
using UnityEngine.UIElements;
using static Snowlift.HudIcon;

namespace Snowlift
{
    // Miniatures peintes à la résolution de l'écran. Aucun atlas, aucune texture en lecture seule.
    // Les tracés restent en unités logiques (96 × 96) et ne sont régénérés qu'au changement de palier.
    internal sealed class AlpineIcon : VisualElement
    {
        static readonly Color Ink = RGB(0x152d4d), Snow = RGB(0xfffcf1), Sun = RGB(0xffc241),
            Red = RGB(0xf04c52), Sea = RGB(0x199da4), Ice = RGB(0xb9ecff), Blue = RGB(0x327ee6);
        static readonly int[] Materials = {
            0xb76834, 0x855033, 0x6799ba, 0xc97438, 0xa2c2d1, 0xf6a323, 0xaab4ea, 0x2ecadf, 0x404ebb
        };
        static readonly int[] Highlights = {
            0xffc878, 0xf1ad64, 0xc9f0ff, 0xffb475, 0xf0ffff, 0xffec94, 0xfffaff, 0xd9ffff, 0xffcc48
        };

        Facility facility;
        bool bus, started;
        int tier, unit, places;
        float scaleUnit, pulse;
        double began = -1;
        bool sparks;
        Painter2D pen;
        Color material, shine, accent, shade;

        public AlpineIcon()
        {
            name = "illustration-service";
            AddToClassList("hero-art");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        public void Display(Facility f, int stage, bool isBus, int gate, int capacity, double now, bool reduced)
        {
            stage = Mathf.Clamp(stage, 0, Materials.Length - 1);
            if (started && stage == tier && f == facility && bus == isBus && gate == unit && places == capacity) return;
            bool upgrade = started && facility == f && (stage > tier || capacity > places) && unit == gate && !reduced;
            facility = f;
            unit = gate;
            places = capacity;
            bus = isBus;
            tier = stage;
            started = true;
            began = upgrade ? now : -1;
            pulse = 0;
            style.scale = new Scale(Vector3.one);
            MarkDirtyRepaint();
        }

        public void Animate(double now, bool reduced, bool particles)
        {
            if (began < 0) return;
            float t = reduced ? 1 : Mathf.Clamp01((float)((now - began) / (tier >= 5 ? .80 : .52)));
            pulse = t == 1 ? 0 : Mathf.Sin(t * Mathf.PI);
            sparks = particles && !reduced;
            float zoom = 1 + pulse * (tier >= 5 ? .13f : .085f);
            style.scale = new Scale(new Vector3(zoom, zoom, 1));
            if (t == 1) began = -1;
            MarkDirtyRepaint();
        }

        Vector2 V(float x, float y) => new Vector2(scaleUnit * x, scaleUnit * y);

        void Trace(float[] points)
        {
            pen.BeginPath();
            pen.MoveTo(V(points[0], points[1]));
            for (int i = 2; i < points.Length; i += 2)
                pen.LineTo(V(points[i], points[i+1]));
        }

        void Stroke(Color ink, float width)
        {
            pen.strokeColor = ink;
            pen.lineWidth = scaleUnit * width;
            pen.Stroke();
        }

        void Fill(Color color, float edge)
        {
            pen.ClosePath();
            pen.fillColor = color;
            pen.Fill();
            if (edge > 0) Stroke(Ink, edge);
        }

        void Path(Color color, float width, params float[] points)
        {
            Trace(points);
            Stroke(color, width);
        }

        void Facet(Color color, float edge, params float[] points)
        {
            Trace(points);
            Fill(color, edge);
        }

        void Circle(Color color, float x, float y, float r, float edge = 0)
        {
            pen.BeginPath();
            pen.Arc(V(x,y), scaleUnit*r, 0, 360);
            Fill(color, edge);
        }

        void Rect(Color color, float x, float y, float w, float h, float radius, float edge = 0)
        {
            float r = Mathf.Min(radius, .49f * Mathf.Min(w,h));
            pen.BeginPath();
            pen.MoveTo(V(x+r,y));
            pen.LineTo(V(x+w-r,y));
            pen.QuadraticCurveTo(V(x+w,y), V(x+w,y+r));
            pen.LineTo(V(x+w,y+h-r));
            pen.QuadraticCurveTo(V(x+w,y+h), V(x+w-r,y+h));
            pen.LineTo(V(x+r,y+h));
            pen.QuadraticCurveTo(V(x,y+h), V(x,y+h-r));
            pen.LineTo(V(x,y+r));
            pen.QuadraticCurveTo(V(x,y), V(x+r,y));
            Fill(color, edge);
        }

        void Spark(float x, float y, float r)
        {
            float h = r * .32f;
            Facet(Snow, 1.65f, x,y-r, x+h,y-h, x+r,y, x+h,y+h, x,y+r, x-h,y+h, x-r,y, x-h,y-h);
        }

        void Paint(MeshGenerationContext ctx)
        {
            scaleUnit = Mathf.Min(contentRect.width, contentRect.height) / 96f;
            if (!(scaleUnit > 0) || !started) return;
            pen = ctx.painter2D;
            pen.lineJoin = LineJoin.Round;
            pen.lineCap = LineCap.Round;
            material = RGB(Materials[tier]);
            shine = RGB(Highlights[tier]);
            shade = Color.Lerp(material, Ink, .42f);
            accent = facility switch
            {
                Facility.Turquoise or Facility.Pool or Facility.Parking => RGB(0x1ac4bc),
                Facility.Orange or Facility.Luge => RGB(0xff782f),
                Facility.Violet or Facility.Snowpark => RGB(0x8263e5),
                Facility.School => RGB(0x28b975), Facility.Black => Ink,
                Facility.Blue or Facility.Rental => Blue, _ => Red
            };
            Circle(Color.Lerp(RGB(0xe4f4ff), RGB(0xffecaf), pulse), 48, 47, 42);
            Circle(tier == 8 ? Sun : Snow, 71, 23, 8);
            Facet(RGB(0xc0e2f9), 0, 7,56, 27,23, 42,44, 58,17, 88,57, 48,82);
            Facet(Snow, 0, 18,38, 27,23, 36,36, 28,33, 25,37);
            Facet(Snow, 0, 47,35, 58,17, 72,36, 60,31, 56,36);
            Rect(RGB(0xbcd8ed), 21, 79, 56, 7, 3.4f);
            if (Balance.IsLift(facility) || facility == Facility.Sorbiers) Lift();
            else if (facility == Facility.Parking) Parking();
            else if (Balance.IsTrail(facility)) Trail();
            else if (SurfaceLine.Is(facility)) Surface();
            else if (facility == Facility.Luge || facility == Facility.Snowpark) Slope();
            else Chalet();

            if (tier >= 3)
            {
                if (tier == 4) Path(shine,3, 60,77, 65,82, 82,78);
                if (tier >= 5)
                {
                    Facet(shine,2, 58,71, 66,75, 78,73, 86,65, 87,79, 74,87, 62,82);
                    Path(material,2, 66,79, 74,83, 82,77);
                }
                Circle(shine, 73, 72, 10, 3);
                Circle(material, 73, 72, 7);
                Spark(73,72,5);
            }
            if (tier >= 5) Spark(15, 23, 5);
            if (tier >= 6) Spark(84, 36, 5);
            if (tier >= 7)
            {
                Facet(Ice, 2, 6,70, 10,57, 16,61, 19,73, 14,79);
                Facet(Snow, 0, 10,58, 13,64, 12,74);
            }
            if (tier == 8)
            {
                Facet(Sun, 2, 30,9, 41,14, 48,4, 55,14, 66,9, 62,21, 34,21);
                Circle(Red,48,15,3);
            }
            if (sparks && pulse > .06f)
            {
                Spark(15-pulse*5, 50-pulse*13, 8*pulse);
                Spark(75+pulse*10, 33-pulse*13, 7*pulse);
                if (tier >= 5) Spark(32-pulse*6, 73+pulse*10, 7*pulse);
            }
            pen = null;
        }

        void Lift()
        {
            bool cabin = facility == Facility.Violet || facility == Facility.Sorbiers;
            Path(Ink, 4, 10,22, 86,6);
            Path(Ink, 8, 41,16, 48,29, 48,39);
            Path(shine, 3, 41,16, 48,29, 48,39);
            Path(Ink, 10, 32,17, 55,12);
            Path(material, 4, 32,17, 55,12);
            Circle(shine,41,15,4,2);
            if (cabin)
            {
                Rect(accent, 15,33,66,47, tier < 2 ? 11 : 17, 4);
                Rect(Ink, 20,37,56,26,9);
                Rect(Ice, 24,40,22,19,6);
                Rect(Ice, 50,40,22,19,6);
                Path(Snow, 3, 27,52, 36,43);
                Path(Snow, 3, 54,50, 60,44);
                Rect(material, 24,29,48,8,4,3);
                Rect(shine, 24,66,48,4,2);
                Path(Ink, 2, 48,63, 48,79);
                if (tier > 0) Path(shine, 3, 19,42, 19,59, 27,73, 58,73);
            }
            else
            {
                Path(Ink, 7, 15,65, 15,44, 23,30, 71,30, 81,44, 81,65);
                Path(tier > 0 ? shine : material, 3, 15,65, 15,44, 23,30, 71,30, 81,44, 81,65);
                if (tier >= 2)
                {
                    Facet(material, 3, 11,36, 20,24, 72,24, 84,36, 79,40, 16,40);
                    Path(shine, 3, 21,28, 70,28, 75,33);
                }
                Rect(shade, 20,40,56,28,6,3);
                int n = Mathf.Clamp(places, 2, 8);
                float w = 52f / n;
                for (int i=0; i<n; i++)
                {
                    float x = 22 + i*w;
                    Rect(tier < 2 ? material : accent, x,40,w-1,24,6,n > 4 ? 1.6f : 2.4f);
                    Path(shine, n > 4 ? 2 : 3, x+.2f*w,45, x+.75f*w,45);
                    if (tier < 2)
                        Path(shade, 2, x+.16f*w,52, x+.8f*w,52);
                }
                Facet(material,3, 20,61, 76,61, 84,72, 80,79, 16,79, 12,72);
                Rect(accent, 13,65,70,10,4,2.5f);
                Path(Ice,2.5f, 20,68, 74,68);
                Path(Ink,6, 14,59, 81,59);
                Path(tier >= 1 ? shine : Snow,2.5f, 16,59, 79,59);
                Path(Ink,3, 48,60, 48,82, 37,82, 60,82);
                if (tier == 1) Path(shade,4, 22,41, 31,31, 64,31, 73,41);
            }
        }

        void Chalet()
        {
            Rect(material, 19,39,58,40,4,3);
            Rect(shade, 23,49,50,23,3);
            Rect(Ice, 26,51,44,17,3);
            Path(Snow,3, 29,61, 36,54);
            if (tier > 0)
            {
                Path(shine,4, 23,45, 23,74, 73,74, 73,45);
                Path(Ink,3, 48,51, 48,68);
            }
            Rect(shade,57,15,12,22,3,3);
            Rect(Snow,55,13,16,7,3,2);
            Facet(accent,3, 8,43, 48,14, 88,43, 83,50, 48,27, 13,50);
            Path(Snow,6, 12,40, 48,14, 84,40);
            if (tier >=2) Rect(shine,29,36,38,9,4,2);
            if (facility == Facility.Restaurant)
            {
                Circle(Sun,49,47,4,2);
                Circle(Snow,49,67,16,3);
                Rect(material,23,65,50,11,5,3);
                Path(shine,3,29,68,67,68);
            }
            else if (facility == Facility.Rental)
            {
                Path(Ink,9, 61,84, 80,36, 86,34);
                Path(Sun,4, 61,84, 80,36, 86,34);
                Path(Ink,9, 80,84, 59,35, 54,33);
                Path(Red,4, 80,84, 59,35, 54,33);
            }
            else if (facility == Facility.Lessons)
            {
                Path(Ink,4, 48,76, 48,34);
                Facet(Red,2, 48,35, 78,43, 48,51);
                Path(Ink,6, 19,78, 35,57, 45,72, 54,62, 65,78);
                Path(Snow,2.5f, 19,78, 35,57, 45,72, 54,62, 65,78);
            }
            else if (facility == Facility.Pool)
            {
                Rect(Sea,12,61,72,21,8,3);
                Path(Ice,4, 19,69, 26,73, 39,68, 49,73, 59,68, 70,73, 78,69);
                for (int i=0; i<3; i++)
                    Path(Snow,4, 32+i*15,59, 28+i*15,52, 33+i*15,45);
            }
            else
            {
                Rect(Sun,34,53,47,25,5,3);
                Path(Ink,2.5f, 65,55, 65,61, 65,63, 65,76);
                Path(Ink,3, 40,61, 58,61);
                Path(Ink,3, 40,69, 51,69);
            }
        }

        void Parking()
        {
            Path(Ink,5, 66,26, 66,64);
            Rect(Blue,49,10,34,34,7,3);
            if (bus) Rect(Snow,56,20,20,13,3);
            else Path(Snow,5, 61,36, 61,18, 70,18, 74,22, 74,27, 70,29, 61,29);
            Rect(Ink,16,63,13,20,5);
            Rect(Ink,65,63,13,20,5);
            Rect(material, 11,bus ? 30 : 49,72,bus ? 46 : 27,8,3);
            if (bus)
            {
                Rect(Ice,17,36,60,21,5,3);
                Path(Ink,3, 37,36, 37,57);
                Path(Ink,3, 57,36, 57,57);
            }
            else
            {
                Facet(Ice,3, 17,55, 27,34, 62,34, 75,55);
                Path(Snow,3, 26,50, 37,39);
                Path(accent,6, 25,34, 63,34);
            }
            if (tier > 0) Path(shine,4, 17,57, 78,57);
            if (tier >= 2) Rect(shine,26,24,34,7,3,2);
            Circle(Sun,24,64,5,2);
            Circle(Sun,70,64,5,2);
            Rect(shade,35,62,24,7,2);
        }

        void Trail()
        {
            Facet(shine,3, 6,77, 32,30, 45,48, 62,22, 91,77);
            Facet(material,0, 62,27, 63,63, 85,74);
            Facet(Snow,0, 49,47, 62,26, 74,45, 65,40, 59,44, 55,40);
            Path(Snow,9, 58,48, 43,54, 60,64, 32,77);
            Path(accent,4, 58,48, 43,54, 60,64, 32,77);
            Path(Ink,5, 22,69, 22,15);
            Facet(accent,3, 22,16, 48,24, 22,33);
            if (tier > 0) Path(shine,3, 26,22, 36,25);
            if (tier >= 2)
            {
                Path(Ink,4, 74,68, 74,39);
                Facet(accent,2, 74,40, 89,45, 74,51);
            }
        }

        void Surface()
        {
            Rect(material,13,34,12,43,3,3);
            Rect(material,73,17,12,59,3,3);
            Path(Ink,5, 13,36, 80,17);
            Circle(shine,19,34,7,3);
            Circle(shine,79,17,7,3);
            Path(Ink,4, 47,26, 47,55);
            if (facility == Facility.Carpet)
            {
                Path(Ink,18, 12,76, 80,55);
                Path(Red,12, 12,76, 80,55);
                for (int i=0; i<5; i++) Path(Snow,3, 21+12*i,68-3.7f*i, 24+12*i,76-3.7f*i);
            }
            else if (facility == Facility.Rope)
            {
                Path(Ink,9, 18,68, 77,51);
                Path(Sun,4, 18,68, 77,51);
            }
            else
            {
                Path(Ink,12, 32,63, 62,55);
                Path(accent,6, 32,63, 62,55);
            }
            if (tier > 0) Path(shine,3, 19,47, 19,60);
            if (tier >= 2) Path(shine,3, 79,31, 79,43);
        }

        void Slope()
        {
            if (facility == Facility.Luge)
            {
                Path(Ink,8, 12,74, 73,69, 83,61, 80,54);
                Path(shine,3, 12,74, 73,69, 83,61, 80,54);
                Path(Ink,7, 26,73, 26,51, 65,48, 65,69);
                Facet(material,3, 9,40, 70,34, 78,48, 18,56);
                Path(accent,5, 17,43, 68,38);
                if (tier > 0) Path(shine,3, 25,51, 71,45);
                if (tier >= 2) Path(Ink,5, 16,43, 12,24, 18,23);
            }
            else
            {
                Facet(material,3, 7,76, 24,65, 41,40, 47,39, 52,76);
                Path(Snow,7, 10,72, 24,62, 40,38);
                Path(Ink,13, 30,32, 38,35, 75,17, 79,10);
                Path(accent,7, 30,32, 38,35, 75,17, 79,10);
                if (tier > 0) Path(shine,4, 16,72, 44,71);
                if (tier >= 2) Path(Ink,4, 57,64, 60,54, 86,44, 85,54);
            }
        }
    }
}
