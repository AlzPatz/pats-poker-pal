import sys; sys.path.insert(0,'.')
from ranker import *
from collections import Counter
ns,fl,canon,_,_=build()
def key(vals,flush):
    c=Counter(vals); grp=sorted(c.items(),key=lambda kv:(-kv[1],-kv[0]))
    shape=[g[1] for g in grp]; ranks=[g[0] for g in grp]
    s=sorted(set(vals),reverse=True); st=None
    if len(s)==5:
        if s[0]-s[4]==4: st=s[0]
        if s==[14,5,4,3,2]: st=5
    if st and flush: return (8,st)
    if shape==[4,1]: return (7,*ranks)
    if shape==[3,2]: return (6,*ranks)
    if flush: return (5,*s)
    if st: return (4,st)
    if shape==[3,1,1]: return (3,*ranks)
    if shape==[2,2,1]: return (2,*ranks)
    if shape==[2,1,1,1]: return (1,*ranks)
    return (0,*s)
keys=[]
for r in range(1,7463):
    c=canon[r]; flush=(c[-1] in ('sf','f')); vals=[x for x in c if isinstance(x,int)]
    keys.append(key(vals,flush))
print('strictly descending:',all(keys[i]>keys[i+1] for i in range(len(keys)-1)))
