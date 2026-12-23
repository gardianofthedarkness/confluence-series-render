from city import *
out=Path(__file__).resolve().parent
dest=out
rows=list(csv.DictReader((dest/'placements.csv').open()))
host=next(r for r in rows if r['entry']=='S2Seikan15')
R=rot(host['yaw'])

sources=json.loads((out/'probe.json').read_text())['sources']
def build(emit):
 scene={'type':'scene'}
 for r in rows:
  key=r['entry']
  if key not in sources: continue
  shapes,digest=geometry(r,host,emit,True)
  assert digest==sources[key]
  scene.update({key+'_'+k:v for k,v in shapes.items()})
 return scene

hours=np.arange(5,19,.25)
lat=np.deg2rad(35.68)
dec=np.deg2rad(23.44*np.sin(2*np.pi*(172-81)/365))
def axis(hour):
 t=np.deg2rad((hour-12)*15)
 return R.T@np.array([-np.cos(dec)*np.sin(t),np.sin(lat)*np.sin(dec)+np.cos(lat)*np.cos(dec)*np.cos(t),np.cos(lat)*np.sin(dec)-np.sin(lat)*np.cos(dec)*np.cos(t)])
