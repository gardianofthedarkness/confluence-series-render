from pathlib import Path
import sys,json,struct,hashlib,time,csv
p=Path(__file__).resolve().parent
sys.path.insert(0,str(p.parent/'C8/deps'))
import numpy as np
import mitsuba as mi
mi.set_variant('scalar_rgb')
import drjit as dr
dr.set_thread_count(2)
T=mi.ScalarTransform4f
root=Path('Forge09/s2/ApartmentPack')
pin=next(Path('R09/C71/test-0b34ea91-061feaf3').glob('2e0*/raw'))
def sha(b):return hashlib.sha256(b).hexdigest()
from PIL import Image
import io,math
def rot(y):
 t=np.deg2rad(float(y));c,s=np.cos(t),np.sin(t)
 return np.array([[-c,0,s],[0,1,0],[s,0,c]])
def pos(r):return np.array([float(r[k]) for k in 'xyz'])
def geometry(r,target,fixtures,opaque_only=False):
 name=r['entry']
 shell=name=='S2Seikan15'
 R=rot(target['yaw'])
 M=R.T@rot(r['yaw'])
 e=next(x for x in json.loads((root/'Index.json').read_bytes())['entries'] if x['id']==name)
 payload=(root/'Finished'/e['file']).read_bytes()
 assert sha(payload)==e['hash']
 size=struct.unpack_from('<I',payload,12)[0]
 g=json.loads(payload[20:20+size]);buf=memoryview(payload)[28+size:]
 def read(i):
  a=g['accessors'][i];b=g['bufferViews'][a['bufferView']]
  dt={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
  dim={'VEC2':2,'VEC3':3,'SCALAR':1}[a['type']]
  assert 'sparse' not in a and b.get('buffer',0)==0
  return np.ndarray((a['count'],dim),dtype=dt,buffer=buf,offset=b.get('byteOffset',0)+a.get('byteOffset',0),strides=(b.get('byteStride',dim*np.dtype(dt).itemsize),np.dtype(dt).itemsize))
 groups={}
 def visit(idx,t):
  n=g['nodes'][idx];assert not set(n).intersection(['scale','rotation','matrix'])
  t=t+np.array(n.get('translation',[0,0,0]))
  for j in n.get('children',[]):visit(j,t)
  if 'mesh' not in n:return
  for m in g['meshes'][n['mesh']]['primitives']:
   assert m.get('mode',4)==4
   mat=g['materials'][m['material']]
   glass=mat['name'].lower() in ('glass','skyglass','shopglass','floatglass','shopfront','display pane')
   key=(m['material'],glass)
   v,f,uv,count=groups.setdefault(key,[[],[],[],0])
   xyz=read(m['attributes']['POSITION'])+t+np.array(e['base'])*[-1,1,1]
   v.append(xyz@M.T+R.T@(pos(r)-pos(target)));f.append(read(m['indices']).astype(np.uint32)+count);groups[key][3]+=len(v[-1])
   uv.append(read(m['attributes']['TEXCOORD_0']) if 'TEXCOORD_0' in m['attributes'] else np.zeros((len(xyz),2)))
 for idx in g['scenes'][g['scene']]['nodes']:visit(idx,np.zeros(3))
 objects={}
 for k,((idx,glass),(v,f,uv,count)) in enumerate(groups.items()):
  if glass and opaque_only:continue
  mat=g['materials'][idx];pbr=mat.get('pbrMetallicRoughness',{})
  c=np.array(pbr.get('baseColorFactor',[1]*4)[:3])
  texture={'type':'rgb','value':c.tolist()}
  if 'baseColorTexture' in pbr:
   img=g['images'][g['textures'][pbr['baseColorTexture']['index']]['source']]
   bv=g['bufferViews'][img['bufferView']];off=bv.get('byteOffset',0)
   im=Image.open(io.BytesIO(buf[off:off+bv['byteLength']])).convert('RGB')
   im.thumbnail((64,64) if shell else (512,512))
   pixels=np.asarray(im,np.float32)/255
   pixels=np.where(pixels<.04045,pixels/12.92,((pixels+.055)/1.055)**2.4)*c
   texture={'type':'bitmap','bitmap':mi.Bitmap(np.array(pixels,dtype=np.float32)),'raw':True}
  prop=mi.Properties()
  bs={'type':'null'} if glass else {'type':'twosided','nested':{'type':'diffuse','reflectance':texture}}
  if glass:bs={'type':'thindielectric','int_ior':1.5}
  prop['bsdf']=mi.load_dict(bs)
  power=np.array(mat.get('emissiveFactor',[0]*3))*mat.get('extensions',{}).get('KHR_materials_emissive_strength',{}).get('emissiveStrength',1)
  if fixtures and power.max()>0 :
   rad={'type':'rgb','value':power.tolist()}
   if 'emissiveTexture' in mat:
    img=g['images'][g['textures'][mat['emissiveTexture']['index']]['source']]
    bv=g['bufferViews'][img['bufferView']];off=bv.get('byteOffset',0)
    im=Image.open(io.BytesIO(buf[off:off+bv['byteLength']])).convert('RGB');im.thumbnail((256,256))
    pix=np.asarray(im,np.float32)/255
    pix=np.where(pix<.04045,pix/12.92,((pix+.055)/1.055)**2.4)*power
    rad={'type':'bitmap','bitmap':mi.Bitmap(np.array(pix,dtype=np.float32)),'raw':True}
   prop['emitter']=mi.load_dict({'type':'area','radiance':rad})
  faces=np.concatenate(f).ravel()
  mesh=mi.Mesh('group'+str(k),count,len(faces)//3,prop,False,True)
  params=mi.traverse(mesh);params['vertex_positions']=np.concatenate(v).astype(np.float32).ravel();params['faces']=faces;params['vertex_texcoords']=np.concatenate(uv).astype(np.float32).ravel();params.update()
  objects[('shell' if shell else 'shop')+str(k)]=mesh
 return objects,e['hash']
def complex_scene(slug,mode):
 global pin
 pin=next(Path('R09/C71/test-0b34ea91-061feaf3').glob(('2e0' if slug=='games' else 'b91')+'*/raw'))
 rows=list(csv.DictReader((pin/'placements.csv').open()))
 target=next(x for x in rows if x['entry']=='S2Seikan15');R=rot(target['yaw'])
 world={'type':'scene'};hashes={}
 for row in rows:
  if not row['entry'].startswith('S2') or max(abs((R.T@(pos(row)-pos(target)))[[0,2]])/[16.85,15.63])>1:continue
  key=row['entry'];print(key,flush=True)
  meshes,h=geometry(row,target,mode!='sky');world.update({key+'_'+k:v for k,v in meshes.items()});hashes[key]=h
 sun=R.T@np.array([-.59,.71,-.37]);sun/=np.linalg.norm(sun)
 if mode!='night':
  scale=.88*(1-.55*.13) if mode=='day' else 1.
  # C88 diffuse sky only. Sunlight evaluated against live shadow maps.
  world['sky']={'type':'constant','radiance':{'type':'rgb','value':[scale*v for v in [.36,.43,.52]]}}
 shots=[]
 for row in list(csv.reader((pin/'shots.csv').open()))[::3]:
  eye,aim=[R.T@(np.array(row[j:j+3],float)-pos(target)) for j in (0,3)]
  shots.append(dict(eye=eye.tolist(),aim=aim.tolist(),fov=float(row[6])))
 meta=dict(slug=slug,hashes=hashes,placement=target,shots=shots,sun=sun.tolist(),pins={k:sha((pin/k).read_bytes()) for k in ('placements.csv','shots.csv','cameras.csv')})
 assert mode=='sky' and 'sun' not in world
 meta.pop('sun');meta['illuminant']='constant sky only'
 return mi.load_dict(world),meta

def room_scene(slug,mode):
 global pin
 pin=next(Path('R09/C71/test-0b34ea91-061feaf3').glob(('2e0' if slug=='games' else 'b91')+'*/raw'))
 rows=list(csv.DictReader((pin/'placements.csv').open()))
 target=rows[0];R=rot(target['yaw'])
 world={'type':'scene'};hashes={}
 for row in [target,next(x for x in rows if x['entry']=='S2Seikan15')]:
  meshes,h=geometry(row,target,mode!='sky');world.update(meshes);hashes[row['entry']]=h
 sun=R.T@np.array([-.59,.71,-.37]);sun/=np.linalg.norm(sun)
 if mode!='night':
  scale=.88*(1-.55*.13) if mode=='day' else 1.
  # C88 diffuse sky only. Sunlight evaluated against live shadow maps.
  world['sky']={'type':'constant','radiance':{'type':'rgb','value':[scale*v for v in [.36,.43,.52]]}}
 shots=[]
 for row in list(csv.reader((pin/'shots.csv').open()))[::3]:
  eye,aim=[R.T@(np.array(row[j:j+3],float)-pos(target)) for j in (0,3)]
  shots.append(dict(eye=eye.tolist(),aim=aim.tolist(),fov=float(row[6])))
 meta=dict(slug=slug,hashes=hashes,placement=target,shots=shots,sun=sun.tolist(),pins={k:sha((pin/k).read_bytes()) for k in ('placements.csv','shots.csv','cameras.csv')})
 assert mode=='sky' and 'sun' not in world
 meta.pop('sun');meta['illuminant']='constant sky only'
 return mi.load_dict(world),meta

def setup(slug,mode):return (complex_scene if slug=='mall' else room_scene)(slug,mode)


