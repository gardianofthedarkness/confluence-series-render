using System;
using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

// Patch-local classification at spawn. Never mutate a shared material or an authored cabin.
static class Room54 {
 struct Cell {public Transform root; public Bounds box;}
 static readonly List<Cell> cells=new List<Cell>();
 public static float Weight(V eye){
  float best=0;
  for(int i=cells.Count-1;i>=0;i--){
   var cell=cells[i];if(!cell.root){cells.RemoveAt(i);continue;}
   if(!cell.root.gameObject.activeInHierarchy)continue;
   var q=cell.root.InverseTransformPoint(eye);var b=cell.box;
   if(q.y>b.center.y+.03f||q.y<b.center.y-4.1f)continue;
   float edge=Mathf.Min(b.extents.x-Mathf.Abs(q.x-b.center.x),b.extents.z-Mathf.Abs(q.z-b.center.z));
   best=Mathf.Max(best,Mathf.SmoothStep(0,1,Mathf.Clamp01((edge+.15f)/1.25f)));
  }
  return best;
 }
 struct Source60 { public MeshRenderer renderer;public V color;public float radius; }
 static readonly List<Source60> sources60=new List<Source60>();
 static readonly Vector4[] position60=new Vector4[16],color60=new Vector4[16];
 static readonly float[] rank60=new float[16];
 static int last60=-1;
 public static void Bind60(Material m,Camera cam){
  if(last60!=Time.frameCount){
   last60=Time.frameCount;Complex85.Tick();Field70.UpdateNear(cam);
   Array.Clear(position60,0,16);Array.Clear(color60,0,16);Array.Clear(rank60,0,16);
   var center=cam.transform.position;
   for(int i=sources60.Count-1;i>=0;i--){
    var source=sources60[i];var r=source.renderer;
    if(!r){sources60.RemoveAt(i);continue;}
    if(!r.enabled||!r.gameObject.activeInHierarchy)continue;
    V p=r.bounds.center;var delta=p-center;float dist=delta.sqrMagnitude;
    if(dist>3600||V.Dot(delta,cam.transform.forward)<-6)continue;
    float score=source.color.magnitude*source.radius/(18+dist);
    if(score<=rank60[7])continue;
    int j=7;
    for(;j>0&&score>rank60[j-1];j--){rank60[j]=rank60[j-1];position60[j]=position60[j-1];color60[j]=color60[j-1];}
    rank60[j]=score;position60[j]=new Vector4(p.x,p.y,p.z,source.radius);
    color60[j]=new Vector4(source.color.x,source.color.y,source.color.z,1);
   }
   if(Time.frameCount%60==0)Debug.Log("EMIT60 "+sources60.Count+" best "+position60[0]+" "+color60[0]);
  }
  m.SetVectorArray("_Src60",position60);m.SetVectorArray("_Col60",color60);
 }
 struct Piece { public MeshRenderer r; public Bounds b; public string label; }
 static Bounds Local(Matrix4x4 m,Bounds b){
  V e=b.extents;
  var x=m.MultiplyVector(new V(e.x,0,0));var y=m.MultiplyVector(new V(0,e.y,0));var z=m.MultiplyVector(new V(0,0,e.z));
  return new Bounds(m.MultiplyPoint3x4(b.center),2*(Abs(x)+Abs(y)+Abs(z)));
 }
 static V Abs(V v)=>new V(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
 public static void Apply(GameObject root){
  var pieces=new List<Piece>();var lids=new List<Bounds>();var openings=new List<Bounds>();var emit=new List<V>();
  var inv=root.transform.worldToLocalMatrix;
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
   if(!r.sharedMaterial)continue;
   string s=(r.transform.parent.name+" "+r.name).ToLowerInvariant();
   var b=Local(inv*r.localToWorldMatrix,r.localBounds);
   var glow60=r.sharedMaterial.GetVector("_GlowRGB");
   V color60=new V(glow60.x,glow60.y,glow60.z);
   var size60=r.bounds.size;
   if(color60.sqrMagnitude>.0225f&&size60.magnitude>.18f&&size60.magnitude<26&&sources60.Count<4096){
    float radius60=Mathf.Clamp(Mathf.Sqrt(size60.x*size60.y+size60.y*size60.z+size60.x*size60.z),.36f,4.5f);
    sources60.Add(new Source60{renderer=r,color=color60/Mathf.Max(.86f,color60.magnitude),radius=radius60});
   }
   pieces.Add(new Piece{r=r,b=b,label=s});
   if((s.Contains("ceiling")||s.Contains("soffit_inside"))&&b.size.x>1.6f&&b.size.z>1.6f&&b.size.y<.65f&&lids.Count<32)lids.Add(b);
   if((s.Contains("shopfront")||s.Contains("portal_street")||s.Contains("window")||s.Contains("storefront"))&&b.size.y>1&&openings.Count<32)openings.Add(b);
   if(emit.Count<64&&(s.Contains("lamp")||s.Contains("led")||s.Contains("halogen")||s.Contains("light")||s.Contains("indirect"))&&r.sharedMaterial.GetVector("_GlowRGB").sqrMagnitude>.002f)emit.Add(b.center);
  }
  if(lids.Count==0)return;
  Field70 field=null;
  if(emit.Count>0&&root.GetComponent<Field70>()==null){
   field=root.AddComponent<Field70>();
   Bounds region=lids[0];foreach(var lid in lids)region.Encapsulate(lid);
   region.Encapsulate(region.min-V.up*4.8f);
   field.box=region;
   foreach(var o in openings){
    float thick=Mathf.Min(o.size.x,o.size.z), span=Mathf.Max(o.size.x,o.size.z);
    if(thick<.06f && span>.65f && span>thick*8)field.panes.Add(o);
   }
   field.panes.Sort((u,v)=>(v.size.y*Mathf.Max(v.size.x,v.size.z)).CompareTo(u.size.y*Mathf.Max(u.size.x,u.size.z)));
   foreach(var piece in pieces){
    var bounds=piece.b;var size=bounds.size;
    if(!region.Intersects(bounds))continue;
    if(field.panes.Contains(bounds)){
      var mat=piece.r.sharedMaterial;
      float trans=mat.GetVector("_Optic").y;
      Debug.Log("GLASS71 "+root.name+" "+piece.label+" "+mat.shader.name+" T="+trans+" "+bounds);
      if(trans>.01f||mat.shader.name.Contains("Glass")||piece.label.Contains("glass"))field.glass.Add(piece.r);
    }
    if(emit.Contains(bounds.center)&&field.lights.Count<24){
     V e=bounds.extents;var glow=piece.r.sharedMaterial.GetVector("_GlowRGB");
     field.lights.Add(new Field70.Emitter{center=bounds.center,extent=(e.x>=e.z?V.right*e.x:V.forward*e.z)*.77f,flux=Mathf.Clamp(glow.magnitude,.35f,1.5f)});
    }else if(field.blockers.Count<20&&size.y>.95f&&Mathf.Max(size.x,size.z)>.55f&&Mathf.Min(size.x,size.z)<.85f&&(piece.label.Contains("partition")||piece.label.Contains("shelf")||piece.label.Contains("wall")||piece.label.Contains("rack"))&&!piece.label.Contains("glass")&&!piece.label.Contains("window"))field.blockers.Add(bounds);
   }
   if(field.lights.Count>0)field.Register();
  }


  foreach(var b in lids)cells.Add(new Cell{root=root.transform,box=b});int n=0,hits=0;var mp=new MaterialPropertyBlock();
  foreach(var part in pieces){
   var r=part.r;var p=part.b.center;var label=part.label;
   if(label.Contains("exterior")||label.Contains("facade")||label.Contains("shopfront")||label.Contains("roof")||label.Contains("street")||label.Contains("window")||label.Contains("signage"))continue;
   bool floor71=field && label.Contains("floor") && part.b.size.y<.45f;
   float best=4.8f;Bounds room=default;
   foreach(var b in lids){
    if(floor71&&(part.b.min.x<b.min.x-.25f||part.b.max.x>b.max.x+.25f||part.b.min.z<b.min.z-.25f||part.b.max.z>b.max.z+.25f))continue;
    float d=b.center.y-p.y;
    if(d<-.12f||d>=best||p.x<b.min.x||p.x>b.max.x||p.z<b.min.z||p.z>b.max.z)continue;
    room=b;best=d;
   }
   if(best>=4.8f||part.b.size.y>5||part.b.size.x>room.size.x+.5f||part.b.size.z>room.size.z+.5f)continue;
   float near=5;
   foreach(var o in openings)near=Mathf.Min(near,V.Distance(o.ClosestPoint(p),p));
   float cover=Mathf.Lerp(.32f,.96f,Mathf.SmoothStep(0,1,Mathf.Clamp01(near/3.6f)));
   r.GetPropertyBlock(mp);
   if(floor71)Debug.Log("FLOOR71 "+root.name+" "+label+" "+part.b+" "+room+" prior="+mp.GetFloat("_Indoors"));
   if(mp.GetFloat("_Indoors")>0||mp.GetVector("_LightAt").w>0){
    if(floor71&&mp.GetFloat("_Indoors")>0)field.parts.Add(r);
    continue;
   }
   mp.SetFloat("_Indoors",cover);
   V lamp=default;float dist=25;
   foreach(var v in emit){
    if(v.y<room.center.y-1.1f||v.y>room.center.y+.1f||v.x<room.min.x||v.x>room.max.x||v.z<room.min.z||v.z>room.max.z)continue;
    float d=(v-p).sqrMagnitude;if(d<dist&&d>.04f){dist=d;lamp=v;}
   }
   if(dist<25){var w=root.transform.TransformPoint(lamp);mp.SetVector("_LightAt",new Vector4(w.x,w.y,w.z,1.05f*cover*Mathf.Clamp01((25-dist)/8)));hits++;}
   r.SetPropertyBlock(mp);if(field)field.parts.Add(r);n++;
  }
  Debug.Log("ROOM54 "+root.name+" ceilings="+lids.Count+" openings="+openings.Count+" sources="+emit.Count+" indoor="+n+"/"+pieces.Count+" local="+hits);
 }
}
