from city import *
from scipy.ndimage import gaussian_filter
from scipy.spatial.transform import Rotation
import cv2
cv2.setNumThreads(1)
def solve(slug,mode,N):
 start=time.monotonic()
 world,meta=setup(slug,mode)
 integ=mi.load_dict({'type':'path','max_depth':7,'rr_depth':5})
 sampler=mi.load_dict({'type':'independent'});sampler.seed(819)
 w,d=(10,6) if slug=='games' else (6,10)
 lo=np.array([-w/2+.19,.23,-d/2+.19]);hi=np.array([w/2-.19,2.74,d/2-.19])
 nx,ny,nz=w*2-1,7,d*2-1
 if slug=='mall':
  lo=np.array([-16.,.55,-15.]);hi=np.array([16.,32.05,15.]);nx,ny,nz=17,22,16
 rng=np.random.default_rng(119)
 normals=np.vstack((np.eye(3),-np.eye(3)))
 a=np.arange(N);h=1-2*(a+.5)/N;t=a*2.39996322972865
 directions=np.stack([np.sqrt(1-h*h)*np.cos(t),h,np.sqrt(1-h*h)*np.sin(t)],axis=1)
 field=np.empty((nz,ny,nx,6,3),np.float32)
 for z,y,x in np.ndindex(nz,ny,nx):
  pt=lo+(hi-lo)*[x,y,z]/np.array([nx-1,ny-1,nz-1])
  dirs=directions@Rotation.random(random_state=rng).as_matrix()
  values=np.array([np.array(integ.sample(world,sampler,mi.RayDifferential3f(mi.Ray3f(pt,v)))[0]) for v in dirs])
  field[z,y,x]=np.maximum(normals@dirs.T,0)@values*(4/N)
 assert np.isfinite(field).all() and field.mean()>0
 # Local bilateral filter with luminance edges. Filter transport only.
 base=gaussian_filter(field,(.52,.52,.52,0,0))
 # Symmetric pairwise diffusion keeps each channel sum invariant.
 clean=field.copy()
 for axis in range(3):
  sl=[slice(None)]*5;sl[axis]=slice(1,None);i=tuple(sl)
  sl[axis]=slice(None,-1);j=tuple(sl)
  delta=abs(base[i]-base[j]).mean(-1,keepdims=True)
  scale=(base[i]+base[j]).mean(-1,keepdims=True)*.22+.002
  flux=.13*np.exp(-(delta/scale)**2)*(field[i]-field[j])
  clean[i]-=flux;clean[j]+=flux
 assert np.allclose(clean.sum(axis=(0,1,2),dtype=float),field.sum(axis=(0,1,2),dtype=float),rtol=1e-5)
 np.savez_compressed(p/f'{slug}-{mode}.npz',raw=field,clean=clean)
 meta.update(low=lo.tolist(),high=hi.tolist(),dims=[nx,ny,nz],rays=N,seconds=time.monotonic()-start)
 (p/f'{slug}-{mode}.json').write_text(json.dumps(meta,indent=2))
 print(slug,mode,meta['seconds'],np.percentile(clean,[10,50,90,99,100]),flush=True)

for slug in ('mall','records','games'):
 if not (p/f'{slug}-sky.json').exists():
  solve(slug,'sky',384 if slug=='mall' else 1536)

