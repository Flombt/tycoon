using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    internal enum HudSymbol
    {
        Peaks, Pencil, Coin, Infinity, Bonus, Music, Minus, Close, Settings, Locate, Book,
        Tracks, Lift, Orange, Cabin, Ticket, Car, Chalet, Coat, Sparkles, Check, Lock,
        Blue, Red, Black, Audio, Motion, Back, Hand,
        Timer, Fare, Bumps, Slalom, Seats, Stall, Counter, Plus, Office, Rescue, School,
        People, Barrier, Skis, Board, Type, BusStop, Shuttle, SchoolBus, Meal, Statistics, Stands, RedCabin, Coach, Pool, Heat, Spruce, Carpet, Rope, Tow, Sled, Snowpark
    }

    /// Pictogrammes du domaine, dessinés dans un carré de 48 unités.
    internal sealed class HudIcon : VisualElement
    {
        readonly HudSymbol symbol;
        Color ink, highlight;
        bool inverted;
        Painter2D pen;
        float unit;
        static readonly Color Navy = RGB(0x17354a), Ivory = RGB(0xfffbef), Pine = RGB(0x176449),
            Gold = RGB(0xffbf34), Amber = RGB(0xdb7618), Ice = RGB(0x94e6dc), Teal = RGB(0x1aa3a3);

        public static Color32 RGB(int hex, byte alpha = 255) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, alpha);

        public HudIcon(HudSymbol symbol, float size, bool light = false)
        {
            this.symbol = symbol;
            inverted = light;
            ink = light ? Ivory : Navy;
            highlight = light ? Ice : Teal;
            style.width = style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Inverted(bool value)
        {
            if (value == inverted) return;
            inverted = value;
            ink = value ? Ivory : Navy;
            highlight = value ? Ice : Teal;
            MarkDirtyRepaint();
        }

        public void SetAccent(Color accent) { highlight = accent; MarkDirtyRepaint(); }

        Vector2 V(float x, float y) => new Vector2(x * unit, y * unit);
        void Stroke(Color color, float size)
        {
            pen.lineWidth = size * unit;
            pen.strokeColor = color;
            pen.Stroke();
        }
        void Fill(Color color)
        {
            pen.fillColor = color;
            pen.Fill();
        }
        void Begin(float x, float y)
        {
            pen.BeginPath();
            pen.MoveTo(V(x, y));
        }
        void Line(Color color, float size, params float[] points)
        {
            Begin(points[0], points[1]);
            for (int i = 2; i < points.Length; i += 2) pen.LineTo(V(points[i], points[i+1]));
            Stroke(color, size);
        }
        void Poly(Color color, params float[] points)
        {
            Begin(points[0], points[1]);
            for (int i = 2; i < points.Length; i += 2) pen.LineTo(V(points[i], points[i+1]));
            pen.ClosePath();
            Fill(color);
        }
        void Dot(Color color, float x, float y, float radius)
        {
            pen.BeginPath();
            pen.Arc(V(x, y), radius * unit, 0, 360);
            pen.ClosePath();
            Fill(color);
        }
        void Box(Color color, float x, float y, float w, float h, float r)
        {
            Begin(x + r, y);
            pen.LineTo(V(x + w - r, y));
            pen.QuadraticCurveTo(V(x + w, y), V(x + w, y + r));
            pen.LineTo(V(x + w, y + h - r));
            pen.QuadraticCurveTo(V(x + w, y + h), V(x + w - r, y + h));
            pen.LineTo(V(x + r, y + h));
            pen.QuadraticCurveTo(V(x, y + h), V(x, y + h - r));
            pen.LineTo(V(x, y + r));
            pen.QuadraticCurveTo(V(x, y), V(x + r, y));
            pen.ClosePath();
            Fill(color);
        }

        void Draw(MeshGenerationContext ctx)
        {
            unit = Mathf.Min(contentRect.width, contentRect.height) / 48;
            if (!(unit > 0)) return;
            pen = ctx.painter2D;
            pen.lineCap = LineCap.Round;
            pen.lineJoin = LineJoin.Round;
            switch (symbol)
            {
                case HudSymbol.Statistics:
                    Box(RGB(0x259bd6), 5, 24, 10, 19, 3);
                    Box(RGB(0x0fa38b), 19, 15, 10, 28, 3);
                    Box(RGB(0xf39234), 33, 5, 10, 38, 3);
                    break;
                case HudSymbol.BusStop:
                    // Le totem bleu à casquette d'or et les deux montants du quai.
                    Box(ink, 12,25,5,21,2);
                    Box(ink, 31,25,5,21,2);
                    Box(ink, 5,4,38,33,6);
                    Box(RGB(0x146eaa), 8,7,32,27,4);
                    Box(Gold, 10,2,28,5,2);
                    Box(Ivory, 13,11,22,18,4);
                    Box(ink, 16,15,16,7,2);
                    Dot(ink,18,25,1.8f); Dot(ink,30,25,1.8f);
                    Box(Ivory,15,27,4,5,1.5f); Box(Ivory,29,27,4,5,1.5f);
                    break;
                case HudSymbol.Meal:
                    Dot(ink, 24, 24, 13);
                    Dot(Ivory, 24, 24, 10.5f);
                    Dot(highlight, 24, 24, 7.5f);
                    Line(ink, 3, 6, 8, 6, 40);
                    Line(ink, 2.5f, 2, 8, 2, 18, 6, 21, 10, 18, 10, 8);
                    Box(ink, 41, 18, 3, 23, 1);
                    Box(ink, 39, 7, 7, 17, 3);
                    break;
                case HudSymbol.Shuttle:
                case HudSymbol.SchoolBus:
                    bool school = symbol == HudSymbol.SchoolBus;
                    Color coach = school ? RGB(0xffc438) : RGB(0x37b7eb);
                    Box(ink,9,36,8,10,3); Box(ink,31,36,8,10,3);
                    Box(ink,2,15,6,12,2); Box(ink,40,15,6,12,2);
                    Box(ink,6,4,36,38,7);
                    Box(coach,9,7,30,32,5);
                    Box(ink,14,7,20,5,2);
                    Line(Ivory,1.5f,19,9.5f,29,9.5f);
                    Box(ink,10,14,28,14,3);
                    if (school)
                    {
                        Dot(RGB(0xe3542e),11,9,2); Dot(RGB(0xe3542e),37,9,2);
                        Line(coach,2.4f,24,14,24,27);
                        Dot(ink,14,33,3.8f); Dot(ink,34,33,3.8f);
                        Dot(Ivory,14,33,2.1f); Dot(Ivory,34,33,2.1f);
                        Box(ink,19,31,10,5,1);
                    }
                    else
                    {
                        Poly(RGB(0x28608a),12,16,35,16,26,26,12,26);
                        Line(Ice,2.2f,14,25,21,17);
                        Box(Ivory,10,31,8,4,1.8f); Box(Ivory,30,31,8,4,1.8f);
                        Poly(ink,19,32,29,32,27,36,21,36);
                    }
                    break;
                case HudSymbol.Stands:
                    Poly(RGB(0xc74577), 4,41, 4,33, 16,33, 16,25, 28,25, 28,17, 44,17, 44,41);
                    Stroke(ink, 3);
                    Dot(ink, 10,24,6.5f); Dot(Gold, 10,24,3.5f);
                    Dot(ink, 22,16,6.5f); Dot(RGB(0x298ded), 22,16,3.5f);
                    Dot(ink, 36,8,6.5f); Dot(RGB(0x37c38a), 36,8,3.5f);
                    break;
                case HudSymbol.People:
                    Dot(ink, 15,13,9);
                    Dot(highlight, 15,13,5);
                    Dot(ink, 33,17,7);
                    Dot(Gold, 33,17,3.8f);
                    Box(ink, 22,26,23,17,7);
                    Box(Gold, 27,30,14,9,3);
                    Box(ink, 2,24,27,19,7);
                    Box(highlight, 6,28,19,11,3);
                    break;
                case HudSymbol.Coach:
                    Line(Navy, 4, 4,43, 21,3); Line(Navy, 4, 30,45, 44,13);
                    Line(Ice, 2, 4,43, 21,3); Line(Gold, 2, 30,45, 44,13);
                    Box(Navy, 12,24,24,22,6); Box(RGB(0xd7263d), 15,28,18,14,4);
                    Line(Ivory, 2, 24,28, 24,44); Line(Ivory, 2, 17,34, 21,34);
                    Dot(Navy, 24,15,12); Dot(RGB(0xefb58e), 24,16,9);
                    Box(Navy, 13,12,22,7,3); Box(Ice, 16,13,16,4,2);
                    Poly(RGB(0xd7263d), 13,10, 15,6, 24,2, 33,6, 35,10);
                    break;
                case HudSymbol.Spruce:
                    Line(Navy,3, 5,42, 5,13, 43,6, 43,42);
                    Line(Navy,3, 23,10, 23,34);
                    Box(Navy, 13,27,22,12,4); Box(Gold, 16,30,16,6,2);
                    Dot(Navy,5,12,4); Dot(Gold,5,12,2); Dot(Navy,43,6,4); Dot(Gold,43,6,2);
                    Line(RGB(0x1aa3a3),3, 2,43, 46,43);
                    break;
                case HudSymbol.Carpet:
                    Poly(Navy, 4,37, 29,7, 44,12, 19,43);
                    Poly(RGB(0x579dbe), 8,35, 29,11, 40,15, 19,39);
                    for(int i=0;i<5;i++) Line(Ivory,2, 12+i*4,32-i*4, 21+i*4,35-i*4);
                    Line(Navy,3, 5,37, 20,43, 45,13);
                    break;
                case HudSymbol.Rope:
                    Line(Navy,4, 6,43, 6,10, 42,18, 42,43);
                    Dot(Navy,6,10,6); Dot(Gold,6,10,3); Dot(Navy,42,18,6); Dot(Gold,42,18,3);
                    Line(RGB(0x176449),3, 6,10, 42,18); Line(RGB(0x176449),3, 6,16, 42,24);
                    Line(Navy,2, 19,19, 19,27, 24,27); Line(Navy,2, 32,22, 32,32, 37,32);
                    break;
                case HudSymbol.Tow:
                    Line(Navy,4, 4,14, 44,5); Line(Navy,4, 24,10, 24,35);
                    Box(Navy,17,5,14,9,3); Box(Gold,19,7,10,5,2);
                    Line(Navy,5, 11,35, 37,35); Line(RGB(0xf39234),2, 11,35, 37,35);
                    break;
                case HudSymbol.Sled:
                    Line(Navy,4, 3,35, 14,40, 35,40, 44,30);
                    Line(Navy,3, 13,24, 15,36); Line(Navy,3, 32,22, 32,37);
                    Box(Navy, 5,8,36,19,6); Box(RGB(0xe3542e),8,11,30,13,4);
                    Line(Ivory,2, 14,14, 33,14);
                    break;
                case HudSymbol.Snowpark:
                    Poly(Navy, 3,41, 3,15, 14,28, 26,30, 40,10, 40,41);
                    Poly(RGB(0xbde9ef), 7,37, 7,24, 14,32, 28,34, 37,19, 37,37);
                    Line(RGB(0xe3542e),3, 25,8, 41,19); Dot(Gold,31,9,5);
                    break;
                case HudSymbol.Pool:
                    Line(ink, 4, 14,4, 11,9, 16,13, 13,18);
                    Line(ink, 4, 25,4, 22,9, 27,13, 24,18);
                    Line(ink, 4, 36,4, 33,9, 38,13, 35,18);
                    Box(ink, 2,22,44,22,8);
                    Box(highlight, 6,26,36,14,5);
                    Line(Ivory, 3, 9,32, 14,29, 20,33, 26,29, 32,33, 39,29);
                    break;
                case HudSymbol.Heat:
                    Line(ink, 13, 20,9, 20,30);
                    Dot(ink, 20,35,10.5f);
                    Line(Ivory, 7, 20,9, 20,30);
                    Dot(RGB(0xe94e54), 20,35,6.5f);
                    Line(RGB(0xe94e54), 4, 20,17, 20,33);
                    Line(ink, 3.4f, 32,10, 40,10);
                    Line(ink, 3.4f, 32,18, 37,18);
                    Line(ink, 3.4f, 32,26, 40,26);
                    break;
                case HudSymbol.Barrier:
                    Box(ink, 5,22,12,22,4);
                    Box(Gold, 9,25,4,16,2);
                    Box(ink, 2,10,44,16,5);
                    Box(Ivory, 5,13,38,10,2);
                    for (int i = 0; i < 3; i++)
                    {
                        int x = 7 + 12 * i;
                        Poly(RGB(0xf9654c), x,23, x+5,13, x+11,13, x+6,23);
                    }
                    break;
                case HudSymbol.Skis:
                    for (int i = 0; i < 2; i++)
                    {
                        int x = i == 0 ? 14 : 31;
                        Box(ink, x-7,1,14,46,7);
                        Box(i == 0 ? highlight : Gold, x-4,5,8,39,4);
                        Box(ink, x-5,20,10,10,3);
                        Box(Ivory, x-2,22,4,5,2);
                        Line(Ivory,2, x-3,16, x+3,11);
                    }
                    break;
                case HudSymbol.Board:
                    Box(ink, 11,1,26,46,13);
                    Box(Gold, 15,5,18,38,9);
                    Poly(highlight, 15,16, 33,8, 33,31, 15,39);
                    Line(ink,5, 19,14, 29,18);
                    Line(ink,5, 19,34, 29,30);
                    break;
                case HudSymbol.Type:
                    Line(ink,4, 3,38, 15,8, 27,38); Line(ink,4, 9,28, 21,28);
                    Line(highlight,4, 27,38, 35,19, 43,38); Line(highlight,4, 31,32, 39,32);
                    break;
                case HudSymbol.Timer:
                    Line(ink, 4, 17,5, 29,5);
                    Line(ink, 4, 23,6, 23,12);
                    Line(ink, 4, 36,15, 41,10);
                    Begin(23,11);
                    pen.Arc(V(23,27), 16*unit, -90, 270);
                    Stroke(ink,4);
                    Line(ink, 4, 23,27, 30,19);
                    Dot(highlight,23,27,4);
                    break;
                case HudSymbol.Fare:
                    Box(ink, 5,13,38,27,6);
                    Box(highlight, 8,16,32,21,4);
                    Box(ink, 25,21,19,12,4);
                    Dot(Gold,31,27,3);
                    Line(ink, 4, 8,14, 30,6, 34,13);
                    break;
                case HudSymbol.Bumps:
                    Begin(3,34);
                    pen.QuadraticCurveTo(V(9,17),V(16,28));
                    pen.QuadraticCurveTo(V(23,5),V(31,28));
                    pen.QuadraticCurveTo(V(38,17),V(45,34));
                    Stroke(ink, 4);
                    Line(highlight, 4, 7,39, 41,39);
                    break;
                case HudSymbol.Slalom:
                    Line(ink, 4, 8,39, 11,8);
                    Line(ink, 4, 34,31, 37,4);
                    Poly(highlight, 12,9, 26,14, 11,19);
                    Poly(Gold, 37,4, 46,9, 37,14);
                    Begin(17,42);
                    pen.BezierCurveTo(V(43,39), V(12,30), V(28,21));
                    Stroke(ink,3.8f);
                    break;
                case HudSymbol.Seats:
                    Box(ink, 7,7,15,21,5);
                    Box(ink, 26,7,15,21,5);
                    Box(highlight, 3,30,42,7,2);
                    Line(ink, 4, 10,39, 10,43);
                    Line(ink, 4, 38,39, 38,43);
                    break;
                case HudSymbol.Stall:
                    Line(ink, 4, 7,6, 7,42, 41,42, 41,6);
                    Begin(19,31);
                    pen.LineTo(V(19,11));
                    pen.LineTo(V(26,11));
                    pen.BezierCurveTo(V(36,11), V(36,24), V(26,24));
                    pen.LineTo(V(20,24));
                    Stroke(ink, 4.5f);
                    break;
                case HudSymbol.Counter:
                    Box(ink, 8,9,32,6,2);
                    Line(ink, 4, 10,18, 10,41, 38,41, 38,18);
                    Dot(highlight,24,21,5);
                    Box(ink, 3,29,42,6,2);
                    break;
                case HudSymbol.Plus:
                    Line(ink,7,6,24,42,24);
                    Line(ink,7,24,6,24,42);
                    break;
                case HudSymbol.Office:
                case HudSymbol.Rescue:
                    bool patrol = symbol == HudSymbol.Rescue;
                    Box(Navy, 7,18,34,26,4);
                    Box(RGB(0x3985b9), 10,19,28,21,2);
                    Poly(Navy, 1,20, 24,3, 47,20, 44,25, 24,10, 4,25);
                    Poly(Ivory, 3,19, 24,4, 45,19, 43,22, 24,9, 5,22);
                    if (patrol)
                    {
                        Box(Ivory, 14,25,20,6,1);
                        Box(Ivory, 21,18,6,20,1);
                    }
                    else
                    {
                        Dot(Gold,24,20,3.5f);
                        Box(Ivory, 21,25,6,11,2);
                        Line(Ivory, 3, 19,36, 29,36);
                    }
                    break;
                case HudSymbol.School:
                    Dot(Pine,24,24,21);
                    Line(Ivory, 4, 13,29, 21,19, 27,26, 34,16);
                    Dot(Gold,35,15,4);
                    break;
                case HudSymbol.Peaks:
                    Dot(Gold, 36, 10, 5);
                    Poly(ink, 1,39, 18,7, 28,24, 34,16, 47,39);
                    Poly(Teal, 1,39, 13,18, 18,25, 22,21, 28,31, 33,25, 46,39);
                    Poly(RGB(0x127481), 1,39, 18,31, 28,39);
                    break;
                case HudSymbol.Pencil:
                    Line(ink, 4.7f, 6,42, 9,30, 32,7, 35,6, 42,13, 41,16, 18,39, 6,42);
                    Line(ink, 4, 27,13, 36,22);
                    break;
                case HudSymbol.Coin:
                    Dot(RGB(0x9b5016), 24,26,21);
                    Dot(RGB(0xf39a09), 24,23,21);
                    Dot(RGB(0xffea8a), 24,22,18.5f);
                    Dot(Gold, 24,22.5f,15.8f);
                    Poly(Amber, 10,30, 21,14, 27,23, 31,18, 39,30);
                    Poly(Ivory, 17,20, 21,14, 25,20, 21,22);
                    Line(Ivory, 2.8f, 12,12, 16,9, 21,7);
                    break;
                case HudSymbol.Infinity:
                    Begin(24,24);
                    pen.BezierCurveTo(V(9,-1), V(-5,33), V(12,34));
                    pen.BezierCurveTo(V(22,35), V(26,13), V(36,14));
                    pen.BezierCurveTo(V(53,15), V(39,49), V(24,24));
                    Stroke(ink, 6.5f);
                    break;
                case HudSymbol.Bonus:
                    Dot(Navy, 29,18,16);
                    Dot(Amber, 29,18,13);
                    Dot(Gold, 29,16,11);
                    Line(Ivory, 2.5f, 27,8, 32,8, 36,11);
                    Dot(Navy, 18,29,17);
                    Dot(Amber, 18,29,14);
                    Dot(RGB(0xffed91), 18,27,13);
                    Dot(Gold, 18,27,10.5f);
                    Poly(Amber, 8,32, 16,21, 21,27, 24,23, 28,32);
                    Poly(Ivory, 13,25, 16,21, 19,25, 16,26);
                    Star(40,34,6);
                    break;
                case HudSymbol.Music:
                    Poly(ink, 13,12, 39,5, 39,14, 13,21);
                    Line(ink,4, 15,16, 15,34);
                    Line(ink,4, 37,12, 37,29);
                    Dot(ink,10,36,8); Dot(ink,32,31,8);
                    Dot(highlight,10,36,4); Dot(Gold,32,31,4);
                    break;
                case HudSymbol.Minus:
                    Line(ink, 5, 8,24, 40,24);
                    break;
                case HudSymbol.Close:
                    Line(ink, 6, 10,10, 38,38);
                    Line(ink, 6, 38,10, 10,38);
                    break;
                case HudSymbol.Settings:
                    for (int i = 0; i < 3; i++)
                    {
                        int y = 10 + 14 * i, x = i == 1 ? 32 : 16;
                        Line(ink, 4.5f, 5,y, 43,y);
                        Dot(ink, x,y,7);
                        Dot(Gold, x,y,3.2f);
                    }
                    break;
                case HudSymbol.Locate:
                    Dot(ink, 24,24,16);
                    Dot(Ivory, 24,24,12);
                    Dot(Teal, 24,24,6);
                    Line(ink, 4, 24,2, 24,10);
                    Line(ink, 4, 24,38, 24,46);
                    Line(ink, 4, 2,24, 10,24);
                    Line(ink, 4, 38,24, 46,24);
                    break;
                case HudSymbol.Book:
                    Box(ink, 8,3,33,42,6);
                    Box(RGB(0xffcc66), 12,7,25,30,3);
                    Line(Ivory, 3, 14,40, 37,40);
                    Line(ink, 4, 5,14, 14,14);
                    Line(ink, 4, 5,28, 14,28);
                    Poly(Navy, 17,29, 24,16, 29,22, 32,18, 36,29);
                    break;
                case HudSymbol.Tracks:
                    Line(ink, 3.8f, 7,39, 7,7, 24,11, 40,7, 40,39, 24,43, 7,39);
                    Line(highlight, 4, 13,31, 21,20, 28,27, 35,17);
                    Dot(Gold, 35,16,4);
                    break;
                case HudSymbol.Lift:
                case HudSymbol.Orange:
                case HudSymbol.RedCabin:
                case HudSymbol.Cabin:
                    Line(Navy, 3.4f, 2,12, 46,4);
                    Line(Navy, 3.8f, 24,8, 24,15, 14,21, 14,36, 35,36, 35,23);
                    Box(Navy, 16,3,15,10,3);
                    Box(Gold, 18.5f,5.5f,10,5,2);
                    bool cabin = symbol == HudSymbol.Cabin || symbol==HudSymbol.RedCabin;
                    Color paint = symbol==HudSymbol.RedCabin?RGB(0xe33d38):cabin ? RGB(0x9664cd) : symbol == HudSymbol.Orange ? RGB(0xf58837) : Teal;
                    Box(Navy, 7,19,34,cabin ? 25 : 20,6);
                    Box(paint, 10,22,28,cabin ? 19 : 14,4);
                    if (cabin) Box(Ice, 12,24,24,11,3);
                    else Line(Navy, 4.5f, 11,41, 37,41);
                    Line(Ivory, 1.8f, 19,23, 19,34);
                    Line(Ivory, 1.8f, 29,23, 29,34);
                    break;
                case HudSymbol.Ticket:
                    Box(Navy, 8,16,32,28,3);
                    Box(RGB(0xdf8139), 12,20,24,12,2);
                    Box(Gold, 14,21,18,11,1);
                    Box(Navy, 5,31,38,7,2);
                    Box(RGB(0xffca7a), 6,32,36,3,1);
                    Poly(Navy, 3,21, 9,6, 39,6, 45,21);
                    Poly(Gold, 6,18, 11,8, 37,8, 42,18);
                    Poly(Ivory, 13,13, 15,8, 26,8, 24,13);
                    break;
                case HudSymbol.Car:
                    Box(Navy, 7,31,8,12,3);
                    Box(Navy, 33,31,8,12,3);
                    Poly(Navy, 5,26, 11,9, 37,9, 43,26);
                    Poly(Ice, 10,23, 14,12, 34,12, 38,23);
                    Box(Navy, 3,21,42,17,5);
                    Box(Teal, 6,23,36,12,4);
                    Box(Ivory, 8,25,8,5,2);
                    Box(Ivory, 32,25,8,5,2);
                    Line(Navy, 3, 20,31, 28,31);
                    break;
                case HudSymbol.Chalet:
                    Box(Navy, 7,19,34,24,3);
                    Box(RGB(0xcf8a50), 10,22,28,18,2);
                    Box(Navy, 16,27,10,14,1);
                    Box(Gold, 29,26,7,8,1);
                    Poly(Navy, 1,20, 24,3, 47,20, 44,25, 24,10, 4,25);
                    Poly(RGB(0xdf5942), 3,20, 24,5, 45,20, 43,22, 24,9, 5,23);
                    Line(Ivory, 3, 6,17, 16,10);
                    break;
                case HudSymbol.Coat:
                    Poly(ink, 19,5, 29,5, 32,10, 39,13, 46,33, 37,37, 34,31, 34,43, 14,43,
                        14,31, 11,37, 2,33, 9,13, 16,10);
                    Poly(highlight, 20,8, 28,8, 31,13, 37,16, 42,31, 38,33, 31,22, 31,40, 17,40, 17,22,
                        10,33, 6,31, 11,16, 17,13);
                    Line(ink, 2, 24,13, 24,40);
                    break;
                case HudSymbol.Sparkles:
                    Star(9,24,8); Star(24,15,10); Star(40,24,7);
                    break;
                case HudSymbol.Check:
                    Line(ink, 5, 6,24, 19,36, 41,10);
                    break;
                case HudSymbol.Lock:
                    Dot(ink, 24,18,13);
                    Dot(inverted ? Navy : Ivory, 24,18,8);
                    Box(ink, 6,20,36,24,5);
                    Dot(Gold, 24,31,4);
                    break;
                case HudSymbol.Blue:
                case HudSymbol.Red:
                case HudSymbol.Black:
                    if (symbol == HudSymbol.Blue) Dot(RGB(0x1168d6), 24,24,21);
                    if (symbol == HudSymbol.Red) Box(RGB(0xdb3937), 5,5,38,38,5);
                    if (symbol == HudSymbol.Black) Poly(RGB(0x233141), 24,1, 47,24, 24,47, 1,24);
                    Line(Ivory, 3.7f, 18,29, 28,19);
                    if (symbol != HudSymbol.Blue) Line(Ivory, 3.7f, 25,32, 33,24);
                    if (symbol == HudSymbol.Black) Line(Ivory, 3.7f, 14,23, 22,15);
                    break;
                case HudSymbol.Audio:
                    Poly(ink, 4,17, 13,17, 25,6, 25,42, 13,31, 4,31);
                    Begin(31,15); pen.QuadraticCurveTo(V(40,24), V(31,33)); Stroke(ink,4);
                    Begin(38,9); pen.QuadraticCurveTo(V(51,24), V(38,39)); Stroke(ink,4);
                    break;
                case HudSymbol.Motion:
                    Line(ink, 4, 4,15, 13,15); Line(ink,4, 7,24, 21,24);
                    Line(ink,4, 2,33, 11,33); Line(ink,4, 25,8, 42,24, 25,40);
                    break;
                case HudSymbol.Back:
                    Line(ink,5, 23,8, 7,24, 23,40);
                    Line(ink,5, 7,24, 42,24);
                    break;
                case HudSymbol.Hand:
                    Dot(Gold, 22,12,10);
                    Line(ink, 6, 11,26, 17,35, 24,40, 33,37, 37,25, 30,21, 23,22, 22,12);
                    break;
            }
            pen = null;
        }

        void Star(float x, float y, float r)
        {
            float t = .31f * r;
            Poly(Gold, x,y-r, x+t,y-t, x+r,y, x+t,y+t, x,y+r, x-t,y+t, x-r,y, x-t,y-t);
        }
    }
}
