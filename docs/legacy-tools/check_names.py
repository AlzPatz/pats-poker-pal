import sys; sys.path.insert(0,'.')
from ranker import *
ns,fl,canon,n,m=build()
print('nonsuited entries',len(ns),'flush entries',len(fl),'high',n,'flush',m)
print('ranks covered', sorted(set(ns.values())|set(fl.values()))==list(range(1,7463)))
W={14:'Ace',13:'King',12:'Queen',11:'Jack',10:'Ten',9:'Nine',8:'Eight',7:'Seven',6:'Six',5:'Five',4:'Four',3:'Three',2:'Two'}
PL={14:'Aces',13:'Kings',12:'Queens',11:'Jacks',10:'Tens',9:'Nines',8:'Eights',7:'Sevens',6:'Sixes',5:'Fives',4:'Fours',3:'Threes',2:'Twos'}
names={int(l.split('\t')[0]):l.rstrip('\n').split('\t')[1] for l in open('names.tsv')}
bad=0
for r in range(1,7463):
    c=canon[r]; nm=names[r]
    if r==1: exp=' Royal Flush'
    elif r<=10: exp=f' {W[c[0]]}-High Straight Flush'
    elif r<=166: exp=f' Four of a Kind {PL[c[0]]}'
    elif r<=322: exp=f' Full House  {PL[c[0]]} Full over {PL[c[3]]}'
    elif r<=1599: exp=f' {W[c[0]]}-High Flush'
    elif r<=1609: exp=f' {W[c[0]]}-High Straight'
    elif r<=2467: exp=f' Three of a Kind - {PL[c[0]]}'
    elif r<=3325: exp=f' Two Pair - {PL[c[0]]} and {PL[c[2]]}'
    elif r<=6185: exp=f' Pair of {PL[c[0]]}'
    else: exp=f' {W[c[0]]}-High'
    if exp!=nm:
        bad+=1
        if bad<15: print(r,repr(nm),'expected',repr(exp),c)
print('mismatches',bad)
