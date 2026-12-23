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

def probe(pt,M,rng):
 dirs=dirs0@Rotation.random(random_state=rng).as_matrix()
 weights=(4/N)*np.maximum(axes@dirs.T,0)
 dirs=dirs@M.T
 rgb=np.zeros((len(sun),N,3))
 misses=0
 for j,d in enumerate(dirs):
  si=world.ray_intersect(mi.Ray3f(pt,d))
  if not si.is_valid():
   misses+=1
   continue
  normal=np.array(si.n,dtype=float)
  if d@normal>0:normal=-normal
  start=np.array(si.p)+normal*.003
  gain=np.maximum(0,sun@normal)
  color=np.array(si.bsdf().eval_diffuse_reflectance(si))
  for k in np.flatnonzero(gain):
   if not world.ray_test(mi.Ray3f(start,sun[k])):
    rgb[k,j]=gain[k]*color/np.pi
 return weights@rgb


meta=[]
for site,(name,r) in enumerate(zip(shops,tenants)):
 C=R.T@(pos(r)-pos(host));M=R.T@rot(r['yaw'])
 size=np.array([float(r['w']),2.65,float(r['d'])])
 lo=size*[-.5,0,-.5]+[.21,.21,.21];hi=size*[.5,1,.5]-[.21,0,.21]
 meta.append(dict(name=name,center=C.tolist(),axes=M.T.tolist(),lo=lo.tolist(),hi=hi.tolist()))
 (out/'grid.json').write_text(json.dumps(dict(times=times,shops=meta)))
 for z in range(5):
  fn=out/f'{name}-{z}.npy'
  if fn.exists():continue
  rng=np.random.default_rng(123+site*11+z)
  block=np.empty((3,7,len(times),6,3),np.float32)
  for y,x in np.ndindex(3,7):
   pt=C+M@(lo+(hi-lo)*[x/6,y/2,z/4])
   block[y,x]=probe(pt,M,rng)
  assert np.isfinite(block).all()
  np.save(fn,block)
  print(name,z,block.mean(),block.max(),flush=True)
atlas=[]
for t in range(len(times)):
 for name in shops:
  grid=np.stack([np.load(out/f'{name}-{z}.npy')[:,:,t] for z in range(5)])
  atlas.append(gaussian_filter(grid,(.53,.38,.53,0,0)).transpose(3,0,1,2,4))
rgb=np.stack(atlas).reshape(1800,3,7,3)
def encode(a):
 peak=a.max(axis=-1)
 exp=np.clip(np.floor(np.log2(np.maximum(peak,2.**-16)))+16,0,31)
 exp=np.minimum(31,exp+(np.rint(np.ldexp(peak,24-exp.astype(int)))>=512)).astype(np.uint32)
 rgb=np.clip(np.rint(a*np.exp2(24.-exp[...,None])),0,511).astype(np.uint32)
 return (rgb[...,0]|(rgb[...,1]<<9)|(rgb[...,2]<<18)|(exp<<27)).astype('<u4')
def decode(v):
 return np.stack([(v>>k)&511 for k in (0,9,18)],-1)*np.exp2((v>>27).astype(float)-24)[...,None]
assert np.array_equal(encode(np.array([[0.,0,0],[1.,1.,1.]])),[0,0x84020100])
q=encode(rgb)
assert np.abs(decode(q)-rgb).sum()/rgb.sum()<.005
(out/'solar.rgb9').write_bytes(q.tobytes())
print(q.nbytes,sha(q.tobytes()))
for i,name in enumerate(shops):
 m=rgb.reshape(20,3,6,5,3,7,3)[:,i].mean(axis=(1,2,3,4,5))
 print(name,[(times[k],round(float(m[k]),6)) for k in np.argsort(-m)[:5]])
