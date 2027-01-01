# Original Snowlift artwork. All geometry is drawn, no screenshot manipulated.
from PIL import Image, ImageDraw, ImageFont
from pathlib import Path
import math
ROOT=Path(__file__).resolve().parent
UNITY=ROOT/'Generated'/'Branding'
PLAY=ROOT/'Generated'/'Fiche-Play'; UNITY.mkdir(parents=True,exist_ok=True); PLAY.mkdir(parents=True,exist_ok=True)
FONT=Path('C:/Windows/Fonts')/'bahnschrift.ttf'
S=3

def canvas(w,h,fill=None): return Image.new('RGBA',(w*S,h*S),fill or (0,0,0,0))
def xy(p): return tuple(round(v*S) for v in p)
def poly(d,pts,fill): d.polygon([xy(p) for p in pts],fill=fill)
def line(d,pts,fill,width): d.line([xy(p) for p in pts],fill=fill,width=round(width*S),joint='curve')
def rr(d,box,r,fill,outline=None,width=1): d.rounded_rectangle(xy(box),radius=round(r*S),fill=fill,outline=outline,width=round(width*S))
def el(d,box,fill): d.ellipse(xy(box),fill=fill)
def save(im,path,w,h,alpha=True):
    arr=im.resize((w,h),Image.Resampling.LANCZOS)
    arr=(arr if alpha else arr.convert('RGB')); arr.save(path,optimize=True)
def text(d,point,t,size,fill,anchor='mm'):
    f=ImageFont.truetype(str(FONT),round(size*S)); d.text(xy(point),t,font=f,fill=fill,anchor=anchor,stroke_width=0)
def sky(w,h):
    im=canvas(w,h);d=ImageDraw.Draw(im)
    for i in range(h*S):
        t=i/(h*S-1); c=tuple(round(a*(1-t)+b*t) for a,b in zip((14,78,130),(117,211,217)))
        d.line([(0,i),(w*S,i)],fill=c+(255,))
    return im

def tree(d,x,y,s):
    poly(d,[(x,y-s*.05),(x-s*.06,y+s*.29),(x+s*.06,y+s*.29)],'#76513c')
    for off,m in [(0.20,.95),(0,.74),(-.20,.52)]:
        a=y-s*.75+off*s; b=a+s*.48; wi=s*.35*m
        poly(d,[(x,a),(x-wi,b),(x+wi,b)],'#185e60')
        poly(d,[(x,a),(x,b),(x+wi,b)],'#0e444f')
        poly(d,[(x,a),(x-wi*.52,a+(b-a)*.53),(x-wi*.10,a+(b-a)*.47),(x+wi*.40,a+(b-a)*.62)],'#dceff5')
def terrain(im,w,h):
    d=ImageDraw.Draw(im)
    el(d,(w*.72,h*.10,w*.84,h*.22),'#ffe3b4')
    poly(d,[(0,h*.53),(w*.19,h*.22),(w*.30,h*.32),(w*.46,h*.13),(w*.69,h*.49),(w*.80,h*.24),(w,h*.52),(w,h),(0,h)],'#a5c8e3')
    poly(d,[(w*.19,h*.22),(w*.32,h*.43),(w*.16,h*.37),(w*.08,h*.40)],'#ecfaff')
    poly(d,[(w*.46,h*.13),(w*.69,h*.49),(w*.50,h*.42),(w*.43,h*.34),(w*.37,h*.38)],'#e9f8ff')
    poly(d,[(w*.46,h*.13),(w*.59,h*.43),(w*.50,h*.42),(w*.43,h*.34)],'#bdd9eb')
    poly(d,[(w*.80,h*.24),(w,h*.52),(w*.86,h*.43),(w*.77,h*.37),(w*.70,h*.43)],'#f5fcff')
    poly(d,[(0,h*.63),(w*.20,h*.54),(w*.44,h*.65),(w*.68,h*.55),(w,h*.64),(w,h),(0,h)],'#eff9fc')
    poly(d,[(0,h*.81),(w*.29,h*.70),(w*.58,h*.79),(w*.83,h*.68),(w,h*.78),(w,h),(0,h)],'#c4e3ef')
    for x,y,s in [(w*.05,h*.75,w*.16),(w*.17,h*.77,w*.12),(w*.89,h*.75,w*.19),(w*.97,h*.85,w*.20),(w*.03,h*.96,w*.22),(w*.25,h*.92,w*.10),(w*.80,h*.95,w*.12)]:tree(d,x,y,s)

def gondola(im,cx,cy,s):
    d=ImageDraw.Draw(im); p=lambda x,y:(cx+x*s,cy+y*s); box=lambda a,b,c,e:(cx+a*s,cy+b*s,cx+c*s,cy+e*s)
    # Suspension arm and original, graphic cabin focal mark.
    line(d,[p(-1.04,-.78),p(1.04,-.98)],'#163d59',.10*s)
    line(d,[p(-1.04,-.83),p(1.04,-1.03)],'#b9e8ef',.018*s)
    el(d,box(-.13,-1.00,.15,-.72),'#f8aa41'); el(d,box(-.08,-.95,.10,-.77),'#163d59')
    line(d,[p(0,-.87),p(.05,-.56),p(-.05,-.38)],'#163d59',.11*s)
    rr(d,box(-.61,-.51,.64,.65),.23*s,'#133b57')
    rr(d,box(-.66,-.56,.60,.58),.24*s,'#f9b34c')
    rr(d,box(-.55,-.42,.49,.43),.16*s,'#094c69')
    poly(d,[p(-.53,-.39),p(.42,-.39),p(.44,.07),p(-.50,.07)],'#b7eff2')
    poly(d,[p(-.40,-.39),p(.02,-.39),p(-.16,.07),p(-.50,.07)],'#79c9dd')
    poly(d,[p(.38,-.39),p(.46,-.39),p(.44,.07),p(.19,.07)],'#f5ffff')
    line(d,[p(-.04,-.39),p(-.04,.07)],'#24465c',.06*s)
    poly(d,[p(-.53,.10),p(.46,.10),p(.43,.36),p(.32,.44),p(-.40,.44),p(-.53,.33)],'#068b91')
    poly(d,[p(-.53,.10),p(.46,.10),p(.40,.16),p(-.49,.16)],'#77ede4')
    poly(d,[p(-.33,.33),p(-.10,.19),p(0,.27),p(.17,.17),p(.34,.34),p(.16,.28),p(.0,.37),p(-.10,.29)],'#ecffff')
    line(d,[p(-.35,.49),p(.36,.49)],'#b17035',.035*s)

def mark(im,x,y,s):
    d=ImageDraw.Draw(im)
    poly(d,[(x-s*.87,y+s*.24),(x-s*.39,y-s*.28),(x-s*.13,y-s*.03),(x+s*.29,y-s*.47),(x+s*.88,y+s*.24)],'#e9f8ff')
    poly(d,[(x+s*.29,y-s*.47),(x+s*.88,y+s*.24),(x+s*.37,y+s*.05),(x+s*.27,y-s*.07)],'#73bccf')
    gondola(im,x,y+s*.32,s*.45)

# Full bleed legacy/store icon. Layered adaptive icon has a safe gondola size.
legacy=sky(512,512); terrain(legacy,512,512); gondola(legacy,256,274,145)
save(legacy,UNITY/'IconLegacy.png',512,512,False); save(legacy,PLAY/'Icone-512.png',512,512,False)
# PNG 32 bits pour la fiche Play ; les pixels restent strictement opaques.
with Image.open(PLAY/'Icone-512.png') as store_icon:
    store_icon.convert('RGBA').save(PLAY/'Icone-512-Play-RGBA.png', optimize=True)
background=sky(432,432); terrain(background,432,432); save(background,UNITY/'IconBackground.png',432,432,False)
foreground=canvas(432,432); gondola(foreground,216,222,102); save(foreground,UNITY/'IconForeground.png',432,432)
# Transparent brand mark, readable on dark background; used as Sprite for splash.
logo=canvas(1024,512); mark(logo,512,135,138); d=ImageDraw.Draw(logo)
text(d,(512,325),'SNOWLIFT',112,'#edfaff'); text(d,(512,430),'V A L L E Y',52,'#7be0dc'); save(logo,UNITY/'SplashLogo.png',1024,512)
# Original store feature artwork, no screenshot or simulated UI.
banner=sky(1024,500); terrain(banner,1024,500); gondola(banner,745,275,116)
d=ImageDraw.Draw(banner); rr(d,(47,105,566,410),24,'#163d59'); text(d,(306,194),'SNOWLIFT',73,'#f0fcff'); text(d,(306,266),'V A L L E Y',41,'#81e1e3'); line(d,[(131,307),(480,307)],'#45afb2',2); text(d,(306,350),'VOTRE STATION, VOS SOMMETS',23,'#f5c46e'); save(banner,PLAY/'Banniere-1024x500.png',1024,500,False)
print('Identite originale generee.')