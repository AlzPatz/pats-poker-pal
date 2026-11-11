# Faithful Python port of legacy PokerHandRanker.cs table construction (rank tables keyed by prime product)
P=[0,0,2,3,5,7,11,13,17,19,23,29,31,37,41]
def build():
    ns={}; fl={}; canon={}  # canon: rank -> sorted values (for naming check)
    def setr(t,key,r,vals,force=False):
        if force or key not in t:
            t[key]=r; canon.setdefault(r,vals)
    ci=0
    for i in range(2,15):
        ci+=1; cj=0
        for j in range(2,15):
            if i!=j:
                cj+=1; setr(ns,P[i]**4*P[j],10+(157-((ci-1)*12+cj)),(i,i,i,i,j),True)
    ci=0
    for i in range(2,15):
        ci+=1; cj=0
        for j in range(2,15):
            if i!=j:
                cj+=1; setr(ns,P[i]**3*P[j]**2,166+(157-((ci-1)*12+cj)),(i,i,i,j,j))
    for i in range(1,10):
        s=1
        for j in range(5): s*=P[15-i-j]
        setr(ns,s,i+1599,tuple(15-i-j for j in range(5)))
    setr(ns,P[14]*P[2]*P[3]*P[4]*P[5],1609,(5,4,3,2,14))
    tc=0
    for c in range(14,1,-1):
        for i in range(14,2,-1):
            if i==c: continue
            for j in range(i-1,1,-1):
                s=P[c]**3*P[i]*P[j]
                if c==j or i==j or s in ns: continue
                tc+=1; setr(ns,s,1609+tc,(c,c,c,i,j))
    tc=0
    for c1 in range(14,2,-1):
        for c2 in range(c1-1,1,-1):
            for i in range(14,1,-1):
                s=P[c1]**2*P[c2]**2*P[i]
                if c1==i or c2==i or s in ns: continue
                tc+=1; setr(ns,s,2467+tc,(c1,c1,c2,c2,i))
    tc=0
    for c in range(14,1,-1):
        for c1 in range(14,3,-1):
            if c==c1: continue
            for c2 in range(c1-1,2,-1):
                if c==c2: continue
                for c3 in range(c2-1,1,-1):
                    s=P[c]**2*P[c1]*P[c2]*P[c3]
                    if c!=c3 and s not in ns:
                        tc+=1; setr(ns,s,3325+tc,(c,c,c1,c2,c3))
    def highs(t,off,canonoff):
        tc=0
        for c1 in range(14,5,-1):
         for c2 in range(c1-1,4,-1):
          for c3 in range(c2-1,3,-1):
           for c4 in range(c3-1,2,-1):
            for c5 in range(c4-1,1,-1):
                s=P[c1]*P[c2]*P[c3]*P[c4]*P[c5]
                if s not in t:
                    tc+=1; t[s]=off+tc; canon.setdefault(off+tc,(c1,c2,c3,c4,c5,canonoff))
        return tc
    n=highs(ns,6185,'h')
    for i in range(1,10):
        s=1
        for j in range(5): s*=P[15-i-j]
        fl[s]=i; canon[i]=tuple(15-i-j for j in range(5))+('sf',)
    fl[P[14]*P[2]*P[3]*P[4]*P[5]]=10; canon[10]=(5,4,3,2,14,'sf')
    m=highs(fl,322,'f')
    return ns,fl,canon,n,m
def rank5(cards,ns,fl):
    s=1
    for v,_ in cards: s*=P[v]
    if len({x for _,x in cards})==1: return fl[s]
    return ns[s]
from itertools import combinations
def rank7(cards,ns,fl):
    return min(rank5(c,ns,fl) for c in combinations(cards,5))
