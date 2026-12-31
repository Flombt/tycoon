using UnityEngine;
using UnityEngine.UIElements;

namespace Tycoon.Commerce
{
    // Vector enamel icons. All dimensions below use a 48-unit drawing space.
    sealed class TradeArt : VisualElement
    {
        public string Kind { get; private set; }
        public void Set(string symbol) { if (Kind == symbol) return; Kind = symbol; MarkDirtyRepaint(); }
        public TradeArt(string symbol, float size)
        {
            Kind = symbol;
            style.width = style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }
        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float k = contentRect.width / 48;
            Color C(uint c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            Vector2 V(float x,float y) => new Vector2(x*k,y*k);
            void Poly(uint c,params float[] a)
            {
                p.fillColor=C(c); p.BeginPath(); p.MoveTo(V(a[0],a[1]));
                for (int i=2;i<a.Length;i+=2) p.LineTo(V(a[i],a[i+1]));
                p.ClosePath(); p.Fill();
            }
            void Bar(uint c,float x,float y,float a,float b,float w)
            {
                p.lineCap=LineCap.Round; p.lineWidth=w*k; p.strokeColor=C(c);
                p.BeginPath(); p.MoveTo(V(x,y)); p.LineTo(V(a,b)); p.Stroke();
            }
            void Dot(uint c,float x,float y,float r)
            {
                p.fillColor=C(c);p.BeginPath();
                p.Arc(V(x,y),r*k,new Angle(0,AngleUnit.Degree),new Angle(360,AngleUnit.Degree));
                p.ClosePath();p.Fill();
            }
            const uint navy=0x143756, white=0xFFFFFF, gold=0xFFBB23, ice=0xB7EDFF, teal=0x078C8B;
            switch(Kind)
            {
                case "gem":
                    // A cushion-cut glacial crystal. The broad table and glint survive at 20 px.
                    Poly(0x063F72,1,18,8,7,28,2,41,7,47,19,43,32,28,46,16,43,3,31);
                    Poly(0x0062C6,4,18,10,9,28,5,39,9,44,19,40,30,27,43,17,40,6,30);
                    Poly(0x00A9EC,4,18,22,18,17,40,6,30);
                    Poly(0x2F64EF,17,40,18,30,35,27,27,43);
                    Poly(0x199DF9,26,43,33,26,40,30);
                    Poly(0x83EFFF,4,18,10,9,28,5,39,9,29,18,12,22);
                    Poly(0x00D6E4,29,5,39,9,44,19,33,26,28,18);
                    Poly(0x91FFFF,31,15,39,9,44,19);
                    Poly(0x01ACE4,9,20,16,12,30,9,38,18,34,27,19,34,10,28);
                    Poly(0x12E5ED,10,19,16,12,30,9,37,18,32,26,19,32,11,27);
                    Poly(0x58FCEE,10,19,16,12,30,9,16,30,11,27);
                    Poly(0xBFFFFF,10,19,16,12,24,10,11,25);
                    Poly(0x5CFFFF,19,32,32,26,37,18,34,28);
                    Poly(0xCCFFFF,6,24,12,31,17,40,6,30);
                    Poly(white,15,4,17,12,24,14,17,16,15,24,13,16,6,14,13,12);
                    Dot(white,31,15,2.4f);
                    break;
                case "cash":
                    for(int i=0;i<3;i++)
                    {
                        float x=i==2?29:19,y=35-i*10;
                        Bar(0xAB5515,x-11,y+2,x+10,y+2,11);
                        Bar(gold,x-11,y,x+10,y,10);
                        Bar(0xFFF397,x-10,y-2,x+10,y-2,3);
                    }
                    Dot(0xC27019,14,19,12); Dot(gold,14,18,11); Dot(0xF59917,14,18,8);
                    Poly(0xFFF2A2,7,21,13,13,16,17,18,15,22,21);break;
                case "gift":
                    Bar(navy,15,10,24,17,12);Bar(navy,33,10,24,17,12);
                    Bar(0xFF6754,15,10,24,17,7);Bar(0xFF6754,33,10,24,17,7);
                    Poly(navy,4,16,44,16,44,26,42,26,42,43,6,43,6,26,4,26);
                    Poly(gold,8,23,40,23,40,40,8,40);
                    Poly(0xFFF093,6,18,42,18,42,24,6,24);
                    Bar(0xDE8613,9,26,39,26,2);Poly(0xF45A4A,20,17,28,17,28,40,20,40);break;
                case "time":
                    Dot(navy,24,26,20); Dot(ice,24,25,17); Dot(white,24,25,14);
                    Bar(navy,21,4,27,4,5); Bar(navy,24,14,24,25,3.8f);Bar(teal,24,25,33,30,3.8f);
                    Dot(gold,24,25,3); break;
                case "bus":
                    Bar(navy,11,34,11,41,7); Bar(navy,37,34,37,41,7);
                    Bar(navy,15,13,33,13,20); Bar(navy,10,31,38,31,12);
                    Poly(gold,7,11,41,11,41,35,7,35); Bar(gold,13,10,35,10,11);
                    Poly(navy,9,13,39,13,39,26,9,26); Poly(ice,11,15,37,15,37,23,11,23);
                    Poly(white,17,15,23,15,17,23,11,23);Bar(navy,18,9,30,9,3);
                    Dot(white,12,31,2.4f);Dot(white,36,31,2.4f);Bar(navy,21,31,27,31,3);
                    break;
                case "flight":
                    Bar(navy,10,39,32,39,2.8f);Bar(navy,15,33,15,38,3);Bar(navy,27,33,27,38,3);
                    Bar(navy,20,10,20,17,3);Bar(navy,4,10,37,10,3);
                    Poly(0xE96034,25,22,42,18,42,13,46,13,45,24,26,29);
                    Bar(navy,13,26,24,26,20);Bar(gold,13,25,24,25,17);
                    Poly(navy,5,26,11,17,20,17,20,27);Poly(ice,8,24,12,19,18,19,18,24);
                    Bar(white,10,31,28,31,2.5f);Dot(navy,43,20,4); Dot(white,43,20,1.7f);
                    break;
                case "float":
                    Dot(navy,24,24,21); Dot(0xF86942,24,24,19);
                    Bar(white,24,8,24,40,9); Bar(white,8,24,40,24,9);
                    Dot(navy,24,24,11); Dot(0x80DFEB,24,24,9); break;
                case "flower":
                    Bar(navy,24,16,24,43,6); Bar(0x20A668,24,17,24,42,3);
                    Poly(0x078D64,24,41,26,32,41,29,39,36);Poly(0x39C987,23,38,10,37,5,29,17,30);
                    Dot(0x8B3476,24,15,14);
                    Dot(0xFC76AC,24,8,7); Dot(0xF65491,15,15,7);
                    Dot(0xFF9EC7,33,15,7); Dot(0xF83E8D,24,24,7);
                    Dot(gold,24,15,6);Dot(white,22,13,2);break;
                case "harvest":
                    Bar(navy,19,15,26,4,4);Poly(0x007759,23,9,29,3,41,3,36,9,30,11);
                    Dot(navy,16,26,14);Dot(navy,32,26,14);Dot(navy,24,31,14);
                    Dot(0xF24D3B,16,26,12);Dot(0xE23737,32,26,12);Dot(0xE23737,24,32,11);
                    Bar(0xFFAB75,9,25,14,19,4);break;
                case "climb":
                    Poly(navy,1,39,15,10,21,18,30,4,47,39);Poly(ice,19,25,30,6,40,25,30,19,26,24,23,20);
                    Bar(gold,17,34,31,34,4);break;
                case "fair":
                    Poly(navy,5,22,24,7,43,22,41,40,7,40);Poly(white,7,23,41,23,41,38,7,38);
                    Poly(0xE45656,1,23,24,8,47,23);Poly(white,12,23,24,8,36,23);Poly(gold,18,23,24,8,30,23);
                    Poly(0xE45656,8,23,15,23,15,38,8,38);Poly(0xE45656,33,23,40,23,40,38,33,38);
                    Bar(navy,24,30,24,38,8);Poly(gold,23,9,23,1,36,4);break;
                case "play":Poly(white,13,6,42,24,13,42);break;
                case "close":Bar(navy,11,11,37,37,5);Bar(navy,37,11,11,37,5);break;
                case "star":
                default:
                    Dot(navy,24,24,21);Dot(gold,24,23,18);Dot(0xEE941C,24,23,14);
                    Poly(0xFFFAAD,24,9,28,19,39,19,30,25,33,36,24,29,15,36,18,25,9,19,20,19);break;
            }
        }
    }
}
