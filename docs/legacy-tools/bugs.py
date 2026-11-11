import sys, random; sys.path.insert(0,'.')
from ranker import *
ns,fl,canon,_,_=build()
names={int(l.split('\t')[0]):l.rstrip('\n').split('\t')[1] for l in open('names.tsv')}
S={'s':0,'h':1,'c':2,'d':3}; R={'2':2,'3':3,'4':4,'5':5,'6':6,'7':7,'8':8,'9':9,'T':10,'J':11,'Q':12,'K':13,'A':14}
def cs(t): return [(R[x[0]],S[x[1]]) for x in t.split()]
# 1. river most-likely loop k<7263
h=cs('Jh Td 8c 6s 5h 3d 2c'); r=rank7(h,ns,fl); print('river J-T-8-6-5 high:',r,names[r],'-> >7262 so legacy shows Unrecognized' if r>7262 else '')
# 2. accomplice miscount: player ties best opp, accomplice strictly better
board=cs('2c 7d 9h Js Kd'); P=cs('Ah 3c'); A=cs('Kh Kc'); O=cs('As 4d')
pr,ar,orr=(rank7(x+board,ns,fl) for x in (P,A,O)); print('accomplice case ranks P,A,O:',pr,ar,orr, names[pr],names[ar],names[orr])
# 3. wheel / flush vs straight / kicker / split checks
for t in ['Ah 2c 3d 4s 5h Kc Qd','6h 2c 3d 4s 5h Kc Qd','Ah 2h 3h 4h 5h Kc Qd','As Ks Qs Js Ts 9s 8s','2h 5h 9h Jh Kh Ts Qd']:
    r=rank7(cs(t),ns,fl); print(t,'->',r,names[r].strip())
b=cs('Ad Kc 8h 7s 2d')
a=rank7(cs('Qh 3c')+b,ns,fl); c=rank7(cs('Qs 4c')+b,ns,fl); print('kicker tie (Q3 vs Q4 on AK872, both play AKQ87):',a,c, 'split' if a==c else '')
a=rank7(cs('Qh Jc')+b,ns,fl); c=rank7(cs('Qs Tc')+b,ns,fl); print('kicker J vs T:',a,c)
# 4. SINGLE-mode replica: AA vs 1 random opp, preflop
def sim(hole,nopp,n,seed=1):
    rnd=random.Random(seed); deck=[(v,s) for v in range(2,15) for s in range(4) if (v,s) not in hole]
    w=d=l=0
    for _ in range(n):
        dk=rnd.sample(deck,5+2*nopp); board=dk[:5]
        p=rank7(hole+board,ns,fl); best=min(rank7(dk[5+2*i:7+2*i]+board,ns,fl) for i in range(nopp))
        if p<best:w+=1
        elif p==best:d+=1
        else:l+=1
    return w/n,d/n,l/n
print('AA vs 1 (sample 20k):',sim(cs('As Ah'),1,20000))
