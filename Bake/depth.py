from base89 import *
out=Path(__file__).resolve().parent
shops=['Atrium','Studio','Sushi']
tenants=[dict(host,x=71.13,z=-272.9,w=15,d=10)]+[next(r for r in rows if r['entry'].endswith(s)) for s in shops[1:]]

from scipy.ndimage import gaussian_filter
from scipy.spatial.transform import Rotation
world=mi.load_dict(build(False))
times=[5,5.25,5.5,5.75,6,6.25,6.5,7,8,9,10,11,12,13,14,15,16,16.5,17.5,19]
sun=np.stack([axis(h) for h in times])

import time
meta=json.loads((out/'grid.json').read_text())
# Project parallel rays onto a receiver-centred orthogonal plane in host space.
atlas=[]
W,H=256,160
for j,room in enumerate(meta['shops']):
 center=np.array(room['center'])+[0,1.5,0]
 for k,d in enumerate(sun):
  right=np.cross([0.,1.,0.],d);right/=np.linalg.norm(right)
  up=np.cross(d,right)
  ext=np.array(room['hi'])+[.3,-1.10,.3]
  M=np.array(room['axes'])
  w,h=[abs(M@v)@ext+.35 for v in (right,up)]
  u=right*(2*w/W);v=up*(2*h/H)
  start=center+60*d+u*(.5-W/2)+v*(.5-H/2)
  depth=np.full((H,W),-64,dtype='<f4')
  for y in range(H):
   row=start+v*y
   for x in range(W):
    si=world.ray_intersect(mi.Ray3f(row+u*x,-d))
    if si.is_valid(): depth[y,x]=60.-float(si.t)
  atlas.append(depth)
  if k%5==0:print(j,k,w,h,np.percentile(depth,[10,90]),flush=True)
buf=np.stack(atlas).astype('<f2').tobytes()
(out/'depth.bin').write_bytes(buf)
print(len(buf),sha(buf))
