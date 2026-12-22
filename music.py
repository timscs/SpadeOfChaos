import numpy as n
rng=n.random.default_rng(42)
sr=22050
beat=.8
a=n.zeros(round(sr*beat*64))
def note(start,key,vol,length,bass=False):
 t=n.arange(round(sr*length))/sr
 x=t*2*n.pi*440*2**((key-69)/12)
 y=(n.sin(x)+.23*n.sin(x*2.001)+.056*n.sin(x*3.01))*n.exp(-t*4/length)*(1-n.exp(-t*65))*n.minimum(1,(length-t)*4)
 for offset,g in [(0,1),(.26,.09),(.39,.06)]:
  a[(round((start*beat+offset)*sr)+n.arange(len(y)))%len(a)]+=y*vol*g
for i,(root,ch) in enumerate([(41,[57,60,64,67]),(38,[53,57,60,64]),(43,[58,62,65,69]),(36,[52,58,62,67]),(41,[57,60,64,67]),(45,[55,60,64,69]),(43,[53,58,62,69]),(36,[52,57,58,62])]*2):
 b=i*4
 note(b,root,.23,2.7)
 note(b+2.6,root+7,.11,1.2)
 for j,k in enumerate(ch):note(b+j*.071,k,.102,3.7)
 for j,k in enumerate([[72,76,74],[72,69],[70,74,77],[76,72],[69,72],[76,79,76],[74,70],[69,67],[72,79,81],[76,74],[77,74,70],[72,76],[79,76,72],[69,72,76],[77,74],[72,67]][i]):
  note(b+[.65,1.65,2.15][j],k,.125,2.1)
def save(name,y): (y/max(abs(y))*14500).astype('<i2').tofile('Quartet/'+name+'.pcm')
save('Lounge',a)
a=n.zeros(sr)
for i,t0 in enumerate([.01,.085]+list(.15+.55*n.linspace(0,1,52)**.86)+[.764,.815]):
 t=n.arange(1900)/sr
 f=rng.uniform(480,990)
 noise=rng.normal(size=len(t))
 y=(.36*noise+.46*n.sin(6.28*f*t/(1+7*t))+.8*n.sin(2.9*f*t))*n.exp(-t*122)*(1-n.exp(-t*1700))
 if i<2:y=n.convolve(noise,n.ones(8)/8,'same')*n.sin(n.pi*t/.086)**2*.8
 if i>=54:y+=1.2*n.sin(t*980)*n.exp(-t*49)
 p=int((t0+rng.uniform(0,.005))*sr)
 a[p:p+len(t)]+=y*rng.uniform(.48,1)
save('Shuffle',a)
