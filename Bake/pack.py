from pathlib import Path
import numpy as np, json,hashlib
p=Path(__file__).parent
out=p/'volumes';out.mkdir(exist_ok=True)
meta={};lines=[]
def encode(a):
 peak=a.max(axis=-1)
 exp=np.clip(np.floor(np.log2(np.maximum(peak,2.**-16)))+16,0,31)
 exp=np.minimum(31,exp+(np.rint(np.ldexp(peak,24-exp.astype(int)))>=512)).astype(np.uint32)
 rgb=np.clip(np.rint(a*np.exp2(24.-exp[...,None])),0,511).astype(np.uint32)
 return (rgb[...,0]|(rgb[...,1]<<9)|(rgb[...,2]<<18)|(exp<<27)).astype('<u4')
def decode(v):
 return np.stack([(v>>k)&511 for k in (0,9,18)],-1)*np.exp2((v>>27).astype(float)-24)[...,None]
assert np.array_equal(encode(np.array([[0.,0,0],[1.,1.,1.]])),[0,0x84020100])
index={e['id']:e for e in json.loads(Path('Forge09/s2/ApartmentPack/Index.json').read_bytes())['entries']}
for slug in ['games','records','mall']:
 m,s=[json.loads((p/f'{slug}-{x}.json').read_text()) for x in ['night','sky']]
 for k in ['hashes','placement','dims','low','high','pins']:assert m[k]==s[k]
 for key,h in m['hashes'].items():assert index[key]['hash']==h
 assert s['illuminant']=='constant sky only'
 group=[]
 for k in ['night','sky']:
  a=np.load(p/f'{slug}-{k}.npz')['clean']
  assert np.isfinite(a).all() and (a>=0).all() and a.max()<65408
  group.append(a.transpose(3,0,1,2,4))
 data=np.concatenate(group);encoded=encode(data)
 err=decode(encoded)-data
 rel=float(np.linalg.norm(err)/np.linalg.norm(data));assert rel<.003
 raw=encoded.tobytes()
 digest=hashlib.sha256(raw).hexdigest()
 (out/(digest+'.rgb9')).write_bytes(raw)
 r=m['placement'];dims=','.join(map(str,m['dims']))
 pos=','.join(r[k]+'f' for k in 'xyz')
 lines.append(f""" if(t.name.Contains("{r['entry']}") && (t.position-new Vector3({pos})).sqrMagnitude<.0025f && Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y,{r['yaw']}f))<.1f)
 return new Ticket("{digest}",new Vector3({dims}),{len(raw)});""")
 if slug=='mall':
  mall=lines.pop().split('return new Ticket')[1].strip()
 meta[slug]=dict(digest=digest,bytes=len(raw),relative_rms=rel,max_abs=float(abs(err).max()),source=m['hashes'],placement=r)
 print(slug,rel,len(raw))
(p/'volumes.json').write_text(json.dumps(meta,indent=2))
(p/'Transport81.cs').write_text((p/'loader.cs.txt').read_text().replace(' public static Ticket Lookup', ' public static Ticket MallTicket(){return new Ticket'+mall+'}\\n public static Ticket Lookup'.replace('\\n','\n')).replace('//LOOKUP','\n'.join(lines)))


