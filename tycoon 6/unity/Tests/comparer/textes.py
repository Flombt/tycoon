# Place et largeur de chaque texte, web contre Unity :  python3 textes.py <dossier web> <dossier unity> [seuil en px]
import sys,glob,os
a,b=sys.argv[1:3];seuil=float(sys.argv[3]) if len(sys.argv)>3 else 1.0
for f in sorted(glob.glob(a+'/*.txt')):
    n=os.path.basename(f);W=[l.rstrip('\n').split('\t') for l in open(f)];U=[l.rstrip('\n').split('\t') for l in open(b+'/'+n)]
    k=lambda s:s.replace('\u00a0',' ').replace('\u202f',' ').strip()
    u=list(U);mx=0;pb=[]
    for w in W:
        q=next((x for x in u if k(x[0])==k(w[0])),None)
        if not q:pb.append(('ABSENT',w[0]));continue
        u.remove(q);x,y,l,h=map(float,w[1:5]);X,Y,L,H,M=map(float,q[1:]);dx=min(abs(X-x),abs(X+L/2-x-l/2),abs(X+L-x-l));dy=(Y+H/2)-(y+h/2);dl=M-l;mx=max(mx,dx,abs(dy))
        if dx>seuil or abs(dy)>seuil or abs(dl)>seuil:pb.append((w[0],f'dx {dx:.1f} dy {dy:.1f} dlargeur {dl:.1f} (web {l:.1f}x{h:.0f}, {w[5]})'))
    print(n,len(W),'textes, écart max',round(mx,1),'; en trop :',[x[0] for x in u]);[print('    ',*p) for p in pb[:14]]
