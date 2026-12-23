from base89 import *
out=Path(__file__).resolve().parent
shops=['Atrium','Studio','Sushi']
tenants=[dict(host,x=71.13,z=-272.9,w=15,d=10)]+[next(r for r in rows if r['entry'].endswith(s)) for s in shops[1:]]

from scipy.ndimage import gaussian_filter
from scipy.spatial.transform import Rotation
world=mi.load_dict(build(False))
times=[5,5.25,5.5,5.75,6,6.25,6.5,7,8,9,10,11,12,13,14,15,16,16.5,17.5,19]
sun=np.stack([axis(h) for h in times])
N=384
a=np.arange(N);h=1-2*(a+.5)/N;t=a*2.39996322972865
dirs0=np.stack((np.sqrt(1-h*h)*np.cos(t),h,np.sqrt(1-h*h)*np.sin(t)),1)
axes=np.vstack((np.eye(3),-np.eye(3)))


meta=json.loads((out/'grid.json').read_text())
assert meta['times']==times
grids=[]
for j,room in enumerate(meta['shops']):
 name=room['name']
 M=np.array(room['axes']).T
 lo=np.array(room['lo']);hi=np.array(room['hi']);origin=np.array(room['center'])
 cache=out/(name+'.npy')
 if not cache.exists():
  field=np.zeros((13,5,17,28),'f')
  for z,y,x in np.ndindex(13,5,17):
   pt=origin+M@(lo+(hi-lo)*[x/16,y/4,z/12])
   # Fixed stratified sky and lower hemisphere. Opaque scene only, through tagged panes.
   dirs=dirs0@M.T
   clear=np.array([not world.ray_test(mi.Ray3f(pt,v)) for v in dirs])
   if not clear.any(): continue
   weight=.24+.76*np.clip(dirs[:,1]*1.8+.6,0,1)
   cell=field[z,y,x]
   cell[:6]=(4/N)*np.maximum(axes@dirs0[clear].T,0)@weight[clear]
   cell[6]=clear.mean()
   cell[7]=weight[clear].sum()/N
   cell[8:]=[not world.ray_test(mi.Ray3f(pt,v)) for v in sun]
  np.save(cache,field)
 field=np.load(cache)
 print(name,'exposure',np.percentile(field[...,6],[10,50,90,100]),'sun',field[...,8:].mean(axis=(0,1,2)),flush=True)
 field=gaussian_filter(field,(.58,.42,.58,0))
 field=field.reshape(13,5,17,7,4).transpose(3,0,1,2,4)
 grids.append(field)
atlas=np.stack(grids).reshape(273,5,17,4)
assert np.isfinite(atlas).all()
(out/'daylight.bin').write_bytes(np.rint(np.sqrt(atlas.clip(0,1))*255).astype('u1').tobytes())
print('complete',sha((out/'daylight.bin').read_bytes()))
