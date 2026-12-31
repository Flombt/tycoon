using UnityEngine;
using UnityEngine.UIElements;
using static MobileTycoon.Park.HudIcon;

namespace MobileTycoon.Park
{
    // Les employés et leur matériel utilisent la même encre que les pictogrammes.
    // Les coordonnées de référence incluent le détourage, dans un carré de 96.
    internal sealed class HudPortrait : VisualElement
    {
        readonly HudSymbol trade;
        int character;
        readonly bool thumbnail;
        bool hiring;
        Painter2D pen;
        float scaleUnit;
        static readonly Color Ink = RGB(0x152752), White = RGB(0xfffdf5), Gold = RGB(0xffc543);

        public HudPortrait(HudSymbol trade, int character = 0, bool thumbnail = false)
        {
            this.trade = trade;
            this.character = character;
            this.thumbnail = thumbnail;
            pickingMode = PickingMode.Ignore;
            AddToClassList(thumbnail ? "portrait" : "hero-art");
            generateVisualContent += Paint;
        }

        public void ShowClerk(int ordinal)
        {
            if (trade != HudSymbol.Ticket || character == ordinal) return;
            character = ordinal;
            MarkDirtyRepaint();
        }

        public void Construction(bool value)
        {
            if (value == hiring) return;
            hiring = value;
            MarkDirtyRepaint();
        }

        void Bonnet(Color wool, Color brim)
        {
            Begin(39,11); To(40,7); To(43,5); To(47,5); To(50,7); To(51,11);
            To(49,15); To(41,15); Shape(White,3);
            Begin(20,29); To(21,23); To(24,18); To(29,14); To(36,12);
            To(44,11); To(52,12); To(59,14); To(64,18); To(67,23); To(68,29);
            Shape(wool,3.7f);
            Begin(20,27); To(31,25); To(44,24); To(57,25); To(68,27);
            To(70,30); To(68,35); To(55,33); To(44,32); To(33,33);
            To(20,35); To(18,30); Shape(brim,3);
            Begin(35,24); To(42,16); To(46,21); To(50,18); To(55,24); Shape(White);
        }

        // Warm places: a cap at the colours of the job, its visor to the side.
        void Cap(Color cloth, Color visor)
        {
            Begin(21,31); To(21,24); To(24,17); To(30,12); To(37,9); To(44,8); To(51,9);
            To(58,12); To(64,17); To(67,24); To(67,31); To(55,29); To(44,28); To(33,29); Shape(cloth,3.7f);
            Dot(White,44,8,2.6f,2);
            Begin(19,30); To(32,27); To(44,26); To(58,27); To(72,30); To(84,35); To(82,39);
            To(70,37); To(56,34); To(44,33); To(32,34); To(20,36); Shape(visor,3);
            HudTheme.Paint(pen, V(44,18.5f), 6.2f * scaleUnit, White);
        }

        // Farm and desert: a straw hat with a ribbon.
        void Straw(Color ribbon)
        {
            Color straw = RGB(0xffd777);
            Begin(25,27); To(27,17); To(32,11); To(40,8); To(48,8); To(56,11); To(61,17); To(63,27); Shape(straw,3.7f);
            Begin(25,28); To(26,21); To(35,19); To(53,19); To(62,21); To(63,28); Shape(ribbon,2.4f);
            Begin(9,32); To(20,27); To(34,25); To(54,25); To(68,27); To(79,32); To(72,36); To(56,34); To(44,33); To(32,34); To(16,36); Shape(straw,3.4f);
        }

        Vector2 V(float x, float y) => new Vector2(scaleUnit * x, scaleUnit * y);

        Vector2 cursor,first;
        void Begin(float x, float y)
        {
            pen.BeginPath();
            pen.MoveTo(cursor=first=V(x, y));
        }
        void To(float x, float y) => pen.LineTo(cursor=V(x, y));
        void Bend(float x, float y, float endX, float endY) 
        {
            Vector2 start=cursor,handle=V(x,y),end=V(endX,endY);
            for(int i=1;i<=5;i++)
            {
                float t=.2f*i;
                pen.LineTo((1-t)*(1-t)*start + 2*t*(1-t)*handle + t*t*end);
            }
            cursor=end;
        }
        void Stroke(Color ink, float width)
        {
            pen.strokeColor = ink;
            pen.lineWidth = scaleUnit * width;
            pen.Stroke();
        }
        void Shape(Color fill, float width = 0)
        {
            if ((cursor-first).sqrMagnitude>.0001f) pen.LineTo(first);
            pen.fillColor = fill;
            pen.Fill();
            if (width > 0) Stroke(Ink, width);
        }
        void Dot(Color fill, float x, float y, float radius, float width = 0)
        {
            pen.BeginPath();
            pen.Arc(V(x, y), radius * scaleUnit, 0, 360);
            pen.fillColor=fill; pen.Fill(); if(width>0) Stroke(Ink,width);
        }
        void Line(Color ink, float width, float x, float y, float endX, float endY)
        {
            Begin(x, y); To(endX, endY); Stroke(ink, width);
        }

        void Paint(MeshGenerationContext ctx)
        {
            scaleUnit = Mathf.Min(contentRect.width, contentRect.height) / 96;
            if (!(scaleUnit > 0)) return;
            pen = ctx.painter2D;
            pen.lineCap = LineCap.Round;
            pen.lineJoin = LineJoin.Round;
            bool ski = trade == HudSymbol.Chalet || trade == HudSymbol.School || trade == HudSymbol.Blue ||
                trade == HudSymbol.Red || trade == HudSymbol.Black;
            bool waiter = trade == HudSymbol.Meal;
            bool parking = trade == HudSymbol.Car;
            bool driver = trade == HudSymbol.BusStop;
            bool lift = trade == HudSymbol.Lift || trade == HudSymbol.Cabin || trade == HudSymbol.Orange;
            bool goggles = ski || lift;
            Color parka = RGB(waiter ? 0xe94e54 : driver ? 0x318bd9 : parking ? 0xf87945 : ski ? 0x13bcb4 : lift ? 0xec5261 : character switch
            {
                1 => 0x37a9ec, 2 => 0xe94e54, 3 => 0x466395, _ => 0x17a9b5
            });
            Color dark = RGB(waiter ? 0x952f3a : driver ? 0x174d8b : parking ? 0xc24630 : ski ? 0x008998 : lift ? 0xc63851 : character switch
            {
                1 => 0x1858c9, 2 => 0xb13653, 3 => 0x243761, _ => 0x087d8d
            });
            // Les bonnets suivent les quatre employés de la scène, dans l'ordre
            // d'ouverture des guichets et non de gauche à droite.
            Color wool = driver ? Gold : trade != HudSymbol.Ticket ? parka : RGB(character switch
            {
                1 => 0x33557e, 2 => 0xffc442, 3 => 0x14acb6, _ => 0xff6261
            });
            Color brim = driver ? RGB(0xe88b26) : trade != HudSymbol.Ticket ? dark : RGB(character switch
            {
                1 => 0x1d385c, 2 => 0xe28c24, 3 => 0x138094, _ => 0xc53553
            });
            Color skin = RGB(character switch { 1 => 0xc77a54, 2 => 0xffc593, 3 => 0x925340, _ => 0xffce9c });
            Color hair = RGB(character switch { 1 => 0x302438, 2 => 0x9d542c, 3 => 0x39263e, _ => 0x6a3641 });
            Dot(RGB(thumbnail ? hiring ? 0xffded0 : 0xa2efd5 : 0xe2f3ff), 48,49,45);

            if (ski && !thumbnail)
            {
                // Une paire de skis en biais derrière l'épaule.
                for (int i = 0; i < 2; i++)
                {
                    float x = 70 + 14 * i;
                    Begin(x-18,77); To(x-5,17); Bend(x+1,3,x+6,17); To(x-6,77);
                    Shape(i == 0 ? Gold : RGB(0xff7764), 3.2f);
                    Line(White, 3.5f, x-4,25, x+3,22);
                    Line(Ink, 2.5f, x-6,33, x+1,30);
                }
            }

            // Col matelassé, passepoils clairs, fermeture éclair et insigne.
            Begin(12,86); To(12,79); Bend(12,67,31,63); To(40,59); To(56,59);
            Bend(78,66,79,79); To(79,86); Bend(47,97,12,86); Shape(parka,4);
            Begin(20,69); To(35,63); To(35,89); To(28,88); To(28,72); Shape(White);
            Begin(58,64); To(68,69); To(63,72); To(63,88); To(57,89); Shape(White);
            Line(Ink,3,44,66,44,90);
            Begin(26,60); To(37,56); To(45,64); To(55,56); To(66,60); To(59,76);
            To(45,69); To(34,76); Shape(dark,3.3f);
            if (thumbnail || ski || lift)
            {
                Begin(50,79); To(55,72); To(62,80); Shape(Gold);
            }
            // Oreilles, joues et cheveux.
            if (character == 1 || character == 3)
                for (int j = 0; j < 4; j++) Dot(hair,j < 2 ? 22 : 66, (j%2) * 9 + 47,8,2.4f);
            Begin(22,35); Bend(16,35,17,43); Bend(17,49,25,49);
            Bend(28,61,44,65); Bend(60,63,64,49); Bend(72,49,72,41);
            Bend(72,35,66,35); To(65,24); To(24,24); Shape(skin,3.6f);
            // Deux mèches indépendantes sous le revers. Les extrémités rondes
            // évitent tout polygone de cheveux reliant les deux tempes.
            Line(Ink, 8.6f, 26,30, 26.5f,37.5f);
            Line(hair, 4.4f, 26,30, 26.5f,37.5f);
            Line(Ink, 8.6f, 63,30, 62.5f,37.5f);
            Line(hair, 4.4f, 63,30, 62.5f,37.5f);
            if (!goggles)
            {
                Begin(30,45); Bend(34,38,38,45); Stroke(Ink,3.7f);
                Begin(50,45); Bend(54,38,58,45); Stroke(Ink,3.7f);
                Line(RGB(0xef896f),2.6f,30,50,34,50);
                Line(RGB(0xef896f),2.6f,54,50,58,50);
            }
            else
            {
                Begin(23,37); Bend(42,33,66,37); To(64,46); Bend(62,53,52,49); To(45,45);
                To(38,49); Bend(27,52,24,44); Shape(RGB(0x4bc9fb),3.7f);
                Line(White,3,31,44,36,39); Line(White,3,53,43,58,38);
            }
            Begin(38,54); Bend(44,59,50,54); Stroke(Ink,3.1f);

            // Bonnet aux couleurs du poste et écusson des deux sommets.
            // Des contours sans sommet final dupliqué. Le tessellateur de
            // Painter2D peut sinon raccorder la dernière courbe à (0, 0).
            if (HudTheme.Snow) Bonnet(wool, brim);
            else if (HudTheme.Straw) Straw(brim);
            else Cap(wool, brim);

            if (!thumbnail && !ski)
            {
                if (waiter)
                {
                    Begin(35,71); To(54,71); To(57,89); To(34,90); Shape(White, 2);
                    Begin(57,73); Bend(60,47,75,47); Bend(90,47,93,73); Shape(Gold,3.8f);
                    Dot(Gold,75,46,4,3);
                    Line(White,4,65,66,69,59);
                    Line(Ink,7,54,75,94,75);
                    Line(White,2.4f,54,75,94,75);
                }
                else if (trade == HudSymbol.Ticket)
                {
                    Begin(58,70); To(64,65); Bend(71,69,72,58); To(80,51); To(94,66);
                    To(86,73); Bend(77,70,78,80); To(71,86); Shape(Gold,3.8f);
                    Line(White,3,69,74,81,63);
                    Line(RGB(0xd5781c),2,64,69,73,78);
                }
                else if (driver)
                {
                    Line(Ink,5,69,72,69,87); Line(Ink,5,84,72,84,87);
                    Begin(61,47); To(91,47); To(91,77); To(61,77);
                    Shape(RGB(0x166aab),3.7f);
                    Begin(63,47); To(90,47); To(90,52); To(63,52); Shape(Gold);
                    Begin(66,56); To(86,56); To(86,71); To(66,71); Shape(White);
                    Line(Ink,4.5f,70,61,82,61);
                    Dot(Ink,70,67,1.7f); Dot(Ink,82,67,1.7f);
                    Line(White,3,69,70,69,73); Line(White,3,83,70,83,73);
                }
                else if (parking)
                {
                    Line(Ink,7,72,61,72,87);
                    Dot(RGB(0x1d71e7),72,60,16,3.2f);
                    Begin(69,69); To(69,53); To(74,53); Bend(83,58,74,62); To(69,62);
                    Stroke(White,3.8f);
                }
                else if (lift)
                {
                    Line(Ink,4,81,47,81,64);
                    Begin(64,60); To(87,60); To(87,83); Bend(76,88,64,83); Shape(RGB(0x35518c),3);
                    Line(Gold,3,69,65,81,65);
                    Line(White,2,70,72,80,72);
                    Line(White,2,70,77,80,77);
                }
            }
            pen = null;
        }
    }

    /// Une étoile par palier acquis, y compris le niveau d’ouverture.
    internal sealed class HudStars : VisualElement
    {
        int count, earned;

        public HudStars()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("rank");
            generateVisualContent += Paint;
        }

        public void Set(int actual, int total)
        {
            if (count == total && earned == actual) return;
            count = total;
            earned = actual;
            style.width = count * 16;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float size = Mathf.Min(16, contentRect.width / count);
            if (!(size > 0) || count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var center = new Vector2((i + .5f) * size, 8);
                p.BeginPath();
                for (int j = 0; j < 10; j++)
                {
                    float angle = Mathf.PI * (.2f * j - .5f);
                    float radius = (j % 2 == 0 ? .50f : .255f) * size;
                    var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    if (j == 0) p.MoveTo(point);
                    else p.LineTo(point);
                }
                p.ClosePath();
                p.fillColor = RGB(i < earned ? 0xffb726 : 0xb4bee4);
                p.Fill();
            }
        }
    }
}
